#pragma once
#include "StudError.h"
#include <Windows.h>
#include <llama.h>
#include <string>
#define EXPORT __declspec(dllexport)
namespace Stud{
	struct StudModel;
	enum class MessageRole{
		User, Assistant, Tool
	};
	using ToolHandlerFn = std::string(*)(const char*, const char*);
	using TokenCallbackFn = void(*)(const char* slotName, const char* think, const char* message, int tokenCount, int tokensTotal, double ftTime, int tool);
	using RetokenizationCallbackFn = void(*)(const char* slotName, int active);
	using ManagedToolCallbackFn = char*(*)(const char* slotName, const char* name, const char* argsJson);
	using LocalApiTextCallback = int(*)(const char* delta, void* userData);
	using LocalApiCancelCallback = int(*)(void* userData);
	enum class OutboundApiEvent{ Poll, Text, Response };
	using OutboundApiCallback = int(*)(OutboundApiEvent event, const char* data, size_t length, void* userData);
	struct LocalApiSnapshot;
	struct LocalModelOptions{
		int gpuLayers, numaStrategy, memoryMap, memoryLock;
	};
	struct LocalContextOptions{
		int contextSize, batchSize, flashAttn, offloadKQV, offloadOP, threads, batchThreads, kType, vType, mtpTokens, swaFull, draftTokens;
	};
	struct SamplingOptions{
		float minP = 0.0f, topP = 1.0f;
		int topK = 0;
		float temperature = 1.0f, repeatPenalty = 1.0f;
	};
	enum class LocalSlotStage{ Model, Context, Sampler };
}
extern "C" {
	EXPORT void SetHWnd(HWND hWnd);
	EXPORT void BackendInit();
	EXPORT char* RequestOutboundApi(const char* request, int* chatFallback, Stud::OutboundApiCallback callback, void* userData);
	EXPORT char* ParseApiResponse(const char* json);
	EXPORT char* PrepareLocalApiHistory(const char* history);
	EXPORT void AddTool(const char* slotName, const char* name, const char* description, const char* parameters, Stud::ToolHandlerFn handler);
	EXPORT void ClearTools(const char* slotName);
	EXPORT char* ExecuteTool(const char* slotName, const char* name, const char* argsJson);
	EXPORT const char* GetToolsJson(const char* slotName, int* length);
	EXPORT StudError CreateContext(const char* slotName, int nCtx, int nBatch, unsigned int flashAttn, bool offloadKQV, bool offloadOP, int nThreads, int nThreadsBatch, int kType, int vType, int mtpDraftTokens);
	EXPORT StudError CreateContextWithSwaCache(const char* slotName, int nCtx, int nBatch, unsigned int flashAttn, bool offloadKQV, bool offloadOP, int nThreads, int nThreadsBatch, int kType, int vType, int mtpDraftTokens, bool swaFull);
	EXPORT StudError CreateContextWithDraftModel(const char* slotName, int nCtx, int nBatch, unsigned int flashAttn, bool offloadKQV, bool offloadOP, int nThreads, int nThreadsBatch, int kType, int vType, int mtpDraftTokens, bool swaFull, const char* draftPath, int draftTokens);
	EXPORT StudError CreateSampler(const char* slotName, float minP, float topP, int topK, float temp, float repeatPenalty);
	EXPORT void DestroySession(const char* slotName);
	EXPORT StudError ResetChat(const char* slotName);
	EXPORT bool IsModelSlotLoaded(const char* slotName);
	EXPORT char* GetLocalOffloadDevices();
	EXPORT char* GetLoadedLocalModelPath(const char* slotName);
	EXPORT int GetLocalSlotContextLength(const char* slotName);
	EXPORT StudError LoadLocalSlot(const char* slotName,
									const char* filename,
									const char* jinjaTemplate,
									const char* draftPath,
									const Stud::LocalModelOptions* modelOptions,
									const Stud::LocalContextOptions* contextOptions,
									const Stud::SamplingOptions* sampling,
									Stud::LocalSlotStage* stage,
									char** detail);
	EXPORT StudError LoadLocalSlotWithDevices(const char* slotName,
											const char* filename,
											const char* jinjaTemplate,
											const char* draftPath,
											const char* devicesJson,
											const Stud::LocalModelOptions* modelOptions,
											const Stud::LocalContextOptions* contextOptions,
											const Stud::SamplingOptions* sampling,
											Stud::LocalSlotStage* stage,
											char** detail);
	EXPORT StudError UpdateLocalSlot(const char* slotName, const char* draftPath, const Stud::LocalContextOptions* contextOptions, const Stud::SamplingOptions* sampling, Stud::LocalSlotStage* stage, char** detail);
	EXPORT void FreeModel(const char* slotName);
	EXPORT void FreeModelSlot(const char* slotName);
	EXPORT void FreeAllModelSlots();
	EXPORT char* InspectGguf(const char* path, int* contextLength, int* offloadLayers);
	EXPORT char* GetFirstGgufShard(const char* path);
	EXPORT char* GetMissingGgufShard(const char* path);
	EXPORT char* GetGgufShardPaths(const char* path, int maxShards);
	EXPORT StudError LoadModel(const char* slotName, const char* filename, const char* jinjaTemplate, int nGPULayers, bool mMap, bool mLock, ggml_numa_strategy numaStrategy);
	EXPORT StudError LoadVisionProjector(const char* slotName, const char* filename, bool useGPU, int nThreads, unsigned int flashAttn);
	EXPORT bool HasVisionProjector(const char* slotName);
	EXPORT void SetTokenCallback(Stud::TokenCallbackFn cb);
	EXPORT void SetRetokenizationCallback(Stud::RetokenizationCallbackFn cb);
	EXPORT void SetManagedToolCallback(Stud::ManagedToolCallbackFn cb);
	EXPORT void StreamManagedToolOutput(const char* slotName, const char* text);
	EXPORT char* FormatJsonForDisplay(const char* json);
	EXPORT char* FormatToolOutputForDisplay(const char* result);
	EXPORT char* FormatToolCallForDisplay(const char* message);
	EXPORT void SetLocalSlotThreads(const char* slotName, int threads, int batchThreads);
	EXPORT int LlamaMemSize(const char* slotName);
	EXPORT int GetStateSize(const char* slotName);
	EXPORT StudError GetStateData(const char* slotName, unsigned char* dst, int size);
	EXPORT StudError SetStateData(const char* slotName, const unsigned char* src, int size);
	EXPORT StudError DialecticRelaySwap(const char* slotName, const char* fromSlotName, const char* toSlotName);
	EXPORT StudError SetSystemPrompt(const char* slotName, const char* prompt, const char* toolsPrompt);
	EXPORT StudError SetMessageAt(const char* slotName, int index, const char* think, const char* message);
	EXPORT StudError SetMessageAtJson(const char* slotName, int index, const char* think, const char* contentJson);
	EXPORT StudError RemoveMessageAt(const char* slotName, int index);
	EXPORT StudError RemoveMessagesStartingAt(const char* slotName, int index);
	EXPORT StudError AddMessage(const char* slotName, Stud::MessageRole role, const char* think, const char* message);
	EXPORT StudError SyncChatMessagesJson(const char* slotName, const char* messagesJson);
	EXPORT StudError CompactChatReasoning(const char* slotName, int* keepLatestTurn);
	EXPORT char* GetChatMessagesJson(const char* slotName);
	EXPORT StudError GenerateWithTools(const char* slotName, Stud::MessageRole role, const char* prompt, int nPredict, bool callback);
	EXPORT StudError GenerateWithToolsJson(const char* slotName, Stud::MessageRole role, const char* contentJson, int nPredict, bool callback);
	EXPORT StudError GenerateForAPI(const char* slotName, Stud::MessageRole role, const char* prompt, const char* toolsJson, int nPredict, bool callback, char** responseJson);
	EXPORT StudError GenerateLocalApi(const char* slotName,
									const char* messageJson,
									const char* historyJson,
									const char* instructions,
									const char* toolsJson,
									int nPredict,
									float temperature,
									float topP,
									const Stud::LocalApiSnapshot* prior,
									bool captureSnapshot,
									Stud::LocalApiSnapshot** snapshot,
									Stud::LocalApiTextCallback text,
									Stud::LocalApiCancelCallback cancel,
									void* userData,
									char** responseJson,
									int* tokenCount,
									char** detail);
	EXPORT void FreeLocalApiSnapshot(Stud::LocalApiSnapshot* snapshot);
	EXPORT void StopGeneration(const char* slotName);
	EXPORT const char* GetLastErrorMessage();
	EXPORT void ClearLastErrorMessage();
	EXPORT void* CaptureChatState(const char* slotName);
	EXPORT void RestoreChatState(const char* slotName, void* state);
	EXPORT void FreeChatState(void* state);
}
Stud::StudModel* GetModel(const char* slotName);