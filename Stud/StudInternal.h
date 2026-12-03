#pragma once
#include "StudState.h"
#include <string_view>
namespace Stud::Internal{
	std::string& LastErrorMessage();
	bool& GpuOomDetected();
	struct ScopedOperationError{
		std::string message;
		bool gpuOom = false;
		ScopedOperationError();
		~ScopedOperationError();
	private:
		ScopedOperationError* previous;
	};
	void AppendLastErrorLogMessage(std::string_view message);
	void BackendLogCallback(ggml_log_level level, const char* text, void* userData);
	class ScopedBackendErrorCapture{
	public:
		ScopedBackendErrorCapture();
		~ScopedBackendErrorCapture();
		ScopedBackendErrorCapture(const ScopedBackendErrorCapture&) = delete;
		ScopedBackendErrorCapture& operator=(const ScopedBackendErrorCapture&) = delete;
	private:
		std::unique_lock<std::mutex> _logLock;
	};
	std::string NormalizeSlotName(const char* slotName);
	StudModel* FindModel(const std::string& slotName);
	void FreeSpeculativeContext(StudSession& session);
	size_t RestoreBackendState(StudSession& session, const uint8_t* bytes, size_t size);
	StudError CreateSampler(const llama_vocab* vocab, const SamplingOptions& options, const std::vector<llama_token>& cachedTokens, llama_sampler*& sampler);
	void ClearSessionMemoryAndSpeculativeState(StudModel* model);
	bool RemoveSessionMemoryAfter(const StudSession& session, llama_pos position);
	bool RemoveDraftMemoryAfter(const StudSession& session, llama_pos position);
	StudError DecodeTokenBatch(StudSession& session, const llama_token* tokens, int tokenCount, llama_pos startPosition, bool verifyDraft = false);
	void RecreateSpeculativeContext(StudModel* model);
	StudLane& ActiveLane(const char* slotName);
	std::string RoleString(MessageRole role);
	void EnsureMessageMediaAligned(StudLane& lane);
	void EnsureToolCallIds(common_chat_msg& message);
	StudError ParseContentJson(MessageRole role, const char* reasoning, const char* contentJson, PromptMessage& result);
	StudError BuildChatTemplateParams(const char* slotName, common_chat_params& chatData, const std::vector<common_chat_msg>& messages, bool addGenerationPrompt, bool includeTools);
	StudError LoadChatSyntax(StudSession& session, common_chat_params& chatData);
	bool RestoreCachedTokenPrefix(StudModel* model, size_t prefix);
	StudError RetokenizeChat(const char* slotName, bool rebuildMemory);
	StudError DecodeSinglePromptMessage(const char* slotName, const PromptMessage& input, bool addAssistantPrompt, bool appendToChat = true);
}
