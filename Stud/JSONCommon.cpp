#include "JSONCommon.h"
#include <algorithm>
#include <cctype>
#include <charconv>
#include <cmath>
#include <cstring>
#include <cstdlib>
#include <locale>
#include <sstream>
#include <stdexcept>
#include <unordered_map>
#ifndef EXPORT
#define EXPORT __declspec(dllexport)
#endif
struct JsonProperty{
	std::string name;
	std::string rawValue;
};
static std::string TrimCopy(std::string text){
	const auto begin = std::find_if_not(text.begin(), text.end(), [](unsigned char ch){ return std::isspace(ch); });
	if(begin == text.end()) return {};
	const auto end = std::find_if_not(text.rbegin(), text.rend(), [](unsigned char ch){ return std::isspace(ch); }).base();
	return std::string(begin, end);
}
const char* SkipJsonWhitespace(const char* p){
	while(p && *p && std::isspace(static_cast<unsigned char>(*p))) ++p;
	return p;
}
static int JsonHexValue(const char ch){
	if(ch >= '0' && ch <= '9') return ch - '0';
	if(ch >= 'a' && ch <= 'f') return ch - 'a' + 10;
	if(ch >= 'A' && ch <= 'F') return ch - 'A' + 10;
	return -1;
}
static bool ReadJsonUnicodeEscape(const char*& p, unsigned int& codepoint){
	codepoint = 0;
	for(int i = 0; i < 4; ++i){
		const int value = JsonHexValue(p[i]);
		if(value < 0) return false;
		codepoint = (codepoint << 4) | static_cast<unsigned int>(value);
	}
	p += 4;
	return true;
}
static void AppendUtf8Codepoint(std::string& value, const unsigned int codepoint){
	if(codepoint <= 0x7F) value += static_cast<char>(codepoint);
	else if(codepoint <= 0x7FF){
		value += static_cast<char>(0xC0 | (codepoint >> 6));
		value += static_cast<char>(0x80 | (codepoint & 0x3F));
	} else if(codepoint <= 0xFFFF){
		value += static_cast<char>(0xE0 | (codepoint >> 12));
		value += static_cast<char>(0x80 | ((codepoint >> 6) & 0x3F));
		value += static_cast<char>(0x80 | (codepoint & 0x3F));
	} else{
		value += static_cast<char>(0xF0 | (codepoint >> 18));
		value += static_cast<char>(0x80 | ((codepoint >> 12) & 0x3F));
		value += static_cast<char>(0x80 | ((codepoint >> 6) & 0x3F));
		value += static_cast<char>(0x80 | (codepoint & 0x3F));
	}
}
struct Utf8Sequence{
	size_t size;
	bool valid;
};
static Utf8Sequence ReadUtf8Sequence(std::string_view bytes){
	const auto first = static_cast<unsigned char>(bytes.front());
	if(first < 0x80) return {1, true};
	if(first < 0xC2 || first > 0xF4) return {1, false};
	size_t size = 2;
	if(first >= 0xF0) size = 4;
	else if(first >= 0xE0) size = 3;
	for(size_t i = 1; i < size; ++i){
		if(i >= bytes.size()) return {i, false};
		const auto byte = static_cast<unsigned char>(bytes[i]);
		if(byte < 0x80 || byte > 0xBF) return {i, false};
		if(i == 1 && ((first == 0xE0 && byte < 0xA0) || (first == 0xED && byte > 0x9F) || (first == 0xF0 && byte < 0x90) || (first == 0xF4 && byte > 0x8F))) return {i, false};
	}
	return {size, true};
}
static bool ValidUtf8(std::string_view bytes){
	while(!bytes.empty()){
		const auto sequence = ReadUtf8Sequence(bytes);
		if(!sequence.valid) return false;
		bytes.remove_prefix(sequence.size);
	}
	return true;
}
static bool ReadQuotedJsonString(const char*& p, std::string& value, const bool strict){
	if(!p || *p != '"') return false;
	++p;
	value.clear();
	while(*p){
		const char c = *p++;
		if(c == '"') return !strict || ValidUtf8(value);
		if(c != '\\'){
			if(strict && static_cast<unsigned char>(c) < 0x20) return false;
			value += c;
			continue;
		}
		if(!*p) return false;
		const char esc = *p++;
		switch(esc){
			case '"': value += '"';
				break;
			case '\\': value += '\\';
				break;
			case '/': value += '/';
				break;
			case 'b': value += '\b';
				break;
			case 'f': value += '\f';
				break;
			case 'n': value += '\n';
				break;
			case 'r': value += '\r';
				break;
			case 't': value += '\t';
				break;
			case 'u': {
				unsigned int codepoint;
				if(!ReadJsonUnicodeEscape(p, codepoint)) return false;
				if(codepoint >= 0xD800 && codepoint <= 0xDBFF){
					if(p[0] != '\\' || p[1] != 'u') return false;
					p += 2;
					unsigned int lowSurrogate;
					if(!ReadJsonUnicodeEscape(p, lowSurrogate) || lowSurrogate < 0xDC00 || lowSurrogate > 0xDFFF) return false;
					codepoint = 0x10000 + ((codepoint - 0xD800) << 10) + (lowSurrogate - 0xDC00);
				} else if(codepoint >= 0xDC00 && codepoint <= 0xDFFF) return false;
				AppendUtf8Codepoint(value, codepoint);
				break;
			}
			default: if(strict) return false;
				value += esc;
				break;
		}
	}
	return false;
}
bool ReadJsonString(const char*& p, std::string& value){
	p = SkipJsonWhitespace(p);
	return ReadQuotedJsonString(p, value, false);
}
static const char* SkipJsonStringRaw(const char* p){
	if(!p || *p != '"') return nullptr;
	++p;
	while(*p){
		const char c = *p++;
		if(c == '\\'){
			if(*p) ++p;
			continue;
		}
		if(c == '"') return p;
	}
	return nullptr;
}
static const char* SkipJsonObjectRaw(const char* p){
	p = SkipJsonWhitespace(p);
	if(!p || *p != '{') return nullptr;
	++p;
	for(;;){
		p = SkipJsonWhitespace(p);
		if(!p || !*p) return nullptr;
		if(*p == '}') return p + 1;
		p = SkipJsonStringRaw(p);
		if(!p) return nullptr;
		p = SkipJsonWhitespace(p);
		if(!p || *p != ':') return nullptr;
		p = SkipJsonValue(p + 1);
		if(!p) return nullptr;
		p = SkipJsonWhitespace(p);
		if(!p || !*p) return nullptr;
		if(*p == ','){
			++p;
			continue;
		}
		if(*p == '}') return p + 1;
		return nullptr;
	}
}
static const char* SkipJsonArrayRaw(const char* p){
	p = SkipJsonWhitespace(p);
	if(!p || *p != '[') return nullptr;
	++p;
	for(;;){
		p = SkipJsonWhitespace(p);
		if(!p || !*p) return nullptr;
		if(*p == ']') return p + 1;
		p = SkipJsonValue(p);
		if(!p) return nullptr;
		p = SkipJsonWhitespace(p);
		if(!p || !*p) return nullptr;
		if(*p == ','){
			++p;
			continue;
		}
		if(*p == ']') return p + 1;
		return nullptr;
	}
}
const char* SkipJsonValue(const char* p){
	p = SkipJsonWhitespace(p);
	if(!p || !*p) return nullptr;
	if(*p == '"') return SkipJsonStringRaw(p);
	if(*p == '{') return SkipJsonObjectRaw(p);
	if(*p == '[') return SkipJsonArrayRaw(p);
	while(*p && *p != ',' && *p != '}' && *p != ']' && !std::isspace(static_cast<unsigned char>(*p))) ++p;
	return p;
}
bool GetJsonPropertyRaw(const std::string& objectJson, const char* key, std::string& rawValue){
	const char* p = SkipJsonWhitespace(objectJson.c_str());
	if(!p || *p != '{') return false;
	++p;
	for(;;){
		p = SkipJsonWhitespace(p);
		if(!p || !*p || *p == '}') return false;
		std::string propertyName;
		if(!ReadJsonString(p, propertyName)) return false;
		p = SkipJsonWhitespace(p);
		if(!p || *p != ':') return false;
		const char* valueStart = SkipJsonWhitespace(p + 1);
		const char* valueEnd = SkipJsonValue(valueStart);
		if(!valueStart || !valueEnd) return false;
		if(propertyName == key){
			rawValue.assign(valueStart, static_cast<size_t>(valueEnd - valueStart));
			return true;
		}
		p = SkipJsonWhitespace(valueEnd);
		if(!p || !*p || *p == '}') return false;
		if(*p != ',') return false;
		++p;
	}
}
bool GetJsonStringProperty(const std::string& objectJson, const char* key, std::string& value){
	std::string rawValue;
	if(!GetJsonPropertyRaw(objectJson, key, rawValue)) return false;
	const char* p = rawValue.c_str();
	return ReadJsonString(p, value);
}
std::vector<std::string> ExtractJsonObjects(const char* json){
	std::vector<std::string> objects;
	const char* p = SkipJsonWhitespace(json);
	if(!p || !*p) return objects;
	if(*p == '{'){
		if(const char* end = SkipJsonObjectRaw(p)) objects.emplace_back(p, static_cast<size_t>(end - p));
		return objects;
	}
	if(*p != '[') return objects;
	++p;
	for(;;){
		p = SkipJsonWhitespace(p);
		if(!p || !*p || *p == ']') return objects;
		const char* valueEnd = SkipJsonValue(p);
		if(!valueEnd) return objects;
		if(*p == '{') objects.emplace_back(p, static_cast<size_t>(valueEnd - p));
		p = SkipJsonWhitespace(valueEnd);
		if(!p || !*p || *p == ']') return objects;
		if(*p != ',') return objects;
		++p;
	}
}
bool IsJsonNull(const std::string& rawValue){
	const char* p = SkipJsonWhitespace(rawValue.c_str());
	if(!p || std::strncmp(p, "null", 4) != 0) return false;
	p = SkipJsonWhitespace(p + 4);
	return p && !*p;
}
static void AppendJsonEscaped(std::string& escaped, std::string_view in, const bool replaceInvalidUtf8){
	constexpr char hex[] = "0123456789abcdef";
	while(!in.empty()){
		const auto c = static_cast<unsigned char>(in.front());
		if(replaceInvalidUtf8 && c >= 0x80){
			const auto sequence = ReadUtf8Sequence(in);
			if(sequence.valid) escaped.append(in.data(), sequence.size);
			else escaped += "\xEF\xBF\xBD";
			in.remove_prefix(sequence.size);
			continue;
		}
		in.remove_prefix(1);
		switch(c){
			case '"': escaped += "\\\"";
				break;
			case '\\': escaped += "\\\\";
				break;
			case '\b': escaped += "\\b";
				break;
			case '\f': escaped += "\\f";
				break;
			case '\n': escaped += "\\n";
				break;
			case '\r': escaped += "\\r";
				break;
			case '\t': escaped += "\\t";
				break;
			default: if(c < 0x20){
					escaped += "\\u00";
					escaped += hex[c >> 4];
					escaped += hex[c & 0x0F];
				} else escaped += static_cast<char>(c);
				break;
		}
	}
}
std::string JsonEscape(const std::string& in){
	std::string escaped;
	escaped.reserve(in.size());
	AppendJsonEscaped(escaped, in, false);
	return escaped;
}
std::string JsonString(const std::string& in){ return "\"" + JsonEscape(in) + "\""; }
static bool ReadJsonObjectProperties(const std::string& objectJson, std::vector<JsonProperty>& properties){
	properties.clear();
	const char* p = SkipJsonWhitespace(objectJson.c_str());
	if(!p || *p != '{') return false;
	++p;
	for(;;){
		p = SkipJsonWhitespace(p);
		if(!p || !*p) return false;
		if(*p == '}') return !*SkipJsonWhitespace(p + 1);
		JsonProperty property;
		if(!ReadJsonString(p, property.name)) return false;
		p = SkipJsonWhitespace(p);
		if(!p || *p != ':') return false;
		const char* valueStart = SkipJsonWhitespace(p + 1);
		const char* valueEnd = SkipJsonValue(valueStart);
		if(!valueStart || !valueEnd) return false;
		property.rawValue.assign(valueStart, static_cast<size_t>(valueEnd - valueStart));
		properties.push_back(std::move(property));
		p = SkipJsonWhitespace(valueEnd);
		if(!p || !*p) return false;
		if(*p == ','){
			++p;
			continue;
		}
		if(*p == '}') return !*SkipJsonWhitespace(p + 1);
		return false;
	}
}
static bool ReadJsonArrayValues(const std::string& arrayJson, std::vector<std::string>& values){
	values.clear();
	const char* p = SkipJsonWhitespace(arrayJson.c_str());
	if(!p || *p != '[') return false;
	++p;
	for(;;){
		p = SkipJsonWhitespace(p);
		if(!p || !*p) return false;
		if(*p == ']') return !*SkipJsonWhitespace(p + 1);
		const char* valueEnd = SkipJsonValue(p);
		if(!valueEnd) return false;
		values.emplace_back(p, static_cast<size_t>(valueEnd - p));
		p = SkipJsonWhitespace(valueEnd);
		if(!p || !*p) return false;
		if(*p == ','){
			++p;
			continue;
		}
		if(*p == ']') return !*SkipJsonWhitespace(p + 1);
		return false;
	}
}
static bool ReadJsonStringRaw(const std::string& rawValue, std::string& value){
	const char* p = rawValue.c_str();
	if(!ReadJsonString(p, value)) return false;
	p = SkipJsonWhitespace(p);
	return p && !*p;
}
static bool IsJsonObjectRaw(const std::string& rawValue){
	const char* p = SkipJsonWhitespace(rawValue.c_str());
	return p && *p == '{';
}
static bool IsJsonArrayRaw(const std::string& rawValue){
	const char* p = SkipJsonWhitespace(rawValue.c_str());
	return p && *p == '[';
}
static std::string RawJsonValueForDisplay(const std::string& rawValue);
static void AppendDisplayStringChar(std::string& output, char ch, char next){
	switch(ch){
		case '"': output += "\\\"";
			break;
		case '\\': output += "\\\\";
			break;
		case '\n': output += "\r\n";
			break;
		case '\r': if(next != '\n') output += "\r\n";
			break;
		case '\t': output += "\\t";
			break;
		case '\b': output += "\\b";
			break;
		case '\f': output += "\\f";
			break;
		default: output += ch;
			break;
	}
}
static std::string DisplayJsonString(const std::string& value){
	std::string output = "\"";
	for(size_t i = 0; i < value.size(); ++i) AppendDisplayStringChar(output, value[i], i + 1 < value.size() ? value[i + 1] : '\0');
	output += "\"";
	return output;
}
static std::string IndentMultilineValue(const std::string& value, const std::string& indent){
	std::string output;
	output.reserve(value.size() + indent.size() * 2);
	for(size_t i = 0; i < value.size(); ++i){
		output += value[i];
		if(value[i] == '\n' && i + 1 < value.size()) output += indent;
	}
	return output;
}
std::string FormatJsonForDisplayText(const char* json){
	const std::string raw = TrimCopy(json ? std::string(json) : std::string());
	if(raw.empty()) return {};
	if(IsJsonObjectRaw(raw)){
		std::vector<JsonProperty> properties;
		if(!ReadJsonObjectProperties(raw, properties)) return raw;
		if(properties.empty()) return "{ }";
		std::string output = "{";
		const std::string indent = "  ";
		for(size_t i = 0; i < properties.size(); ++i){
			const auto& property = properties[i];
			const auto value = RawJsonValueForDisplay(property.rawValue);
			output += "\r\n";
			output += indent;
			output += DisplayJsonString(property.name);
			output += ": ";
			output += IndentMultilineValue(value, indent);
			if(i + 1 < properties.size()) output += ",";
		}
		output += "\r\n}";
		return output;
	}
	if(IsJsonArrayRaw(raw)){
		std::vector<std::string> values;
		if(!ReadJsonArrayValues(raw, values)) return raw;
		if(values.empty()) return "[ ]";
		std::string output = "[";
		const std::string indent = "  ";
		for(size_t i = 0; i < values.size(); ++i){
			const auto& valueRaw = values[i];
			const auto value = RawJsonValueForDisplay(valueRaw);
			output += "\r\n";
			output += indent;
			output += IndentMultilineValue(value, indent);
			if(i + 1 < values.size()) output += ",";
		}
		output += "\r\n]";
		return output;
	}
	return RawJsonValueForDisplay(raw);
}
static std::string RawJsonValueForDisplay(const std::string& rawValue){
	const std::string raw = TrimCopy(rawValue);
	std::string stringValue;
	if(ReadJsonStringRaw(raw, stringValue)) return DisplayJsonString(stringValue);
	if(IsJsonNull(raw)) return "null";
	if(IsJsonObjectRaw(raw) || IsJsonArrayRaw(raw)) return FormatJsonForDisplayText(raw.c_str());
	return raw;
}
std::string FormatToolOutputForDisplayText(const char* result){
	const std::string raw = TrimCopy(result ? std::string(result) : std::string());
	if(raw.empty()) return {};
	if(IsJsonObjectRaw(raw) || IsJsonArrayRaw(raw)) return FormatJsonForDisplayText(raw.c_str());
	std::string decodedString;
	if(ReadJsonStringRaw(raw, decodedString)) return decodedString;
	return RawJsonValueForDisplay(raw);
}
std::string FormatToolCallForDisplayText(const char* message){
	const std::string text = message ? std::string(message) : std::string();
	const std::string marker = "Tool arguments:";
	const auto index = text.find(marker);
	if(index == std::string::npos) return text;
	const auto argsStart = index + marker.size();
	const auto args = TrimCopy(text.substr(argsStart));
	if(args.empty()) return text;
	return TrimCopy(text.substr(0, argsStart)) + "\r\n" + FormatJsonForDisplayText(args.c_str());
}
static void AppendJsonIndent(std::string& output, const int depth){ output.append(static_cast<size_t>(depth * 2), ' '); }
static bool AppendNormalizedJsonValue(const char*& p, std::string& output, bool indented, int depth);
static bool AppendNormalizedJsonObject(const char*& p, std::string& output, const bool indented, const int depth){
	p = SkipJsonWhitespace(p);
	if(!p || *p != '{') return false;
	output += '{';
	++p;
	p = SkipJsonWhitespace(p);
	if(!p || !*p) return false;
	if(*p == '}'){
		output += '}';
		++p;
		return true;
	}
	for(;;){
		if(indented){
			output += '\n';
			AppendJsonIndent(output, depth + 1);
		}
		p = SkipJsonWhitespace(p);
		const char* nameStart = p;
		const char* nameEnd = SkipJsonStringRaw(p);
		if(!nameEnd) return false;
		output.append(nameStart, static_cast<size_t>(nameEnd - nameStart));
		p = SkipJsonWhitespace(nameEnd);
		if(!p || *p != ':') return false;
		output += indented ? ": " : ":";
		++p;
		if(!AppendNormalizedJsonValue(p, output, indented, depth + 1)) return false;
		p = SkipJsonWhitespace(p);
		if(!p || !*p) return false;
		if(*p == '}'){
			if(indented){
				output += '\n';
				AppendJsonIndent(output, depth);
			}
			output += '}';
			++p;
			return true;
		}
		if(*p != ',') return false;
		output += ',';
		++p;
	}
}
static bool AppendNormalizedJsonArray(const char*& p, std::string& output, const bool indented, const int depth){
	p = SkipJsonWhitespace(p);
	if(!p || *p != '[') return false;
	output += '[';
	++p;
	p = SkipJsonWhitespace(p);
	if(!p || !*p) return false;
	if(*p == ']'){
		output += ']';
		++p;
		return true;
	}
	for(;;){
		if(indented){
			output += '\n';
			AppendJsonIndent(output, depth + 1);
		}
		if(!AppendNormalizedJsonValue(p, output, indented, depth + 1)) return false;
		p = SkipJsonWhitespace(p);
		if(!p || !*p) return false;
		if(*p == ']'){
			if(indented){
				output += '\n';
				AppendJsonIndent(output, depth);
			}
			output += ']';
			++p;
			return true;
		}
		if(*p != ',') return false;
		output += ',';
		++p;
	}
}
static bool IsJsonPrimitiveRawValid(std::string_view raw){
	if(raw == "true" || raw == "false" || raw == "null") return true;
	if(raw.empty()) return false;
	size_t i = 0;
	if(raw[i] == '-'){
		++i;
		if(i == raw.size()) return false;
	}
	if(raw[i] == '0'){ ++i; } else if(raw[i] >= '1' && raw[i] <= '9'){ do{ ++i; } while(i < raw.size() && raw[i] >= '0' && raw[i] <= '9'); } else return false;
	if(i < raw.size() && raw[i] == '.'){
		++i;
		const size_t fractionStart = i;
		while(i < raw.size() && raw[i] >= '0' && raw[i] <= '9') ++i;
		if(i == fractionStart) return false;
	}
	if(i < raw.size() && (raw[i] == 'e' || raw[i] == 'E')){
		++i;
		if(i < raw.size() && (raw[i] == '+' || raw[i] == '-')) ++i;
		const size_t exponentStart = i;
		while(i < raw.size() && raw[i] >= '0' && raw[i] <= '9') ++i;
		if(i == exponentStart) return false;
	}
	return i == raw.size();
}
static bool AppendNormalizedJsonValue(const char*& p, std::string& output, const bool indented, const int depth){
	p = SkipJsonWhitespace(p);
	if(!p || !*p) return false;
	if(*p == '{') return AppendNormalizedJsonObject(p, output, indented, depth);
	if(*p == '[') return AppendNormalizedJsonArray(p, output, indented, depth);
	if(*p == '"'){
		const char* end = SkipJsonStringRaw(p);
		if(!end) return false;
		output.append(p, static_cast<size_t>(end - p));
		p = end;
		return true;
	}
	const char* start = p;
	const char* end = SkipJsonValue(p);
	if(!end || end == start) return false;
	std::string raw(start, end - start);
	raw = TrimCopy(raw);
	if(!IsJsonPrimitiveRawValid(raw)) return false;
	output += raw;
	p = end;
	return true;
}
std::string NormalizeJsonText(const char* json, const bool indented){
	const char* p = SkipJsonWhitespace(json);
	if(!p || !*p) return {};
	std::string output;
	if(!AppendNormalizedJsonValue(p, output, indented, 0)) throw std::invalid_argument("Invalid JSON");
	p = SkipJsonWhitespace(p);
	if(p && *p) throw std::invalid_argument("Trailing JSON content");
	return output;
}
namespace Stud{
	static constexpr size_t maxLinearProperties = 16;
	static auto SortedProperties(const Json::ObjectMembers& fields){
		std::vector<const Json::ObjectMembers::value_type*> sorted;
		sorted.reserve(fields.size());
		for(const auto& field : fields) sorted.push_back(&field);
		std::sort(sorted.begin(), sorted.end(), [](const auto a, const auto b){ return a->first < b->first; });
		return sorted;
	}
	Json::Json(std::initializer_list<ObjectMembers::value_type> fields){
		value_.emplace<ObjectMembers>().reserve(fields.size());
		for(const auto& field : fields) (*this)[field.first] = field.second;
	}
	Json Json::Object(){
		Json value;
		value.value_.emplace<ObjectMembers>();
		return value;
	}
	Json Json::Array(std::initializer_list<Json> items){
		Json value;
		value.value_.emplace<ArrayValues>(items);
		return value;
	}
	bool Json::Empty() const{ return IsNull() || (IsArray() && Elements().empty()) || (IsObject() && Properties().empty()); }
	int Json::Int() const{
		if(const auto value = std::get_if<int64_t>(&value_)) return static_cast<int>(*value);
		return static_cast<int>(std::get<uint64_t>(value_));
	}
	double Json::Number() const{
		if(const auto value = std::get_if<int64_t>(&value_)) return static_cast<double>(*value);
		if(const auto value = std::get_if<uint64_t>(&value_)) return static_cast<double>(*value);
		return std::get<double>(value_);
	}
	const Json::ArrayValues& Json::Elements() const{
		static const ArrayValues empty;
		const auto values = std::get_if<ArrayValues>(&value_);
		return values ? *values : empty;
	}
	const Json::ObjectMembers& Json::Properties() const{
		static const ObjectMembers empty;
		const auto fields = std::get_if<ObjectMembers>(&value_);
		return fields ? *fields : empty;
	}
	template <class Fields> static auto FindProperty(Fields& fields, std::string_view key){ return std::find_if(fields.begin(), fields.end(), [key](const auto& field){ return field.first == key; }); }
	const Json* Json::Find(std::string_view key) const{
		const auto& fields = Properties();
		const auto found = FindProperty(fields, key);
		return found == fields.end() ? nullptr : &found->second;
	}
	Json& Json::operator[](std::string_view key){
		if(IsNull()) value_.emplace<ObjectMembers>();
		auto& fields = std::get<ObjectMembers>(value_);
		const auto found = FindProperty(fields, key);
		if(found != fields.end()) return found->second;
		fields.emplace_back(std::string(key), Json());
		return fields.back().second;
	}
	void Json::Erase(std::string_view key){
		auto& fields = std::get<ObjectMembers>(value_);
		const auto found = FindProperty(fields, key);
		if(found != fields.end()) fields.erase(found);
	}
	Json::ArrayValues& Json::EditArray(){
		if(IsNull()) value_.emplace<ArrayValues>();
		return std::get<ArrayValues>(value_);
	}
	bool Json::operator==(const Json& other) const{
		if(IsObject()){
			const auto& fields = Properties();
			if(!other.IsObject() || fields.size() != other.Properties().size()) return false;
			if(fields.size() > maxLinearProperties){
				const auto left = SortedProperties(fields);
				const auto right = SortedProperties(other.Properties());
				return std::equal(left.begin(), left.end(), right.begin(), [](const auto a, const auto b){ return *a == *b; });
			}
			for(const auto& field : fields){
				const auto match = other.Find(field.first);
				if(!match || !(field.second == *match)) return false;
			}
			return true;
		}
		if(value_.index() == other.value_.index()) return value_ == other.value_;
		return IsNumber() && other.IsNumber() && (!IsInteger() || !other.IsInteger()) && Number() == other.Number();
	}
	static const char* SkipWireJsonWhitespace(const char* p){
		while(*p == ' ' || *p == '\t' || *p == '\n' || *p == '\r') ++p;
		return p;
	}
	bool Json::ReadNumber(std::string_view text, Json& value){
		const auto begin = text.data();
		const auto end = begin + text.size();
		if(text.front() == '-'){
			int64_t integer;
			const auto parsed = std::from_chars(begin, end, integer);
			if(parsed.ec == std::errc{} && parsed.ptr == end){
				value = integer;
				return true;
			}
		} else{
			uint64_t integer;
			const auto parsed = std::from_chars(begin, end, integer);
			if(parsed.ec == std::errc{} && parsed.ptr == end){
				value = integer;
				return true;
			}
		}
		double number;
		const auto parsed = std::from_chars(begin, end, number);
		if(parsed.ec == std::errc::result_out_of_range){
			std::istringstream stream{std::string(text)};
			stream.imbue(std::locale::classic());
			if(!(stream >> number)) return false;
		} else if(parsed.ec != std::errc{} || parsed.ptr != end) return false;
		if(!std::isfinite(number)) return false;
		value = Json(number);
		return true;
	}
	bool Json::ReadValue(const char*& p, Json& value, size_t depth){
		p = SkipWireJsonWhitespace(p);
		if(*p == '{' || *p == '['){
			constexpr size_t maxDepth = 256;
			if(depth >= maxDepth) return false;
			const bool object = *p++ == '{';
			const char close = object ? '}' : ']';
			value = object ? Object() : Array();
			p = SkipWireJsonWhitespace(p);
			if(*p == close){
				++p;
				return true;
			}
			std::optional<std::unordered_map<std::string, size_t>> positions;
			for(;;){
				std::string key;
				if(object){
					if(!ReadQuotedJsonString(p, key, true)) return false;
					p = SkipWireJsonWhitespace(p);
					if(*p != ':') return false;
					++p;
				}
				Json item;
				if(!ReadValue(p, item, depth + 1)) return false;
				if(object){
					auto& fields = std::get<ObjectMembers>(value.value_);
					if(!positions && fields.size() == maxLinearProperties){
						positions.emplace();
						for(size_t i = 0; i < fields.size(); ++i) positions->emplace(fields[i].first, i);
					}
					if(positions){
						const auto inserted = positions->emplace(key, fields.size());
						if(inserted.second) fields.emplace_back(std::move(key), std::move(item));
						else fields[inserted.first->second].second = std::move(item);
					} else value[key] = std::move(item);
				} else value.Append(std::move(item));
				p = SkipWireJsonWhitespace(p);
				if(*p == close){
					++p;
					return true;
				}
				if(*p != ',') return false;
				p = SkipWireJsonWhitespace(p + 1);
			}
		}
		if(*p == '"'){
			std::string text;
			if(!ReadQuotedJsonString(p, text, true)) return false;
			value = std::move(text);
			return true;
		}
		if(!*p || std::isspace(static_cast<unsigned char>(*p))) return false;
		const char* end = SkipJsonValue(p);
		const std::string_view token(p, end - p);
		p = end;
		if(token == "null"){
			value = nullptr;
			return true;
		}
		if(token == "true" || token == "false"){
			value = token == "true";
			return true;
		}
		return IsJsonPrimitiveRawValid(token) && ReadNumber(token, value);
	}
	std::optional<Json> Json::Parse(const std::string& text){
		const char* p = text.c_str();
		if(text.compare(0, 3, "\xEF\xBB\xBF") == 0) p += 3;
		Json value;
		if(!ReadValue(p, value, 0) || SkipWireJsonWhitespace(p) != text.c_str() + text.size()) return std::nullopt;
		return value;
	}
	void Json::Write(std::string& output, KeyOrder order) const{
		const auto writeString = [&](const std::string& text){
			output += '"';
			AppendJsonEscaped(output, text, true);
			output += '"';
		};
		if(IsNull()) output += "null";
		else if(IsBoolean()) output += IsTrue() ? "true" : "false";
		else if(const auto value = std::get_if<int64_t>(&value_)) output += std::to_string(*value);
		else if(const auto value = std::get_if<uint64_t>(&value_)) output += std::to_string(*value);
		else if(const auto value = std::get_if<double>(&value_)){
			char buffer[32];
			const auto written = std::to_chars(buffer, buffer + sizeof(buffer), *value, std::chars_format::general);
			if(written.ec != std::errc{}) throw std::runtime_error("Could not format JSON number.");
			const std::string_view number(buffer, written.ptr - buffer);
			output.append(number.data(), number.size());
			if(number.find_first_of(".e") == std::string_view::npos) output += ".0";
		} else if(IsString()) writeString(String());
		else if(IsArray()){
			output += '[';
			bool first = true;
			for(const auto& item : Elements()){
				if(!first) output += ',';
				first = false;
				item.Write(output, order);
			}
			output += ']';
		} else{
			output += '{';
			bool first = true;
			const auto writeField = [&](const ObjectMembers::value_type& field){
				if(!first) output += ',';
				first = false;
				writeString(field.first);
				output += ':';
				field.second.Write(output, order);
			};
			const auto& fields = Properties();
			if(order == KeyOrder::Sorted){ for(const auto field : SortedProperties(fields)) writeField(*field); } else for(const auto& field : fields) writeField(field);
			output += '}';
		}
	}
	std::string Json::Dump(KeyOrder order) const{
		std::string output;
		Write(output, order);
		return output;
	}
}
static char* CopyDisplayCString(const std::string& text){
	auto* buffer = static_cast<char*>(std::malloc(text.size() + 1));
	if(!buffer) return nullptr;
	std::memcpy(buffer, text.data(), text.size());
	buffer[text.size()] = '\0';
	return buffer;
}
extern "C" EXPORT char* FormatJsonForDisplay(const char* json){ try{ return CopyDisplayCString(FormatJsonForDisplayText(json)); } catch(...){ return CopyDisplayCString(json ? json : ""); } }
extern "C" EXPORT char* FormatToolOutputForDisplay(const char* result){ try{ return CopyDisplayCString(FormatToolOutputForDisplayText(result)); } catch(...){ return CopyDisplayCString(result ? result : ""); } }
extern "C" EXPORT char* FormatToolCallForDisplay(const char* message){ try{ return CopyDisplayCString(FormatToolCallForDisplayText(message)); } catch(...){ return CopyDisplayCString(message ? message : ""); } }
extern "C" EXPORT char* JsonPretty(const char* json){ try{ return CopyDisplayCString(NormalizeJsonText(json, true)); } catch(...){ return CopyDisplayCString(""); } }
extern "C" EXPORT int JsonGetKind(const char* json){
	const char* p = SkipJsonWhitespace(json);
	if(!p || !*p) return 0;
	int kind = 0;
	if(*p == '{') kind = 5;
	else if(*p == '[') kind = 6;
	else if(*p == '"') kind = 4;
	else if(std::strncmp(p, "null", 4) == 0) kind = 1;
	else if(std::strncmp(p, "true", 4) == 0 || std::strncmp(p, "false", 5) == 0) kind = 2;
	else if(*p == '-' || (*p >= '0' && *p <= '9')) kind = 3;
	if(kind == 0) return 0;
	const char* end = SkipJsonValue(p);
	if(!end || end == p) return 0;
	if(kind == 3){
		const std::string raw(p, end - p);
		if(!IsJsonPrimitiveRawValid(raw)) return 0;
	}
	end = SkipJsonWhitespace(end);
	if(end && *end) return 0;
	return kind;
}
extern "C" EXPORT char* JsonGetProperty(const char* objectJson, const char* key){
	try{
		std::string rawValue;
		if(!objectJson || !key || !GetJsonPropertyRaw(std::string(objectJson), key, rawValue)) return nullptr;
		return CopyDisplayCString(rawValue);
	} catch(...){ return nullptr; }
}
extern "C" EXPORT char* JsonObjectKeys(const char* objectJson){
	try{
		std::vector<JsonProperty> properties;
		if(!objectJson || !ReadJsonObjectProperties(std::string(objectJson), properties)) return nullptr;
		std::string json = "[";
		for(size_t i = 0; i < properties.size(); ++i){
			if(i > 0) json += ",";
			json += JsonString(properties[i].name);
		}
		json += "]";
		return CopyDisplayCString(json);
	} catch(...){ return nullptr; }
}
extern "C" EXPORT int JsonArrayCount(const char* arrayJson){
	try{
		std::vector<std::string> values;
		if(!arrayJson || !ReadJsonArrayValues(std::string(arrayJson), values)) return -1;
		return static_cast<int>(values.size());
	} catch(...){ return -1; }
}
extern "C" EXPORT char* JsonArrayItem(const char* arrayJson, const int index){
	try{
		std::vector<std::string> values;
		if(index < 0 || !arrayJson || !ReadJsonArrayValues(std::string(arrayJson), values) || static_cast<size_t>(index) >= values.size()) return nullptr;
		return CopyDisplayCString(values[static_cast<size_t>(index)]);
	} catch(...){ return nullptr; }
}
extern "C" EXPORT char* JsonReadStringValue(const char* rawValue){
	try{
		if(!rawValue) return nullptr;
		std::string value;
		if(!ReadJsonStringRaw(std::string(rawValue), value)) return nullptr;
		return CopyDisplayCString(value);
	} catch(...){ return nullptr; }
}
extern "C" EXPORT char* JsonMakeString(const char* value){ try{ return CopyDisplayCString(JsonString(value ? std::string(value) : std::string())); } catch(...){ return CopyDisplayCString("\"\""); } }
static std::string GetJsonValue(const char* json, const char* key){
	if(!json || !key) return "";
	std::string rawValue;
	if(!GetJsonPropertyRaw(std::string(json), key, rawValue)) return "";
	const char* p = rawValue.c_str();
	std::string stringValue;
	if(ReadJsonString(p, stringValue)) return stringValue;
	if(IsJsonNull(rawValue)) return "";
	const char* start = SkipJsonWhitespace(rawValue.c_str());
	if(!start) return "";
	const char* end = rawValue.c_str() + rawValue.size();
	while(end > start && std::isspace(static_cast<unsigned char>(*(end - 1)))) --end;
	return std::string(start, static_cast<size_t>(end - start));
}
std::string GetArgValue(const char* args, const char* key){
	if(!args || !key) return "";
	std::string paramTag = "<parameter=";
	paramTag += key;
	paramTag += ">";
	const char* p = std::strstr(args, paramTag.c_str());
	if(p){
		p += paramTag.size();
		const char* end = std::strstr(p, "</parameter>");
		if(end){
			while(*p == '\n' || *p == '\r') ++p;
			const char* e = end;
			while(e > p && (*(e - 1) == '\n' || *(e - 1) == '\r')) --e;
			return std::string(p, e);
		}
	}
	std::string openTag = "<";
	openTag += key;
	openTag += ">";
	p = std::strstr(args, openTag.c_str());
	if(p){
		p += openTag.size();
		std::string closeTag = "</";
		closeTag += key;
		closeTag += ">";
		const char* end = std::strstr(p, closeTag.c_str());
		if(end) return std::string(p, end);
	}
	return GetJsonValue(args, key);
}