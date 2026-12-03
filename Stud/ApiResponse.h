#pragma once
#include <nlohmann/json.hpp>
#include <string>

namespace Stud::Api{
	using Json = nlohmann::ordered_json;
	struct EmptyResponse{};

	std::string Lower(std::string text);
	std::string Trim(const std::string& text);
	bool Blank(const std::string& text);
	const Json& Field(const Json& value, const char* key);
	const Json& Items(const Json& value);
	const Json& Coalesce(const Json& first, const Json& second);
	std::string Text(const Json& value);
	std::string Text(const Json& value, const char* key);
	Json Integer(const Json& value);
	Json ParseBody(const std::string& body);
	Json DecodeResponse(const Json& root);
	std::string ContentText(const Json& content);
	void ReadUsage(Json& result, const Json& usage);
	bool Incomplete(const Json& result);
	char* CopyReply(const Json& reply);
}
