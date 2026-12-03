#include "StudGguf.h"
#include "JSONCommon.h"
#include "stud.h"
#include <gguf.h>
#include <algorithm>
#include <array>
#include <charconv>
#include <climits>
#include <cstdio>
#include <cstring>
#include <filesystem>
#include <iomanip>
#include <iterator>
#include <limits>
#include <locale>
#include <memory>
#include <sstream>
#include <stdexcept>
#include <utility>

namespace{
	constexpr size_t ArrayPreviewLimit = 32;
	constexpr uint64_t GgufHeaderSize = 24;
	constexpr size_t ShardSuffixSize = 20; // -00001-of-00002.gguf
	using Stud::GgufKind;

	bool EndsWith(std::string_view text, std::string_view suffix){
		return text.size() >= suffix.size() && text.substr(text.size() - suffix.size()) == suffix;
	}
	std::string LowerAscii(std::string value){
		for(auto& c : value) if(c >= 'A' && c <= 'Z') c += 'a' - 'A';
		return value;
	}
	struct GgufShard{
		int number = 1;
		int count = 1;
	};
	GgufShard ParseShard(std::string_view path){
		if(path.size() <= ShardSuffixSize) return {};
		const auto suffix = path.substr(path.size() - ShardSuffixSize);
		if(suffix[0] != '-' || LowerAscii(std::string(suffix.substr(6, 4))) != "-of-" || LowerAscii(std::string(suffix.substr(15))) != ".gguf") return {};
		int number, count;
		const auto* partEnd = suffix.data() + 6;
		const auto* countEnd = suffix.data() + 15;
		if(suffix[1] < '0' || suffix[1] > '9' || suffix[10] < '0' || suffix[10] > '9') return {};
		if(std::from_chars(suffix.data() + 1, partEnd, number).ptr != partEnd || std::from_chars(suffix.data() + 10, countEnd, count).ptr != countEnd) return {};
		return count > 1 && number > 0 && number <= count ? GgufShard{number, count} : GgufShard{};
	}
	std::string ShardPath(std::string_view path, int number){
		char digits[6];
		std::snprintf(digits, sizeof(digits), "%05d", number);
		std::string result(path);
		result.replace(result.size() - ShardSuffixSize + 1, 5, digits);
		return result;
	}
	bool IsFile(std::string_view path){
		std::error_code error;
		return std::filesystem::is_regular_file(std::filesystem::u8path(path), error);
	}
	bool IsVisionProjector(const std::filesystem::path& path){
		return LowerAscii(path.stem().u8string()).find("mmproj") != std::string::npos;
	}

	class GgufReader{
		std::unique_ptr<FILE, decltype(&std::fclose)> file;
		std::array<char, 64 * 1024> buffer;
		size_t offset = 0;
		size_t buffered = 0;
		uint64_t remaining = 0;
		void Refill(){
			buffered = std::fread(buffer.data(), 1, buffer.size(), file.get());
			offset = 0;
			if(buffered == 0) throw std::runtime_error("Truncated GGUF file");
		}
	public:
		explicit GgufReader(std::string_view path) : file(_wfopen(std::filesystem::u8path(path).c_str(), L"rb"), std::fclose){
			if(!file || _fseeki64(file.get(), 0, SEEK_END) != 0) throw std::runtime_error("Cannot open GGUF file");
			const auto size = _ftelli64(file.get());
			if(size < 0 || _fseeki64(file.get(), 0, SEEK_SET) != 0) throw std::runtime_error("Cannot read GGUF file size");
			remaining = size;
		}
		void Read(void* data, size_t size){
			if(size > remaining) throw std::runtime_error("Truncated GGUF file");
			remaining -= size;
			auto* dest = static_cast<char*>(data);
			while(size != 0){
				if(offset == buffered) Refill();
				const auto chunk = std::min(size, buffered - offset);
				std::memcpy(dest, buffer.data() + offset, chunk);
				offset += chunk;
				dest += chunk;
				size -= chunk;
			}
		}
		template<class T> T Read(){
			T value;
			Read(&value, sizeof(value));
			return value;
		}
		void Skip(uint64_t size){
			if(size > remaining) throw std::runtime_error("Truncated GGUF file");
			remaining -= size;
			const auto cached = std::min<uint64_t>(size, buffered - offset);
			offset += static_cast<size_t>(cached);
			size -= cached;
			if(size >= buffer.size()){
				if(_fseeki64(file.get(), static_cast<int64_t>(size), SEEK_CUR) != 0) throw std::runtime_error("Truncated GGUF file");
				offset = buffered = 0;
			} else if(size != 0){
				Refill();
				if(size > buffered) throw std::runtime_error("Truncated GGUF file");
				offset = static_cast<size_t>(size);
			}
		}
		std::string ReadString(){
			const auto size = Read<uint64_t>();
			if(size > remaining || size > std::string().max_size()) throw std::runtime_error("Invalid GGUF string size");
			std::string value(static_cast<size_t>(size), '\0');
			Read(value.data(), value.size());
			return value;
		}
		bool ReadMagic(){
			if(remaining < GgufHeaderSize) return false;
			char magic[4];
			Read(magic, sizeof(magic));
			return std::memcmp(magic, GGUF_MAGIC, sizeof(magic)) == 0;
		}
	};

