#pragma once
#include "StudError.h"
#define EXPORT __declspec(dllexport)
using WhisperCallbackFn = void(*)(const char* transcription);
using SpeechEndCallbackFn = void(*)();
enum class SpeechModelKind{ Unknown, Whisper, Silero, Parakeet };
extern "C" {
	EXPORT SpeechModelKind GetSpeechModelKind(const char* path);
	EXPORT const char* GetWhisperLanguage(int id, const char** name);
	EXPORT void SetWhisperLanguage(const char* language);
	EXPORT StudError LoadSpeechModel(const char* modelPath, int nThreads, int gpuDevice, bool useVAD, const char* vadModel);
	EXPORT StudError LoadWhisperModel(const char* modelPath, int nThreads, bool useGPU, bool useVAD, const char* vadModel);
	EXPORT void UnloadWhisperModel();
	EXPORT bool StartSpeechTranscription();
	EXPORT void StopSpeechTranscription();
	EXPORT void SetWhisperCallback(WhisperCallbackFn cb);
	EXPORT void SetSpeechEndCallback(SpeechEndCallbackFn cb);
	EXPORT void SetWakeCommand(const char* wakeCmd);
	EXPORT void SetVADThresholds(float threshold, float freq);
	EXPORT void SetWakeWordSimilarity(float similarity);
	EXPORT void SetWhisperTemp(float temp);
	EXPORT void SetSilenceTimeout(int ms);
	EXPORT void SetCommittedText(const char* text);
}