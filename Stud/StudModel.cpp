#include "JSONCommon.h"
#include "StudInternal.h"
#include "StudGguf.h"
#include <algorithm>
#include <cctype>
#include <cmath>
#include <cstdlib>
#include <cstring>
#include <filesystem>
#include <ggml-cpp.h>
#include <iterator>
#include <jinja\parser.h>
#include <system_error>
static constexpr int DraftTokensMax = 62;
static constexpr int RepeatPenaltyWindow = 128;
static constexpr int VisionImageMaxTokens = 1024;
static std::atomic<uint64_t> nextContextEpoch{1};
struct OffloadDevice{
	ggml_backend_dev_t device;
	ggml_backend_dev_props info;
	std::string id;
};
static std::vector<OffloadDevice> ListOffloadDevices(){
	std::vector<OffloadDevice> devices;
	for(size_t i = 0; i < ggml_backend_dev_count(); ++i){
		const auto device = ggml_backend_dev_get(i);
		if(ggml_backend_dev_type(device) == GGML_BACKEND_DEVICE_TYPE_CPU) continue;
		ggml_backend_dev_props info{};
		ggml_backend_dev_get_props(device, &info);
		const auto backend = ggml_backend_reg_name(ggml_backend_dev_backend_reg(device));
		const bool hasId = info.device_id && *info.device_id;
		std::string id = std::string(backend) + (hasId ? "/id/" : "/name/") + (hasId ? info.device_id : info.name);
		devices.push_back({device, info, std::move(id)});
	}
	std::unordered_map<std::string, size_t> counts;
	for(const auto& entry : devices) ++counts[entry.id];
	for(auto& entry : devices) if(counts[entry.id] > 1) entry.id += "/" + std::string(entry.info.name);
	return devices;
}
char* GetLocalOffloadDevices(){
	try{
		auto result = Stud::Json::Array();
		int speechIndex = 0;
		for(const auto& entry : ListOffloadDevices()){
			Stud::Json device{{"id", entry.id}, {"name", entry.info.name}, {"description", entry.info.description}, {"memory", entry.info.memory_total}};
			// Whisper and Parakeet count only GPUs, in GGML registry order.
			const auto type = ggml_backend_dev_type(entry.device);
			if(type == GGML_BACKEND_DEVICE_TYPE_GPU || type == GGML_BACKEND_DEVICE_TYPE_IGPU) device["speechIndex"] = speechIndex++;
			result.Append(std::move(device));
		}
		return _strdup(result.Dump(Stud::Json::KeyOrder::Sorted).c_str());
	} catch(...){ return nullptr; }
}
static std::vector<ggml_backend_dev_t> ResolveOffloadDevices(const char* devicesJson){
	if(!devicesJson) return {};
	const auto ids = Stud::Json::Parse(devicesJson);
	if(!ids || !ids->IsArray()) throw std::invalid_argument("Expected an array of model offload device IDs.");
	std::vector<ggml_backend_dev_t> devices;
	if(!ids->Empty()){
		const auto available = ListOffloadDevices();
		for(const auto& item : ids->Elements()){
			if(!item.IsString()) throw std::invalid_argument("Expected an array of model offload device IDs.");
			const auto& id = item.String();
			const auto found = std::find_if(available.begin(), available.end(), [&](const OffloadDevice& entry){ return entry.id == id; });
			if(found == available.end()) throw std::invalid_argument("Model offload device unavailable: " + id + ". Select an available device or choose Automatic in the slot editor.");
			if(std::find(devices.begin(), devices.end(), found->device) == devices.end()) devices.push_back(found->device);
		}
	}
	devices.push_back(nullptr);
	return devices;
}
static std::string NormalizeModelPathKey(const char* filename){
	if(!filename || filename[0] == '\0') return std::string();
	const std::filesystem::path path = std::filesystem::u8path(filename);
	std::error_code error;
	auto normalized = weakly_canonical(path, error);
	if(error){
		error.clear();
		normalized = absolute(path, error);
		if(error) normalized = path;
	}
	normalized = normalized.lexically_normal();
	auto key = normalized.u8string();
	std::transform(key.begin(), key.end(), key.begin(), [](unsigned char ch){ return static_cast<char>(std::tolower(ch)); });
	return key;
}
static std::string BuildSharedModelCacheKey(const char* filename, const int nGpuLayers, const bool memoryMap, const bool memoryLock, const ggml_numa_strategy numaStrategy, const std::vector<ggml_backend_dev_t>& devices){
	std::string key = NormalizeModelPathKey(filename);
	key += "|gpu=" + std::to_string(nGpuLayers);
	key += "|mmap=" + std::to_string(memoryMap ? 1 : 0);
	key += "|mlock=" + std::to_string(memoryLock ? 1 : 0);
	key += "|numa=" + std::to_string(numaStrategy);
	key += "|devices=";
	for(const auto device : devices) key += std::to_string(reinterpret_cast<uintptr_t>(device)) + ",";
	return key;
}
static std::shared_ptr<Stud::StudSharedModel> LoadOrReuseSharedModel(const char* filename, const int nGpuLayers, const bool memoryMap, const bool memoryLock, const ggml_numa_strategy numaStrategy, std::vector<ggml_backend_dev_t> devices){
	auto& errorMessage = Stud::Internal::LastErrorMessage();
	if(!filename || filename[0] == '\0'){
		errorMessage = "Model filename is empty.";
		return nullptr;
	}
	const auto key = BuildSharedModelCacheKey(filename, nGpuLayers, memoryMap, memoryLock, numaStrategy, devices);
	std::lock_guard<std::mutex> cacheLock(Stud::sharedModelsMutex);
	const auto it = Stud::sharedModels.find(key);
	if(it != Stud::sharedModels.end()){
		if(auto shared = it->second.lock()) return shared;
		Stud::sharedModels.erase(it);
	}
	auto shared = std::make_shared<Stud::StudSharedModel>();
	shared->offloadDevices = std::move(devices);
	auto params = llama_model_default_params();
	params.devices = shared->offloadDevices.empty() ? nullptr : shared->offloadDevices.data();
	params.n_gpu_layers = nGpuLayers;
	params.load_mode = memoryMap ? (memoryLock ? LLAMA_LOAD_MODE_MMAP_MLOCK : LLAMA_LOAD_MODE_MMAP) : (memoryLock ? LLAMA_LOAD_MODE_MLOCK : LLAMA_LOAD_MODE_NONE);
	params.load_mtp = true;
	llama_numa_init(numaStrategy);
	Stud::Internal::GpuOomDetected() = false;
	llama_model* llamaModel = nullptr;
	{
		std::lock_guard<std::mutex> logLock(Stud::llamaLogMutex);
		llama_log_set(Stud::Internal::BackendLogCallback, nullptr);
		try{ llamaModel = llama_model_load_from_file(filename, params); } catch(const std::exception& e){ errorMessage = e.what(); } catch(...){ errorMessage = "llama_model_load_from_file failed."; }
		llama_log_set(nullptr, nullptr);
	}
	if(!llamaModel) return nullptr;
	shared->llModel = llamaModel;
	shared->gpuLayers = nGpuLayers;
	shared->cacheKey = key;
	Stud::sharedModels[key] = shared;
	return shared;
}
static void ClearSessionMemory(const Stud::StudSession& session){ if(session.memory) llama_memory_clear(session.memory, true); }
static int EffectiveDraftTokens(const int requestedDraftTokens, const llama_context_params& contextParams){
	const int contextRoom = contextParams.n_ctx == 0 ? requestedDraftTokens : std::max(0, static_cast<int>(contextParams.n_ctx) - 1);
	const int batchRoom = std::max(0, static_cast<int>(contextParams.n_batch) - 1);
	return std::max(0, std::min({requestedDraftTokens, contextRoom, batchRoom, DraftTokensMax}));
}
static void TryCreateMtpContext(Stud::StudModel* model, llama_context_params contextParams, const int draftTokens){
	if(draftTokens <= 0 || !model->session.ctx) return;
	if(model->session.visionCtx){
		Stud::Internal::AppendLastErrorLogMessage("MTP disabled: speculative decoding cannot mirror multimodal image embeddings.");
		return;
	}
	const auto sequenceRemovalType = common_context_can_seq_rm(model->session.ctx);
	if(sequenceRemovalType == COMMON_CONTEXT_SEQ_RM_TYPE_FULL || sequenceRemovalType == COMMON_CONTEXT_SEQ_RM_TYPE_NO){
		Stud::Internal::AppendLastErrorLogMessage("MTP disabled: this model context cannot roll back partially accepted draft tokens.");
		return;
	}
	contextParams.ctx_type = LLAMA_CONTEXT_TYPE_MTP;
	contextParams.ctx_other = model->session.ctx;
	contextParams.n_ctx = llama_n_ctx(model->session.ctx);
	contextParams.n_rs_seq = 0;
	contextParams.n_outputs_max = 1;
	contextParams.n_outputs_max_per_seq = 1;
	llama_context* mtpContext = nullptr;
	try{ mtpContext = llama_init_from_model(model->llModel, contextParams); } catch(const std::exception& e){ Stud::Internal::AppendLastErrorLogMessage(e.what()); } catch(...){ Stud::Internal::AppendLastErrorLogMessage("llama_init_from_model failed for the MTP context."); }
	if(!mtpContext){
		Stud::Internal::AppendLastErrorLogMessage("MTP disabled: the loaded model does not expose a compatible MTP head.");
		return;
	}
	const auto mtpSequenceRemovalType = common_context_can_seq_rm(mtpContext);
	if(mtpSequenceRemovalType == COMMON_CONTEXT_SEQ_RM_TYPE_FULL || mtpSequenceRemovalType == COMMON_CONTEXT_SEQ_RM_TYPE_NO){
		llama_free(mtpContext);
		Stud::Internal::AppendLastErrorLogMessage("MTP disabled: the MTP draft context cannot roll back draft state.");
		return;
	}
	common_params_speculative speculativeParams;
	speculativeParams.types = {COMMON_SPECULATIVE_TYPE_DRAFT_MTP};
	speculativeParams.draft.cache_type_k = contextParams.type_k;
	speculativeParams.draft.cache_type_v = contextParams.type_v;
	speculativeParams.draft.ctx_tgt = model->session.ctx;
	speculativeParams.draft.ctx_dft = mtpContext;
	speculativeParams.draft.n_max = draftTokens;
	speculativeParams.draft.n_min = 0;
	try{ model->session.speculative = common_speculative_init(speculativeParams, 1); } catch(const std::exception& e){ Stud::Internal::AppendLastErrorLogMessage(e.what()); } catch(...){ Stud::Internal::AppendLastErrorLogMessage("common_speculative_init failed for MTP."); }
	if(!model->session.speculative){
		llama_free(mtpContext);
		Stud::Internal::AppendLastErrorLogMessage("MTP disabled: llama.cpp did not create a speculative decoder.");
		return;
	}
	model->session.mtpCtx = mtpContext;
	model->session.mtpDraftTokens = draftTokens;
}
static void InitExternalDraftDecoder(Stud::StudSession& session){
	common_params_speculative params;
	params.types = {COMMON_SPECULATIVE_TYPE_DRAFT_DFLASH};
	params.draft.ctx_tgt = session.ctx;
	params.draft.ctx_dft = session.draftCtx.get();
	params.draft.n_max = session.externalDraftTokens;
	params.draft.n_min = 0;
	params.draft.p_min = 0.0f;
	params.draft.backend_sampling = true;
	session.speculative = common_speculative_init(params, 1);
	if(!session.speculative) throw std::runtime_error("llama.cpp could not create the external draft decoder.");
}
static void LoadExternalDraft(Stud::StudModel& model){
	auto& session = model.session;
	if(session.visionCtx) throw std::runtime_error("DSpark and DFlash2 require a text-only context.");
	const auto removal = common_context_can_seq_rm(session.ctx);
	if(removal == COMMON_CONTEXT_SEQ_RM_TYPE_FULL || removal == COMMON_CONTEXT_SEQ_RM_TYPE_NO) throw std::runtime_error("The target context cannot roll back partially accepted draft tokens.");
	auto params = session.ctxParams;
	params.ctx_other = session.ctx;
	params.n_ctx = llama_n_ctx(session.ctx);
	params.n_ubatch = std::min(params.n_batch, 64u);
	params.n_rs_seq = 0;
	params.n_outputs_max = session.externalDraftTokens + 1;
	params.n_outputs_max_per_seq = params.n_outputs_max;
	session.draftCtx.reset(llama_init_from_model(session.draftModel.get(), params));
	if(!session.draftCtx) throw std::runtime_error("llama.cpp could not create the external draft context.");
	InitExternalDraftDecoder(session);
}
static llama_model_ptr LoadExternalDraftModel(const char* filename, const Stud::StudModel& model){
	if(Stud::InspectGgufKind(filename) != Stud::GgufKind::ExternalDraft) throw std::runtime_error("Select a DSpark or DFlash2 draft GGUF.");
	auto params = llama_model_default_params();
	params.devices = model.sharedModel->offloadDevices.empty() ? nullptr : model.sharedModel->offloadDevices.data();
	params.n_gpu_layers = model.sharedModel->gpuLayers == 0 ? 0 : -1;
	llama_model_ptr draft(llama_model_load_from_file(filename, params));
	if(!draft) throw std::runtime_error("llama.cpp could not load the external draft GGUF.");
	const auto variant = llama_model_dflash_variant(draft.get());
	if(variant != LLAMA_DFLASH_VARIANT_DSPARK && variant != LLAMA_DFLASH_VARIANT_DFLASH2) throw std::runtime_error("Select a DSpark or DFlash2 draft GGUF.");
	const auto layers = llama_model_target_layer_ids(draft.get());
	const auto layerCount = llama_model_target_layer_ids_n(draft.get());
	const auto targetLayers = llama_model_n_layer(model.llModel);
	if(layerCount == 0 || std::any_of(layers, layers + layerCount, [targetLayers](int layer){ return layer < 0 || layer > targetLayers; })) throw std::runtime_error("The draft GGUF expects different target layers.");
	if(llama_model_n_embd(draft.get()) != llama_model_n_embd(model.llModel)) throw std::runtime_error("The draft GGUF expects a different target embedding size.");
	if(!common_speculative_are_compatible(model.llModel, draft.get())) throw std::runtime_error("The draft GGUF expects a different target vocabulary.");
	return draft;
}
static StudError ValidateSampling(const Stud::SamplingOptions& options){
	auto& error = Stud::Internal::LastErrorMessage();
	if(!std::isfinite(options.temperature) || options.temperature < 0.0f){
		error = "Temperature must be finite and non-negative.";
		return StudError::CantCreateSampler;
	}
	if(!std::isfinite(options.repeatPenalty) || options.repeatPenalty <= 0.0f || !std::isfinite(1.0f / options.repeatPenalty)){
		error = "Repeat penalty must be finite and positive, with a finite reciprocal.";
		return StudError::CantCreateSampler;
	}
	if(!(options.topP >= 0.0f && options.topP <= 1.0f) || !(options.minP >= 0.0f && options.minP <= 1.0f)){
		error = "Top P and Min P must be between 0 and 1.";
		return StudError::CantCreateSampler;
	}
	if(options.topK < 0){
		error = "Top K must be non-negative.";
		return StudError::CantCreateSampler;
	}
	return StudError::Success;
}
StudError Stud::Internal::CreateSampler(const llama_vocab* vocab, const SamplingOptions& options, const std::vector<llama_token>& cachedTokens, llama_sampler*& sampler){
	if(!vocab) return StudError::ModelNotLoaded;
	const auto validation = ValidateSampling(options);
	if(validation != StudError::Success) return validation;
	auto& error = LastErrorMessage();
	try{
		llama_sampler_ptr replacement(llama_sampler_chain_init(llama_sampler_chain_default_params()));
		if(!replacement) throw std::runtime_error("llama.cpp could not create a sampler chain.");
		const auto add = [&](llama_sampler_ptr stage){
			if(!stage) throw std::runtime_error("llama.cpp could not create a sampler stage.");
			llama_sampler_chain_add(replacement.get(), stage.get());
			stage.release();
		};
		if(options.repeatPenalty != 1.0f) add(llama_sampler_ptr(llama_sampler_init_penalties(llama_vocab_n_tokens(vocab), RepeatPenaltyWindow, options.repeatPenalty, 0.0f, 0.0f)));
		if(options.temperature == 0.0f){ add(llama_sampler_ptr(llama_sampler_init_greedy())); } else{
			if(options.temperature != 1.0f) add(llama_sampler_ptr(llama_sampler_init_temp(options.temperature)));
			if(options.topK > 0) add(llama_sampler_ptr(llama_sampler_init_top_k(options.topK)));
			if(options.topP < 1.0f) add(llama_sampler_ptr(llama_sampler_init_top_p(options.topP, 1)));
			if(options.minP > 0.0f) add(llama_sampler_ptr(llama_sampler_init_min_p(options.minP, 1)));
			add(llama_sampler_ptr(llama_sampler_init_dist(LLAMA_DEFAULT_SEED)));
		}
		if(options.repeatPenalty != 1.0f){
			auto first = cachedTokens.end();
			for(int remaining = RepeatPenaltyWindow; first != cachedTokens.begin() && remaining > 0;) if(*--first != LLAMA_TOKEN_NULL) --remaining;
			for(; first != cachedTokens.end(); ++first) if(*first != LLAMA_TOKEN_NULL) llama_sampler_accept(replacement.get(), *first);
		}
		llama_sampler_free(sampler);
		sampler = replacement.release();
	} catch(const std::exception& e){
		error = e.what();
		return StudError::CantCreateSampler;
	}
	error.clear();
	return StudError::Success;
}
namespace Stud::Internal{
	void FreeSpeculativeContext(StudSession& session){
		if(session.speculative){
			common_speculative_free(session.speculative);
			session.speculative = nullptr;
			llama_set_embeddings_nextn(session.ctx, false, false);
		}
		if(session.draftCtx){
			llama_set_embeddings_layer_inp_dev(session.ctx, false);
			const auto layers = llama_model_target_layer_ids(session.draftModel.get());
			const auto layerCount = llama_model_target_layer_ids_n(session.draftModel.get());
			for(uint32_t i = 0; i < layerCount; ++i) llama_set_embeddings_layer_inp(session.ctx, layers[i], false);
		}
		if(session.mtpCtx){
			llama_free(session.mtpCtx);
			session.mtpCtx = nullptr;
		}
	}
	size_t RestoreBackendState(StudSession& session, const uint8_t* bytes, size_t size){
		FreeSpeculativeContext(session);
		return llama_state_set_data(session.ctx, bytes, size);
	}
	bool RemoveSessionMemoryAfter(const StudSession& session, const llama_pos position){
		bool success = true;
		if(session.memory) success = llama_memory_seq_rm(session.memory, 0, position, -1) && success;
		if(session.speculative) success = RemoveDraftMemoryAfter(session, position) && success;
		return success;
	}
	bool RemoveDraftMemoryAfter(const StudSession& session, const llama_pos position){
		const auto draftCtx = session.DraftContext();
		const auto memory = draftCtx ? llama_get_memory(draftCtx) : nullptr;
		return !memory || llama_memory_seq_rm(memory, 0, position, -1);
	}
	StudError DecodeTokenBatch(StudSession& session, const llama_token* tokens, const int tokenCount, const llama_pos startPosition, const bool verifyDraft){
		if(session.localApi && session.StopRequested()) return StudError::Cancelled;
		if(tokenCount <= 0) return StudError::Success;
		auto& batch = session.targetBatch;
		if(!batch.batch) batch = common_batch(session.ctx);
		if(!batch.batch) return StudError::LlamaDecodeError;
		batch.clear();
		for(int i = 0; i < tokenCount; ++i) batch.add(tokens[i], startPosition + i, 0, verifyDraft || i == tokenCount - 1);
		const auto result = llama_process(session.ctx, LLAMA_PROCESS_TYPE_DECODE, batch.get());
		if(result == 0 && session.speculative && !verifyDraft && !common_speculative_process(session.speculative, batch)) return StudError::LlamaDecodeError;
		return result == 0 ? StudError::Success : result == 1 ? StudError::ConvTooLong : StudError::LlamaDecodeError;
	}
	void RecreateSpeculativeContext(StudModel* model){
		auto& session = model->session;
		if(session.draftCtx){
			FreeSpeculativeContext(session);
			if(const auto memory = llama_get_memory(session.draftCtx.get())) llama_memory_clear(memory, true);
			try{ InitExternalDraftDecoder(session); } catch(const std::exception& e){
				FreeSpeculativeContext(session);
				AppendLastErrorLogMessage(e.what());
			}
			return;
		}
		const int draftTokens = session.mtpDraftTokens;
		if(draftTokens <= 0 || !session.ctx || !model->llModel || !session.hasCtxParams) return;
		const auto contextParams = session.ctxParams;
		FreeSpeculativeContext(session);
		TryCreateMtpContext(model, contextParams, draftTokens);
	}
	void ClearSessionMemoryAndSpeculativeState(StudModel* model){
		ClearSessionMemory(model->session);
		RecreateSpeculativeContext(model);
	}
}
static void PublishSlotStatus(Stud::StudModel& model){
	std::lock_guard<std::mutex> lock(Stud::modelsMutex);
	model.loadedContextLength = model.session.ctx && !model.updating ? static_cast<int>(llama_n_ctx(model.session.ctx)) : 0;
	model.visionReady = model.session.visionCtx && !model.updating;
}
class ScopedSlotUpdate{
	Stud::StudModel& model;
public:
	explicit ScopedSlotUpdate(Stud::StudModel& slot) : model(slot){ model.updating = true; }
	~ScopedSlotUpdate(){
		model.updating = false;
		PublishSlotStatus(model);
	}
};
int GetLocalSlotContextLength(const char* slotName){
	const auto key = Stud::Internal::NormalizeSlotName(slotName);
	std::lock_guard<std::mutex> lock(Stud::modelsMutex);
	const auto slot = Stud::models.find(key);
	return slot == Stud::models.end() ? 0 : slot->second->loadedContextLength;
}
bool IsModelSlotLoaded(const char* slotName){ return GetLocalSlotContextLength(slotName) > 0; }
char* GetLoadedLocalModelPath(const char* slotName){
	const auto key = Stud::Internal::NormalizeSlotName(slotName);
	std::lock_guard<std::mutex> lock(Stud::modelsMutex);
	const auto slot = Stud::models.find(key);
	return slot == Stud::models.end() || !slot->second->loadedContextLength ? nullptr : _strdup(slot->second->modelPath.c_str());
}
StudError CreateContext(const char* slotName, const int nCtx, const int nBatch, const unsigned int flashAttn, const bool offloadKQV, const bool offloadOP, const int nThreads, const int nThreadsBatch, const int kType, const int vType, const int mtpDraftTokens){
	return CreateContextWithSwaCache(slotName, nCtx, nBatch, flashAttn, offloadKQV, offloadOP, nThreads, nThreadsBatch, kType, vType, mtpDraftTokens, llama_context_default_params().swa_full);
}
StudError CreateContextWithSwaCache(const char* slotName, const int nCtx, const int nBatch, const unsigned int flashAttn, const bool offloadKQV, const bool offloadOP, const int nThreads, const int nThreadsBatch, const int kType, const int vType, const int mtpDraftTokens, const bool swaFull){
	return CreateContextWithDraftModel(slotName, nCtx, nBatch, flashAttn, offloadKQV, offloadOP, nThreads, nThreadsBatch, kType, vType, mtpDraftTokens, swaFull, nullptr, 0);
}
static bool ValidContextSize(const int contextSize, const int batchSize, const int threads, const int batchThreads){
	if(contextSize >= 0 && batchSize > 0 && threads > 0 && batchThreads > 0) return true;
	Stud::Internal::LastErrorMessage() = "Context size must be non-negative, and batch size and thread counts must be positive.";
	return false;
}
static ggml_type CacheType(const int index, const ggml_type defaultType){
	static constexpr ggml_type types[] = {
		GGML_TYPE_COUNT, GGML_TYPE_Q4_0, GGML_TYPE_Q5_0, GGML_TYPE_Q8_0, GGML_TYPE_F16,
		GGML_TYPE_Q4_1, GGML_TYPE_Q5_1, GGML_TYPE_IQ4_NL, GGML_TYPE_F8_E4M3, GGML_TYPE_BF16, GGML_TYPE_F32,
		GGML_TYPE_Q2_K, GGML_TYPE_Q3_K, GGML_TYPE_Q4_K, GGML_TYPE_Q5_K, GGML_TYPE_Q6_K
	};
	return index > 0 && static_cast<size_t>(index) < std::size(types) ? types[index] : defaultType;
}
static bool UsesKQuants(const llama_context_params& params){
	return ggml_blck_size(params.type_k) == 256 || ggml_blck_size(params.type_v) == 256;
}
static bool ConfigureCache(const llama_model* model, llama_context_params& params, const int kType, const int vType, const unsigned int flashAttn, const bool offloadKQV){
	params.type_k = CacheType(kType, params.type_k);
	params.type_v = CacheType(vType, params.type_v);
	if(flashAttn == 0) params.flash_attn_type = LLAMA_FLASH_ATTN_TYPE_DISABLED;
	else if(flashAttn == 1) params.flash_attn_type = LLAMA_FLASH_ATTN_TYPE_ENABLED;
	else if(flashAttn == 2) params.flash_attn_type = LLAMA_FLASH_ATTN_TYPE_AUTO;
	const bool kQuants = UsesKQuants(params);
	if(params.flash_attn_type == LLAMA_FLASH_ATTN_TYPE_DISABLED && (kQuants || ggml_is_quantized(params.type_v))){
		Stud::Internal::LastErrorMessage() = "Set Flash Attention to On or Auto for K-quants or a quantized V cache.";
		return false;
	}
	char arch[32];
	if(kQuants && llama_model_meta_val_str(model, "general.architecture", arch, sizeof(arch)) > 0 && std::strcmp(arch, "grok") == 0){
		Stud::Internal::LastErrorMessage() = "Grok disables Flash Attention. Try Q8_0 for keys and FP16 for values.";
		return false;
	}
	const bool iq4Flash = params.flash_attn_type != LLAMA_FLASH_ATTN_TYPE_DISABLED && (params.type_k == GGML_TYPE_IQ4_NL || params.type_v == GGML_TYPE_IQ4_NL);
	params.offload_kqv = offloadKQV && !kQuants && !iq4Flash;
	return true;
}
StudError CreateContextWithDraftModel(const char* slotName,
									const int nCtx,
									const int nBatch,
									const unsigned int flashAttn,
									const bool offloadKQV,
									const bool offloadOP,
									const int nThreads,
									const int nThreadsBatch,
									const int kType,
									const int vType,
									const int mtpDraftTokens,
									const bool swaFull,
									const char* draftPath,
									const int draftTokens){
	const auto model = GetModel(slotName);
	std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
	if(!model->llModel) return StudError::ModelNotLoaded;
	auto& errorMessage = Stud::Internal::LastErrorMessage();
	if(!ValidContextSize(nCtx, nBatch, nThreads, nThreadsBatch)) return StudError::CantCreateContext;
	auto contextParams = llama_context_default_params();
	if(!ConfigureCache(model->llModel, contextParams, kType, vType, flashAttn, offloadKQV)) return StudError::CantCreateContext;
	Stud::Internal::FreeSpeculativeContext(model->session);
	model->session.draftCtx.reset();
	model->session.draftModel.reset();
	model->session.mtpDraftTokens = 0;
	model->session.targetBatch = common_batch();
	if(model->session.ctx){
		llama_free(model->session.ctx);
		model->session.ctx = nullptr;
		model->session.memory = nullptr;
	}
	model->contextEpoch = 0;
	PublishSlotStatus(*model);
	model->session.syntax = {};
	contextParams.n_ctx = nCtx;
	contextParams.swa_full = swaFull;
	contextParams.n_batch = nBatch;
	const bool useExternalDraft = draftPath && *draftPath && draftTokens > 0;
	const int requestedMtpTokens = useExternalDraft || model->session.visionCtx || llama_model_n_layer_nextn(model->llModel) == 0 ? 0 : mtpDraftTokens;
	model->session.mtpDraftTokens = EffectiveDraftTokens(requestedMtpTokens, contextParams);
	model->session.externalDraftTokens = useExternalDraft ? EffectiveDraftTokens(draftTokens, contextParams) : 0;
	const int effectiveDraftTokens = std::max(model->session.mtpDraftTokens, model->session.externalDraftTokens);
	contextParams.n_rs_seq = effectiveDraftTokens > 0 ? static_cast<uint32_t>(effectiveDraftTokens) : 0;
	contextParams.n_outputs_max = effectiveDraftTokens + 1;
	contextParams.n_outputs_max_per_seq = effectiveDraftTokens + 1;
	contextParams.op_offload = offloadOP;
	contextParams.n_threads = nThreads;
	contextParams.n_threads_batch = nThreadsBatch;
	constexpr auto initFailedMessage = "llama_init_from_model failed.";
	{
		std::lock_guard<std::mutex> logLock(Stud::llamaLogMutex);
		Stud::Internal::GpuOomDetected() = false;
		errorMessage.clear();
		llama_log_set(Stud::Internal::BackendLogCallback, nullptr);
		try{ model->session.ctx = llama_init_from_model(model->llModel, contextParams); } catch(const std::exception& e){ errorMessage = e.what(); } catch(...){ errorMessage = initFailedMessage; }
		llama_log_set(nullptr, nullptr);
	}
	if(!model->session.ctx){
		if(errorMessage.empty()) errorMessage = initFailedMessage;
		if(UsesKQuants(contextParams) && errorMessage.find("does not divide n_embd_head_") != std::string::npos)
			errorMessage += "\nK-quants need head widths divisible by 256. For 128-wide heads, try Q4_1, Q5_1 or Q8_0.";
		return Stud::Internal::GpuOomDetected() ? StudError::GpuOutOfMemory : StudError::CantCreateContext;
	}
	model->contextEpoch = nextContextEpoch.fetch_add(1, std::memory_order_relaxed);
	model->session.memory = llama_get_memory(model->session.ctx);
	model->session.batchSize = std::min(std::max(1, nBatch), static_cast<int>(llama_n_batch(model->session.ctx)));
	model->session.ctxParams = contextParams;
	model->session.hasCtxParams = true;
	std::string draftError;
	if(useExternalDraft){
		Stud::Internal::ScopedBackendErrorCapture logCapture;
		Stud::Internal::GpuOomDetected() = false;
		try{
			if(effectiveDraftTokens == 0) throw std::runtime_error("External drafting requires a context and batch size of at least two tokens.");
			model->session.draftModel = LoadExternalDraftModel(draftPath, *model);
			LoadExternalDraft(*model);
		} catch(const std::exception& e){
			draftError = e.what();
			if(!errorMessage.empty()) draftError += "\n" + errorMessage;
			Stud::Internal::FreeSpeculativeContext(model->session);
			model->session.draftCtx.reset();
			model->session.draftModel.reset();
		}
	} else TryCreateMtpContext(model, contextParams, model->session.mtpDraftTokens);
	errorMessage.clear();
	model->session.stop.store(false);
	const auto result = model->session.lane.sampler ? Stud::Internal::RetokenizeChat(slotName, true) : StudError::Success;
	if(result == StudError::Success){
		model->contextOptions = {nCtx, nBatch, static_cast<int>(flashAttn), offloadKQV, offloadOP, nThreads, nThreadsBatch, kType, vType, mtpDraftTokens, swaFull, draftTokens};
		model->draftPath = draftPath ? draftPath : "";
	}
	PublishSlotStatus(*model);
	if(result == StudError::Success && !draftError.empty()){
		errorMessage = "The target model is ready without speculative drafting.\n\n" + draftError;
		return StudError::DraftUnavailable;
	}
	return result;
}
StudError CreateSampler(const char* slotName, const float minP, const float topP, const int topK, const float temp, const float repeatPenalty){
	const auto model = GetModel(slotName);
	std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
	auto& session = model->session;
	const Stud::SamplingOptions options{minP, topP, topK, temp, repeatPenalty};
	const auto result = Stud::Internal::CreateSampler(session.vocab, options, session.lane.cachedTokens, session.lane.sampler);
	if(result == StudError::Success) session.sampling = options;
	return result;
}
void DestroySession(const char* slotName){
	const auto model = GetModel(slotName);
	std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
	Stud::Internal::FreeSpeculativeContext(model->session);
	model->session.draftCtx.reset();
	model->session.draftModel.reset();
	model->session.targetBatch = common_batch();
	if(model->session.lane.sampler){
		llama_sampler_free(model->session.lane.sampler);
		model->session.lane.sampler = nullptr;
	}
	if(model->session.ctx){
		llama_free(model->session.ctx);
		model->session.ctx = nullptr;
		model->session.memory = nullptr;
	}
	model->session.mtpDraftTokens = 0;
	model->session.hasCtxParams = false;
	model->contextEpoch = 0;
	model->contextOptions = {};
	model->draftPath.clear();
	PublishSlotStatus(*model);
}
void FreeModel(const char* slotName){
	const auto model = GetModel(slotName);
	std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
	if(model->session.visionCtx){
		mtmd_free(model->session.visionCtx);
		model->session.visionCtx = nullptr;
	}
	DestroySession(slotName);
	model->session.lane.cachedTokens.clear();
	model->session.vocab = nullptr;
	model->chatTemplates = nullptr;
	model->caps = jinja::caps();
	model->sharedModel.reset();
	model->llModel = nullptr;
	{
		std::lock_guard<std::mutex> statusLock(Stud::modelsMutex);
		model->modelPath.clear();
	}
}
void FreeModelSlot(const char* slotName){
	StopGeneration(slotName);
	FreeModel(slotName);
}
void FreeAllModelSlots(){
	std::unordered_map<std::string, std::unique_ptr<Stud::StudModel>> modelsToFree;
	{
		std::lock_guard<std::mutex> lock(Stud::modelsMutex);
		modelsToFree.swap(Stud::models);
	}
	{
		std::lock_guard<std::mutex> lock(Stud::sharedModelsMutex);
		Stud::sharedModels.clear();
	}
	modelsToFree.clear();
}
static StudError LoadModelForDevices(const char* slotName, const char* filename, const char* jinjaTemplate, const int nGPULayers, const bool mMap, const bool mLock, const ggml_numa_strategy numaStrategy, std::vector<ggml_backend_dev_t> devices){
	const auto model = GetModel(slotName);
	std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
	auto& errorMessage = Stud::Internal::LastErrorMessage();
	if(!filename || !filename[0]){
		errorMessage = "No GGUF file was specified.";
		return StudError::CantLoadModel;
	}
	std::string firstShard;
	try{
		firstShard = Stud::FirstGgufShard(filename);
		const auto missing = Stud::MissingGgufShard(firstShard);
		if(!missing.empty()){
			errorMessage = "Model file not found: " + missing;
			return StudError::CantLoadModel;
		}
	} catch(const std::exception& e){
		errorMessage = e.what();
		return StudError::CantLoadModel;
	}
	filename = firstShard.c_str();
	switch(Stud::InspectGgufKind(firstShard)){
		case Stud::GgufKind::MtpHead: errorMessage = "This GGUF contains only an MTP draft head. Select the full model GGUF.";
			return StudError::CantLoadModel;
		case Stud::GgufKind::ExternalDraft: errorMessage = "This GGUF is a speculative draft model. Select the full model GGUF.";
			return StudError::CantLoadModel;
		case Stud::GgufKind::VisionProjector: errorMessage = "This GGUF is a vision projector. Select the full model GGUF.";
			return StudError::CantLoadModel;
		default: break;
	}
	if(model->llModel || model->sharedModel) FreeModel(slotName);
	model->sharedModel = LoadOrReuseSharedModel(filename, nGPULayers, mMap, mLock, numaStrategy, std::move(devices));
	model->llModel = model->sharedModel ? model->sharedModel->llModel : nullptr;
	if(!model->llModel) return Stud::Internal::GpuOomDetected() ? StudError::GpuOutOfMemory : StudError::CantLoadModel;
	model->session.vocab = llama_model_get_vocab(model->llModel);
	try{
		std::string templateSource;
		if(jinjaTemplate && jinjaTemplate[0] != '\0'){
			model->chatTemplates = common_chat_templates_init(model->llModel, jinjaTemplate);
			templateSource = jinjaTemplate;
		} else{
			model->chatTemplates = common_chat_templates_init(model->llModel, "");
			const char* modelTemplate = llama_model_chat_template(model->llModel, nullptr);
			if(modelTemplate) templateSource = modelTemplate;
		}
		model->caps = jinja::caps();
		if(!templateSource.empty()){
			jinja::lexer lexer;
			const jinja::lexer_result lexed = lexer.tokenize(templateSource);
			jinja::program program = parse_from_tokens(lexed);
			model->caps = caps_get(program);
		}
	} catch(const std::exception& e){
		errorMessage = e.what();
		FreeModel(slotName);
		return StudError::CantApplyTemplate;
	} catch(...){
		errorMessage = "The chat template could not be parsed.";
		FreeModel(slotName);
		return StudError::CantApplyTemplate;
	}
	{
		std::lock_guard<std::mutex> statusLock(Stud::modelsMutex);
		model->modelPath = std::move(firstShard);
	}
	return StudError::Success;
}
StudError LoadModel(const char* slotName, const char* filename, const char* jinjaTemplate, const int nGPULayers, const bool mMap, const bool mLock, const ggml_numa_strategy numaStrategy){ return LoadModelForDevices(slotName, filename, jinjaTemplate, nGPULayers, mMap, mLock, numaStrategy, {}); }
StudError LoadVisionProjector(const char* slotName, const char* filename, const bool useGPU, const int nThreads, const unsigned int flashAttn){
	const auto model = GetModel(slotName);
	std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
	auto& errorMessage = Stud::Internal::LastErrorMessage();
	if(!model->llModel){
		errorMessage = "Load the text model before loading its multimodal projector.";
		return StudError::ModelNotLoaded;
	}
	if(model->session.ctx) model->contextEpoch = nextContextEpoch.fetch_add(1, std::memory_order_relaxed);
	if(model->session.visionCtx){
		mtmd_free(model->session.visionCtx);
		model->session.visionCtx = nullptr;
	}
	PublishSlotStatus(*model);
	if(!filename || filename[0] == '\0') return StudError::Success;
	mtmd_context_params params = mtmd_context_params_default();
	params.use_gpu = useGPU;
	if(useGPU && model->sharedModel && !model->sharedModel->offloadDevices.empty()) params.device = model->sharedModel->offloadDevices.front();
	params.print_timings = false;
	params.n_threads = std::max(1, nThreads);
	params.image_max_tokens = VisionImageMaxTokens;
	if(flashAttn == 0) params.flash_attn_type = LLAMA_FLASH_ATTN_TYPE_DISABLED;
	else if(flashAttn == 1) params.flash_attn_type = LLAMA_FLASH_ATTN_TYPE_ENABLED;
	else params.flash_attn_type = LLAMA_FLASH_ATTN_TYPE_AUTO;
	if(useGPU && params.flash_attn_type == LLAMA_FLASH_ATTN_TYPE_ENABLED) params.flash_attn_type = LLAMA_FLASH_ATTN_TYPE_AUTO;
	Stud::Internal::GpuOomDetected() = false;
	errorMessage.clear();
	{
		Stud::Internal::ScopedBackendErrorCapture logCapture;
		try{ model->session.visionCtx = mtmd_init_from_file(filename, model->llModel, params); } catch(const std::exception& e){ errorMessage = e.what(); } catch(...){ errorMessage = "mtmd_init_from_file failed."; }
	}
	if(!model->session.visionCtx){
		if(errorMessage.empty()) errorMessage = "The multimodal projector could not be loaded.";
		return Stud::Internal::GpuOomDetected() ? StudError::GpuOutOfMemory : StudError::CantLoadVisionProjector;
	}
	if(!mtmd_support_vision(model->session.visionCtx)){
		mtmd_free(model->session.visionCtx);
		model->session.visionCtx = nullptr;
		errorMessage = "The selected multimodal projector does not support image input.";
		return StudError::CantLoadVisionProjector;
	}
	Stud::Internal::FreeSpeculativeContext(model->session);
	model->session.mtpDraftTokens = 0;
	model->session.draftCtx.reset();
	model->session.draftModel.reset();
	PublishSlotStatus(*model);
	return StudError::Success;
}
bool HasVisionProjector(const char* slotName){
	const auto key = Stud::Internal::NormalizeSlotName(slotName);
	std::lock_guard<std::mutex> lock(Stud::modelsMutex);
	const auto slot = Stud::models.find(key);
	return slot != Stud::models.end() && slot->second->visionReady;
}
static bool ContextReady(StudError result){ return result == StudError::Success || result == StudError::DraftUnavailable; }
static StudError ConfigureContext(const char* slotName, const Stud::LocalContextOptions& options, const char* draftPath){
	return CreateContextWithDraftModel(slotName, options.contextSize, options.batchSize, options.flashAttn, options.offloadKQV != 0, options.offloadOP != 0, options.threads, options.batchThreads, options.kType, options.vType, options.mtpTokens, options.swaFull != 0, draftPath, options.draftTokens);
}
static StudError ConfigureSampler(const char* slotName, const Stud::SamplingOptions& options){ return CreateSampler(slotName, options.minP, options.topP, options.topK, options.temperature, options.repeatPenalty); }
struct LocalSlotResult{
	Stud::Internal::ScopedOperationError error;
	Stud::LocalSlotStage* stage;
	char** detail;
	LocalSlotResult(Stud::LocalSlotStage* stage, char** detail) : stage(stage), detail(detail){
		if(detail) *detail = nullptr;
		SetStage(Stud::LocalSlotStage::Model);
	}
	void SetStage(Stud::LocalSlotStage value){ if(stage) *stage = value; }
	~LocalSlotResult(){ if(detail && !error.message.empty()) *detail = _strdup(error.message.c_str()); }
};
static bool ValidateLocalContext(const Stud::LocalContextOptions& context, LocalSlotResult& report){
	report.SetStage(Stud::LocalSlotStage::Context);
	return ValidContextSize(context.contextSize, context.batchSize, context.threads, context.batchThreads);
}
StudError LoadLocalSlot(const char* slotName, const char* filename, const char* jinjaTemplate, const char* draftPath, const Stud::LocalModelOptions* modelOptions, const Stud::LocalContextOptions* contextOptions, const Stud::SamplingOptions* sampling, Stud::LocalSlotStage* stage, char** detail){
	return LoadLocalSlotWithDevices(slotName, filename, jinjaTemplate, draftPath, nullptr, modelOptions, contextOptions, sampling, stage, detail);
}
StudError LoadLocalSlotWithDevices(const char* slotName,
									const char* filename,
									const char* jinjaTemplate,
									const char* draftPath,
									const char* devicesJson,
									const Stud::LocalModelOptions* modelOptions,
									const Stud::LocalContextOptions* contextOptions,
									const Stud::SamplingOptions* sampling,
									Stud::LocalSlotStage* stage,
									char** detail){
	LocalSlotResult report(stage, detail);
	if(!modelOptions || !contextOptions || !sampling) return StudError::Generic;
	report.SetStage(Stud::LocalSlotStage::Sampler);
	const auto validation = ValidateSampling(*sampling);
	if(validation != StudError::Success) return validation;
	if(!ValidateLocalContext(*contextOptions, report)) return StudError::CantCreateContext;
	const auto model = GetModel(slotName);
	std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
	ScopedSlotUpdate update(*model);
	bool replaced = false;
	try{
		report.SetStage(Stud::LocalSlotStage::Model);
		auto devices = ResolveOffloadDevices(devicesJson);
		const auto gpuLayers = !devices.empty() && !devices.front() ? 0 : modelOptions->gpuLayers;
		auto result = LoadModelForDevices(slotName, filename, jinjaTemplate, gpuLayers, modelOptions->memoryMap != 0, modelOptions->memoryLock != 0, static_cast<ggml_numa_strategy>(modelOptions->numaStrategy), std::move(devices));
		if(result != StudError::Success) return result;
		replaced = true;
		const auto projector = Stud::FindGgufVisionProjector(model->modelPath);
		if(!projector.empty()) result = LoadVisionProjector(slotName, projector.c_str(), gpuLayers != 0, contextOptions->threads, contextOptions->flashAttn);
		if(result == StudError::Success){
			report.SetStage(Stud::LocalSlotStage::Context);
			result = ConfigureContext(slotName, *contextOptions, draftPath);
			if(ContextReady(result)){
				const auto contextResult = result;
				auto warning = std::move(report.error.message);
				report.SetStage(Stud::LocalSlotStage::Sampler);
				result = ConfigureSampler(slotName, *sampling);
				if(result == StudError::Success){
					if(contextResult == StudError::DraftUnavailable) report.SetStage(Stud::LocalSlotStage::Context);
					report.error.message = std::move(warning);
					return contextResult;
				}
			}
		}
		FreeModel(slotName);
		return result;
	} catch(const std::exception& exception){
		if(replaced || !model->session.ctx) FreeModel(slotName);
		report.error.message = exception.what();
		return StudError::Generic;
	}
}
StudError UpdateLocalSlot(const char* slotName, const char* draftPath, const Stud::LocalContextOptions* contextOptions, const Stud::SamplingOptions* sampling, Stud::LocalSlotStage* stage, char** detail){
	LocalSlotResult report(stage, detail);
	const auto model = GetModel(slotName);
	std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
	if(!model->session.ctx || !model->session.lane.sampler) return StudError::ModelNotLoaded;
	if(sampling){
		report.SetStage(Stud::LocalSlotStage::Sampler);
		const auto validation = ValidateSampling(*sampling);
		if(validation != StudError::Success) return validation;
	}
	if(contextOptions && !ValidateLocalContext(*contextOptions, report)) return StudError::CantCreateContext;
	ScopedSlotUpdate update(*model);
	const auto previousContext = model->contextOptions;
	const auto previousDraft = model->draftPath;
	const bool rebuilding = contextOptions != nullptr;
	auto result = StudError::Success;
	try{
		if(rebuilding){
			report.SetStage(Stud::LocalSlotStage::Context);
			result = ConfigureContext(slotName, *contextOptions, draftPath);
		}
		if(ContextReady(result) && sampling){
			auto warning = std::move(report.error.message);
			report.SetStage(Stud::LocalSlotStage::Sampler);
			const auto samplerResult = ConfigureSampler(slotName, *sampling);
			if(samplerResult == StudError::Success){
				if(result == StudError::DraftUnavailable) report.SetStage(Stud::LocalSlotStage::Context);
				report.error.message = std::move(warning);
			} else result = samplerResult;
		}
		if(ContextReady(result)) return result;
	} catch(const std::exception& exception){
		report.error.message = exception.what();
		result = StudError::Generic;
	}
	if(rebuilding){
		auto failure = std::move(report.error.message);
		bool restored = false;
		try{ restored = ContextReady(ConfigureContext(slotName, previousContext, previousDraft.c_str())); } catch(const std::exception& exception){ report.error.message = exception.what(); }
		if(!restored){
			FreeModel(slotName);
			failure += "\n\nThe previous slot context could not be restored. " + report.error.message;
		}
		report.error.message = std::move(failure);
	}
	return result;
}
void SetLocalSlotThreads(const char* slotName, const int threadCount, const int batchThreadCount){
	const auto model = Stud::Internal::FindModel(Stud::Internal::NormalizeSlotName(slotName));
	if(!model) return;
	std::lock_guard<std::recursive_mutex> lock(model->runtimeMutex);
	model->contextOptions.threads = threadCount;
	model->contextOptions.batchThreads = batchThreadCount;
	model->session.ctxParams.n_threads = threadCount;
	model->session.ctxParams.n_threads_batch = batchThreadCount;
	if(model->session.ctx) llama_set_n_threads(model->session.ctx, threadCount, batchThreadCount);
	if(const auto draftCtx = model->session.DraftContext()) llama_set_n_threads(draftCtx, threadCount, batchThreadCount);
}
int LlamaMemSize(const char* slotName){ return static_cast<int>(GetModel(slotName)->session.lane.cachedTokens.size()); }
int GetStateSize(const char* slotName){
	const auto model = GetModel(slotName);
	if(!model->session.ctx) return 0;
	return static_cast<int>(llama_state_get_size(model->session.ctx));
}
StudError GetStateData(const char* slotName, unsigned char* destination, const int size){
	const auto model = GetModel(slotName);
	auto& errorMessage = Stud::Internal::LastErrorMessage();
	if(!model->session.ctx || !destination || size <= 0){
		errorMessage = "Invalid Parameter";
		return StudError::Generic;
	}
	const auto expected = static_cast<size_t>(size);
	const auto copied = llama_state_get_data(model->session.ctx, destination, expected);
	if(copied != expected){
		errorMessage = "llama_state_get_data copied " + std::to_string(copied) + " bytes, expected " + std::to_string(expected);
		return StudError::Generic;
	}
	return StudError::Success;
}
StudError SetStateData(const char* slotName, const unsigned char* source, const int size){
	const auto model = GetModel(slotName);
	auto& errorMessage = Stud::Internal::LastErrorMessage();
	if(!model->session.ctx || !source || size <= 0){
		errorMessage = "Invalid Parameter";
		return StudError::Generic;
	}
	const auto expected = static_cast<size_t>(size);
	const auto read = Stud::Internal::RestoreBackendState(model->session, source, expected);
	if(read != expected){
		errorMessage = "llama_state_set_data read " + std::to_string(read) + " bytes, expected " + std::to_string(expected);
		return StudError::Generic;
	}
	return StudError::Success;
}