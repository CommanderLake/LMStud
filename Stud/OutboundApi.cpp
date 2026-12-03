#define CURL_STATICLIB
#include "ApiResponse.h"
#include "stud.h"
#include <curl/curl.h>
#include <algorithm>
#include <chrono>
#include <exception>
#include <map>
#include <memory>
#include <stdexcept>
#include <utility>

namespace{
	using namespace Stud::Api;
	using Clock = std::chrono::steady_clock;
	using namespace std::chrono_literals;
	using Event = Stud::OutboundApiEvent;
	struct Cancelled{};
	struct InvalidUrl{};
	struct TransportError{ std::string message; bool timeout; };
	struct HttpError{ Json reply; bool endpointUnavailable; };

	bool StartsWith(const std::string& text, const char* prefix){ return text.find(prefix) == 0; }
	bool EndsWith(const std::string& text, const std::string& suffix){
		return text.size() >= suffix.size() && text.compare(text.size() - suffix.size(), suffix.size(), suffix) == 0;
	}
	int Index(const Json& root, const char* key){
		const auto value = Integer(Field(root, key));
		return value.is_null() ? 0 : value.get<int>();
	}
	Json ConvertContent(const Json& content){
		if(!content.is_array()) return content;
		auto parts = Json::array();
		for(const auto& part : content){
			if(!part.is_object()) continue;
			const auto type = Text(part, "type");
			if(type == "input_text" || type == "output_text"){
				parts.push_back({{"type", "text"}, {"text", Text(part, "text")}});
			} else if(type == "input_image"){
				const auto url = Text(part, "image_url");
				if(Blank(url)) throw std::runtime_error("Chat Completions requires an image URL for this image input.");
				Json image = {{"url", url}};
				if(part.contains("detail")) image["detail"] = Field(part, "detail");
				parts.push_back({{"type", "image_url"}, {"image_url", std::move(image)}});
			} else{
				parts.push_back(part);
			}
		}
		return parts;
	}
	Json ChatMessages(const Json& history){
		auto messages = Json::array();
		Json assistant;
		const auto flush = [&]{
			if(assistant.is_null()) return;
			messages.push_back(std::move(assistant));
			assistant = nullptr;
		};
		for(const auto& item : Items(history)){
			const auto type = Text(item, "type");
			if(type == "reasoning") continue;
			if(type == "function_call"){
				if(assistant.is_null()) assistant = {{"role", "assistant"}, {"content", nullptr}};
				const Json function = {{"name", Field(item, "name")}, {"arguments", Text(item, "arguments")}};
				assistant["tool_calls"].push_back({{"id", Field(item, "call_id")}, {"type", "function"}, {"function", function}});
				continue;
			}
			const auto role = Text(item, "role");
			if(type != "function_call_output" && Blank(role)) continue;
			flush();
			if(type == "function_call_output"){
				messages.push_back({{"role", "tool"}, {"tool_call_id", Field(item, "call_id")}, {"content", ConvertContent(Field(item, "output"))}});
			} else{
				Json message = {{"role", role}, {"content", ConvertContent(Field(item, "content"))}};
				if(role == "assistant") assistant = std::move(message);
				else messages.push_back(std::move(message));
			}
		}
		flush();
		return messages;
	}
	Json ConvertDefinition(const Json& value, const std::string& type, bool chat){
		const auto& nested = Field(value, type.c_str());
		auto definition = nested.is_object() ? nested : value.is_object() ? value : Json::object();
		definition.erase("type");
		if(chat) return {{"type", type}, {type, std::move(definition)}};
		definition["type"] = type;
		return definition;
	}
	Json ConvertTool(const Json& value, bool chat){
		const auto type = Text(Coalesce(Field(value, "type"), Json("function")));
		return type == "function" || type == "custom" ? ConvertDefinition(value, type, chat) : value;
	}
	Json ConvertTools(const Json& tools, bool chat){
		auto converted = Json::array();
		for(const auto& tool : Items(tools)) converted.push_back(ConvertTool(tool, chat));
		return converted;
	}
	Json ConvertChoice(const Json& choice, bool chat){
		if(Text(choice, "type") != "allowed_tools") return choice.is_object() ? ConvertTool(choice, chat) : choice;
		const auto& nested = Field(choice, "allowed_tools");
		const auto& options = nested.is_object() ? nested : choice;
		Json converted = {{"mode", Field(options, "mode")}, {"tools", ConvertTools(Field(options, "tools"), chat)}};
		if(chat) return {{"type", "allowed_tools"}, {"allowed_tools", std::move(converted)}};
		converted["type"] = "allowed_tools";
		return converted;
	}
	bool Enabled(const Json& options, const char* key){ return Field(options, key) == true; }
	void CopyOption(Json& destination, const Json& options, const char* key){
		const auto& value = Field(options, key);
		if(!value.is_null()) destination[key] = value;
	}

