#pragma once
#include <cstddef>
#include <cstdint>
#include <initializer_list>
#include <optional>
#include <string>
#include <string_view>
#include <type_traits>
#include <utility>
#include <variant>
#include <vector>
const char* SkipJsonWhitespace(const char* p);
bool ReadJsonString(const char*& p, std::string& value);
const char* SkipJsonValue(const char* p);
bool GetJsonPropertyRaw(const std::string& objectJson, const char* key, std::string& rawValue);
bool GetJsonStringProperty(const std::string& objectJson, const char* key, std::string& value);
std::vector<std::string> ExtractJsonObjects(const char* json);
bool IsJsonNull(const std::string& rawValue);
std::string JsonEscape(const std::string& in);
std::string JsonString(const std::string& in);
std::string GetArgValue(const char* args, const char* key);
std::string FormatJsonForDisplayText(const char* json);
std::string FormatToolOutputForDisplayText(const char* result);
std::string FormatToolCallForDisplayText(const char* message);
std::string NormalizeJsonText(const char* json, bool indented);
namespace Stud{
	class Json{
	public:
		using ArrayValues = std::vector<Json>;
		using ObjectMembers = std::vector<std::pair<std::string, Json>>;
		enum class KeyOrder{ Insertion, Sorted };
		Json() = default;
		Json(std::nullptr_t){}
		Json(bool value) : value_(value){}
		Json(std::string value) : value_(std::move(value)){}
		Json(const char* value) : Json(std::string(value ? value : "")){}
		Json(std::initializer_list<ObjectMembers::value_type> fields);
		template <class Integer, std::enable_if_t<std::is_integral_v<Integer>, int>  = 0> Json(Integer value){
			if constexpr(std::is_signed_v<Integer>){
				if(value < 0){
					value_ = static_cast<int64_t>(value);
					return;
				}
			}
			value_ = static_cast<uint64_t>(value);
		}
		static Json Object();
		static Json Array(std::initializer_list<Json> items = {});
		static std::optional<Json> Parse(const std::string& text);
		std::string Dump(KeyOrder order = KeyOrder::Insertion) const;
		bool IsNull() const{ return std::holds_alternative<std::nullptr_t>(value_); }
		bool IsObject() const{ return std::holds_alternative<ObjectMembers>(value_); }
		bool IsArray() const{ return std::holds_alternative<ArrayValues>(value_); }
		bool IsString() const{ return std::holds_alternative<std::string>(value_); }
		bool IsBoolean() const{ return std::holds_alternative<bool>(value_); }
		bool IsTrue() const{ return IsBoolean() && std::get<bool>(value_); }
		bool IsInteger() const{ return std::holds_alternative<int64_t>(value_) || std::holds_alternative<uint64_t>(value_); }
		bool IsNumber() const{ return IsInteger() || std::holds_alternative<double>(value_); }
		bool Empty() const;
		const std::string& String() const{ return std::get<std::string>(value_); }
		int Int() const;
		double Number() const;
		const ArrayValues& Elements() const;
		const ObjectMembers& Properties() const;
		const Json* Find(std::string_view key) const;
		Json& operator[](std::string_view key);
		void Erase(std::string_view key);
		ArrayValues& EditArray();
		void Append(Json value){ EditArray().push_back(std::move(value)); }
		bool operator==(const Json& other) const;
	private:
		explicit Json(double value) : value_(value){}
		static bool ReadValue(const char*& p, Json& value, size_t depth);
		static bool ReadNumber(std::string_view text, Json& value);
		void Write(std::string& output, KeyOrder order) const;
		std::variant<std::nullptr_t, bool, int64_t, uint64_t, double, std::string, ArrayValues, ObjectMembers> value_;
	};
}