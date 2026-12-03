#include "StudInternal.h"
#include "JSONCommon.h"
#include "MCP.h"
#include "tools.h"
#include <algorithm>
#include <cctype>
#include <chrono>
#include <cmath>
#include <condition_variable>
#include <cstdlib>
#include <cstring>
#include <sampling.h>
#include <stdexcept>
#include <thread>
#include <utility>
using Clock = std::chrono::high_resolution_clock;
using PromptMessage = Stud::PromptMessage;
using Stud::Internal::RetokenizeChat;
static char* CopyCString(const std::string& text){
	const auto size = text.size();
	auto* buffer = static_cast<char*>(std::malloc(size + 1));
	if(!buffer) return nullptr;
	std::memcpy(buffer, text.data(), size);
	buffer[size] = '\0';
	return buffer;
}
static bool TryExecuteMcpTool(const common_chat_tool_call& toolCall, std::string& toolResult){
	if(!MCPHasTool(toolCall.name.c_str())) return false;
	char* result = MCPExecuteTool(toolCall.name.c_str(), toolCall.arguments.c_str());
	if(!result){
		toolResult = "{\"error\":\"MCP tool execution failed\"}";
		return true;
	}
	try{ toolResult = result; } catch(...){ toolResult = "{\"error\":\"MCP tool execution failed\"}"; }
	std::free(result);
	return true;
}
static bool TryExecuteManagedTool(const char* callerSlotName, const common_chat_tool_call& toolCall, std::string& toolResult){
	const auto callback = Stud::managedToolCb;
	if(!callback) return false;
	char* result = callback(callerSlotName, toolCall.name.c_str(), toolCall.arguments.c_str());
	if(!result) return false;
	try{ toolResult = result; } catch(...){ toolResult = "{\"error\":\"managed tool execution failed\"}"; }
	LocalFree(result);
	return true;
}
static StudError RegisterApiToolSchemas(const char* slotName, const char* toolsJson){
	auto& session = GetModel(slotName)->session;
	session.tools.clear();
	session.toolHandlers.clear();
	const char* json = SkipJsonWhitespace(toolsJson);
	if(!json || !*json) return StudError::Success;
	std::string toolsRoot(json);
	std::string toolsProperty;
	if(*json == '{' && GetJsonPropertyRaw(toolsRoot, "tools", toolsProperty)) toolsRoot = toolsProperty;
	json = SkipJsonWhitespace(toolsRoot.c_str());
	if(!json || !*json || IsJsonNull(toolsRoot)) return StudError::Success;
	const auto toolObjects = ExtractJsonObjects(json);
	if(toolObjects.empty()){
		if(*json == '[') return StudError::Success;
		Stud::Internal::LastErrorMessage() = "API tools must be a JSON object or array.";
		return StudError::ChatParseError;
	}
	for(const auto& toolObject : toolObjects){
		std::string type;
		GetJsonStringProperty(toolObject, "type", type);
		if(!type.empty() && type != "function") continue;
		std::string functionObject;
		std::string toolDefinition = toolObject;
		if(GetJsonPropertyRaw(toolObject, "function", functionObject)){
			const char* functionStart = SkipJsonWhitespace(functionObject.c_str());
			if(functionStart && *functionStart == '{') toolDefinition = functionObject;
		}
		std::string name;
		if(!GetJsonStringProperty(toolDefinition, "name", name) || name.empty()) continue;
		std::string description;
		GetJsonStringProperty(toolDefinition, "description", description);
		std::string parameters;
		if(!GetJsonPropertyRaw(toolDefinition, "parameters", parameters)) GetJsonPropertyRaw(toolDefinition, "input_schema", parameters);
		if(parameters.empty() || IsJsonNull(parameters)) parameters = "{}";
		AddTool(slotName, name.c_str(), description.c_str(), parameters.c_str(), nullptr);
	}
	return StudError::Success;
}
class ScopedApiTools{
public:
	explicit ScopedApiTools(const char* slotName) : _model(GetModel(slotName)), _toolsSnapshot(_model->session.tools), _handlersSnapshot(_model->session.toolHandlers), _syntaxSnapshot(_model->session.syntax){}
	~ScopedApiTools(){ Restore(); }
	void Restore(){
		if(_restored) return;
		_model->session.tools = std::move(_toolsSnapshot);
		_model->session.toolHandlers = std::move(_handlersSnapshot);
		_model->session.syntax = std::move(_syntaxSnapshot);
		_restored = true;
	}
private:
	Stud::StudModel* _model;
	std::vector<common_chat_tool> _toolsSnapshot;
	std::unordered_map<std::string, Stud::ToolHandlerFn> _handlersSnapshot;
	Stud::StudChatSyntax _syntaxSnapshot{};
	bool _restored = false;
};
static void NormalizeXmlToolBoolParameters(common_chat_input& response){
	auto& normalized = response.text;
	const std::string parameterTag = "<parameter=";
	const std::string closeTag = "</parameter>";
	size_t searchFrom = 0;
	while((searchFrom = normalized.find(parameterTag, searchFrom)) != std::string::npos){
		const size_t valueStart = normalized.find('>', searchFrom + parameterTag.size());
		if(valueStart == std::string::npos) break;
		const size_t closeStart = normalized.find(closeTag, valueStart + 1);
		if(closeStart == std::string::npos) break;
		size_t trimStart = valueStart + 1;
		size_t trimEnd = closeStart;
		while(trimStart < trimEnd && std::isspace(static_cast<unsigned char>(normalized[trimStart]))) ++trimStart;
		while(trimEnd > trimStart && std::isspace(static_cast<unsigned char>(normalized[trimEnd - 1]))) --trimEnd;
		const std::string value = normalized.substr(trimStart, trimEnd - trimStart);
		if(value == "True" || value == "False"){
			normalized[trimStart] = value == "True" ? 't' : 'f';
			std::fill(response.tokens.begin() + trimStart, response.tokens.begin() + trimEnd, LLAMA_TOKEN_NULL);
		}
		searchFrom = closeStart + closeTag.size();
	}
}
static common_chat_msg ParseGeneratedMessage(const common_chat_input& response, const common_chat_parser_params& syntax, const bool isPartial, const bool toolsEnabled = false, std::string* toolParseError = nullptr){
	try{
		if(!isPartial && toolsEnabled && response.text.find("<parameter=") != std::string::npos){
			auto normalized = response;
			NormalizeXmlToolBoolParameters(normalized);
			return common_chat_parse(normalized, false, syntax);
		}
		return common_chat_parse(response, isPartial, syntax);
	} catch(const std::exception& e){
		if(!isPartial && toolsEnabled && toolParseError) *toolParseError = e.what();
		OutputDebugStringA((std::string("CHAT PARSE FALLBACK:\r\n") + e.what()).c_str());
		common_chat_msg fallback;
		fallback.role = "assistant";
		fallback.content = response.text;
		return fallback;
	}
}
struct PendingToken{
	llama_token token;
	int memorySize;
};
void Stud::LocalApiCallbacks::Emit(const std::string& cumulative){
	if(!text || cumulative.empty() || streamStopped.load()) return;
	const auto prefix = cumulative.compare(0, streamedText.size(), streamedText) == 0 ? streamedText.size() : 0;
	streamedText = cumulative;
	if(prefix < cumulative.size() && text(cumulative.c_str() + prefix, userData)) streamStopped.store(true);
}
class AsyncTokenPostProcessor{
public:
	AsyncTokenPostProcessor(const char* slotName, const Stud::TokenCallbackFn callback, const bool streamCallback, const common_chat_parser_params& chatSyntax, const Clock::time_point& preparationStart, common_chat_input& response, common_chat_msg& parsedMessage, double& firstTokenTime) :
		_slotName(slotName),
		_model(GetModel(slotName)),
		_callback(callback),
		_streamCallback(streamCallback),
		_chatSyntax(chatSyntax),
		_preparationStart(preparationStart),
		_response(response),
		_parsedMessage(parsedMessage),
		_firstTokenTime(firstTokenTime),
		_queue(QueueCapacity){ _worker = std::thread([this]{ WorkerLoop(); }); }
	~AsyncTokenPostProcessor(){ Close(); }
	StudError Error() const{ return _asyncError.load(std::memory_order_acquire); }
	void Close(){
		const bool wasClosed = _queueClosed.exchange(true, std::memory_order_acq_rel);
		if(!wasClosed) _queueCondition.notify_all();
		if(_worker.joinable()) _worker.join();
	}
	StudError Enqueue(const llama_token token, const int memorySize){
		for(;;){
			const StudError error = Error();
			if(error != StudError::Success) return error;
			const size_t head = _queueHead.load(std::memory_order_acquire);
			const size_t tail = _queueTail.load(std::memory_order_relaxed);
			if((tail - head) < QueueCapacity){
				_queue[tail % QueueCapacity] = PendingToken{token, memorySize};
				_queueTail.store(tail + 1, std::memory_order_release);
				if(tail == head) _queueCondition.notify_one();
				return StudError::Success;
			}
			std::this_thread::yield();
		}
	}
private:
	void EmitStreamingCallback(const int memorySize){
		if((!_callback && !_model->session.localApi) || !_streamCallback || _pendingCallbackTokens <= 0) return;
		_parsedMessage = ParseGeneratedMessage(_response, _chatSyntax, true);
		if(auto* api = _model->session.localApi) api->Emit(_parsedMessage.content);
		else _callback(_slotName, _parsedMessage.reasoning_content.c_str(), _parsedMessage.content.c_str(), _pendingCallbackTokens, memorySize, _firstTokenTime, 0);
		_pendingCallbackTokens = 0;
		_lastCallbackTime = std::chrono::steady_clock::now();
	}
	void WorkerLoop(){
		constexpr auto MinimumCallbackInterval = std::chrono::milliseconds(16);
		constexpr int MaximumTokensPerCallback = 8;
		int lastMemorySize = 0;
		for(;;){
			const size_t head = _queueHead.load(std::memory_order_relaxed);
			const size_t tail = _queueTail.load(std::memory_order_acquire);
			if(head == tail){
				if(_queueClosed.load(std::memory_order_acquire)){
					EmitStreamingCallback(lastMemorySize);
					return;
				}
				if(_pendingCallbackTokens > 0 && std::chrono::steady_clock::now() - _lastCallbackTime >= MinimumCallbackInterval) EmitStreamingCallback(lastMemorySize);
				std::unique_lock<std::mutex> lock(_queueWaitMutex);
				_queueCondition.wait_for(lock, std::chrono::milliseconds(1), [&](){ return _queueClosed.load(std::memory_order_acquire) || _queueHead.load(std::memory_order_relaxed) != _queueTail.load(std::memory_order_acquire); });
				continue;
			}
			const PendingToken pending = _queue[head % QueueCapacity];
			_queueHead.store(head + 1, std::memory_order_release);
			char buffer[256];
			const int length = llama_token_to_piece(_model->session.vocab, pending.token, buffer, sizeof buffer, 0, true);
			if(length < 0){
				_asyncError.store(StudError::CantConvertToken, std::memory_order_release);
				_queueClosed.store(true, std::memory_order_release);
				_queueCondition.notify_all();
				return;
			}
			if(_firstTokenTime == 0.0) _firstTokenTime = std::chrono::duration<double>(Clock::now() - _preparationStart).count();
			_response.append(std::string(buffer, static_cast<size_t>(length)), pending.token);
			if(length > 0){
				lastMemorySize = pending.memorySize;
				++_pendingCallbackTokens;
				const bool reachedBatchSize = _pendingCallbackTokens >= MaximumTokensPerCallback;
				const bool reachedRateLimit = std::chrono::steady_clock::now() - _lastCallbackTime >= MinimumCallbackInterval;
				if(reachedBatchSize || reachedRateLimit) EmitStreamingCallback(lastMemorySize);
			}
		}
	}
	const char* _slotName;
	static constexpr size_t QueueCapacity = 128;
	Stud::StudModel* _model;
	Stud::TokenCallbackFn _callback;
	bool _streamCallback;
	common_chat_parser_params _chatSyntax;
	Clock::time_point _preparationStart;
	common_chat_input& _response;
	common_chat_msg& _parsedMessage;
	double& _firstTokenTime;
	std::vector<PendingToken> _queue;
	std::atomic<size_t> _queueHead{0};
	std::atomic<size_t> _queueTail{0};
	std::atomic<bool> _queueClosed{false};
	std::atomic<StudError> _asyncError{StudError::Success};
	std::mutex _queueWaitMutex;
	std::condition_variable _queueCondition;
	std::thread _worker;
	std::chrono::steady_clock::time_point _lastCallbackTime = std::chrono::steady_clock::now();
	int _pendingCallbackTokens = 0;
};
static StudError RollbackGenerate(const char* slotName, const size_t chatStart, const size_t newMessageCount, const size_t cacheStart, common_chat_msg& outputMessage, const StudError error){
	const auto model = GetModel(slotName);
	model->session.lane.messages.resize(chatStart + newMessageCount);
	model->session.lane.messageMedia.resize(chatStart + newMessageCount);
	if(Stud::Internal::RestoreCachedTokenPrefix(model, cacheStart)){
		model->session.lane.endsWithEOG = false;
		outputMessage = common_chat_msg();
		return error;
	}
	const auto retokenizeError = RetokenizeChat(slotName, true);
	outputMessage = common_chat_msg();
	return retokenizeError != StudError::Success ? retokenizeError : error;
}
static StudError DecodePromptMessages(const char* slotName, const std::vector<PromptMessage>& messages, common_chat_msg& outputMessage){
	for(const auto& message : messages){
		const bool addAssistantPrompt = !message.message.role._Equal("assistant");
		const auto error = Stud::Internal::DecodeSinglePromptMessage(slotName, message, addAssistantPrompt);
		if(error != StudError::Success){
			outputMessage = common_chat_msg();
			return error;
		}
	}
	return StudError::Success;
}
struct ApiUsage{
	int input = 0;
	int output = 0;
	bool lengthLimited = false;
};
class GenerationSampler{
	const Stud::StudSession& session;
	common_sampler_ptr constrained;
	bool borrowed = false;
public:
	explicit GenerationSampler(const Stud::StudSession& session) : session(session){}
	~GenerationSampler(){ if(borrowed) llama_sampler_chain_remove(common_sampler_get(constrained.get()), 0); }
	StudError Init(){
		if(!session.lane.sampler) return StudError::CantCreateSampler;
		const auto& syntax = session.syntax;
		if(syntax.grammar.empty()) return StudError::Success;
		try{
			common_params_sampling params;
			params.grammar = {COMMON_GRAMMAR_TYPE_TOOL_CALLS, syntax.grammar};
			params.grammar_lazy = syntax.grammarLazy;
			params.generation_prompt = syntax.generation_prompt.text;
			params.samplers.clear();
			common_sampling_add_preserved_tokens(params, session.vocab, syntax.preservedTokens);
			common_sampling_add_grammar_triggers(params, session.vocab, syntax.grammarTriggers);
			if(!syntax.thinkingStart.empty() && !syntax.thinkingEnds.empty()){
				params.reasoning_budget_start = common_tokenize(session.vocab, syntax.thinkingStart, false, true);
				for(const auto& end : syntax.thinkingEnds) params.reasoning_budget_end.push_back(common_tokenize(session.vocab, end, false, true));
			}
			constrained.reset(common_sampler_init(llama_get_model(session.ctx), params));
			if(!constrained) return StudError::CantCreateSampler;
			auto* chain = common_sampler_get(constrained.get());
			while(llama_sampler_chain_n(chain) > 0) llama_sampler_free(llama_sampler_chain_remove(chain, 0));
			llama_sampler_chain_add(chain, session.lane.sampler);
			borrowed = true;
		} catch(const std::exception& e){
			Stud::Internal::LastErrorMessage() = e.what();
			return StudError::CantCreateSampler;
		}
		return StudError::Success;
	}
	llama_token Sample(const int index){
		if(!constrained) return llama_sampler_sample(session.lane.sampler, session.ctx, index);
		const auto token = common_sampler_sample(constrained.get(), session.ctx, index);
		if(token != LLAMA_TOKEN_NULL) common_sampler_accept(constrained.get(), token, true);
		return token;
	}
};
static StudError Generate(const char* slotName, const std::vector<PromptMessage>& messages, const int predictionCount, const bool callback, common_chat_msg& outputMessage, const bool emitFinalCallback = true, std::string* toolParseError = nullptr, ApiUsage* usage = nullptr){
	if(toolParseError) toolParseError->clear();
	const auto preparationStart = Clock::now();
	auto model = GetModel(slotName);
	auto& session = model->session;
	auto& lane = session.lane;
	if(!session.localApi) session.stop.store(false);
	const Stud::TokenCallbackFn tokenCallback = session.localApi ? nullptr : Stud::tokenCb;
	const size_t chatStart = lane.messages.size();
	Stud::Internal::EnsureMessageMediaAligned(lane);
	const auto promptError = DecodePromptMessages(slotName, messages, outputMessage);
	if(promptError != StudError::Success) return promptError;
	const size_t cacheStart = lane.cachedTokens.size();
	GenerationSampler sampler(session);
	const auto samplerError = sampler.Init();
	if(samplerError != StudError::Success) return RollbackGenerate(slotName, chatStart, messages.size(), cacheStart, outputMessage, samplerError);
	common_chat_input response;
	common_chat_msg message;
	double firstTokenTime = 0.0;
	AsyncTokenPostProcessor postProcessor(slotName, tokenCallback, callback, session.syntax, preparationStart, response, message, firstTokenTime);
	auto failWith = [&](const StudError error){
		postProcessor.Close();
		return RollbackGenerate(slotName, chatStart, messages.size(), cacheStart, outputMessage, error);
	};
	const int maxDraft = session.speculative ? common_speculative_n_max(session.speculative) : 0;
	if(session.speculative) common_speculative_begin(session.speculative, 0, lane.cachedTokens);
	std::vector<llama_token> draft;
	std::vector<llama_token> decodeTokens;
	draft.reserve(maxDraft);
	decodeTokens.reserve(static_cast<size_t>(maxDraft) + 1);
	int generatedCount = 0;
	llama_token nextSample = LLAMA_TOKEN_NULL;
	bool endOfGeneration = false;
	while((predictionCount < 0 || generatedCount < predictionCount) && !endOfGeneration && (!session.StopRequested() || nextSample != LLAMA_TOKEN_NULL)){
		const StudError pendingError = postProcessor.Error();
		if(pendingError != StudError::Success) return failWith(pendingError);
		const int positionStart = static_cast<int>(lane.cachedTokens.size());
		if(positionStart + 1 > static_cast<int>(llama_n_ctx(session.ctx))) return failWith(StudError::ConvTooLong);
		const llama_token sampledToken = nextSample == LLAMA_TOKEN_NULL ? sampler.Sample(-1) : std::exchange(nextSample, LLAMA_TOKEN_NULL);
		if(sampledToken == LLAMA_TOKEN_NULL) return failWith(StudError::LlamaDecodeError);
		const bool sampledEndOfGeneration = llama_vocab_is_eog(session.vocab, sampledToken);
		draft.clear();
		decodeTokens.clear();
		decodeTokens.push_back(sampledToken);
		if(maxDraft > 0 && !sampledEndOfGeneration && !session.StopRequested()){
			const int contextRoom = static_cast<int>(llama_n_ctx(session.ctx)) - positionStart - 1;
			const int batchRoom = static_cast<int>(llama_n_batch(session.ctx)) - 1;
			const int predictionRoom = predictionCount < 0 ? maxDraft : predictionCount - generatedCount - 1;
			if(maxDraft <= std::min({contextRoom, batchRoom, predictionRoom})){
				auto& draftParams = common_speculative_get_draft_params(session.speculative, 0);
				draftParams.drafting = true;
				draftParams.n_max = maxDraft;
				draftParams.pos0 = static_cast<llama_pos>(positionStart);
				draftParams.id_last = sampledToken;
				draftParams.prompt = &lane.cachedTokens;
				draftParams.result = &draft;
				common_speculative_draft(session.speculative);
				if(!Stud::Internal::RemoveDraftMemoryAfter(session, positionStart)) return failWith(StudError::LlamaDecodeError);
				const auto endOfGenerationDraft = std::find_if(draft.begin(), draft.end(), [&](const llama_token token){ return llama_vocab_is_eog(session.vocab, token); });
				if(endOfGenerationDraft != draft.end()) draft.erase(endOfGenerationDraft + 1, draft.end());
				decodeTokens.insert(decodeTokens.end(), draft.begin(), draft.end());
			}
		}
		const auto decodeError = Stud::Internal::DecodeTokenBatch(session, decodeTokens.data(), static_cast<int>(decodeTokens.size()), positionStart, !draft.empty());
		if(decodeError != StudError::Success) return failWith(decodeError);
		size_t acceptedCount = 1;
		if(!draft.empty()){
			for(size_t draftIndex = 0; draftIndex < draft.size(); ++draftIndex){
				const auto targetToken = sampler.Sample(static_cast<int32_t>(draftIndex));
				if(targetToken == LLAMA_TOKEN_NULL) return failWith(StudError::LlamaDecodeError);
				if(targetToken != draft[draftIndex]){
					nextSample = targetToken;
					break;
				}
				++acceptedCount;
				if(llama_vocab_is_eog(session.vocab, targetToken)) break;
			}
			if(acceptedCount < decodeTokens.size() && !Stud::Internal::RemoveSessionMemoryAfter(session, positionStart + static_cast<llama_pos>(acceptedCount))) return failWith(StudError::LlamaDecodeError);
			session.targetBatch.tokens.resize(acceptedCount);
			if(!common_speculative_process(session.speculative, session.targetBatch)) return failWith(StudError::LlamaDecodeError);
			common_speculative_accept(session.speculative, 0, static_cast<uint16_t>(acceptedCount - 1));
		}
		for(size_t acceptedIndex = 0; acceptedIndex < acceptedCount; ++acceptedIndex){
			const llama_token token = decodeTokens[acceptedIndex];
			lane.cachedTokens.push_back(token);
			if(llama_vocab_is_eog(session.vocab, token)){
				endOfGeneration = true;
				break;
			}
			const auto enqueueError = postProcessor.Enqueue(token, static_cast<int>(lane.cachedTokens.size()));
			if(enqueueError != StudError::Success) return failWith(enqueueError);
			++generatedCount;
		}
	}
	postProcessor.Close();
	if(session.localApi && session.StopRequested()) return StudError::Cancelled;
	if(postProcessor.Error() != StudError::Success) return RollbackGenerate(slotName, chatStart, messages.size(), cacheStart, outputMessage, postProcessor.Error());
	try{
		message = ParseGeneratedMessage(response, session.syntax, false, !session.tools.empty(), toolParseError);
		Stud::Internal::EnsureToolCallIds(message);
	} catch(const std::exception& e){
		Stud::Internal::LastErrorMessage() = e.what();
		return RollbackGenerate(slotName, chatStart, messages.size(), cacheStart, outputMessage, StudError::ChatParseError);
	}
	lane.messages.push_back(message);
	lane.messageMedia.emplace_back();
	lane.endsWithEOG = endOfGeneration;
	if(usage){
		usage->input = static_cast<int>(cacheStart);
		usage->output = generatedCount + (endOfGeneration ? 1 : 0);
		usage->lengthLimited = !endOfGeneration && predictionCount >= 0 && generatedCount >= predictionCount;
	}
	if(emitFinalCallback && tokenCallback && !callback) tokenCallback(slotName, message.reasoning_content.c_str(), message.content.c_str(), generatedCount, static_cast<int>(lane.cachedTokens.size()), firstTokenTime, 0);
	outputMessage = std::move(message);
	return StudError::Success;
}
static StudError GenerateWithToolsPrompt(const char* slotName, PromptMessage input, const int predictionCount, const bool callback){
	auto model = GetModel(slotName);
	std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
	common_chat_msg message;
	std::vector<PromptMessage> messages{std::move(input)};
	if(model->session.tools.empty()) return Generate(slotName, messages, predictionCount, callback, message);
	const Stud::TokenCallbackFn tokenCallback = Stud::tokenCb;
	bool toolCalled;
	const auto addToolResult = [&](const std::string& toolMessage){
		if(tokenCallback) tokenCallback(slotName, nullptr, toolMessage.c_str(), 0, LlamaMemSize(slotName), 0, 1);
		messages.push_back(PromptMessage());
		messages.back().message.role = "tool";
		messages.back().message.content = toolMessage;
		toolCalled = true;
	};
	do{
		std::string toolParseError;
		const auto error = Generate(slotName, messages, predictionCount, callback, message, true, &toolParseError);
		if(error != StudError::Success) return error;
		if(!model->session.lane.messages.size()) return StudError::Success;
		messages.clear();
		try{
			toolCalled = false;
			if(!toolParseError.empty()) addToolResult("{\"error\":\"Unable to parse tool call: " + JsonEscape(toolParseError) + "\"}");
			for(common_chat_tool_call& toolCall : message.tool_calls){
				if(model->session.stop.load()) return StudError::Success;
				const auto toolCallMessage = "Tool name: " + toolCall.name + "\r\nTool ID: " + toolCall.id + "\r\nTool arguments: " + toolCall.arguments;
				if(tokenCallback) tokenCallback(slotName, nullptr, toolCallMessage.c_str(), 0, LlamaMemSize(slotName), 0, 3);
				const auto handler = model->session.toolHandlers.find(toolCall.name);
				if(handler != model->session.toolHandlers.end()){
					std::string toolMessage;
					try{ toolMessage = handler->second(slotName, toolCall.arguments.c_str()); } catch(const std::exception& e){ toolMessage = "{\"error\":\"Tool execution failed: " + JsonEscape(e.what()) + "\"}"; } catch(...){ toolMessage = "{\"error\":\"Tool execution failed\"}"; }
					addToolResult(toolMessage);
				} else{
					std::string toolMessage;
					if(TryExecuteMcpTool(toolCall, toolMessage)) addToolResult(toolMessage);
					else if(TryExecuteManagedTool(slotName, toolCall, toolMessage)) addToolResult(toolMessage);
				}
			}
		} catch(const std::exception& e){
			Stud::Internal::LastErrorMessage() = e.what();
			return StudError::ChatParseError;
		}
	} while(toolCalled);
	return StudError::Success;
}
static std::string BuildApiResponseJson(const common_chat_msg& message, const ApiUsage& usage){
	const bool hasContent = !message.content.empty();
	const bool hasToolCalls = !usage.lengthLimited && !message.tool_calls.empty();
	const auto itemStatus = usage.lengthLimited ? "incomplete" : "completed";
	std::string json = "{";
	json += "\"role\":\"assistant\",";
	json += "\"content\":" + JsonString(message.content) + ",";
	json += "\"reasoning\":" + JsonString(message.reasoning_content) + ",";
	json += "\"finish_reason\":\"";
	json += usage.lengthLimited ? "length" : hasToolCalls ? "tool_calls" : "stop";
	json += "\",";
	json += "\"usage\":{\"input_tokens\":" + std::to_string(usage.input);
	json += ",\"output_tokens\":" + std::to_string(usage.output);
	json += ",\"total_tokens\":" + std::to_string(usage.input + usage.output) + "},";
	json += "\"tool_calls\":[";
	for(size_t i = 0; hasToolCalls && i < message.tool_calls.size(); ++i){
		const auto& toolCall = message.tool_calls[i];
		if(i > 0) json += ",";
		json += "{\"id\":" + JsonString(toolCall.id) + ",\"type\":\"function\",\"function\":{";
		json += "\"name\":" + JsonString(toolCall.name) + ",";
		json += "\"arguments\":" + JsonString(toolCall.arguments);
		json += "}}";
	}
	json += "],\"output\":[";
	bool hasOutputItem = false;
	if(hasContent){
		json += "{\"type\":\"message\",\"status\":" + JsonString(itemStatus) + ",\"role\":\"assistant\",\"content\":[{\"type\":\"output_text\",\"text\":" + JsonString(message.content) + "}]}";
		hasOutputItem = true;
	}
	for(const auto& toolCall : message.tool_calls){
		if(!hasToolCalls) break;
		if(hasOutputItem) json += ",";
		json += "{\"type\":\"function_call\",\"status\":\"completed\",";
		json += "\"call_id\":" + JsonString(toolCall.id) + ",";
		json += "\"name\":" + JsonString(toolCall.name) + ",";
		json += "\"arguments\":" + JsonString(toolCall.arguments);
		json += "}";
		hasOutputItem = true;
	}
	json += "]}";
	return json;
}
class ScopedApiSampler{
	Stud::StudSession& _session;
	llama_sampler* _saved = nullptr;
public:
	explicit ScopedApiSampler(Stud::StudSession& session) : _session(session){}
	~ScopedApiSampler(){
		if(!_saved) return;
		llama_sampler_free(_session.lane.sampler);
		_session.lane.sampler = _saved;
	}
	StudError Override(const float temperature, const float topP){
		if(!std::isfinite(temperature) || !std::isfinite(topP)){
			Stud::Internal::LastErrorMessage() = "API temperature and Top P must be finite.";
			return StudError::CantCreateSampler;
		}
		if(temperature < 0.0f && topP < 0.0f) return StudError::Success;
		if(!_session.lane.sampler) return StudError::CantCreateSampler;
		auto options = _session.sampling;
		if(temperature >= 0.0f) options.temperature = temperature;
		if(topP >= 0.0f) options.topP = topP;
		llama_sampler* replacement = nullptr;
		const auto error = Stud::Internal::CreateSampler(_session.vocab, options, _session.lane.cachedTokens, replacement);
		if(error != StudError::Success) return error;
		_saved = _session.lane.sampler;
		_session.lane.sampler = replacement;
		return StudError::Success;
	}
};
static StudError GenerateApiReply(const char* slotName, Stud::StudSession& session, PromptMessage inputMessage, int predictionCount,
	bool callback, float temperature, float topP, ApiUsage& usage, char** responseJson){
	ScopedApiSampler apiSampler(session);
	const auto samplerError = apiSampler.Override(temperature, topP);
	if(samplerError != StudError::Success) return samplerError;
	const auto retokenizeError = RetokenizeChat(slotName, false);
	if(retokenizeError != StudError::Success) return retokenizeError;
	const std::vector<PromptMessage> messages{std::move(inputMessage)};
	common_chat_msg outputMessage;
	const auto generateError = Generate(slotName, messages, predictionCount, callback, outputMessage, false, nullptr, &usage);
	if(generateError != StudError::Success) return generateError;
	*responseJson = CopyCString(BuildApiResponseJson(outputMessage, usage));
	if(!*responseJson){
		Stud::Internal::LastErrorMessage() = "Unable to allocate API generation response.";
		return StudError::Generic;
	}
	return StudError::Success;
}
StudError GenerateForAPI(const char* slotName, const Stud::MessageRole role, const char* prompt, const char* toolsJson, const int predictionCount, const bool callback, char** responseJson){
	if(!responseJson){
		Stud::Internal::LastErrorMessage() = "responseJson is null.";
		return StudError::Generic;
	}
	*responseJson = nullptr;
	const auto model = GetModel(slotName);
	std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
	ScopedApiTools apiTools(slotName);
	const auto toolsError = RegisterApiToolSchemas(slotName, toolsJson);
	if(toolsError != StudError::Success) return toolsError;
	PromptMessage input;
	input.message.role = Stud::Internal::RoleString(role);
	input.message.content = prompt ? prompt : "";
	ApiUsage usage;
	return GenerateApiReply(slotName, model->session, std::move(input), predictionCount, callback, -1.0f, -1.0f, usage, responseJson);
}

