#define CURL_STATICLIB
#include "hug.h"
#include "speech.h"
#include "StudGguf.h"
#include <curl\curl.h>
#include <openssl\evp.h>
#include <algorithm>
#include <climits>
#include <filesystem>
#include <functional>
#include <iterator>
#include <memory>
#include <stdexcept>
#include <string>
#include <vector>
#include <Windows.h>
#include <objbase.h>
#include <winhttp.h>
#pragma comment(lib, "Ole32.lib")
#pragma comment(lib, "winhttp.lib")
static std::wstring Utf8ToWide(const std::string& utf8Str){
	if(utf8Str.empty()){ return std::wstring(); }
	const int size_needed = MultiByteToWideChar(CP_UTF8, 0, &utf8Str[0], static_cast<int>(utf8Str.size()), nullptr, 0);
	std::wstring wstrTo(size_needed, 0);
	MultiByteToWideChar(CP_UTF8, 0, &utf8Str[0], static_cast<int>(utf8Str.size()), &wstrTo[0], size_needed);
	return wstrTo;
}
static bool ResolveSystemProxyForUrl(const char* url, std::string& outProxy){
	WINHTTP_CURRENT_USER_IE_PROXY_CONFIG ie = {0};
	if(!WinHttpGetIEProxyConfigForCurrentUser(&ie)){ return false; }
	BOOL ok = FALSE;
	WINHTTP_PROXY_INFO pi = {0};
	const bool has_auto_proxy = ie.fAutoDetect || ie.lpszAutoConfigUrl;
	if(has_auto_proxy){
		const HINTERNET hSession = WinHttpOpen(L"LMStud/1.0", WINHTTP_ACCESS_TYPE_NO_PROXY, nullptr, nullptr, 0);
		if(hSession){
			WINHTTP_AUTOPROXY_OPTIONS ao = {0};
			ao.dwFlags = (ie.fAutoDetect ? WINHTTP_AUTOPROXY_AUTO_DETECT : 0) | (ie.lpszAutoConfigUrl ? WINHTTP_AUTOPROXY_CONFIG_URL : 0);
			ao.dwAutoDetectFlags = WINHTTP_AUTO_DETECT_TYPE_DHCP | WINHTTP_AUTO_DETECT_TYPE_DNS_A;
			ao.lpszAutoConfigUrl = ie.lpszAutoConfigUrl;
			const std::wstring w_url = Utf8ToWide(url);
			ok = WinHttpGetProxyForUrl(hSession, w_url.c_str(), &ao, &pi);
			WinHttpCloseHandle(hSession);
			if(ok && (!pi.lpszProxy || !pi.lpszProxy[0])){
				if(pi.lpszProxy){
					GlobalFree(pi.lpszProxy);
					pi.lpszProxy = nullptr;
				}
				if(pi.lpszProxyBypass){
					GlobalFree(pi.lpszProxyBypass);
					pi.lpszProxyBypass = nullptr;
				}
				ok = FALSE;
			}
		}
	}
	if(!ok && ie.lpszProxy){
		if(pi.lpszProxy){
			GlobalFree(pi.lpszProxy);
			pi.lpszProxy = nullptr;
		}
		if(pi.lpszProxyBypass){
			GlobalFree(pi.lpszProxyBypass);
			pi.lpszProxyBypass = nullptr;
		}
		pi.dwAccessType = WINHTTP_ACCESS_TYPE_NAMED_PROXY;
		pi.lpszProxy = ie.lpszProxy;
		ie.lpszProxy = nullptr;
		ok = TRUE;
	}
	if(ie.lpszAutoConfigUrl) GlobalFree(ie.lpszAutoConfigUrl);
	if(ie.lpszProxy) GlobalFree(ie.lpszProxy);
	if(ie.lpszProxyBypass) GlobalFree(ie.lpszProxyBypass);
	if(pi.lpszProxy) GlobalFree(pi.lpszProxy);
	if(pi.lpszProxyBypass) GlobalFree(pi.lpszProxyBypass);
	return ok && !outProxy.empty();
}
static size_t WriteCallback(void* ptr, const size_t size, const size_t nmemb, void* userdata){
	const auto response = static_cast<std::string*>(userdata);
	response->append(static_cast<char*>(ptr), size * nmemb);
	return size * nmemb;
}
void FreeMemory(char* ptr){ if(ptr) std::free(ptr); }
static CURLcode PerformWithRetry(CURL* curl, const char* url){
	std::string proxy;
	bool proxy_was_set = false;
	if(ResolveSystemProxyForUrl(url, proxy)){
		curl_easy_setopt(curl, CURLOPT_PROXY, proxy.c_str());
		curl_easy_setopt(curl, CURLOPT_PROXYAUTH, CURLAUTH_NEGOTIATE | CURLAUTH_NTLM | CURLAUTH_BASIC);
		curl_easy_setopt(curl, CURLOPT_PROXYUSERPWD, ":");
		proxy_was_set = true;
	}
	CURLcode res = curl_easy_perform(curl);
	if(proxy_was_set && (res == CURLE_COULDNT_RESOLVE_PROXY || res == CURLE_COULDNT_CONNECT)){
		const CURLcode original_proxy_error = res;
		curl_easy_setopt(curl, CURLOPT_PROXY, NULL);
		curl_easy_setopt(curl, CURLOPT_PROXYUSERPWD, NULL);
		res = curl_easy_perform(curl);
		if(res != CURLE_OK){ return original_proxy_error; }
	}
	return res;
}
char* PerformHttpGet(const char* url){
	if(!url) return nullptr;
	try{
		CURL* curl = curl_easy_init();
		if(!curl) throw std::runtime_error("Failed to initialize libcurl.");
		std::string response;
		curl_easy_setopt(curl, CURLOPT_URL, url);
		curl_easy_setopt(curl, CURLOPT_SSL_OPTIONS, CURLSSLOPT_NATIVE_CA);
		curl_easy_setopt(curl, CURLOPT_WRITEFUNCTION, WriteCallback);
		curl_easy_setopt(curl, CURLOPT_WRITEDATA, &response);
		curl_easy_setopt(curl, CURLOPT_FOLLOWLOCATION, 1L);
		curl_easy_setopt(curl, CURLOPT_USERAGENT, "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36 (LM Stud; +https://github.com/CommanderLake/LMStud)");
		const CURLcode res = PerformWithRetry(curl, url);
		if(res != CURLE_OK){
			std::string err = "HTTP GET failed: ";
			err += curl_easy_strerror(res);
			curl_easy_cleanup(curl);
			throw std::runtime_error(err);
		}
		curl_easy_cleanup(curl);
		const auto out = static_cast<char*>(std::malloc(response.size() + 1));
		if(out){ std::memcpy(out, response.c_str(), response.size() + 1); }
		return out;
	} catch(const std::exception& ex){
		std::string err = "Error: ";
		err += ex.what();
		const auto out = static_cast<char*>(std::malloc(err.size() + 1));
		if(out){ std::memcpy(out, err.c_str(), err.size() + 1); }
		return out;
	}
}
using TransferProgress = std::function<int(curl_off_t, curl_off_t)>;
static int InternalProgressCallback(void* clientp, const curl_off_t dltotal, const curl_off_t dlnow, curl_off_t, curl_off_t){ return (*static_cast<TransferProgress*>(clientp))(dltotal, dlnow); }
struct DownloadWriter{
	FILE* file;
	EVP_MD_CTX* digest;
	int64_t remaining;
	bool oversized = false;
};
static size_t WriteDownload(const char* data, const size_t size, const size_t count, void* userdata){
	auto& writer = *static_cast<DownloadWriter*>(userdata);
	const auto bytes = size * count;
	if(writer.remaining >= 0){
		if(bytes > static_cast<uint64_t>(writer.remaining)){
			writer.oversized = true;
			return 0;
		}
		writer.remaining -= static_cast<int64_t>(bytes);
	}
	if(writer.digest && EVP_DigestUpdate(writer.digest, data, bytes) != 1) return 0;
	return std::fwrite(data, 1, bytes, writer.file);
}
static HugDownloadResult TransferFile(const char* url, const wchar_t* path, const HugFileMetadata& expected, TransferProgress progress, int* transferError){
	const auto failed = [transferError](int code){
		if(transferError) *transferError = code;
		return HugDownloadResult::TransferFailed;
	};
	std::unique_ptr<FILE, decltype(&std::fclose)> fp(_wfopen(path, L"wb"), std::fclose);
	if(!fp) return failed(-2);
	std::unique_ptr<CURL, decltype(&curl_easy_cleanup)> request(curl_easy_init(), curl_easy_cleanup);
	if(!request) return failed(-3);
	std::unique_ptr<EVP_MD_CTX, decltype(&EVP_MD_CTX_free)> digest(nullptr, EVP_MD_CTX_free);
	if(expected.sha256 && *expected.sha256){
		digest.reset(EVP_MD_CTX_new());
		if(!digest || EVP_DigestInit_ex(digest.get(), EVP_sha256(), nullptr) != 1) return failed(CURLE_FAILED_INIT);
	}
	DownloadWriter writer{fp.get(), digest.get(), expected.size};
	CURL* curl = request.get();
	curl_easy_setopt(curl, CURLOPT_URL, url);
	curl_easy_setopt(curl, CURLOPT_SSL_OPTIONS, CURLSSLOPT_NATIVE_CA);
	curl_easy_setopt(curl, CURLOPT_WRITEFUNCTION, WriteDownload);
	curl_easy_setopt(curl, CURLOPT_WRITEDATA, &writer);
	curl_easy_setopt(curl, CURLOPT_FOLLOWLOCATION, 1L);
	curl_easy_setopt(curl, CURLOPT_FAILONERROR, 1L);
	curl_easy_setopt(curl, CURLOPT_BUFFERSIZE, 1048576);
	if(progress){
		curl_easy_setopt(curl, CURLOPT_XFERINFOFUNCTION, InternalProgressCallback);
		curl_easy_setopt(curl, CURLOPT_XFERINFODATA, &progress);
		curl_easy_setopt(curl, CURLOPT_NOPROGRESS, 0L);
	}
	CURLcode result = PerformWithRetry(curl, url);
	curl_off_t total = 0;
	curl_off_t received = 0;
	if(result == CURLE_OK && progress){
		curl_easy_getinfo(curl, CURLINFO_CONTENT_LENGTH_DOWNLOAD_T, &total);
		curl_easy_getinfo(curl, CURLINFO_SIZE_DOWNLOAD_T, &received);
	}
	request.reset();
	if(std::fclose(fp.release()) != 0 && result == CURLE_OK) result = CURLE_WRITE_ERROR;
	if(result == CURLE_ABORTED_BY_CALLBACK) return HugDownloadResult::Cancelled;
	if(writer.oversized) return HugDownloadResult::SizeMismatch;
	if(result != CURLE_OK) return failed(result);
	if(progress && progress(total > 0 ? total : 0, received)) return HugDownloadResult::Cancelled;
	if(writer.remaining > 0) return HugDownloadResult::SizeMismatch;
	if(digest){
		unsigned char hash[EVP_MAX_MD_SIZE];
		unsigned int length = 0;
		char hex[2 * EVP_MAX_MD_SIZE + 1];
		if(EVP_DigestFinal_ex(digest.get(), hash, &length) != 1 || !OPENSSL_buf2hexstr_ex(hex, sizeof(hex), nullptr, hash, length, '\0')) return failed(CURLE_WRITE_ERROR);
		if(_stricmp(hex, expected.sha256) != 0) return HugDownloadResult::ChecksumMismatch;
	}
	return HugDownloadResult::Success;
}
void CurlGlobalInit(){ curl_global_init(CURL_GLOBAL_ALL); }
void CurlGlobalCleanup(){ curl_global_cleanup(); }
namespace{
	namespace fs = std::filesystem;
	std::string EscapeHugUrl(std::string_view value, bool preserveSlashes = false){
		constexpr char hex[] = "0123456789ABCDEF";
		std::string encoded;
		for(const unsigned char c : value){
			if((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || c == '.' || c == '~') encoded += static_cast<char>(c);
			else if(preserveSlashes && (c == '/' || c == '\\')) encoded += '/';
			else{
				encoded += '%';
				encoded += hex[c >> 4];
				encoded += hex[c & 15];
			}
		}
		return encoded;
	}
	std::string HugUrl(const char* baseUrl, std::string_view repo, const char* revision, std::string_view file){ return std::string(baseUrl) + '/' + EscapeHugUrl(repo, true) + "/resolve/" + EscapeHugUrl(revision && *revision ? revision : "main") + '/' + EscapeHugUrl(file, true); }
	bool ValidRelativePath(std::string_view path){
		while(true){
			const auto separator = path.find('/');
			const auto component = path.substr(0, separator);
			if(component.empty() || component.back() == '.' || component.back() == ' ' || component.find_first_of("\\:<>\"|?*") != std::string_view::npos || std::any_of(component.begin(), component.end(), [](unsigned char c){ return c < 32; })) return false;
			if(separator == std::string_view::npos) return true;
			path.remove_prefix(separator + 1);
		}
	}
	bool WithinDirectory(const fs::path& root, const fs::path& directory){
		auto part = directory.begin();
		for(const auto& component : root){
			if(part == directory.end() || CompareStringOrdinal(component.c_str(), -1, part->c_str(), -1, TRUE) != CSTR_EQUAL) return false;
			++part;
		}
		return true;
	}
	struct DownloadPart{
		fs::path destination;
		fs::path staged;
		fs::path backup;
		bool backedUp = false;
		bool installed = false;
	};
	struct StagedDownload{
		fs::path directory;
		std::vector<DownloadPart> parts;
		bool committed = false;
		~StagedDownload(){
			for(const auto& part : parts){
				DeleteFileW(part.staged.c_str());
				if(committed && part.backedUp) DeleteFileW(part.backup.c_str());
			}
			if(!directory.empty()) RemoveDirectoryW(directory.c_str());
		}
	};
	fs::path CreateStagingDirectory(const fs::path& parent){
		GUID id;
		wchar_t name[39];
		if(FAILED(CoCreateGuid(&id)) || StringFromGUID2(id, name, static_cast<int>(std::size(name))) == 0) throw std::runtime_error("Could not name a download staging directory.");
		auto staging = parent / (std::wstring(L".lmstud-download-") + name);
		if(!create_directory(staging)) throw std::runtime_error("Could not create the download staging directory.");
		return staging;
	}
	void MoveDownloadFile(const fs::path& from, const fs::path& to){
		if(MoveFileExW(from.c_str(), to.c_str(), MOVEFILE_WRITE_THROUGH)) return;
		const auto error = GetLastError();
		throw std::runtime_error("Could not move " + from.u8string() + " to " + to.u8string() + " (Windows error " + std::to_string(error) + ").");
	}
	bool RestoreDownload(StagedDownload& download){
		bool restored = true;
		for(auto& part : download.parts){ if(part.installed && !MoveFileExW(part.destination.c_str(), part.staged.c_str(), MOVEFILE_WRITE_THROUGH)) restored = false; }
		for(auto part = download.parts.rbegin(); part != download.parts.rend(); ++part){ if(part->backedUp && !MoveFileExW(part->backup.c_str(), part->destination.c_str(), MOVEFILE_WRITE_THROUGH)) restored = false; }
		return restored;
	}
	bool InstallDownload(StagedDownload& download, HugDownloadProgress progress){
		std::unique_ptr<void, decltype(&CloseHandle)> mutex(CreateMutexW(nullptr, FALSE, L"Local\\LMStud.HuggingFaceInstall"), CloseHandle);
		if(!mutex) throw std::runtime_error("Could not open the model install lock.");
		while(true){
			if(progress && progress(1.0)) return false;
			const auto result = WaitForSingleObject(mutex.get(), 100);
			if(result == WAIT_OBJECT_0 || result == WAIT_ABANDONED) break;
			if(result != WAIT_TIMEOUT) throw std::runtime_error("Could not acquire the model install lock.");
		}
		struct MutexLease{
			HANDLE handle;
			~MutexLease(){ ReleaseMutex(handle); }
		} lease{mutex.get()};
		try{
			for(auto& part : download.parts){
				const auto attributes = GetFileAttributesW(part.destination.c_str());
				if(attributes == INVALID_FILE_ATTRIBUTES && GetLastError() == ERROR_FILE_NOT_FOUND) continue;
				if(attributes != INVALID_FILE_ATTRIBUTES && (attributes & (FILE_ATTRIBUTE_DIRECTORY | FILE_ATTRIBUTE_REPARSE_POINT))) throw std::runtime_error("Model destination is not a regular file: " + part.destination.u8string());
				MoveDownloadFile(part.destination, part.backup);
				part.backedUp = true;
			}
			for(auto part = download.parts.rbegin(); part != download.parts.rend(); ++part){
				MoveDownloadFile(part->staged, part->destination);
				part->installed = true;
			}
			download.committed = true;
			return true;
		} catch(const std::exception& error){
			if(!RestoreDownload(download)) throw std::runtime_error(std::string(error.what()) + "\r\nRollback failed. Recoverable files are in " + download.directory.u8string());
			throw;
		}
	}
}
char* BuildHuggingFaceDownloadUrl(const char* baseUrl, const char* repo, const char* revision, const char* file){ try{ return baseUrl && repo && file ? _strdup(HugUrl(baseUrl, repo, revision, file).c_str()) : nullptr; } catch(...){ return nullptr; } }
HugDownloadResult DownloadHuggingFaceModel(const char* modelsDirectory, const char* baseUrl, const char* repo, const char* revision, const char* file, const HugDownloadProgress progress, char** detail, int* transferError){
	return DownloadHuggingFaceModelWithMetadata(modelsDirectory, baseUrl, repo, revision, file, nullptr, 0, progress, detail, transferError);
}
HugDownloadResult DownloadHuggingFaceModelWithMetadata(const char* modelsDirectory, const char* baseUrl, const char* repo, const char* revision, const char* file, const HugFileMetadata* parts, int metadataCount, HugDownloadProgress progress, char** detail, int* transferError){
	if(detail) *detail = nullptr;
	if(transferError) *transferError = 0;
	const auto report = [detail](const HugDownloadResult result, const char* text){
		if(detail) *detail = _strdup(text);
		return result;
	};
	try{
		const std::string_view repository(repo ? repo : "");
		if(!ValidRelativePath(repository) || std::count(repository.begin(), repository.end(), '/') != 1) return report(HugDownloadResult::InvalidPath, repo ? repo : "");
		std::string modelFile(file ? file : "");
		std::replace(modelFile.begin(), modelFile.end(), '\\', '/');
		if(!ValidRelativePath(modelFile)) return report(HugDownloadResult::InvalidPath, modelFile.c_str());
		const auto files = Stud::GgufShardPaths(modelFile, parts ? metadataCount : INT_MAX);
		if(files.empty() || metadataCount != (parts ? static_cast<int>(files.size()) : 0)) return report(HugDownloadResult::InvalidPath, modelFile.c_str());
		if(!modelsDirectory || !modelsDirectory[0] || !baseUrl || !baseUrl[0]) throw std::runtime_error("The model folder or Hugging Face URL is missing.");
		const auto root = weakly_canonical(absolute(fs::u8path(modelsDirectory)));
		const auto directory = weakly_canonical(root / fs::u8path(repository) / fs::u8path(modelFile).parent_path());
		if(!WithinDirectory(root, directory)) return report(HugDownloadResult::InvalidPath, modelFile.c_str());
		if(progress && progress(0.0)) return HugDownloadResult::Cancelled;
		create_directories(directory);
		StagedDownload download;
		download.directory = CreateStagingDirectory(directory);
		const auto partCount = files.size();
		download.parts.reserve(partCount);
		for(size_t i = 0; i < partCount; ++i){
			const auto fileName = fs::u8path(files[i]).filename();
			const auto stem = std::to_wstring(i + 1);
			download.parts.push_back({directory / fileName, download.directory / (stem + L".part"), download.directory / (stem + L".previous")});
			const auto& part = download.parts.back();
			TransferProgress onTransfer;
			if(progress){
				if(progress(static_cast<double>(i) / partCount)) return HugDownloadResult::Cancelled;
				onTransfer = [progress, i, partCount](curl_off_t total, curl_off_t received){
					const auto fraction = total > 0 ? std::min(1.0, static_cast<double>(received) / total) : 0.0;
					return progress((i + fraction) / partCount);
				};
			}
			const auto expected = parts ? parts[i] : HugFileMetadata{};
			const auto result = TransferFile(HugUrl(baseUrl, repository, revision, files[i]).c_str(), part.staged.c_str(), expected, onTransfer, transferError);
			if(result == HugDownloadResult::Cancelled) return result;
			if(result != HugDownloadResult::Success) return report(result, files[i].c_str());
			if(CompareStringOrdinal(fileName.extension().c_str(), -1, L".bin", -1, TRUE) == CSTR_EQUAL && GetSpeechModelKind(part.staged.u8string().c_str()) == SpeechModelKind::Unknown) return report(HugDownloadResult::InvalidSpeechModel, files[i].c_str());
			if(CompareStringOrdinal(fileName.extension().c_str(), -1, L".gguf", -1, TRUE) == CSTR_EQUAL && !Stud::HasGgufHeader(part.staged.u8string())) return report(HugDownloadResult::InvalidGguf, files[i].c_str());
		}
		std::unique_ptr<char, decltype(&std::free)> installedPath(_strdup(download.parts.front().destination.u8string().c_str()), std::free);
		if(!installedPath) throw std::bad_alloc();
		if(!InstallDownload(download, progress)) return HugDownloadResult::Cancelled;
		if(detail) *detail = installedPath.release();
		return HugDownloadResult::Success;
	} catch(const std::exception& error){ return report(HugDownloadResult::InstallFailed, error.what()); }
}