	enum class Mode{ Auto, Responses, ChatCompletions };
	class Endpoint{
		std::unique_ptr<CURLU, decltype(&curl_url_cleanup)> url{curl_url(), curl_url_cleanup};
		std::string path;
		std::string Get(CURLUPart part) const{
			char* bytes = nullptr;
			curl_url_get(url.get(), part, &bytes, 0);
			std::unique_ptr<char, decltype(&curl_free)> owned(bytes, curl_free);
			return bytes ? bytes : "";
		}
	public:
		std::string host;
		Mode mode;
		Endpoint(const Json& options) : mode(static_cast<Mode>(Index(options, "mode"))){
			if(!url || curl_url_set(url.get(), CURLUPART_URL, Trim(Text(options, "base_url")).c_str(), 0) != CURLUE_OK) throw InvalidUrl{};
			const auto scheme = Get(CURLUPART_SCHEME);
			host = Lower(Get(CURLUPART_HOST));
			if((scheme != "http" && scheme != "https") || host.empty()) throw InvalidUrl{};
			curl_url_set(url.get(), CURLUPART_FRAGMENT, nullptr, 0);
			curl_url_set(url.get(), CURLUPART_USER, nullptr, 0);
			curl_url_set(url.get(), CURLUPART_PASSWORD, nullptr, 0);
			path = Get(CURLUPART_PATH);
			path.erase(path.find_last_not_of('/') + 1);
			const auto lower = Lower(path);
			if(EndsWith(lower, "/chat/completions")){
				path.resize(path.size() - sizeof("/chat/completions") + 1);
				if(mode == Mode::Auto) mode = Mode::ChatCompletions;
			} else if(EndsWith(lower, "/responses")){
				path.resize(path.size() - sizeof("/responses") + 1);
				if(mode == Mode::Auto) mode = Mode::Responses;
			}
			path.erase(path.find_last_not_of('/') + 1);
			if(path.empty()) path = "/v1";
		}
		std::string Resource(const char* name) const{
			if(curl_url_set(url.get(), CURLUPART_PATH, (path + "/" + name).c_str(), 0) != CURLUE_OK) throw InvalidUrl{};
			return Get(CURLUPART_URL);
		}
		bool Loopback() const{
			return host == "localhost" || host == "[::1]" || (StartsWith(host, "127.") && host.find_first_not_of("0123456789.") == std::string::npos);
		}
	};
	struct Model{
		std::string name, family;
		bool gpt62, oSeries, gpt5, openAi, modernLimit;
		Model(const Json& options, const Endpoint& endpoint)
			: name(Trim(Text(options, "model"))), family(Lower(name.substr(name.find_last_of('/') + 1))),
			  gpt62(StartsWith(family, "gpt-6.2")), oSeries(family.size() > 1 && family[0] == 'o' && family[1] >= '0' && family[1] <= '9'),
			  gpt5(StartsWith(family, "gpt-5")), openAi(endpoint.host == "api.openai.com"),
			  modernLimit(openAi || gpt62 || oSeries || gpt5 || endpoint.host == "generativelanguage.googleapis.com"){}
		bool ReasoningFamily() const{ return gpt62 || oSeries || gpt5; }
	};
	Json Payload(const Json& options, const Model& model, const Json& tools, bool chat, bool stream){
		Json payload = {{"model", model.name}};
		const auto& history = Field(options, "input");
		const auto instructions = Text(options, "instructions");
		const bool store = Enabled(options, "store");
		auto effort = Text(options, "reasoning_effort");
		if(model.gpt62 && effort == "none") effort = "low";
		if(!model.gpt62 && !model.oSeries && (!model.gpt5 || effort == "none")){
			CopyOption(payload, options, "temperature");
			CopyOption(payload, options, "top_p");
		}
		if(stream) payload["stream"] = true;
		const auto& maxTokens = Field(options, "max_tokens");
		if(maxTokens.is_number() && maxTokens > 0)
			payload[chat ? (model.modernLimit ? "max_completion_tokens" : "max_tokens") : "max_output_tokens"] = maxTokens;
		if(chat){
			auto messages = ChatMessages(history);
			if(!Blank(instructions)) messages.insert(messages.begin(), Json{{"role", model.ReasoningFamily() ? "developer" : "system"}, {"content", instructions}});
			payload["messages"] = std::move(messages);
			if(!effort.empty()) payload["reasoning_effort"] = effort;
			if(model.openAi || store || Enabled(options, "explicit_store")) payload["store"] = store;
			if(stream && (model.openAi || Enabled(options, "include_usage"))) payload["stream_options"] = {{"include_usage", true}};
		} else{
			payload["input"] = history;
			if(!Blank(instructions)) payload["instructions"] = instructions;
			payload["store"] = store;
			auto reasoning = Json::object();
			if(!effort.empty()) reasoning["effort"] = effort;
			if(!Field(options, "reasoning_summary").is_null()) reasoning["summary"] = Field(options, "reasoning_summary");
			if(!reasoning.empty()) payload["reasoning"] = std::move(reasoning);
			if(model.openAi && !store && model.ReasoningFamily()) payload["include"] = Json::array({"reasoning.encrypted_content"});
		}
		const auto& format = Field(options, "text_format");
		if(!format.is_null()){
			const auto converted = Text(format, "type") == "json_schema" ? ConvertDefinition(format, "json_schema", chat) : format;
			if(chat) payload["response_format"] = converted;
			else payload["text"] = {{"format", converted}};
		}
		if(!tools.is_null()){
			if(!tools.is_array()) throw std::runtime_error("tools must be an array.");
			if(!tools.empty()) payload["tools"] = ConvertTools(tools, chat);
		}
		if(!chat || !model.gpt62){
			const auto& choice = Field(options, "tool_choice");
			if(!choice.is_null()) payload["tool_choice"] = ConvertChoice(choice, chat);
			CopyOption(payload, options, "parallel_tool_calls");
		}
		return payload;
	}