namespace Stud{
	struct LocalApiSnapshot{
		uint64_t contextEpoch = 0;
		std::vector<uint8_t> backend;
		std::vector<common_chat_msg> messages;
		std::vector<MessageMedia> media;
		std::vector<llama_token> tokens;
		std::string instructions;
		bool endsWithEOG = true;
	};
}

static std::vector<uint8_t> CaptureBackendState(llama_context* ctx){
	std::vector<uint8_t> state(llama_state_get_size(ctx));
	if(state.empty()) throw std::runtime_error("The model context has no serializable state.");
	const auto written = llama_state_get_data(ctx, state.data(), state.size());
	if(written == 0 || written > state.size()) throw std::runtime_error("Could not save the model context state.");
	state.resize(written);
	return state;
}

class ScopedLocalApiChat{
	const char* slotName;
	Stud::StudModel& model;
	std::vector<uint8_t> backend;
	Stud::StudLane lane;
	std::string systemPrompt;
	std::string toolsPrompt;
	std::vector<common_chat_tool> tools;
	std::unordered_map<std::string, Stud::ToolHandlerFn> handlers;
	Stud::StudChatSyntax syntax;
	bool restored = false;
	void SwapChat(){
		auto& session = model.session;
		std::swap(lane, session.lane);
		systemPrompt.swap(session.systemPrompt);
		toolsPrompt.swap(session.toolsPrompt);
		tools.swap(session.tools);
		handlers.swap(session.toolHandlers);
		std::swap(syntax, session.syntax);
	}
public:
	ScopedLocalApiChat(const char* slot, Stud::StudModel& owner) : slotName(slot), model(owner), backend(CaptureBackendState(owner.session.ctx)){ SwapChat(); }
	~ScopedLocalApiChat(){
		if(!restored) Restore();
		if(lane.sampler) llama_sampler_free(lane.sampler);
	}
	const std::string& DesktopSystemPrompt() const{ return systemPrompt; }
	bool Restore(){
		restored = true;
		auto& session = model.session;
		session.localApi = nullptr;
		session.stop.store(false);
		SwapChat();
		try{
			if(Stud::Internal::RestoreBackendState(session, backend.data(), backend.size()) == backend.size()) return true;
		} catch(...){}
		try{ if(RetokenizeChat(slotName, true) == StudError::Success) return true; } catch(...){}
		// Keep the transcript but clear any partially restored cache before another desktop turn.
		Stud::Internal::FreeSpeculativeContext(session);
		if(session.memory) llama_memory_clear(session.memory, true);
		session.lane.cachedTokens.clear();
		session.lane.endsWithEOG = false;
		if(session.lane.sampler) llama_sampler_reset(session.lane.sampler);
		return false;
	}
};

