#pragma once
#define EXPORT __declspec(dllexport)
#include <curl\system.h>
#pragma comment(lib, "Ws2_32.lib")
#pragma comment(lib, "Crypt32.lib")
#pragma comment(lib, "libcrypto.lib")
#pragma comment(lib, "libssl.lib")
#ifdef NDEBUG
#pragma comment(lib, "zlib.lib")
#pragma comment(lib, "libcurl.lib")
#else
#pragma comment(lib, "zlibd.lib")
#pragma comment(lib, "libcurl-d.lib")
#endif
using NativeProgressCallback = int(*)(curl_off_t /*dltotal*/, curl_off_t /*dlnow*/);
using HugDownloadProgress = int(*)(double fraction);
enum class HugDownloadResult{Success, Cancelled, InvalidPath, InvalidGguf, TransferFailed, InstallFailed};
extern "C" {
	EXPORT char* PerformHttpGet(const char* url);
	EXPORT int DownloadFile(const char* url, const char* targetPath);
	EXPORT void FreeMemory(char* ptr);
	EXPORT void CurlGlobalInit();
	EXPORT void CurlGlobalCleanup();
	EXPORT int DownloadFileWithProgress(const char* url, const char* targetPath, NativeProgressCallback progressCallback);
	EXPORT char* BuildHuggingFaceDownloadUrl(const char* baseUrl, const char* repo, const char* revision, const char* file);
	EXPORT HugDownloadResult DownloadHuggingFaceModel(const char* modelsDirectory, const char* baseUrl, const char* repo, const char* revision,
		const char* file, HugDownloadProgress progress, char** detail, int* transferError);
}
