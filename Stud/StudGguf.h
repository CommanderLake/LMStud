#pragma once
#include <string>
#include <string_view>
#include <vector>
namespace Stud{
	enum class GgufKind{ Invalid, Model, VisionProjector, ExternalDraft, MtpHead };
	std::string FirstGgufShard(std::string_view path);
	std::string MissingGgufShard(std::string_view path);
	std::vector<std::string> GgufShardPaths(std::string_view path, int maxShards);
	GgufKind InspectGgufKind(std::string_view path);
	bool HasGgufHeader(std::string_view path);
	std::string FindGgufVisionProjector(std::string_view modelPath);
}