static StudError ParseApiMessage(const char* json, PromptMessage& input){
	std::vector<common_chat_msg> messages;
	std::vector<Stud::MessageMedia> media;
	const auto result = Stud::ParseChatMessagesJson(json, messages, media, Stud::Internal::LastErrorMessage());
	if(result != StudError::Success) return result;
	if(messages.size() != 1) return StudError::ChatParseError;
	input = {std::move(messages.front()), std::move(media.front())};
	return StudError::Success;
}

static StudError PrepareLocalApiChat(const char* slotName, Stud::StudModel& model, const Stud::LocalApiSnapshot* prior, const char* historyJson){
	auto& session = model.session;
	if(prior && prior->contextEpoch == model.contextEpoch && prior->instructions == session.systemPrompt
		&& Stud::Internal::RestoreBackendState(session, prior->backend.data(), prior->backend.size()) == prior->backend.size()){
		session.lane.messages = prior->messages;
		session.lane.messageMedia = prior->media;
		session.lane.cachedTokens = prior->tokens;
		session.lane.endsWithEOG = prior->endsWithEOG;
		return Stud::Internal::CreateSampler(session.vocab, session.sampling, session.lane.cachedTokens, session.lane.sampler);
	}
	const auto sampler = Stud::Internal::CreateSampler(session.vocab, session.sampling, session.lane.cachedTokens, session.lane.sampler);
	if(sampler != StudError::Success) return sampler;
	const auto reset = ResetChat(slotName);
	if(reset != StudError::Success || !historyJson || !*SkipJsonWhitespace(historyJson)) return reset;
	return SyncChatMessagesJson(slotName, historyJson);
}