	struct Callbacks{
		Stud::OutboundApiCallback callback;
		void* user;
		bool Notify(Event event, const std::string& value = {}) const{
			if(!callback) return false;
			const auto status = callback(event, value.data(), value.size(), user);
			if(status < 0) throw Cancelled{};
			return status > 0;
		}
	};
	class Stream{
		struct Call{ std::string id, name, arguments; };
		const Callbacks& callbacks;
		const bool forwardEvents;
		std::map<int, Call> calls;
		std::map<int, Json> items;
		std::string line, data, event, body, text, reasoning, refusal;
		Json final, finish, id, usage;
		bool responses = false, sawData = false, skipLf = false, firstLine = true;

		void Append(const std::string& delta, bool forward){
			if(delta.empty()) return;
			text += delta;
			if(forward) callbacks.Notify(Event::Text, delta);
		}
		void Process(){
			if(Blank(data)) return;
			if(Trim(data) == "[DONE]"){
				done = true;
				return;
			}
			const auto root = ParseBody(data);
			const auto& response = Field(root, "response");
			const auto type = Text(Coalesce(Field(root, "type"), Json(event)));
			responses |= StartsWith(type, "response.");
			const bool forwarded = forwardEvents && callbacks.Notify(Event::Response, root.dump());
			const auto& eventId = Coalesce(Field(root, "id"), Field(response, "id"));
			if(!eventId.is_null()) id = eventId;
			if(type == "error" || type == "response.failed"){
				const auto& message = Coalesce(Field(Field(response, "error"), "message"),
					Coalesce(Field(Field(root, "error"), "message"), Field(root, "message")));
				throw std::runtime_error(message.is_null() ? "The upstream stream failed." : Text(message));
			}
			if(type == "response.completed" || type == "response.done" || type == "response.incomplete"){
				if(Field(response, "usage").is_object()) usage = Field(response, "usage");
				if(!Items(Field(response, "output")).empty() || Text(response, "status") == "incomplete") final = DecodeResponse(response);
				if(type == "response.incomplete"){
					if(final.is_null()) final = {{"content", text}, {"reasoning", reasoning}, {"response_id", id}};
					final["incomplete_reason"] = Coalesce(Field(Field(response, "incomplete_details"), "reason"), Json("max_output_tokens"));
					final.erase("tool_calls");
					ReadUsage(final, usage);
				}
				done = true;
				return;
			}
			if(type == "response.output_item.done" && Field(root, "item").is_object()) items[Index(root, "output_index")] = Field(root, "item");
			if(type == "response.output_text.delta") Append(Text(root, "delta"), !forwarded);
			if(type == "response.reasoning_text.delta" || type == "response.reasoning_summary_text.delta") reasoning += Text(root, "delta");
			if(type == "response.refusal.delta") refusal += Text(root, "delta");
			if(Field(root, "usage").is_object()) usage = Field(root, "usage");
			for(const auto& choice : Items(Field(root, "choices"))){
				if(Index(choice, "index") != 0) continue;
				if(!Field(choice, "finish_reason").is_null()) finish = Field(choice, "finish_reason");
				const auto& delta = Field(choice, "delta");
				Append(ContentText(Field(delta, "content")), true);
				reasoning += Text(Coalesce(Field(delta, "reasoning_content"), Field(delta, "reasoning")));
				refusal += Text(delta, "refusal");
				for(const auto& tool : Items(Field(delta, "tool_calls"))){
					auto& call = calls[Index(tool, "index")];
					const auto& function = Field(tool, "function");
					if(!Field(tool, "id").is_null()) call.id = Text(tool, "id");
					if(!Field(function, "name").is_null()) call.name = Text(function, "name");
					call.arguments += Text(function, "arguments");
				}
			}
		}
		void ReadLine(){
			if(firstLine && StartsWith(line, "\xef\xbb\xbf")) line.erase(0, 3);
			firstLine = false;
			if(line.empty()){
				Process();
				data.clear();
				event.clear();
			} else if(StartsWith(line, "event:")){
				event = Trim(line.substr(6));
			} else if(StartsWith(line, "data:")){
				if(!data.empty()) data += '\n';
				data += line.substr(line.size() > 5 && line[5] == ' ' ? 6 : 5);
				sawData = true;
			} else if(!sawData && line[0] != ':'){
				body += line;
				body += '\n';
			}
			line.clear();
		}
	public:
		bool done = false;
		Stream(const Callbacks& callbacks, bool forwardEvents) : callbacks(callbacks), forwardEvents(forwardEvents){}
		void Write(const char* start, size_t bytes){
			for(auto p = start; p != start + bytes && !done; ++p){
				if(*p == '\n' && skipLf){
					skipLf = false;
					continue;
				}
				skipLf = *p == '\r';
				if(skipLf || *p == '\n') ReadLine();
				else line += *p;
			}
		}
		Json Result(){
			if(!done && !line.empty()) ReadLine();
			if(!sawData && !Blank(body)) return DecodeResponse(ParseBody(body));
			if(!done) Process();
			if(!done && (responses || finish.is_null())) throw std::runtime_error("The API stream ended before a completion event.");
			if(!final.is_null()) return std::move(final);
			if(!items.empty()){
				auto output = Json::array();
				for(auto& entry : items) output.push_back(std::move(entry.second));
				return DecodeResponse({{"id", id}, {"output", std::move(output)}, {"usage", usage}});
			}
			Json result = {{"content", text}, {"reasoning", reasoning}, {"response_id", id}, {"finish_reason", finish}};
			if(!refusal.empty()) result["refusal"] = refusal;
			if(!Incomplete(result)){
				auto tools = Json::array();
				for(const auto& entry : calls){
					const auto& call = entry.second;
					if(!Blank(call.id) && !Blank(call.name)) tools.push_back({{"id", call.id}, {"name", call.name}, {"arguments", call.arguments}});
				}
				if(!tools.empty()) result["tool_calls"] = std::move(tools);
			}
			ReadUsage(result, usage);
			return result;
		}
	};

