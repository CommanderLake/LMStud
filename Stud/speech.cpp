#define _USE_MATH_DEFINES
#include "speech.h"
#define SDL_MAIN_HANDLED
#include "common-sdl.h"
#include <whisper.h>
#include <parakeet.h>
#pragma comment(lib, "winmm.lib")
#pragma comment(lib, "imm32.lib")
#pragma comment(lib, "version.lib")
#pragma comment(lib, "setupapi.lib")
#pragma comment(lib, "cfgmgr32.lib")
#ifdef NDEBUG
#pragma comment(lib, "manual-link\\SDL2main.lib")
#pragma comment(lib, "SDL2-static.lib")
#else
#pragma comment(lib, "manual-link\\SDL2maind.lib")
#pragma comment(lib, "SDL2-staticd.lib")
#endif
#pragma comment(lib, "whisper.lib")
#pragma comment(lib, "parakeet.lib")
#pragma comment(lib, "delayimp.lib")
#include <filesystem>
#include <fstream>
#include "StudState.h"
#include <delayimp.h>
#include <algorithm>
#include <atomic>
#include <cctype>
#include <cmath>
#include <cstring>
#include <cstdio>
#include <memory>
#include <numeric>
#include <sstream>
#include <string_view>
#include <thread>
namespace {
	static_assert(PARAKEET_SAMPLE_RATE == WHISPER_SAMPLE_RATE, "Both speech engines share a capture stream");
	constexpr int stepSamples = 4 * 512;
	constexpr int stepMs = stepSamples * 1000 / WHISPER_SAMPLE_RATE;
	constexpr int maxSamples = WHISPER_CHUNK_SIZE * WHISPER_SAMPLE_RATE;
	constexpr int paddingSteps = 2; // 256 ms on either side of speech.
	constexpr int previewSteps = 4; // 512 ms between live updates.
	constexpr int phrasePauseSteps = 10; // 1.28 seconds of silence.
	struct SpeechSettings{
		const char* language = "en";
		std::string wakeCommand;
		float wakeSimilarity = 0.8f;
		float vadThreshold = 0.5f;
		float freqThreshold = 100.0f;
		float temperature = 0.0f;
		int silenceTimeoutMs = 2000;
	};
	std::mutex settingsMutex;
	SpeechSettings settings;
	std::string committed;
	std::atomic<WhisperCallbackFn> whisperCallback{nullptr};
	std::atomic<SpeechEndCallbackFn> speechEndCallback{nullptr};