StudError GenerateLocalApi(const char* slotName, const char* messageJson, const char* historyJson, const char* instructions, const char* toolsJson,
	int nPredict, float temperature, float topP, const Stud::LocalApiSnapshot* prior, bool captureSnapshot, Stud::LocalApiSnapshot** snapshot,
	Stud::LocalApiTextCallback text, Stud::LocalApiCancelCallback cancel, void* userData, char** responseJson, int* tokenCount, char** detail){
	if(snapshot) *snapshot = nullptr;
	if(responseJson) *responseJson = nullptr;
	if(tokenCount) *tokenCount = 0;
	if(detail) *detail = nullptr;
	Stud::Internal::ScopedOperationError error;
	const auto report = [&](StudError result){
		if(detail && result != StudError::Success && !error.message.empty()) *detail = CopyCString(error.message);
		return result;
	};
	try{
		if(!responseJson || !messageJson) return StudError::Generic;
		PromptMessage input;
		const auto parsed = ParseApiMessage(messageJson, input);
		if(parsed != StudError::Success) return report(parsed);
		const auto model = GetModel(slotName);
		std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
		auto& session = model->session;
		if(!session.ctx || !session.lane.sampler) return StudError::ModelNotLoaded;
		if(cancel && cancel(userData)) return StudError::Cancelled;
		Stud::LocalApiCallbacks callbacks{text, cancel, userData};
		ScopedLocalApiChat desktop(slotName, *model);
		std::unique_ptr<Stud::LocalApiSnapshot> next;
		std::unique_ptr<char, decltype(&std::free)> response(nullptr, std::free);
		int tokens = 0;
		auto result = StudError::Success;
		try{
			session.localApi = &callbacks;
			session.stop.store(false);
			session.systemPrompt = instructions ? instructions : desktop.DesktopSystemPrompt();
			result = RegisterApiToolSchemas(slotName, toolsJson);
			if(result == StudError::Success) result = PrepareLocalApiChat(slotName, *model, prior, historyJson);
			if(result == StudError::Success && !session.StopRequested()){
				ApiUsage usage;
				char* json = nullptr;
				result = GenerateApiReply(slotName, session, std::move(input), nPredict, text != nullptr, temperature, topP, usage, &json);
				response.reset(json);
				tokens = static_cast<int>(session.lane.cachedTokens.size());
				if(captureSnapshot && snapshot && result == StudError::Success && !usage.lengthLimited && !session.StopRequested()){
					try{
						auto saved = std::make_unique<Stud::LocalApiSnapshot>();
						saved->backend = CaptureBackendState(session.ctx);
						saved->instructions = session.systemPrompt;
						saved->contextEpoch = model->contextEpoch;
						saved->messages = std::move(session.lane.messages);
						saved->media = std::move(session.lane.messageMedia);
						saved->tokens = std::move(session.lane.cachedTokens);
						saved->endsWithEOG = session.lane.endsWithEOG;
						next = std::move(saved);
					} catch(const std::exception&){ /* A later request can replay the transcript. */ }
				}
			}
			if(session.StopRequested()) result = StudError::Cancelled;
		} catch(const std::exception& exception){
			error.message = exception.what();
			result = StudError::Generic;
		}
		auto requestError = std::move(error.message);
		if(!desktop.Restore()){
			error.message = "Could not restore the desktop model state after the API request.";
			return report(StudError::LlamaDecodeError);
		}
		error.message = std::move(requestError);
		if(result != StudError::Success) return report(result);
		*responseJson = response.release();
		if(snapshot) *snapshot = next.release();
		if(tokenCount) *tokenCount = tokens;
		return StudError::Success;
	} catch(const std::exception& exception){
		error.message = exception.what();
		return report(StudError::Generic);
	}
}

