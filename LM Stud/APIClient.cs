using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.ExceptionServices;
using System.Runtime.Serialization;
using System.Threading;
using LMStud.Properties;
namespace LMStud{
	internal enum ApiMode{
		Auto,
		Responses,
		ChatCompletions
	}
	internal sealed class APIClient{
		private readonly string _apiKey, _model, _instructions, _reasoningEffort, _reasoningSummary;
		private readonly Uri _baseUri;
		private readonly ApiMode _mode;
		private readonly bool _store, _explicitStore;
		private int _chatFallback;
		internal APIClient(string apiBaseUrl,
							string apiKey,
							string model,
							bool store,
							string instructions = null,
							int reasoningEffort = 0,
							int reasoningSummary = 0,
							ApiMode mode = ApiMode.Auto,
							bool explicitStore = false){
			if(!Uri.TryCreate(apiBaseUrl?.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
				throw new InvalidOperationException(Resources.API_base_URL_is_not_configured_);
			_baseUri = uri;
			_apiKey = apiKey;
			_model = model;
			_store = store;
			_instructions = instructions;
			_reasoningEffort = Common.GetReasoningEffort(reasoningEffort);
			_reasoningSummary = Common.GetReasoningSummaryType(reasoningSummary);
			_mode = mode;
			_explicitStore = explicitStore;
		}
		internal ChatCompletionResult CreateChatCompletion(JsonArrayBuilder history,
															float? temperature,
															int? maxTokens,
															string toolsJson,
															JsonNode? toolChoice,
															CancellationToken cancellationToken,
															Action<string> streamCallback = null,
															bool? parallelToolCalls = null,
															float? topP = null,
															JsonNode textFormat = default,
															bool includeUsage = false,
															Func<JsonNode, bool> responseEvent = null){
			if(history == null) throw new InvalidOperationException(Resources.History_is_not_configured_);
			var request = Json.ObjectBuilder(Json.P("model", _model),
											Json.P("store", _store),
											Json.P("explicit_store", _explicitStore),
											Json.P("instructions", _instructions),
											Json.P("reasoning_effort", _reasoningEffort),
											Json.P("reasoning_summary", _reasoningSummary),
											Json.P("input", history),
											Json.P("temperature", temperature),
											Json.P("max_tokens", maxTokens),
											Json.P("tools", string.IsNullOrWhiteSpace(toolsJson) ? JsonNode.Missing : Json.Parse(toolsJson)),
											Json.P("tool_choice", toolChoice),
											Json.P("parallel_tool_calls", parallelToolCalls),
											Json.P("top_p", topP),
											Json.P("text_format", textFormat),
											Json.P("stream", streamCallback != null),
											Json.P("include_usage", includeUsage),
											Json.P("forward_events", responseEvent != null));
			return ReadCompletion(Send(request, cancellationToken, streamCallback, responseEvent));
		}
		internal List<string> GetModels(CancellationToken token){return Send(Json.ObjectBuilder(Json.P("list_models", true)), token).Select(item => item.AsString()).ToList();}
		private JsonNode Send(JsonObjectBuilder request, CancellationToken token, Action<string> text = null, Func<JsonNode, bool> response = null){
			token.ThrowIfCancellationRequested();
			var proxy = _baseUri.IsLoopback ? null : WebRequest.DefaultWebProxy?.GetProxy(_baseUri);
			request.Set("proxy", proxy == _baseUri ? "" : proxy?.AbsoluteUri ?? "");
			request.Set("base_url", _baseUri.AbsoluteUri);
			request.Set("api_key", _apiKey);
			request.Set("mode", (int)_mode);
			ExceptionDispatchInfo failure = null;
			NativeMethods.OutboundApiCallback callback = null;
			if(token.CanBeCanceled || text != null || response != null)
				callback = (kind, data, length, _) => {
					if(token.IsCancellationRequested || failure != null) return -1;
					try{
						switch(kind){
							case NativeMethods.OutboundApiEvent.Text:
								text?.Invoke(NativeMethods.ReadUtf8(data, checked((int)length.ToUInt64())));
								break;
							case NativeMethods.OutboundApiEvent.Response: return response?.Invoke(Json.Parse(NativeMethods.ReadUtf8(data, checked((int)length.ToUInt64())))) == true ? 1 : 0;
						}
						return 0;
					} catch(Exception ex){
						failure = ExceptionDispatchInfo.Capture(ex);
						return -1;
					}
				};
			var reply = NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.RequestOutboundApi(request.ToJson(), ref _chatFallback, callback, IntPtr.Zero));
			token.ThrowIfCancellationRequested();
			failure?.Throw();
			return ReadReply(reply);
		}
		private static JsonNode ReadReply(string json){
			var reply = Json.Parse(json);
			var message = reply.GetString("message");
			switch(reply.GetString("kind")){
				case null: return reply["result"];
				case "http": throw new RequestException(reply);
				case "timeout": throw new WebException(message, WebExceptionStatus.Timeout);
				case "transport": throw new WebException(message, WebExceptionStatus.ConnectFailure);
				case "cancelled": throw new OperationCanceledException();
				case "invalid_url": throw new InvalidOperationException(Resources.API_base_URL_is_not_configured_);
				case "empty_response": throw new InvalidOperationException(Resources.API_response_did_not_contain_any_message_);
				default: throw new InvalidOperationException(message);
			}
		}
		internal static JsonNode PrepareLocalHistory(JsonArrayBuilder history){return ReadReply(NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.PrepareLocalApiHistory(history.ToJson())));}
		internal static ChatCompletionResult ParseResponseBody(string body){return ReadCompletion(ReadReply(NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.ParseApiResponse(body))));}
		private static ChatCompletionResult ReadCompletion(JsonNode result){
			var calls = result["tool_calls"].Select(call => new ToolCall(call.GetString("id"), call.GetString("name"), call.GetString("arguments"))).ToList();
			return new ChatCompletionResult(result.GetString("content"),
											result.GetString("reasoning"),
											calls.Count == 0 ? null : calls,
											result.GetString("response_id"),
											result["output_items"],
											result.GetInt("total_tokens")){
				FinishReason = result.GetString("finish_reason"),
				Refusal = result.GetString("refusal"),
				IncompleteReason = result.GetString("incomplete_reason"),
				InputTokens = result.GetInt("input_tokens"),
				OutputTokens = result.GetInt("output_tokens")
			};
		}
		internal static JsonArrayBuilder ConvertChatMessagesToInput(JsonNode messages){
			if(!messages.IsArray) throw new InvalidOperationException("messages must be an array.");
			var items = Json.ArrayBuilder();
			foreach(var message in messages){
				var role = message.GetString("role");
				if(string.IsNullOrWhiteSpace(role)) throw new InvalidOperationException("Every message needs a role.");
				var content = ConvertChatContentToInput(message["content"], role == "assistant");
				if(role == "tool"){
					var id = message.GetString("tool_call_id");
					if(string.IsNullOrWhiteSpace(id)) throw new InvalidOperationException(Resources.Tool_call_output_requires_a_call_id_);
					items.Add(Json.Object(Json.P("type", "function_call_output"), Json.P("call_id", id), Json.P("output", content)));
					continue;
				}
				var calls = message["tool_calls"];
				if(!content.IsNull || calls.Count == 0) items.Add(Json.Object(Json.P("role", role), Json.P("content", content.IsNull ? Json.String("") : content)));
				foreach(var call in calls){
					var name = call["function"].GetString("name");
					var id = call.GetString("id");
					if(string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(id)) throw new InvalidOperationException("Each function call needs a name and ID.");
					items.Add(Json.Object(Json.P("type", "function_call"), Json.P("name", name), Json.P("call_id", id), Json.P("arguments", call["function"].GetString("arguments") ?? "")));
				}
			}
			return items;
		}
		private static JsonNode ConvertChatContentToInput(JsonNode content, bool assistant){
			if(!content.IsArray) return content;
			var parts = Json.ArrayBuilder();
			foreach(var part in content){
				var type = part.GetString("type");
				if(type == "text"){ parts.Add(Json.Object(Json.P("type", assistant ? "output_text" : "input_text"), Json.P("text", part["text"]))); } else if(type == "image_url"){
					var image = part["image_url"];
					var builder = Json.ObjectBuilder(Json.P("type", "input_image"), Json.P("image_url", image.GetString("url")));
					if(image["detail"].Exists) builder.Set("detail", image["detail"]);
					parts.Add(builder);
				} else{ parts.Add(part); }
			}
			return parts.ToNode();
		}
		internal static JsonNode BuildInputMessagePayload(ChatMessage message){
			var isToolRole = string.Equals(message.Role, "tool", StringComparison.OrdinalIgnoreCase);
			if(isToolRole){
				if(string.IsNullOrWhiteSpace(message.ToolCallId)) throw new InvalidOperationException(Resources.Tool_call_output_requires_a_call_id_);
				return Json.Object(Json.P("type", "function_call_output"), Json.P("call_id", message.ToolCallId), Json.P("output", message.Content ?? ""));
			}
			if(string.Equals(message.Role, "user", StringComparison.OrdinalIgnoreCase)){
				var visionContent = MarkdownImages.BuildResponsesContent(message.Content ?? "", out var hasImages);
				if(hasImages) return Json.Object(Json.P("role", message.Role), Json.P("content", visionContent));
			}
			return Json.Object(Json.P("role", message.Role), Json.P("content", message.Content ?? ""));
		}
		internal static JsonArrayBuilder BuildInputItems(IEnumerable<ChatMessage> messages){
			if(messages == null) return Json.ArrayBuilder();
			var items = Json.ArrayBuilder();
			foreach(var message in messages.Where(message => message != null)){
				if(message.OutputItems.IsArray && message.OutputItems.Count > 0){
					foreach(var item in message.OutputItems) items.Add(item);
					continue;
				}
				var hasToolCalls = message.ToolCalls != null && message.ToolCalls.Count > 0;
				var hasContent = !string.IsNullOrWhiteSpace(message.Content);
				var isToolRole = string.Equals(message.Role, "tool", StringComparison.OrdinalIgnoreCase);
				if(isToolRole || hasContent || !hasToolCalls) items.Add(BuildInputMessagePayload(message));
				if(message.ToolCalls == null) continue;
				foreach(var toolCall in message.ToolCalls){
					if(toolCall == null) continue;
					if(string.IsNullOrWhiteSpace(toolCall.Id) || string.IsNullOrWhiteSpace(toolCall.Name)) continue;
					var toolItem = Json.Object(Json.P("type", "function_call"), Json.P("call_id", toolCall.Id), Json.P("name", toolCall.Name), Json.P("arguments", toolCall.Arguments ?? ""));
					items.Add(toolItem);
				}
			}
			return items;
		}
		internal static void AppendOutputItems(JsonArrayBuilder history, ChatCompletionResult result){
			if(result.OutputItems.IsArray && result.OutputItems.Count > 0){
				foreach(var item in result.OutputItems)
					if(!result.Incomplete || (item.GetString("type") != "function_call" && item.GetString("type") != "custom_tool_call"))
						history.Add(item);
				return;
			}
			if(!string.IsNullOrWhiteSpace(result.Content) || result.ToolCalls?.Count > 0)
				foreach(var item in BuildInputItems(new[]{ new ChatMessage("assistant", result.Content ?? ""){ ToolCalls = result.ToolCalls } }))
					history.Add(item);
		}
		internal static void ShowApiClientError(string action, Exception exception){
			var detail = exception.Message;
			if(exception is RequestException request)
				switch(request.StatusCode){
					case 401:
					case 403:
						detail = Resources.Authentication_failed;
						break;
					case 404 when request.EndpointUnavailable:
						detail = Resources.API_endpoint_not_found;
						break;
					case 429:
						detail = Resources.Rate_limit_exceeded;
						break;
					case 500:
					case 502:
					case 503:
						detail = Resources.The_API_server_encountered_an_error;
						break;
				}
			else if(exception is WebException web) detail = web.Status == WebExceptionStatus.Timeout ? Resources.The_API_request_timed_out : Resources.Unable_to_connect_to_the_API_server;
			if(!string.Equals(detail, exception.Message, StringComparison.Ordinal)) detail += "\r\n\r\n" + exception.Message;
			Program.MainForm.ShowError(action, detail, false);
		}
		internal sealed class RequestException : InvalidOperationException{
			internal RequestException(JsonNode error) : base(string.Format(Resources.API_error___0_____1_, error.GetInt("status"), error.GetString("body"))){
				StatusCode = error.GetInt("status") ?? 502;
				Code = error.GetString("code");
				Parameter = error.GetString("parameter");
				UpstreamMessage = error.GetString("message");
				EndpointUnavailable = error.GetBool("endpoint_unavailable") == true;
			}
			internal int StatusCode{get;}
			internal bool EndpointUnavailable{get;}
			internal string Code{get;}
			internal string Parameter{get;}
			internal string UpstreamMessage{get;}
		}
		internal sealed class ChatMessage{
			public string Content;
			public JsonNode OutputItems;
			public string Role;
			public string ToolCallId;
			public List<ToolCall> ToolCalls;
			public ChatMessage(string role, string content){
				Role = role;
				Content = content;
			}
		}
		[DataContract]
		internal sealed class ToolCall{
			[DataMember(Name = "arguments")] public string Arguments;
			[DataMember(Name = "id")] public string Id;
			[DataMember(Name = "name")] public string Name;
			public ToolCall(string id, string name, string arguments){
				Id = id;
				Name = name;
				Arguments = arguments;
			}
		}
		internal sealed class ChatCompletionResult{
			public string Content;
			public string FinishReason;
			public string IncompleteReason;
			public int? InputTokens;
			public JsonNode OutputItems;
			public int? OutputTokens;
			public string Reasoning;
			public string Refusal;
			public string ResponseId;
			public List<ToolCall> ToolCalls;
			public int? TotalTokens;
			public ChatCompletionResult(string content, string reasoning, List<ToolCall> toolCalls, string responseId, JsonNode outputItems, int? totalTokens = null){
				Content = content;
				Reasoning = reasoning;
				ToolCalls = toolCalls;
				ResponseId = responseId;
				OutputItems = outputItems;
				TotalTokens = totalTokens;
			}
			internal bool Incomplete => IncompleteReason != null || FinishReason == "length" || FinishReason == "content_filter";
		}
	}
}