	std::mutex modelMutex;
	std::unique_ptr<whisper_context, decltype(&whisper_free)> whisperContext(nullptr, whisper_free);
	std::unique_ptr<parakeet_context, decltype(&parakeet_free)> parakeetContext(nullptr, parakeet_free);
	std::unique_ptr<whisper_vad_context, decltype(&whisper_vad_free)> vad(nullptr, whisper_vad_free);
	std::unique_ptr<audio_async> capture;
	whisper_full_params whisperParams{};
	parakeet_full_params parakeetParams{};
	std::atomic<bool> running{false};
	std::thread worker;
	bool LoadParakeetLibrary(){
		__try{
			return SUCCEEDED(__HrLoadAllImportsForDll("parakeet.dll"));
		} __except(GetExceptionCode() == VcppException(ERROR_SEVERITY_ERROR, ERROR_MOD_NOT_FOUND)
				|| GetExceptionCode() == VcppException(ERROR_SEVERITY_ERROR, ERROR_PROC_NOT_FOUND)
				? EXCEPTION_EXECUTE_HANDLER : EXCEPTION_CONTINUE_SEARCH){
			return false;
		}
	}
	bool AbortSpeech(void*){ return !running.load(); }
	std::atomic<bool> gpuOom{false};
	void SpeechLog(ggml_log_level level, const char* text, void*){
		if(!text || (level != GGML_LOG_LEVEL_ERROR && level != GGML_LOG_LEVEL_WARN)) return;
		const std::string_view message(text);
		if(message.find("out of memory") != std::string_view::npos || message.find("failed to allocate") != std::string_view::npos || message.find("cudaMalloc failed") != std::string_view::npos) gpuOom = true;
		fputs(text, stderr);
	}
	struct SpeechLoadLog{
		std::lock_guard<std::mutex> lock{Stud::llamaLogMutex};
		ggml_log_callback previous = nullptr;
		void* userData = nullptr;
		explicit SpeechLoadLog(const SpeechModelKind kind){
			ggml_log_get(&previous, &userData);
			gpuOom = false;
			whisper_log_set(SpeechLog, nullptr);
			if(kind == SpeechModelKind::Parakeet) parakeet_log_set(SpeechLog, nullptr);
		}
		~SpeechLoadLog(){ ggml_log_set(previous, userData); }
	};
	struct BasicVad{
		float previousInput = 0.0f, previousOutput = 0.0f, average = -1.0f;
		bool Detect(const std::vector<float>& audio, const SpeechSettings& options){
			const float alpha = 1.0f / (1.0f + 2.0f * static_cast<float>(M_PI) * options.freqThreshold / WHISPER_SAMPLE_RATE);
			float energy = 0.0f;
			for(const float sample : audio){
				previousOutput = options.freqThreshold > 0.0f ? alpha * (previousOutput + sample - previousInput) : sample;
				previousInput = sample;
				energy += std::abs(previousOutput);
			}
			energy /= static_cast<float>(audio.size());
			if(average < 0.0f) average = energy;
			const bool speech = energy > 0.0f && energy >= options.vadThreshold * (energy + average);
			average += 0.013f * (energy - average);
			return speech;
		}
	};
	bool DetectSpeech(const std::vector<float>& audio, const float threshold){
		if(!whisper_vad_detect_speech_no_reset(vad.get(), audio.data(), static_cast<int>(audio.size()))) return false;
		const float* probs = whisper_vad_probs(vad.get());
		const int count = whisper_vad_n_probs(vad.get());
		for(int i = 0; i < count; ++i) if(probs[i] > threshold) return true;
		return false;
	}
	float Similarity(const std::string& a, const std::string& b){
		const size_t length = std::max(a.size(), b.size());
		if(length == 0) return 1.0f;
		std::vector<size_t> row(b.size() + 1);
		std::iota(row.begin(), row.end(), size_t{0});
		for(size_t i = 1; i <= a.size(); ++i){
			size_t diagonal = row[0];
			row[0] = i;
			for(size_t j = 1; j <= b.size(); ++j){
				const size_t above = row[j];
				row[j] = std::min({row[j - 1] + 1, above + 1, diagonal + (a[i - 1] != b[j - 1])});
				diagonal = above;
			}
		}
		return 1.0f - static_cast<float>(row.back()) / static_cast<float>(length);
	}
	std::string Normalize(const std::string& text){
		std::string result;
		for(const unsigned char ch : text) if(!std::ispunct(ch)) result += static_cast<char>(std::tolower(ch));
		return result;
	}
	bool StripWakeCommand(std::string& text, const SpeechSettings& options){
		const std::string wake = Normalize(options.wakeCommand);
		if(wake.empty()) return false;
		const size_t maxWords = 3 + std::count(wake.begin(), wake.end(), ' ');
		std::istringstream stream(text);
		std::vector<std::string> words;
		std::string word;
		while(stream >> word) words.push_back(word);
		float best = -1.0f;
		size_t end = 0;
		for(size_t i = 0; i < words.size() && best < 1.0f; ++i){
			std::string phrase;
			for(size_t j = i; j < std::min(words.size(), i + maxWords); ++j){
				if(j > i) phrase += ' ';
				phrase += Normalize(words[j]);
				const float score = Similarity(phrase, wake);
				if(score > best){
					best = score;
					end = j + 1;
				}
			}
		}
		if(best < options.wakeSimilarity) return false;
		text.clear();
		for(size_t i = end; i < words.size(); ++i){
			if(i > end) text += ' ';
			text += words[i];
		}
		return true;
	}
	bool HasTokenLoop(const std::vector<int32_t>& tokens){
		for(size_t period = 1; period * 3 <= tokens.size(); ++period){
			size_t matches = 0;
			for(size_t i = period; i < tokens.size(); ++i){
				matches = tokens[i] == tokens[i - period] ? matches + 1 : 0;
				if(matches >= 2 * period && matches + period >= 12) return true;
			}
		}
		return false;
	}
	bool DecodeParakeet(const std::vector<float>& audio, std::string& text){
		auto* ctx = parakeetContext.get();
		if(parakeet_full(ctx, parakeetParams, audio.data(), static_cast<int>(audio.size())) != 0 || !running) return false;
		std::vector<int32_t> tokens;
		const int count = parakeet_full_n_segments(ctx);
		for(int i = 0; i < count; ++i){
			const int n = parakeet_full_n_tokens(ctx, i);
			for(int j = 0; j < n; ++j) tokens.push_back(parakeet_full_get_token_id(ctx, i, j));
			const char* segment = parakeet_full_get_segment_text(ctx, i);
			if(segment) text += segment;
		}
		return !HasTokenLoop(tokens);
	}
	bool DecodeWhisper(const std::vector<float>& audio, bool final, const SpeechSettings& options, std::string& text){
		auto current = whisperParams;
		current.language = whisper_is_multilingual(whisperContext.get()) ? options.language : "en";
		current.temperature = options.temperature;
		if(current.temperature > 1.0f) current.temperature_inc = 0.0f;
		if(!final){
			const int positions = (static_cast<int>(audio.size()) + 4 * WHISPER_SAMPLE_RATE) / (2 * WHISPER_HOP_LENGTH);
			current.audio_ctx = std::min(whisper_n_audio_ctx(whisperContext.get()), std::max(512, (positions + 255) / 256 * 256));
			current.max_tokens = 8 + static_cast<int>(audio.size()) * 8 / WHISPER_SAMPLE_RATE;
			current.temperature_inc = 0.0f;
			current.greedy.best_of = 1;
		}
		if(whisper_full(whisperContext.get(), current, audio.data(), static_cast<int>(audio.size())) != 0 || !running) return false;
		std::vector<int32_t> tokens;
		const int count = whisper_full_n_segments(whisperContext.get());
		for(int i = 0; i < count; ++i){
			const int n = whisper_full_n_tokens(whisperContext.get(), i);
			if(!final && n >= current.max_tokens) return false;
			for(int j = 0; j < n; ++j) tokens.push_back(whisper_full_get_token_id(whisperContext.get(), i, j));
			const char* segment = whisper_full_get_segment_text(whisperContext.get(), i);
			if(segment) text += segment;
		}
		return !HasTokenLoop(tokens);
	}
	struct Transcript{
		bool awake = false;
		bool hasText = false;
		std::string lastOutput;
		void Update(const std::vector<float>& audio, const bool final, const SpeechSettings& options){
			std::string text;
			const bool valid = parakeetContext ? DecodeParakeet(audio, text) : DecodeWhisper(audio, final, options, text);
			if(!running || (!valid && !final)) return;
			const bool accepted = valid && (awake || options.wakeCommand.empty() || StripWakeCommand(text, options));
			if(!accepted) text.clear();
			text.erase(0, text.find_first_not_of(" \t\r\n"));
			if(final && accepted){
				awake = true;
				if(!text.empty()) hasText = true;
			}
			if(text.empty() && (!final || lastOutput.empty())) return;
			std::string combined;
			{
				std::lock_guard<std::mutex> lock(settingsMutex);
				combined = committed;
				if(!combined.empty() && !text.empty() && !std::isspace(static_cast<unsigned char>(combined.back()))) combined += ' ';
				combined += text;
				if(final) committed = combined;
			}
			if(combined != lastOutput){
				lastOutput = combined;
				if(const auto callback = whisperCallback.load()) callback(combined.c_str());
			}
		}
		void End(){
			awake = false;
			if(hasText){
				hasText = false;
				if(const auto callback = speechEndCallback.load()) callback();
			}
		}
	};
	void Transcribe(){
		std::vector<float> audio, step;
		audio.reserve(maxSamples);
		BasicVad basic;
		Transcript transcript;
		int voicedSteps = 0, silentSteps = 0;
		size_t lastPreview = 0;
		bool caughtUp = false;
		if(vad) whisper_vad_reset_state(vad.get());
		while(running && capture->read(stepSamples, step, caughtUp)){
			SpeechSettings options;
			{
				std::lock_guard<std::mutex> lock(settingsMutex);
				options = settings;
			}
			const bool speech = vad ? DetectSpeech(step, options.vadThreshold) : basic.Detect(step, options);
			audio.insert(audio.end(), step.begin(), step.end());
			if(speech){
				++voicedSteps;
				silentSteps = 0;
			} else if(voicedSteps || transcript.awake){
				++silentSteps;
			}
			const bool timeout = !speech && static_cast<int64_t>(silentSteps) * stepMs >= options.silenceTimeoutMs;
			if(!voicedSteps){
				if(audio.size() > paddingSteps * stepSamples) audio.erase(audio.begin(), audio.begin() + stepSamples);
			} else{
				const bool final = timeout || silentSteps >= phrasePauseSteps || audio.size() + stepSamples > maxSamples;
				const bool preview = speech && caughtUp && voicedSteps >= previewSteps && audio.size() - lastPreview >= previewSteps * stepSamples;
				if((final || preview) && (!vad || voicedSteps >= 2)){
					if(final && silentSteps > paddingSteps) audio.resize(audio.size() - (silentSteps - paddingSteps) * stepSamples);
					transcript.Update(audio, final, options);
					lastPreview = audio.size();
				}
				if(final){
					audio.clear();
					voicedSteps = 0;
					lastPreview = 0;
					transcript.lastOutput.clear();
					if(vad && !speech) whisper_vad_reset_state(vad.get());
				}
			}
			if(running && timeout && transcript.awake) transcript.End();
		}
	}
	void StopWorker(){
		running = false;
		if(worker.joinable()){
			capture->pause();
			worker.join();
		}
		std::lock_guard<std::mutex> lock(settingsMutex);
		committed.clear();
	}
	void ReleaseModel(){
		if(worker.joinable()) StopWorker();
		capture.reset();
		vad.reset();
		whisperContext.reset();
		parakeetContext.reset();
	}
}
SpeechModelKind GetSpeechModelKind(const char* path){
	if(!path || !*path) return SpeechModelKind::Unknown;
	try{
		std::ifstream file(std::filesystem::u8path(path).c_str(), std::ios::binary);
		uint32_t header[18]{};
		file.read(reinterpret_cast<char*>(header), sizeof(header));
		if(file.gcount() < 14 * sizeof(uint32_t) || header[0] != GGML_FILE_MAGIC) return SpeechModelKind::Unknown;
		if(header[1] == 10 && std::memcmp(header + 2, "silero-16k", 10) == 0) return SpeechModelKind::Silero;
		// Vocabulary, audio/text widths, mel bands and the following filter bank.
		if(header[1] >= 51864 && header[1] <= 51866 && header[2] && header[3] && header[3] == header[7]
			&& header[4] && header[5] && header[6] && header[8] && header[9]
			&& (header[10] == 80 || header[10] == 128) && header[12] == header[10] && header[13] == WHISPER_N_FFT / 2 + 1) return SpeechModelKind::Whisper;
		if(file.gcount() != sizeof(header)) return SpeechModelKind::Unknown;
		constexpr uint32_t limits[] = { 8192, 5000, 1024, 8, 24, 128, 0, 512, 8, 256, 9, 640, 2, 5, 10 };
		for(size_t i = 0; i < std::size(limits); ++i){
			if(limits[i] && (!header[i + 1] || header[i + 1] > limits[i])) return SpeechModelKind::Unknown;
		}
		if(header[3] % header[4] == 0 && header[16] == header[6] && header[17] == header[8] / 2 + 1) return SpeechModelKind::Parakeet;
	} catch(const std::exception&){}
	return SpeechModelKind::Unknown;
}
const char* GetWhisperLanguage(const int id, const char** name){
	if(id < 0 || id > whisper_lang_max_id()) return nullptr;
	if(name) *name = whisper_lang_str_full(id);
	return whisper_lang_str(id);
}
void SetWhisperLanguage(const char* language){
	const bool automatic = language && std::string_view(language) == "auto";
	const int id = !automatic && language && *language ? whisper_lang_id(language) : -1;
	std::lock_guard<std::mutex> lock(settingsMutex);
	settings.language = automatic ? "auto" : id >= 0 ? whisper_lang_str(id) : "en";
}
StudError LoadWhisperModel(const char* modelPath, const int nThreads, const bool useGPU, const bool useVAD, const char* vadModel){
	return LoadSpeechModel(modelPath, nThreads, useGPU ? 0 : -1, useVAD, vadModel);
}
StudError LoadSpeechModel(const char* modelPath, const int nThreads, const int gpuDevice, const bool useVAD, const char* vadModel){
	std::lock_guard<std::mutex> lock(modelMutex);
	const bool useGPU = gpuDevice >= 0;
	ReleaseModel();
	const auto kind = GetSpeechModelKind(modelPath);
	if(kind != SpeechModelKind::Whisper && kind != SpeechModelKind::Parakeet) return StudError::CantLoadWhisperModel;
	if(useVAD && GetSpeechModelKind(vadModel) != SpeechModelKind::Silero) return StudError::CantLoadVADModel;
	if(kind == SpeechModelKind::Parakeet && !LoadParakeetLibrary()) return StudError::ParakeetUnavailable;
	{
		SpeechLoadLog log(kind);
		if(kind == SpeechModelKind::Parakeet){
			auto config = parakeet_context_default_params();
			config.use_gpu = useGPU;
			if(useGPU) config.gpu_device = gpuDevice;
			parakeetContext.reset(parakeet_init_from_file_with_params(modelPath, config));
			if(!parakeetContext) return useGPU && gpuOom ? StudError::GpuOutOfMemory : StudError::CantLoadParakeetModel;
			parakeetParams = parakeet_full_default_params(PARAKEET_SAMPLING_GREEDY);
			if(nThreads > 0) parakeetParams.n_threads = nThreads;
			// Each preview replays the entire current utterance, including its previous prefix.
			parakeetParams.no_context = true;
			parakeetParams.abort_callback = AbortSpeech;
		} else{
			auto config = whisper_context_default_params();
			config.use_gpu = useGPU;
			if(useGPU) config.gpu_device = gpuDevice;
			whisperContext.reset(whisper_init_from_file_with_params(modelPath, config));
			if(!whisperContext) return useGPU && gpuOom ? StudError::GpuOutOfMemory : StudError::CantLoadWhisperModel;
			whisperParams = whisper_full_default_params(WHISPER_SAMPLING_GREEDY);
			if(nThreads > 0) whisperParams.n_threads = nThreads;
			whisperParams.print_progress = false;
			whisperParams.print_timestamps = false;
			whisperParams.no_timestamps = true;
			whisperParams.suppress_nst = true;
			whisperParams.single_segment = true;
			whisperParams.vad = false;
			whisperParams.abort_callback = AbortSpeech;
		}
		if(useVAD){
			auto vadConfig = whisper_vad_default_context_params();
			if(nThreads > 0) vadConfig.n_threads = std::min(nThreads, vadConfig.n_threads);
			vadConfig.use_gpu = false;
			vad.reset(whisper_vad_init_from_file_with_params(vadModel, vadConfig));
			if(!vad){
				ReleaseModel();
				return StudError::CantLoadVADModel;
			}
		}
	}
	capture = std::make_unique<audio_async>(WHISPER_CHUNK_SIZE * 1000);
	if(!capture->init(-1, WHISPER_SAMPLE_RATE)){
		ReleaseModel();
		return StudError::CantInitAudioCapture;
	}
	return StudError::Success;
}
void UnloadWhisperModel(){
	std::lock_guard<std::mutex> lock(modelMutex);
	ReleaseModel();
}
bool StartSpeechTranscription(){
	std::lock_guard<std::mutex> lock(modelMutex);
	if((!whisperContext && !parakeetContext) || !capture || worker.joinable() || !capture->resume()) return false;
	running = true;
	try{ worker = std::thread(Transcribe); }
	catch(const std::system_error&){
		running = false;
		capture->pause();
		return false;
	}
	return true;
}
void StopSpeechTranscription(){
	std::lock_guard<std::mutex> lock(modelMutex);
	StopWorker();
}
void SetWhisperCallback(const WhisperCallbackFn cb){ whisperCallback = cb; }
void SetSpeechEndCallback(const SpeechEndCallbackFn cb){ speechEndCallback = cb; }
void SetWakeCommand(const char* wakeCmd){
	std::lock_guard<std::mutex> lock(settingsMutex);
	settings.wakeCommand = wakeCmd ? wakeCmd : "";
}
void SetVADThresholds(const float threshold, const float freq){
	std::lock_guard<std::mutex> lock(settingsMutex);
	settings.vadThreshold = std::clamp(threshold, 0.0f, 1.0f);
	settings.freqThreshold = std::max(freq, 0.0f);
}
void SetWakeWordSimilarity(const float similarity){
	std::lock_guard<std::mutex> lock(settingsMutex);
	settings.wakeSimilarity = std::clamp(similarity, 0.0f, 1.0f);
}
void SetWhisperTemp(const float temp){
	std::lock_guard<std::mutex> lock(settingsMutex);
	settings.temperature = temp;
}
void SetSilenceTimeout(const int ms){
	std::lock_guard<std::mutex> lock(settingsMutex);
	settings.silenceTimeoutMs = std::max(ms, 0);
}
void SetCommittedText(const char* text){
	std::lock_guard<std::mutex> lock(settingsMutex);
	committed = text ? text : "";
}