	struct Headers{
		curl_slist* list = nullptr;
		~Headers(){ curl_slist_free_all(list); }
		void Add(const std::string& header){
			auto* next = curl_slist_append(list, header.c_str());
			if(!next) throw std::bad_alloc();
			list = next;
		}
	};
	struct Transfer{
		CURL* curl;
		Stream* stream;
		std::string body;
		std::exception_ptr exception;
		Clock::time_point activity = Clock::now();
		long Status() const{
			long status = 0;
			curl_easy_getinfo(curl, CURLINFO_RESPONSE_CODE, &status);
			return status;
		}
		static size_t ReadHeader(char*, size_t size, size_t count, void* user){
			static_cast<Transfer*>(user)->activity = Clock::now();
			return size * count;
		}
		static size_t ReadBody(char* data, size_t size, size_t count, void* user){
			auto& transfer = *static_cast<Transfer*>(user);
			transfer.activity = Clock::now();
			const auto bytes = size * count;
			try{
				const auto status = transfer.Status();
				if(status >= 300){
					if(status < 400) return 0;
					const auto limit = 8192 - transfer.body.size();
					transfer.body.append(data, (std::min)(limit, bytes));
					if(transfer.body.size() == 8192) return 0;
				} else if(transfer.stream){
					transfer.stream->Write(data, bytes);
					if(transfer.stream->done) return 0;
				} else{
					transfer.body.append(data, bytes);
				}
				return bytes;
			} catch(...){
				transfer.exception = std::current_exception();
				return 0;
			}
		}
	};
	HttpError ReadHttpError(long status, const std::string& body){
		const auto root = Json::parse(body, nullptr, false);
		const auto& error = Field(root, "error");
		const auto code = Text(error, "code");
		const auto trimmed = Lower(Trim(body));
		const bool unavailable = status == 405 || status == 501 || (status == 404 &&
			(root.contains("error") || !error.is_null()
				? code == "endpoint_not_found" || code == "unsupported_endpoint" || code == "route_not_found"
				: trimmed.empty() || trimmed == "404 page not found" || trimmed == "not found"));
		return {{{"kind", "http"}, {"status", status}, {"body", body}, {"code", Field(error, "code")},
			{"parameter", Field(error, "param")}, {"message", Coalesce(Field(error, "message"), error.is_string() ? error : Json())},
			{"endpoint_unavailable", unavailable}}, unavailable};
	}
	void CheckMulti(CURLMcode status){
		if(status != CURLM_OK) throw TransportError{curl_multi_strerror(status), false};
	}
	CURLcode Perform(CURL* curl, const Callbacks& callbacks, const Transfer& transfer){
		std::unique_ptr<CURLM, decltype(&curl_multi_cleanup)> multi(curl_multi_init(), curl_multi_cleanup);
		if(!multi) throw TransportError{"Failed to initialize libcurl.", false};
		CheckMulti(curl_multi_add_handle(multi.get(), curl));
		struct Attachment{
			CURLM* multi;
			CURL* curl;
			~Attachment(){ curl_multi_remove_handle(multi, curl); }
		} attachment{multi.get(), curl};
		const auto start = Clock::now();
		int running;
		do{
			callbacks.Notify(Event::Poll);
			CheckMulti(curl_multi_perform(multi.get(), &running));
			if(!running) break;
			const auto now = Clock::now();
			const bool awaitingHeaders = transfer.Status() < 200;
			if(awaitingHeaders ? now - start >= 300s : now - transfer.activity >= 120s)
				throw TransportError{"The API request timed out.", true};
			CheckMulti(curl_multi_poll(multi.get(), nullptr, 0, 100, nullptr));
		} while(running);
		int remaining = 0;
		const auto* result = curl_multi_info_read(multi.get(), &remaining);
		return result && result->msg == CURLMSG_DONE ? result->data.result : CURLE_RECV_ERROR;
	}
	Json Send(const Json& options, const Endpoint& endpoint, const Callbacks& callbacks, const char* resource,
		const Json& payload = {}, bool streamed = false, bool forwardEvents = false){
		callbacks.Notify(Event::Poll);
		const auto url = endpoint.Resource(resource);
		const auto bytes = payload.is_null() ? std::string() : payload.dump();
		const auto key = Trim(Text(options, "api_key"));
		if(key.find_first_of("\r\n") != std::string::npos || key.find('\0') != std::string::npos)
			throw std::runtime_error("The API key contains an invalid header character.");
		Headers headers;
		headers.Add(streamed ? "Accept: text/event-stream, application/json" : "Accept: application/json");
		if(!key.empty()) headers.Add("Authorization: Bearer " + key);
		if(!bytes.empty()){
			headers.Add("Content-Type: application/json; charset=utf-8");
			headers.Add("Expect:");
		}
		Stream stream(callbacks, forwardEvents);
		std::unique_ptr<CURL, decltype(&curl_easy_cleanup)> curl(curl_easy_init(), curl_easy_cleanup);
		if(!curl) throw TransportError{"Failed to initialize libcurl.", false};
		Transfer transfer{curl.get(), streamed ? &stream : nullptr};
		char detail[CURL_ERROR_SIZE] = {};
		curl_easy_setopt(curl.get(), CURLOPT_URL, url.c_str());
		curl_easy_setopt(curl.get(), CURLOPT_PROTOCOLS_STR, "http,https");
		curl_easy_setopt(curl.get(), CURLOPT_FOLLOWLOCATION, 0L);
		curl_easy_setopt(curl.get(), CURLOPT_SSL_OPTIONS, CURLSSLOPT_NATIVE_CA);
		curl_easy_setopt(curl.get(), CURLOPT_ACCEPT_ENCODING, "gzip, deflate");
		curl_easy_setopt(curl.get(), CURLOPT_SUPPRESS_CONNECT_HEADERS, 1L);
		curl_easy_setopt(curl.get(), CURLOPT_NOSIGNAL, 1L);
		curl_easy_setopt(curl.get(), CURLOPT_CONNECTTIMEOUT_MS, 300000L);
		curl_easy_setopt(curl.get(), CURLOPT_HTTPHEADER, headers.list);
		curl_easy_setopt(curl.get(), CURLOPT_ERRORBUFFER, detail);
		curl_easy_setopt(curl.get(), CURLOPT_WRITEFUNCTION, Transfer::ReadBody);
		curl_easy_setopt(curl.get(), CURLOPT_WRITEDATA, &transfer);
		curl_easy_setopt(curl.get(), CURLOPT_HEADERFUNCTION, Transfer::ReadHeader);
		curl_easy_setopt(curl.get(), CURLOPT_HEADERDATA, &transfer);
		const auto& proxy = Field(options, "proxy");
		if(endpoint.Loopback() || proxy.is_string()){
			curl_easy_setopt(curl.get(), CURLOPT_PROXY, endpoint.Loopback() ? "" : proxy.get_ref<const std::string&>().c_str());
			curl_easy_setopt(curl.get(), CURLOPT_NOPROXY, "");
		}
		if(!bytes.empty()){
			curl_easy_setopt(curl.get(), CURLOPT_POSTFIELDS, bytes.data());
			curl_easy_setopt(curl.get(), CURLOPT_POSTFIELDSIZE_LARGE, static_cast<curl_off_t>(bytes.size()));
		}
		const auto status = Perform(curl.get(), callbacks, transfer);
		callbacks.Notify(Event::Poll);
		if(transfer.exception) std::rethrow_exception(transfer.exception);
		if(transfer.Status() >= 300) throw ReadHttpError(transfer.Status(), transfer.body);
		if(status != CURLE_OK && !stream.done) throw TransportError{detail[0] ? detail : curl_easy_strerror(status), status == CURLE_OPERATION_TIMEDOUT};
		if(streamed) return stream.Result();
		if(Blank(transfer.body) && !payload.is_null()) throw EmptyResponse{};
		const auto root = ParseBody(transfer.body);
		if(!payload.is_null()) return DecodeResponse(root);
		auto models = Json::array();
		for(const auto& item : Items(Field(root, "data"))){
			const auto id = Text(item, "id");
			if(!Blank(id)) models.push_back(id);
		}
		return models;
	}
	Json Complete(const Json& options, const Endpoint& endpoint, const Callbacks& callbacks, int* chatFallback){
		if(!Field(options, "input").is_array()) throw std::runtime_error("History is not configured.");
		const Model model(options, endpoint);
		const auto& tools = Field(options, "tools");
		bool requiresResponses = model.gpt62 && !Items(tools).empty();
		for(const auto& tool : Items(tools))
			requiresResponses |= Text(Coalesce(Field(tool, "type"), Json("function"))) != "function";
		const bool stream = Enabled(options, "stream");
		if(endpoint.mode != Mode::ChatCompletions && (!chatFallback || !*chatFallback || requiresResponses)){
			try{
				return Send(options, endpoint, callbacks, "responses", Payload(options, model, tools, false, stream), stream, Enabled(options, "forward_events"));
			} catch(const HttpError& error){
				if(endpoint.mode != Mode::Auto || requiresResponses || !error.endpointUnavailable) throw;
				if(chatFallback) *chatFallback = 1;
			}
		}
		if(requiresResponses) throw std::runtime_error("The selected tools require the Responses API.");
		return Send(options, endpoint, callbacks, "chat/completions", Payload(options, model, tools, true, stream), stream);
	}
}

