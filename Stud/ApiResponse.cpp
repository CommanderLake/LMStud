#include "ApiResponse.h"
#include "stud.h"
#include <charconv>
#include <cstring>
#include <stdexcept>
namespace Stud::Api{
	std::string Lower(std::string text){
		for(auto& ch : text) if(ch >= 'A' && ch <= 'Z') ch += 'a' - 'A';
		return text;
	}
	std::string Trim(const std::string& text){
		const auto first = text.find_first_not_of(" \t\r\n\v\f");
		return first == std::string::npos ? std::string() : text.substr(first, text.find_last_not_of(" \t\r\n\v\f") - first + 1);
	}
	bool Blank(const std::string& text){ return text.find_first_not_of(" \t\r\n\v\f") == std::string::npos; }
	const Json& Field(const Json& value, const char* key){
		static const Json missing;
		if(!value.IsObject()) return missing;
		if(const auto found = value.Find(key)) return *found;
		const auto lower = Lower(key);
		for(const auto& field : value.Properties()) if(Lower(field.first) == lower) return field.second;
		return missing;
	}
	const Json& Coalesce(const Json& first, const Json& second){ return first.IsNull() ? second : first; }
	std::string Text(const Json& value){
		if(value.IsNull()) return {};
		return value.IsString() ? value.String() : value.Dump();
	}
	std::string Text(const Json& value, const char* key){ return Text(Field(value, key)); }
	Json Integer(const Json& value){
		if(!value.IsInteger() && !value.IsString()) return nullptr;
		const auto text = Trim(Text(value));
		const auto end = text.data() + text.size();
		const auto first = text.data() + (!text.empty() && text.front() == '+');
		int number = 0;
		const auto parsed = std::from_chars(first, end, number);
		return parsed.ec == std::errc() && parsed.ptr == end ? Json(number) : Json();
	}
	Json ParseBody(const std::string& body){
		auto parsed = Json::Parse(body);
		if(!parsed) throw std::runtime_error("Invalid JSON.");
		return std::move(*parsed);
	}
	namespace{
		bool ToolPart(const std::string& type){ return type == "tool_call" || type == "function_call" || type == "tool_use"; }
		bool ReasoningPart(const std::string& type){ return type == "reasoning" || type == "thinking" || type == "redacted_thinking"; }
		void AppendText(std::string& result, const std::string& delta){ if(!Blank(delta)) result += delta; }
		Json OptionalText(const std::string& text){ return text.empty() ? Json() : Json(text); }
		std::string ContentPart(const Json& part){
			if(part.IsString()) return Text(part);
			if(!part.IsObject()) return {};
			const auto type = Lower(Text(part, "type"));
			if(ToolPart(type) || ReasoningPart(type)) return {};
			const auto text = Text(Coalesce(Field(part, "text"), Field(part, "content")));
			if(!Blank(text)) return text;
			return Field(part, "parts").IsArray() ? ContentText(Field(part, "parts")) : std::string();
		}
		std::string ReasoningText(const Json& reasoning){
			if(!reasoning.IsObject()) return ContentText(reasoning);
			const auto summary = ContentText(Field(reasoning, "summary"));
			if(!Blank(summary)) return summary;
			const auto& text = Field(reasoning, "text");
			return text.IsString() ? Text(text) : ContentText(Field(reasoning, "content"));
		}
		std::string ContentReasoning(const Json& content){
			std::string result;
			for(const auto& part : content.Elements()){
				if(!ReasoningPart(Lower(Text(part, "type")))) continue;
				AppendText(result, Text(Coalesce(Field(part, "text"), Coalesce(Field(part, "content"), Field(part, "summary")))));
			}
			return result;
		}
		void AddToolCall(Json& calls, const Json& call){
			const auto& function = Field(call, "function");
			const auto id = Text(Coalesce(Field(call, "call_id"), Field(call, "id")));
			const auto name = Text(Coalesce(Field(call, "name"), Field(function, "name")));
			if(Blank(id) || Blank(name)) return;
			const Json* arguments = &Field(call, "arguments");
			if(!call.Find("arguments") && arguments->IsNull()){
				arguments = &Field(function, "arguments");
				if(!function.Find("arguments") && arguments->IsNull()) arguments = &Field(call, "input");
			}
			calls.Append({{"id", id}, {"name", name}, {"arguments", Text(*arguments)}});
		}
		void AddToolCalls(Json& calls, const Json& content, bool embedded){ for(const auto& call : content.Elements()) if(!embedded || ToolPart(Lower(Text(call, "type")))) AddToolCall(calls, call); }
		struct Completion{
			std::string text, reasoning, refusal;
			Json calls = Json::Array();
			Json output;
			Json finish;
			bool HasContent() const{ return !Blank(text) || !Blank(reasoning) || !calls.Empty(); }
			bool ReadResponses(const Json& root){
				const auto& items = Field(root, "output");
				if(!items.IsArray()) return false;
				for(const auto& item : items.Elements()){
					const auto type = Lower(Text(item, "type"));
					if(type == "message" && Lower(Text(item, "role")) == "assistant"){
						const auto& content = Field(item, "content");
						AppendText(text, ContentText(content));
						AppendText(reasoning, ContentReasoning(content));
						for(const auto& part : content.Elements()) if(Text(part, "type") == "refusal") refusal += Text(part, "refusal");
						AddToolCalls(calls, Field(item, "tool_calls"), false);
						AddToolCalls(calls, content, true);
					} else if(type == "output_text"){ AppendText(text, Text(Coalesce(Field(item, "text"), Field(item, "content")))); } else if(type == "reasoning"){ AppendText(reasoning, ReasoningText(item)); } else if(type == "function_call" || type == "tool_call"){ AddToolCall(calls, item); }
				}
				if(Blank(text) && calls.Empty()) AppendText(text, ContentText(Field(root, "output_text")));
				if(Blank(reasoning)){
					const auto& value = Field(root, "reasoning");
					const auto extracted = ReasoningText(value);
					AppendText(reasoning, extracted.empty() ? ContentText(value) : extracted);
				}
				output = items;
				return HasContent() || !refusal.empty() || !items.Empty() || Text(root, "status") == "incomplete" || !Field(root, "finish_reason").IsNull();
			}
			bool ReadChat(const Json& root){
				const auto& choices = Field(root, "choices").Elements();
				if(choices.empty()) return false;
				const auto& message = Field(choices.front(), "message");
				if(!message.IsObject()) return false;
				const auto& content = Field(message, "content");
				text = ContentText(content);
				const auto& directReasoning = Field(message, "reasoning_content");
				reasoning = directReasoning.IsNull() ? ReasoningText(Field(message, "reasoning")) : Text(directReasoning);
				if(directReasoning.IsNull() && reasoning.empty()) reasoning = ContentReasoning(content);
				AddToolCalls(calls, Field(message, "tool_calls"), false);
				AddToolCalls(calls, content, true);
				finish = Field(choices.front(), "finish_reason");
				refusal = Text(message, "refusal");
				return HasContent() || !finish.IsNull() || !Field(message, "refusal").IsNull();
			}
			bool ReadBlocks(const Json& root){
				const auto& content = Field(root, "content");
				if(!content.IsArray()) return false;
				text = ContentText(content);
				reasoning = ContentReasoning(content);
				AddToolCalls(calls, content, true);
				return HasContent();
			}
			bool ReadMessage(const Json& root){
				const auto& message = Field(root, "message");
				if(!message.IsObject()) return false;
				text = ContentText(Field(message, "content"));
				AddToolCalls(calls, Field(message, "tool_calls"), false);
				return HasContent();
			}
			bool ReadCandidates(const Json& root){
				const auto& candidates = Field(root, "candidates").Elements();
				if(candidates.empty()) return false;
				const auto& content = Field(candidates.front(), "content");
				const auto& parts = Field(content, "parts");
				text = ContentText(parts);
				AddToolCalls(calls, parts, true);
				if(calls.Empty()) AddToolCalls(calls, Field(content, "tool_calls"), false);
				return HasContent();
			}
		};
	}
	std::string ContentText(const Json& content){
		if(!content.IsArray()) return ContentPart(content);
		std::string text;
		for(const auto& part : content.Elements()) AppendText(text, ContentPart(part));
		return text;
	}
	void ReadUsage(Json& result, const Json& usage){
		result["input_tokens"] = Coalesce(Integer(Field(usage, "input_tokens")), Integer(Field(usage, "prompt_tokens")));
		result["output_tokens"] = Coalesce(Integer(Field(usage, "output_tokens")), Integer(Field(usage, "completion_tokens")));
		const auto total = Integer(Field(usage, "total_tokens"));
		if(!total.IsNull()) result["total_tokens"] = total;
	}
	bool Incomplete(const Json& result){
		const auto finish = Text(result, "finish_reason");
		return !Field(result, "incomplete_reason").IsNull() || finish == "length" || finish == "content_filter";
	}
	Json DecodeResponse(const Json& root){
		const auto& error = Field(root, "error");
		const auto status = Text(root, "status");
		if(status == "failed" || !error.IsNull()){
			const auto& message = Coalesce(Field(error, "message"), error);
			throw std::runtime_error(message.IsNull() ? "The API response failed." : Text(message));
		}
		for(const auto read : {&Completion::ReadResponses, &Completion::ReadChat, &Completion::ReadBlocks, &Completion::ReadMessage, &Completion::ReadCandidates}){
			Completion completion;
			if(!(completion.*read)(root)) continue;
			Json result = {
				{"content", completion.text},
				{"reasoning", OptionalText(completion.reasoning)},
				{"response_id", Field(root, "id")},
				{"output_items", completion.output},
				{"refusal", OptionalText(completion.refusal)},
				{"finish_reason", Coalesce(completion.finish, Field(root, "finish_reason"))}
			};
			if(status == "incomplete") result["incomplete_reason"] = Coalesce(Field(Field(root, "incomplete_details"), "reason"), Json("max_output_tokens"));
			if(!Incomplete(result) && !completion.calls.Empty()) result["tool_calls"] = std::move(completion.calls);
			ReadUsage(result, Field(root, "usage"));
			return result;
		}
		throw EmptyResponse{};
	}
	char* CopyReply(const Json& reply){
		const auto bytes = reply.Dump();
		return _strdup(bytes.c_str());
	}
}
char* ParseApiResponse(const char* json){
	using namespace Stud::Api;
	try{
		if(!json || Blank(json)) throw EmptyResponse{};
		return CopyReply({{"result", DecodeResponse(ParseBody(json))}});
	} catch(const EmptyResponse&){ return CopyReply({{"kind", "empty_response"}}); } catch(const std::exception& ex){ return CopyReply({{"kind", "invalid"}, {"message", ex.what()}}); }
}