	template<class Float> std::string FormatFloat(Float value, int precision){
		std::ostringstream text;
		text.imbue(std::locale::classic());
		text << std::setprecision(precision) << value;
		return text.str();
	}
	std::string ReadScalar(GgufReader& reader, gguf_type type){
		switch(type){
			case GGUF_TYPE_UINT8: return std::to_string(reader.Read<uint8_t>());
			case GGUF_TYPE_INT8: return std::to_string(reader.Read<int8_t>());
			case GGUF_TYPE_UINT16: return std::to_string(reader.Read<uint16_t>());
			case GGUF_TYPE_INT16: return std::to_string(reader.Read<int16_t>());
			case GGUF_TYPE_UINT32: return std::to_string(reader.Read<uint32_t>());
			case GGUF_TYPE_INT32: return std::to_string(reader.Read<int32_t>());
			case GGUF_TYPE_UINT64: return std::to_string(reader.Read<uint64_t>());
			case GGUF_TYPE_INT64: return std::to_string(reader.Read<int64_t>());
			case GGUF_TYPE_FLOAT32: return FormatFloat(reader.Read<float>(), 7);
			case GGUF_TYPE_FLOAT64: return FormatFloat(reader.Read<double>(), 15);
			case GGUF_TYPE_BOOL: return reader.Read<uint8_t>() ? "True" : "False";
			case GGUF_TYPE_STRING: return reader.ReadString();
			default: throw std::runtime_error("Invalid GGUF value type");
		}
	}
	std::string ReadArray(GgufReader& reader, bool preview){
		constexpr uint64_t sizes[]{1, 1, 2, 2, 4, 4, 4, 1, 0, 0, 8, 8, 8};
		static_assert(std::size(sizes) == GGUF_TYPE_COUNT, "Update sizes for new GGUF types");
		const auto type = reader.Read<uint32_t>();
		const auto count = reader.Read<uint64_t>();
		if(type >= GGUF_TYPE_COUNT || type == GGUF_TYPE_ARRAY) throw std::runtime_error("Invalid GGUF array type");
		const auto retained = preview ? std::min<uint64_t>(count, ArrayPreviewLimit) : 0;
		std::string text = "[ ";
		for(uint64_t i = 0; i < retained; ++i){
			if(i > 0) text += ", ";
			text += ReadScalar(reader, static_cast<gguf_type>(type));
		}
		const auto unread = count - retained;
		if(type == GGUF_TYPE_STRING){
			for(uint64_t i = 0; i < unread; ++i) reader.Skip(reader.Read<uint64_t>());
		} else{
			if(unread > std::numeric_limits<uint64_t>::max() / sizes[type]) throw std::runtime_error("Invalid GGUF array size");
			reader.Skip(unread * sizes[type]);
		}
		if(preview && unread > 0) text += ", ... (total " + std::to_string(count) + " items)";
		return text + " ]";
	}
	struct GgufEntry{
		std::string key;
		std::string value;
		gguf_type type;
		int Integer() const{
			int number = 0;
			return std::from_chars(value.data(), value.data() + value.size(), number).ec == std::errc{} ? number : 0;
		}
	};
	struct GgufMetadata{
		uint64_t tensors = 0;
		std::vector<GgufEntry> entries;
		const GgufEntry* Find(std::string_view key) const{
			for(const auto& entry : entries) if(entry.key == key) return &entry;
			return nullptr;
		}
		int Count(std::string_view key, bool mtp = false) const{
			const auto entry = Find(key);
			if(!entry) return 0;
			if(mtp ? entry->type != GGUF_TYPE_UINT16 && entry->type != GGUF_TYPE_UINT32
				   : entry->type != GGUF_TYPE_UINT32 && entry->type != GGUF_TYPE_INT32 && entry->type != GGUF_TYPE_UINT64 && entry->type != GGUF_TYPE_INT64) return 0;
			const auto count = entry->Integer();
			return count > 0 && count < INT_MAX ? count : 0;
		}
		std::string Architecture() const{
			const auto entry = Find("general.architecture");
			return entry && entry->type == GGUF_TYPE_STRING ? entry->value : std::string();
		}
		int ContextLength() const{
			for(const auto& entry : entries){
				if(EndsWith(entry.key, ".context_length")) return entry.type == GGUF_TYPE_UINT32 || entry.type == GGUF_TYPE_INT32 ? entry.Integer() : -1;
			}
			return -1;
		}
		int OffloadLayers(const std::string& architecture) const{
			const auto blocks = Count(architecture + ".block_count");
			if(!blocks) return 0;
			if(architecture != "inkling2_loop") return blocks + 1;
			const auto start = Count(architecture + ".loop.start");
			const auto end = Count(architecture + ".loop.end");
			const auto passes = Count(architecture + ".loop.count");
			if(start == 0 || end <= start || end > blocks || passes == 0) return 0;
			const auto slots = blocks + int64_t(passes - 1) * (end - start);
			return slots < INT_MAX ? static_cast<int>(slots) + 1 : 0;
		}
		std::string_view ChatTemplate() const{
			const auto entry = Find("tokenizer.chat_template");
			if(entry && entry->type == GGUF_TYPE_STRING && entry->value.find_first_not_of(" \t\r\n") != std::string::npos) return entry->value;
			for(const auto& candidate : entries){
				if(candidate.type == GGUF_TYPE_STRING && EndsWith(candidate.key, ".chat_template") && candidate.value.find_first_not_of(" \t\r\n") != std::string::npos) return candidate.value;
			}
			return {};
		}
	};
	GgufMetadata ReadMetadata(GgufReader& reader, bool preview){
		if(!reader.ReadMagic()) throw std::runtime_error("Invalid GGUF header");
		const auto version = reader.Read<uint32_t>();
		if(version < 2 || version > GGUF_VERSION) throw std::runtime_error("Unsupported GGUF version");
		GgufMetadata metadata;
		metadata.tensors = reader.Read<uint64_t>();
		const auto count = reader.Read<uint64_t>();
		for(uint64_t i = 0; i < count; ++i){
			auto key = reader.ReadString();
			const auto typeCode = reader.Read<uint32_t>();
			if(typeCode >= GGUF_TYPE_COUNT) throw std::runtime_error("Invalid GGUF value type");
			const auto type = static_cast<gguf_type>(typeCode);
			if(!preview && type == GGUF_TYPE_STRING && key != "general.architecture"){
				reader.Skip(reader.Read<uint64_t>());
				continue;
			}
			auto value = type == GGUF_TYPE_ARRAY ? ReadArray(reader, preview) : ReadScalar(reader, type);
			if(preview || type != GGUF_TYPE_ARRAY) metadata.entries.push_back({std::move(key), std::move(value), type});
		}
		return metadata;
	}
	bool HasTrunkBlocks(GgufReader& reader, uint64_t tensors, int firstHeadBlock, int blocks, bool& hasHead){
		for(uint64_t i = 0; i < tensors; ++i){
			const auto name = reader.ReadString();
			const auto dimensions = reader.Read<uint32_t>();
			reader.Skip(uint64_t(dimensions) * 8 + 12);
			if(name.compare(0, 4, "blk.") != 0) continue;
			const auto end = name.find('.', 4);
			if(end == std::string::npos) continue;
			unsigned block;
			const auto parsed = std::from_chars(name.data() + 4, name.data() + end, block);
			if(parsed.ec != std::errc{} || parsed.ptr != name.data() + end) continue;
			if(block < static_cast<unsigned>(firstHeadBlock)) return true;
			if(block < static_cast<unsigned>(blocks) && name.compare(end, 7, ".nextn.") == 0) hasHead = true;
		}
		return false;
	}
	GgufKind ClassifyModel(std::string_view path, GgufReader& reader, const GgufMetadata& metadata, const std::string& architecture){
		if(architecture == "dflash") return GgufKind::ExternalDraft;
		const auto blocks = metadata.Count(architecture + ".block_count", true);
		const auto headBlocks = metadata.Count(architecture + ".nextn_predict_layers", true);
		if(headBlocks == 0 || headBlocks > blocks) return GgufKind::Model;
		const auto firstHeadBlock = blocks - headBlocks;
		bool hasHead = false;
		if(HasTrunkBlocks(reader, metadata.tensors, firstHeadBlock, blocks, hasHead)) return GgufKind::Model;
		const auto shard = ParseShard(path);
		if(metadata.Count("split.count", true) > shard.count) return GgufKind::Model;
		for(int i = 1; i <= shard.count; ++i){
			if(i == shard.number) continue;
			GgufReader part(ShardPath(path, i));
			const auto partMetadata = ReadMetadata(part, false);
			if(HasTrunkBlocks(part, partMetadata.tensors, firstHeadBlock, blocks, hasHead)) return GgufKind::Model;
		}
		return hasHead ? GgufKind::MtpHead : GgufKind::Model;
	}
}