void FreeLocalApiSnapshot(Stud::LocalApiSnapshot* snapshot){ delete snapshot; }
void AddTool(const char* slotName, const char* name, const char* description, const char* parameters, const Stud::ToolHandlerFn handler){
	if(!name) return;
	const auto model = GetModel(slotName);
	common_chat_tool tool;
	tool.name = name;
	if(description) tool.description = description;
	if(parameters) tool.parameters = parameters;
	model->session.tools.push_back(tool);
	if(handler) model->session.toolHandlers[name] = handler;
}
void ClearMcpToolSchemas(const char* slotName){
	auto& tools = GetModel(slotName)->session.tools;
	tools.erase(std::remove_if(tools.begin(), tools.end(), [](const common_chat_tool& tool){ return _strnicmp(tool.name.c_str(), "mcp_", 4) == 0; }), tools.end());
}
void ClearTools(const char* slotName){
	const auto model = GetModel(slotName);
	CloseCommandPrompt();
	model->session.tools.clear();
	model->session.toolHandlers.clear();
}
extern "C" EXPORT char* ExecuteTool(const char* slotName, const char* name, const char* argumentsJson){
	if(!name || name[0] == '\0') return CopyCString("{\"error\":\"missing tool name\"}");
	const auto model = GetModel(slotName);
	const auto handler = model->session.toolHandlers.find(name);
	if(handler == model->session.toolHandlers.end() || !handler->second) return CopyCString("{\"error\":\"unknown tool\"}");
	try{
		const std::string response = handler->second(slotName, argumentsJson ? argumentsJson : "");
		return CopyCString(response);
	} catch(const std::exception& e){ return CopyCString(std::string("{\"error\":\"") + JsonEscape(e.what()) + "\"}"); } catch(...){ return CopyCString("{\"error\":\"tool execution failed\"}"); }
}
extern "C" EXPORT void SetManagedToolCallback(const Stud::ManagedToolCallbackFn callback){ Stud::managedToolCb = callback; }
extern "C" EXPORT void StreamManagedToolOutput(const char* slotName, const char* text){
	if(!text || !*text) return;
	const auto callback = Stud::tokenCb;
	if(!callback) return;
	callback(slotName, nullptr, text, 0, LlamaMemSize(slotName), 0.0, 2);
}
StudError GenerateWithTools(const char* slotName, const Stud::MessageRole role, const char* prompt, const int predictionCount, const bool callback){
	PromptMessage input;
	input.message.role = Stud::Internal::RoleString(role);
	input.message.content = prompt ? std::string(prompt) : std::string();
	return GenerateWithToolsPrompt(slotName, std::move(input), predictionCount, callback);
}
StudError GenerateWithToolsJson(const char* slotName, const Stud::MessageRole role, const char* contentJson, const int predictionCount, const bool callback){
	PromptMessage input;
	const auto parseError = Stud::Internal::ParseContentJson(role, "", contentJson, input);
	if(parseError != StudError::Success) return parseError;
	return GenerateWithToolsPrompt(slotName, std::move(input), predictionCount, callback);
}
void StopGeneration(const char* slotName){
	const auto key = Stud::Internal::NormalizeSlotName(slotName);
	{
		std::lock_guard<std::mutex> lock(Stud::modelsMutex);
		const auto slot = Stud::models.find(key);
		if(slot != Stud::models.end()) slot->second->session.stop.store(true);
	}
	StopCMDOutput();
}