char* RequestOutboundApi(const char* request, int* chatFallback, Stud::OutboundApiCallback callback, void* userData){
	using namespace Stud::Api;
	try{
		const Callbacks callbacks{callback, userData};
		callbacks.Notify(Event::Poll);
		const auto options = ParseBody(request ? request : "");
		const Endpoint endpoint(options);
		auto result = Enabled(options, "list_models") ? Send(options, endpoint, callbacks, "models") : Complete(options, endpoint, callbacks, chatFallback);
		return CopyReply({{"result", std::move(result)}});
	} catch(const InvalidUrl&){
		return CopyReply({{"kind", "invalid_url"}});
	} catch(const EmptyResponse&){
		return CopyReply({{"kind", "empty_response"}});
	} catch(const Cancelled&){
		return CopyReply({{"kind", "cancelled"}});
	} catch(const HttpError& ex){
		return CopyReply(ex.reply);
	} catch(const TransportError& ex){
		return CopyReply({{"kind", ex.timeout ? "timeout" : "transport"}, {"message", ex.message}});
	} catch(const std::exception& ex){
		return CopyReply({{"kind", "invalid"}, {"message", ex.what()}});
	}
}

char* PrepareLocalApiHistory(const char* history){
	using namespace Stud::Api;
	try{
		auto messages = Json::array();
		auto instructions = Json::array();
		for(auto& message : ChatMessages(ParseBody(history ? history : ""))){
			const auto role = Text(message, "role");
			if(role == "system" || role == "developer") instructions.push_back(ContentText(Field(message, "content")));
			else messages.push_back(std::move(message));
		}
		return CopyReply({{"result", Json{{"messages", std::move(messages)}, {"instructions", std::move(instructions)}}}});
	} catch(const std::exception& ex){
		return CopyReply({{"kind", "invalid"}, {"message", ex.what()}});
	}
}