std::string Stud::FirstGgufShard(std::string_view path){
	return ParseShard(path).number > 1 ? ShardPath(path, 1) : std::string(path);
}
std::string Stud::MissingGgufShard(std::string_view path){
	const auto shard = ParseShard(path);
	if(shard.count == 1) return IsFile(path) ? std::string() : std::string(path);
	for(int i = 1; i <= shard.count; ++i){
		auto part = ShardPath(path, i);
		if(!IsFile(part)) return part;
	}
	return {};
}
GgufKind Stud::InspectGgufKind(std::string_view path){
	try{
		if(IsVisionProjector(std::filesystem::u8path(path))) return GgufKind::VisionProjector;
		GgufReader reader(path);
		const auto metadata = ReadMetadata(reader, false);
		return ClassifyModel(path, reader, metadata, metadata.Architecture());
	} catch(...){ return GgufKind::Invalid; }
}
bool IsStandaloneMtpHead(const char* filename){
	return filename && Stud::InspectGgufKind(filename) == GgufKind::MtpHead;
}
char* InspectGguf(const char* path, int* contextLength, int* offloadLayers){
	if(contextLength) *contextLength = 0;
	if(offloadLayers) *offloadLayers = 0;
	try{
		if(!path || !path[0] || IsVisionProjector(std::filesystem::u8path(path))) return nullptr;
		const auto shard = ParseShard(path);
		if(shard.number != 1 || (shard.count > 1 && !Stud::MissingGgufShard(path).empty())) return nullptr;
		GgufReader reader(path);
		const auto metadata = ReadMetadata(reader, true);
		const auto architecture = metadata.Architecture();
		if(ClassifyModel(path, reader, metadata, architecture) != GgufKind::Model) return nullptr;
		if(contextLength) *contextLength = metadata.ContextLength();
		if(offloadLayers) *offloadLayers = metadata.OffloadLayers(architecture);
		std::string json = "{\"chatTemplate\":" + JsonString(std::string(metadata.ChatTemplate())) + ",\"metadata\":{";
		for(const auto& entry : metadata.entries){
			if(json.back() != '{') json += ',';
			json += JsonString(entry.key) + ':' + JsonString(entry.value);
		}
		json += "}}";
		return _strdup(json.c_str());
	} catch(...){ return nullptr; }
}
char* GetFirstGgufShard(const char* path){
	try{ return path && ParseShard(path).number > 1 ? _strdup(Stud::FirstGgufShard(path).c_str()) : nullptr; } catch(...){ return nullptr; }
}
char* GetMissingGgufShard(const char* path){
	try{
		if(!path) return nullptr;
		const auto missing = Stud::MissingGgufShard(path);
		return missing.empty() && path[0] ? nullptr : _strdup(missing.c_str());
	} catch(...){ return nullptr; }
}
char* GetGgufShardPaths(const char* path, int maxShards){
	try{
		if(!path) return nullptr;
		const auto paths = Stud::GgufShardPaths(path, maxShards);
		if(paths.empty()) return nullptr;
		std::string json = "[";
		for(const auto& part : paths){
			if(json.back() != '[') json += ',';
			json += JsonString(part);
		}
		json += ']';
		return _strdup(json.c_str());
	} catch(...){ return nullptr; }
}
std::vector<std::string> Stud::GgufShardPaths(std::string_view path, int maxShards){
	const auto shard = ParseShard(path);
	if(path.empty() || shard.number != 1 || shard.count > maxShards) return {};
	if(shard.count == 1) return {std::string(path)};
	std::vector<std::string> paths;
	paths.reserve(shard.count);
	for(int i = 1; i <= shard.count; ++i) paths.push_back(ShardPath(path, i));
	return paths;
}
bool HasGgufHeader(const char* path){
	try{ return path && GgufReader(path).ReadMagic(); } catch(...){ return false; }
}
char* FindGgufVisionProjector(const char* modelPath){
	try{
		if(!modelPath) return nullptr;
		const auto directory = std::filesystem::u8path(modelPath).parent_path();
		if(directory.empty()) return nullptr;
		std::string projector;
		for(const auto& entry : std::filesystem::directory_iterator(directory)){
			if(LowerAscii(entry.path().extension().u8string()) != ".gguf" || !IsVisionProjector(entry.path()) || !entry.is_regular_file()) continue;
			if(!projector.empty()) return nullptr;
			projector = entry.path().u8string();
		}
		return projector.empty() ? nullptr : _strdup(projector.c_str());
	} catch(...){ return nullptr; }
}
