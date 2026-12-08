#pragma once
#include "ChatMessageParser.h"
#include "stud.h"
#include <atomic>
#include <chat.h>
#include <jinja\caps.h>
#include <mtmd.h>
#include <speculative.h>
#include <memory>
#include <mutex>
#include <unordered_map>
#include <vector>
namespace Stud{
	struct StudLane{
		llama_sampler* sampler = nullptr;
		std::vector<common_chat_msg> messages;
		std::vector<MessageMedia> messageMedia;
		std::vector<llama_token> cachedTokens;
		bool endsWithEOG = true;
	};
	struct StudChatSyntax : common_chat_parser_params{
		std::string grammar;
		bool grammarLazy = false;
		std::vector<common_grammar_trigger> grammarTriggers;
		std::vector<std::string> preservedTokens;
		std::string thinkingStart;
		std::vector<std::string> thinkingEnds;
	};
	struct LocalApiCallbacks{
		LocalApiTextCallback text;
		LocalApiCancelCallback cancel;
		void* userData;
		std::atomic_bool streamStopped{false};
		std::string streamedText;
		void Emit(const std::string& cumulative);
	};
	struct StudSession{
		SamplingOptions sampling;
		llama_context* ctx = nullptr;
		mtmd_context* visionCtx = nullptr;
		llama_context* mtpCtx = nullptr;
		llama_model_ptr draftModel;
		llama_context_ptr draftCtx;
		common_speculative* speculative = nullptr;
		common_batch targetBatch;
		const llama_vocab* vocab = nullptr;
		llama_memory_t memory = nullptr;
		StudLane lane;
		std::string systemPrompt;
		std::string toolsPrompt;
		std::vector<common_chat_tool> tools;
		std::unordered_map<std::string, ToolHandlerFn> toolHandlers;
		StudChatSyntax syntax;
		std::atomic_bool stop{false};
		LocalApiCallbacks* localApi = nullptr;
		bool StopRequested() const{ return stop.load() || (localApi && (localApi->streamStopped.load() || (localApi->cancel && localApi->cancel(localApi->userData)))); }
		int batchSize = 1;
		int mtpDraftTokens = 0;
		int externalDraftTokens = 0;
		llama_context_params ctxParams{};
		bool hasCtxParams = false;
		llama_context* DraftContext() const{ return draftCtx ? draftCtx.get() : mtpCtx; }
		~StudSession(){
			if(speculative){
				common_speculative_free(speculative);
				speculative = nullptr;
			}
			if(lane.sampler){
				llama_sampler_free(lane.sampler);
				lane.sampler = nullptr;
			}
			if(mtpCtx){
				llama_free(mtpCtx);
				mtpCtx = nullptr;
			}
			draftCtx.reset();
			draftModel.reset();
			targetBatch.batch.reset();
			if(visionCtx){
				mtmd_free(visionCtx);
				visionCtx = nullptr;
			}
			if(ctx){
				llama_free(ctx);
				ctx = nullptr;
				memory = nullptr;
			}
		}
	};
	struct StudSharedModel{
		llama_model* llModel = nullptr;
		int gpuLayers = 0;
		std::vector<ggml_backend_dev_t> offloadDevices;
		std::string cacheKey;
		~StudSharedModel(){ if(llModel) llama_model_free(llModel); }
	};
	struct StudModel{
		llama_model* llModel = nullptr;
		std::shared_ptr<StudSharedModel> sharedModel = nullptr;
		StudSession session;
		common_chat_templates_ptr chatTemplates = nullptr;
		jinja::caps caps;
		std::string slotName = "main";
		std::recursive_mutex runtimeMutex;
		std::string modelPath;
		LocalContextOptions contextOptions{};
		std::string draftPath;
		uint64_t contextEpoch = 0;
		bool updating = false;
		int loadedContextLength = 0;
		bool visionReady = false;
	};
	inline HWND hWnd = nullptr;
	inline std::unordered_map<std::string, std::unique_ptr<StudModel>> models;
	inline std::unordered_map<std::string, std::weak_ptr<StudSharedModel>> sharedModels;
	inline std::mutex modelsMutex;
	inline std::mutex sharedModelsMutex;
	inline std::mutex llamaLogMutex;
	inline TokenCallbackFn tokenCb = nullptr;
	inline RetokenizationCallbackFn retokenizationCb = nullptr;
	inline ManagedToolCallbackFn managedToolCb = nullptr;
}