using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using LMStud;
using LMStud.Properties;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace LM_Stud.Tests{
	[TestClass]
	[DoNotParallelize]
	public class ApplicationWorkflowTests{
		private const int TimeoutMs = 15000;
		private const string Slot = "workflow-chat";
		private static Form1 _form;
		private static Thread _ui;
		private static MessageBoxIcon _downloadNotice;
		private static string _downloadMessage;
		private static LoopbackServer _upstream;
		private static string _profile;
		private static string _models;
		private static string _files;
		private static ManualResetEventSlim _shown;
		private static volatile Exception _uiError;
		[ClassInitialize]
		public static void Start(TestContext context){
			_profile = Path.Combine(Path.GetTempPath(), "lmstud-workflows-" + Guid.NewGuid().ToString("N"));
			_models = Path.Combine(_profile, "models");
			_files = Path.Combine(_profile, "files");
			Directory.CreateDirectory(_models);
			Directory.CreateDirectory(_files);
			_upstream = new LoopbackServer();
			var slot = Json.Object(Json.P("Name", Slot), Json.P("Source", "Api"), Json.P("Use", "Chat,Server"), Json.P("ApiBaseUrl", _upstream.Url), Json.P("ApiModel", "workflow-model"));
			File.WriteAllText(Path.Combine(_profile, "ModelSlots.json"), Json.Object(Json.P("ActiveChatSlot", Slot), Json.P("Slots", Json.Array(slot))).ToJson());
			var settings = Settings.Default;
			settings.ModelsDir = _models;
			settings.LoadAuto = false;
			settings.LastModel = "";
			settings.Speak = false;
			settings.APIServerEnable = false;
			settings.FileBaseDir = _files;
			settings.FileListEnable = settings.FileReadEnable = true;
			settings.FileCreateEnable = settings.FileWriteEnable = settings.CMDToolEnable = false;
			settings.GoogleSearchEnable = settings.WebpageFetchEnable = settings.DateTimeEnable = false;
			_shown = new ManualResetEventSlim();
			_ui = new Thread(() => {
				try{
					Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException, true);
					Application.EnableVisualStyles();
					Application.SetCompatibleTextRenderingDefault(false);
					using(var form = new Form1(_profile, _upstream.Url, (message, icon) => {
						_downloadMessage = message;
						_downloadNotice = icon;
					})){
						Program.MainForm = _form = form;
						form.Shown += (sender, args) => _shown.Set();
						Application.Run(form);
					}
				} catch(Exception ex){
					_uiError = ex;
					_shown.Set();
				}
			}){ IsBackground = true };
			_ui.SetApartmentState(ApartmentState.STA);
			_ui.Start();
			Assert.IsTrue(_shown.Wait(TimeoutMs), "The application window did not open.");
			Assert.IsNull(_uiError, _uiError?.ToString());
			Assert.IsTrue(_form.PopulateLock.Wait(TimeoutMs), "The initial model scan did not finish.");
			_form.PopulateLock.Release();
		}
		[ClassCleanup]
		public static void Stop(){
			try{
				if(_form != null && !_form.IsDisposed)
					_form.BeginInvoke(new MethodInvoker(() => {
						CloseDialog();
						_form.BeginInvoke(new MethodInvoker(_form.Close));
					}));
				Assert.IsTrue(_ui == null || _ui.Join(TimeoutMs), "The form did not close.");
				_shown?.Dispose();
			} finally{
				Program.MainForm = null;
				_upstream?.Dispose();
				Settings.Default.Reload();
				if(Directory.Exists(_profile)) Directory.Delete(_profile, true);
			}
		}
		[TestInitialize]
		public void ResetConversation(){
			_upstream.Error = null;
			WaitFor(ChatIsIdle, "the previous chat action to finish");
			OnForm(() => {
				Control<TabControl>("tabControlMain").SelectTab("tabPageChat");
				_form.textInput.Clear();
				_form.checkStream.Checked = true;
				_form.checkMarkdown.Checked = true;
				_form.butReset.PerformClick();
			});
			WaitFor(() => ChatIsIdle() && _form.ChatMessages.Count == 0, "chat reset");
		}
		[TestCleanup]
		public void CloseTestDialog(){
			if(_uiError == null && !_form.IsDisposed) OnForm(CloseDialog);
		}
		[TestMethod]
		public void OutboundClientDiscoversModelsAndRemembersFallback(){
			using(var deadline = new CancellationTokenSource(TimeoutMs)){
				var probes = 0;
				var chats = 0;
				_upstream.Handle = context => {
					Assert.AreEqual("Bearer workflow-key", context.Request.Headers["Authorization"]);
					Assert.AreEqual("fixture", context.Request.QueryString["api-version"]);
					switch(context.Request.Url.AbsolutePath){
						case "/gateway/models":
							Assert.AreEqual("GET", context.Request.HttpMethod);
							Reply(context, Json.Parse("{\"data\":[{\"id\":\"workflow-model\"},{\"id\":\"\"},{}]}"));
							return;
						case "/gateway/responses":
							Interlocked.Increment(ref probes);
							var request = ReadRequest(context);
							if(request["tools"].Count > 0){
								Assert.AreEqual("web_search", request["tools"][0].GetString("type"));
								Reply(context, Message("Search result"));
							} else{
								context.Response.StatusCode = 404;
								var code = request.GetString("model") == "missing" ? "model_not_found" : "route_not_found";
								Reply(context, Json.Parse("{\"error\":{\"code\":\"" + code + "\",\"message\":\"Fixture error\",\"param\":\"model\"}}"));
							}
							return;
						case "/gateway/chat/completions":
							Interlocked.Increment(ref chats);
							var chat = ReadRequest(context);
							Assert.AreEqual("system", chat["messages"][0].GetString("role"));
							Assert.AreEqual("image_url", chat["messages"][1]["content"][1].GetString("type"));
							Assert.AreEqual("low", chat["messages"][1]["content"][1]["image_url"].GetString("detail"));
							Assert.AreEqual("fixture", chat["response_format"]["json_schema"].GetString("name"));
							context.Response.ContentType = "text/event-stream";
							context.Response.SendChunked = true;
							WriteSse(context.Response,
									"{\"choices\":[{\"delta\":{\"content\":\"Hello \\u03bb\",\"reasoning_content\":\"Think\",\"tool_calls\":[{\"index\":0,\"id\":\"call_1\",\"function\":{\"name\":\"lookup\",\"arguments\":\"{\"}}]}}]}");
							WriteSse(context.Response,
									"{\"choices\":[{\"delta\":{\"tool_calls\":[{\"index\":0,\"function\":{\"arguments\":\"}\"}}]},\"finish_reason\":\"tool_calls\"}],\"usage\":{\"input_tokens\":\"bad\",\"prompt_tokens\":7,\"completion_tokens\":4,\"total_tokens\":11}}");
							WriteSse(context.Response, "[DONE]");
							return;
						default:
							Assert.Fail("Unexpected route " + context.Request.RawUrl);
							return;
					}
				};
				var url = _upstream.Url + "/gateway/?api-version=fixture#ignored";
				var client = new APIClient(url, " workflow-key ", "workflow-model", false, "Fixture instructions.");
				CollectionAssert.AreEqual(new[]{ "workflow-model" }, client.GetModels(deadline.Token));
				var history = Json.ArrayBuilder();
				history.Add(Json.Parse("{\"role\":\"user\",\"content\":[{\"type\":\"input_text\",\"text\":\"Look\"},{\"type\":\"input_image\",\"image_url\":\"data:image/png;base64,eA==\",\"detail\":\"low\"}]}"));
				var format = Json.Parse("{\"type\":\"json_schema\",\"name\":\"fixture\",\"schema\":{\"type\":\"object\"}}");
				for(var turn = 0; turn < 2; ++turn){
					var shown = new StringBuilder();
					var result = client.CreateChatCompletion(history, null, 20, null, null, deadline.Token, text => shown.Append(text), textFormat: format);
					Assert.AreEqual("Hello \u03bb", shown.ToString());
					Assert.AreEqual(shown.ToString(), result.Content);
					Assert.AreEqual("Think", result.Reasoning);
					Assert.AreEqual(7, result.InputTokens);
					Assert.AreEqual(11, result.TotalTokens);
					Assert.AreEqual("{}", result.ToolCalls.Single().Arguments);
				}
				Assert.AreEqual(1, Volatile.Read(ref probes));
				Assert.AreEqual(2, Volatile.Read(ref chats));
				var search = client.CreateChatCompletion(history, null, null, "[{\"type\":\"web_search\"}]", null, deadline.Token);
				Assert.AreEqual("Search result", search.Content);
				var missing = new APIClient(url, "workflow-key", "missing", false);
				var error = Assert.ThrowsExactly<APIClient.RequestException>(() => missing.CreateChatCompletion(history, null, null, null, null, deadline.Token));
				Assert.AreEqual(404, error.StatusCode);
				Assert.AreEqual("model_not_found", error.Code);
				Assert.AreEqual("model", error.Parameter);
				Assert.IsFalse(error.EndpointUnavailable);
				Assert.AreEqual(3, Volatile.Read(ref probes));
				Assert.AreEqual(2, Volatile.Read(ref chats));
				Assert.IsNull(_upstream.Error, _upstream.Error?.ToString());
			}
		}
		[TestMethod]
		public void ARemoteModelSlotRunsAsAStreamingTool(){
			var tool = new ModelSlot{
				Name = "workflow-remote-tool",
				Use = ModelSlotUse.Tool,
				Source = ModelSlotSource.Api,
				ApiBaseUrl = _upstream.Url + "/tool/responses/",
				ApiModel = "provider/gpt-6.2",
				ApiReasoningEffort = 1,
				ApiReasoningSummary = 2
			};
			_upstream.Handle = context => {
				Assert.AreEqual("/tool/responses", context.Request.Url.AbsolutePath);
				var request = ReadRequest(context);
				Assert.AreEqual("Tool instructions", request.GetString("instructions"));
				Assert.AreEqual("Tool prompt", request["input"][0].GetString("content"));
				Assert.AreEqual(19, request.GetInt("max_output_tokens"));
				Assert.AreEqual("low", request["reasoning"].GetString("effort"));
				Assert.AreEqual("concise", request["reasoning"].GetString("summary"));
				Assert.IsFalse(request["temperature"].Exists);
				context.Response.ContentType = "text/event-stream";
				context.Response.SendChunked = true;
				WriteEvent(context.Response, "Tool output");
				WriteSse(context.Response, "{\"type\":\"response.completed\",\"response\":{\"usage\":{\"total_tokens\":13}}}");
			};
			OnForm(() => ModelSlotManager.AddOrUpdate(tool));
			try{
				var shown = new StringBuilder();
				var call = new APIClient.ToolCall("call_1", ModelSlotManager.BuildToolName(tool.Name), "{\"prompt\":\"Tool prompt\",\"instructions\":\"Tool instructions\",\"max_tokens\":19}");
				Assert.IsTrue(ModelSlotManager.TryExecuteToolCall(call, Slot, text => shown.Append(text), out var response));
				Assert.IsNull(_upstream.Error, _upstream.Error?.ToString());
				var result = Json.Parse(response);
				Assert.AreEqual("api", result.GetString("source"), response);
				Assert.AreEqual("Tool output", result.GetString("content"));
				Assert.AreEqual("Tool output", shown.ToString());
				Assert.AreEqual(13, result.GetInt("total_tokens"));
			} finally{ OnForm(() => ModelSlotManager.Remove(tool.Name)); }
		}
		[TestMethod]
		public void NativeApiDecoderReadsProviderReplyFormats(){
			const string arguments = "{\"city\":\"Sydney\"}";
			var anthropic = APIClient.ParseResponseBody("{\"id\":\"anthropic\",\"content\":[{\"type\":\"thinking\",\"text\":\"Plan\"},{\"type\":\"text\",\"text\":\"Reply\"},"
														+ "{\"type\":\"tool_use\",\"id\":\"call_1\",\"name\":\"lookup\",\"input\":"
														+ arguments
														+ "}]}");
			var ollama = APIClient.ParseResponseBody("{\"id\":\"ollama\",\"message\":{\"content\":\"Reply\",\"tool_calls\":[{\"id\":\"call_1\","
													+ "\"function\":{\"name\":\"lookup\",\"arguments\":"
													+ arguments
													+ "}}]}}");
			var gemini = APIClient.ParseResponseBody("{\"id\":\"gemini\",\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"Reply\"}],\"tool_calls\":[{"
													+ "\"id\":\"call_1\",\"function\":{\"name\":\"lookup\",\"arguments\":"
													+ arguments
													+ "}}]}}]}");
			Assert.AreEqual("Plan", anthropic.Reasoning);
			foreach(var reply in new[]{ anthropic, ollama, gemini }){
				Assert.AreEqual("Reply", reply.Content);
				Assert.AreEqual("lookup", reply.ToolCalls.Single().Name);
				Assert.AreEqual(arguments, reply.ToolCalls.Single().Arguments);
			}
		}
		[TestMethod]
		public void NativeApiDecoderValidatesJsonAndPreservesToolArguments(){
			var reply = APIClient.ParseResponseBody("{\"CONTENT\":[{\"type\":\"text\",\"text\":\"\\uD83D\\uDE80\"},"
													+ "{\"type\":\"tool_use\",\"id\":\"call_1\",\"name\":\"lookup\",\"input\":{\"z\":18446744073709551615,\"a\":true}}]}");
			Assert.AreEqual("\U0001F680", reply.Content);
			Assert.AreEqual("{\"z\":18446744073709551615,\"a\":true}", reply.ToolCalls.Single().Arguments);
			const string prefix = "{\"content\":[{\"type\":\"text\",\"text\":\"Reply\"}],\"extra\":";
			foreach(var invalid in new[]{ "1e400}", "[0,]}", "\"\\q\"}" }){
				var error = Assert.ThrowsExactly<InvalidOperationException>(() => APIClient.ParseResponseBody(prefix + invalid));
				Assert.AreEqual("Invalid JSON.", error.Message);
			}
		}
		[TestMethod]
		public void StreamEditRegenerateAndReopenAConversation(){
			const string original = "Original question";
			const string edited = "Corrected question";
			using(var continueStream = new ManualResetEventSlim()){
				_upstream.Handle = context => {
					var input = ReadRequest(context)["input"];
					var question = input.Last(item => item.GetString("role") == "user").GetString("content");
					if(question == original){
						context.Response.ContentType = "text/event-stream";
						context.Response.SendChunked = true;
						WriteEvent(context.Response, "**First**");
						if(!continueStream.Wait(TimeoutMs)) throw new TimeoutException("The first delta never appeared in chat.");
						WriteEvent(context.Response, " reply");
						WriteSse(context.Response, Json.Object(Json.P("type", "response.completed"), Json.P("response", Message("**First** reply"))).ToJson());
						return;
					}
					if(question == edited){
						var item = Json.Object(Json.P("type", "reasoning"), Json.P("id", "rs_regenerated"), Json.P("encrypted_content", "test-state"), Json.P("summary", Json.Array()));
						Reply(context, Json.Object(Json.P("output", Json.Array(item, Message("Regenerated answer")["output"][0]))));
						return;
					}
					CollectionAssert.AreEqual(new[]{ edited, "Regenerated answer", "Continue the saved chat" },
											input.Where(item => item["role"].Exists).Select(item => item["content"].IsString ? item.GetString("content") : item["content"][0].GetString("text"))
												.ToArray(),
											"The reopened conversation must reach the model.");
					Assert.AreEqual("test-state", input.Single(item => item.GetString("id") == "rs_regenerated").GetString("encrypted_content"));
					Reply(context, Message("Continued from saved history"));
				};
				Send(original);
				try{ WaitFor(() => Generation.Generating && VisibleReply() == "First", "the live streamed reply"); } finally{ continueStream.Set(); }
				WaitForReply("First reply");
			}
			OnForm(() => {
				ClickChatAction(2);
				var editor = Control<RichTextBox>("chatMessageEditor");
				Assert.IsTrue(editor.Visible);
				editor.Text = "Discard this edit";
				ClickChatAction(2);
				ClickChatAction(2);
				Assert.AreEqual(original, editor.Text);
				editor.Text = edited;
				ClickChatAction(3);
			});
			WaitFor(() => ChatIsIdle() && _form.ChatMessages[0].Message == edited, "the applied edit");
			OnForm(() => ClickChatAction(3));
			WaitForReply("Regenerated answer");
			var path = Path.Combine(_profile, "conversation.lmchat");
			OnForm(() => {
				_form.textInput.Text = "Unsent draft";
				_form.ExportChatArchive(path);
			});
			WaitFor(() => ChatIsIdle() && File.Exists(path), "the exported chat");
			ResetConversation();
			OnForm(() => _form.RestoreChatArchive(path));
			WaitFor(() => ChatIsIdle() && _form.textInput.Text == "Unsent draft" && VisibleReply() == "Regenerated answer", "the restored chat and draft");
			Send("Continue the saved chat");
			WaitForReply("Continued from saved history");
		}
		[TestMethod]
		public void CompactedReasoningSurvivesArchiveAndStaysOutOfReplayedContext(){
			var path = Path.Combine(_profile, "compacted-reasoning.lmchat");
			var archive = new ChatArchive{
				Messages = new List<ChatArchive.Message>{
					new ChatArchive.Message{ Role = MessageRole.User, Text = "Question" },
					new ChatArchive.Message{ Role = MessageRole.Assistant, Text = "Answer", Reasoning = "Earlier reasoning", ReasoningCompacted = true, ShowReasoning = true },
					new ChatArchive.Message{ Role = MessageRole.User, Text = "Follow-up" },
					new ChatArchive.Message{ Role = MessageRole.Assistant, Text = "New answer", Reasoning = "New reasoning" }
				}
			};
			archive.Write(path);
			OnForm(() => _form.RestoreChatArchive(path));
			WaitFor(() => ChatIsIdle() && _form.ChatMessages.Count == 4, "the compacted chat to restore");
			OnForm(() => {
				Assert.AreEqual("Earlier reasoning", _form.ChatMessages[1].DisplayText);
				var snapshots = NativeChat.CaptureMessages(_form.ChatMessages);
				snapshots[1] = snapshots[1].WithText("Edited reasoning", "Answer");
				var replay = Json.Parse(NativeChat.BuildMessagesJson(snapshots));
				Assert.IsFalse(replay[1]["reasoning_content"].Exists);
				Assert.AreEqual("Answer", replay[1].GetString("content"));
				Assert.AreEqual("New reasoning", replay[3].GetString("reasoning_content"));
			});
		}
		[TestMethod]
		public void VirtualChatScrollsThroughLongHistoryAndOneTallMessage(){
			var code = string.Join("\n", Enumerable.Range(0, 4600).Select(index => "line " + index));
			ChatMessage first = null, tall = null, tail = null;
			OnForm(() => {
				var view = _form.panelChat;
				view.WordWrap = true;
				view.AutoScrollEnable = true;
				first = _form.AddMessage(MessageRole.User, "", "First [message](https://example.invalid)");
				for(var i = 0; i < 1600; i++) _form.AddMessage(MessageRole.User, "", "Message " + i);
				tall = _form.AddMessage(MessageRole.Assistant, "", "```\n" + code + "\n```");
				tail = _form.AddMessage(MessageRole.Assistant, "", "At the bottom");
			});
			WaitFor(() => _form.panelChat.ScrollOffset > short.MaxValue && VisibleReply() == "At the bottom", "the end of the long transcript");
			OnForm(() => {
				Assert.AreEqual(2, _form.panelChat.Controls.Count, "The transcript should only need its scrollbar and editor.");
				PressChatKey(Keys.PageUp);
			});
			WaitFor(() => _form.panelChat.ScrollOffset > short.MaxValue && _form.panelChat.GetVisiblePlainText(tall)?.EndsWith("line 4599", StringComparison.Ordinal) == true && VisibleReply() == null,
					"the lower part of a single tall message");
			OnForm(() => NativeMethods.SendMessage(_form.panelChat.Handle, 0x0115, (IntPtr)6, Control<VScrollBar>("chatScrollBar").Handle));
			WaitFor(() => _form.panelChat.ScrollOffset == 0 && _form.panelChat.GetVisiblePlainText(first) == "First message", "the first message");
			OnForm(() => tail.UpdateText("", "More streamed text"));
			WaitFor(() => tail.MeasuredLayout >= 0, "remeasurement of the streaming reply");
			Assert.AreEqual(0L, OnForm(() => _form.panelChat.ScrollOffset), "Streaming should keep the older messages in view.");
			OnForm(() => PressChatKey(Keys.End));
			WaitForReply("More streamed text");
		}
		[TestMethod]
		public void ChatFindsAndInspectsAFileThroughItsTools(){
			const string name = "\u6587\u4ef6 sample.txt";
			File.WriteAllText(Path.Combine(_files, name), "one\r\n\r\nlast");
			_upstream.Handle = context => {
				var results = ReadRequest(context)["input"].Where(item => item.GetString("type") == "function_call_output").ToArray();
				if(results.Length == 0){ Reply(context, ToolCall("list", "list_directory", Json.Object(Json.P("path", ".")))); } else if(results.Length == 1){
					var listing = results[0].GetString("output");
					Assert.IsTrue(Json.Parse(listing)["entries"].Any(item => item.AsString() == name), listing);
					Reply(context, ToolCall("inspect", "get_file_info", Json.Object(Json.P("path", name))));
				} else{
					var info = Json.Parse(results.Last().GetString("output"));
					Assert.AreEqual(3, info["text"].GetInt("line_count"));
					Reply(context, Message("The file has 3 lines."));
				}
			};
			Send("Find the sample file and tell me how many lines it has.");
			WaitForReply("The file has 3 lines.");
			Assert.AreEqual(2, OnForm(() => _form.ChatMessages.Count(message => message.Role == MessageRole.Tool)));
		}
		[TestMethod]
		public void TheSlotsEditorConnectsAndUsesMcpToolsAcrossProtocolVersions(){
			const string legacyName = "workflow";
			const string modernName = "workflow_pages";
			const string legacyVersion = "2025-06-18";
			const string modernVersion = "2026-07-28";
			const string pagedTool = "mcp_workflow_pages_echo";
			const string failureTool = "mcp_workflow_structured_error";
			const string greeting = "\u4e2d ";
			using(var legacy = new LoopbackServer()){
				using(var modern = new LoopbackServer(true)){
					using(var allowConnection = new ManualResetEventSlim()){
						using(var releaseReply = new ManualResetEventSlim()){
							using(var releaseChange = new ManualResetEventSlim()){
								var legacySessions = 0;
								var closedSessions = 0;
								var extraLegacyTool = 0;
								var failLegacyRefresh = 0;
								var expireNext = 0;
								var expiredCalls = 0;
								var changed = 0;
								var subscriptions = 0;
								legacy.Handle = context => {
									if(context.Request.HttpMethod == "DELETE"){
										Assert.AreEqual(legacyVersion, context.Request.Headers["MCP-Protocol-Version"]);
										Assert.AreEqual("workflow-" + legacySessions, context.Request.Headers["MCP-Session-Id"]);
										Interlocked.Increment(ref closedSessions);
										context.Response.StatusCode = 204;
										return;
									}
									var request = ReadRequest(context);
									var method = request.GetString("method");
									if(method == "server/discover"){
										Assert.IsTrue(allowConnection.Wait(TimeoutMs));
										context.Response.StatusCode = 400;
										return;
									}
									if(method == "initialize"){
										context.Response.Headers["MCP-Session-Id"] = "workflow-" + ++legacySessions;
										Reply(context,
											RpcResult(request,
													Json.Object(Json.P("protocolVersion", legacyVersion),
																Json.P("serverInfo", Json.Object(Json.P("name", "Legacy workflow"))),
																Json.P("capabilities", McpToolCapability(false)))));
										return;
									}
									Assert.AreEqual(legacyVersion, context.Request.Headers["MCP-Protocol-Version"]);
									Assert.AreEqual("workflow-" + legacySessions, context.Request.Headers["MCP-Session-Id"]);
									switch(method){
										case "notifications/initialized":
											context.Response.StatusCode = 202;
											break;
										case "tools/list":
											if(Interlocked.Exchange(ref failLegacyRefresh, 0) == 1){
												context.Response.StatusCode = 503;
												break;
											}
											var cursor = request["params"].GetString("cursor");
											if(cursor == null){
												Reply(context, RpcResult(request, Json.Object(Json.P("tools", Json.Array(McpTool("pages_echo"))), Json.P("nextCursor", "next"))));
											} else{
												Assert.AreEqual("next", cursor);
												var tail = Json.ArrayBuilder();
												tail.Add(McpTool("structured_error"));
												if(Volatile.Read(ref extraLegacyTool) != 0) tail.Add(McpTool("refreshed"));
												Reply(context, RpcResult(request, Json.Object(Json.P("tools", tail.ToNode()))));
											}
											break;
										case "tools/call":
											if(Interlocked.Exchange(ref expireNext, 0) == 1){
												Interlocked.Increment(ref expiredCalls);
												context.Response.StatusCode = 404;
											} else if(request["params"].GetString("name") == "pages_echo"){
												context.Response.ContentType = "text/event-stream";
												context.Response.SendChunked = true;
												WriteSse(context.Response, "{\"jsonrpc\":\"2.0\",\"method\":\"notifications/progress\",\"params\":{\"progressToken\":1,\"progress\":1}}");
												WriteSse(context.Response, RpcResult(request, McpTextResult("Legacy SSE worked")).ToJson());
												Assert.IsTrue(releaseReply.Wait(TimeoutMs), "The form did not finish the tool call while the stream stayed open.");
											} else{
												Assert.AreEqual("structured_error", request["params"].GetString("name"));
												Reply(context, RpcResult(request, Json.Object(Json.P("isError", true), Json.P("structuredContent", Json.Object(Json.P("message", "Workflow error"))))));
											}
											break;
										default:
											Assert.Fail(method);
											break;
									}
								};
								modern.Handle = context => {
									var request = ReadRequest(context);
									var method = request.GetString("method");
									Assert.AreEqual(modernVersion, context.Request.Headers["MCP-Protocol-Version"]);
									Assert.AreEqual(method, context.Request.Headers["Mcp-Method"]);
									Assert.AreEqual(modernVersion, request["params"]["_meta"].GetString("io.modelcontextprotocol/protocolVersion"));
									Assert.IsNull(context.Request.Headers["MCP-Session-Id"]);
									switch(method){
										case "server/discover":
											Reply(context, RpcResult(request, Json.Object(Json.P("supportedVersions", Json.Array(modernVersion)), Json.P("capabilities", McpToolCapability(true)))));
											break;
										case "tools/list":
											var fields = Json.Object(Json.P("text", Json.Object(Json.P("type", "string"), Json.P("x-mcp-header", "Greeting"))));
											var schema = Json.Object(Json.P("type", "object"),
																	Json.P("properties", Json.Object(Json.P("input", Json.Object(Json.P("type", "object"), Json.P("properties", fields))))));
											Reply(context, RpcResult(request, Json.Object(Json.P("tools", Json.Array(McpTool(Volatile.Read(ref changed) == 0 ? "echo" : "new_echo", schema))))));
											break;
										case "subscriptions/listen":
											if(Interlocked.Increment(ref subscriptions) > 1){
												context.Response.StatusCode = 405;
												break;
											}
											Assert.AreEqual(true, request["params"]["notifications"].GetBool("toolsListChanged"));
											context.Response.ContentType = "text/event-stream";
											context.Response.SendChunked = true;
											var meta = Json.Object(Json.P("io.modelcontextprotocol/subscriptionId", request["id"]));
											var filter = Json.Object(Json.P("toolsListChanged", true));
											WriteSse(context.Response, McpNotification("notifications/subscriptions/acknowledged", Json.P("_meta", meta), Json.P("notifications", filter)).ToJson());
											Assert.IsTrue(releaseChange.Wait(TimeoutMs));
											if(Volatile.Read(ref changed) != 0) WriteSse(context.Response, McpNotification("notifications/tools/list_changed", Json.P("_meta", meta)).ToJson());
											break;
										case "tools/call":
											Assert.AreEqual("echo", context.Request.Headers["Mcp-Name"]);
											Assert.AreEqual("=?base64?" + Convert.ToBase64String(Encoding.UTF8.GetBytes(greeting)) + "?=", context.Request.Headers["Mcp-Param-Greeting"]);
											Assert.AreEqual(greeting, request["params"]["arguments"]["input"].GetString("text"));
											Reply(context, RpcResult(request, McpTextResult("Modern tool worked")));
											break;
										default:
											Assert.Fail(method);
											break;
									}
								};
								try{
									SaveStdioSettingsThroughSlots();
									AddMcpSlot(legacyName, legacy.Url);
									OnForm(() => {
										Assert.IsTrue(Control<TextBox>("textSlotsEditMcpUrl").Visible);
										Assert.IsTrue(Control<TextBox>("textSlotsEditMcpHeader").UseSystemPasswordChar);
										Assert.IsFalse(Control<TextBox>("textSlotsEditMcpCommand").Visible);
									});
									allowConnection.Set();
									WaitFor(() => VisibleMcpTools().Contains(failureTool) && Control<Button>("butRefreshMcpTools").Enabled, "both pages of legacy MCP tools in Slots");
									OnForm(() => {
										StringAssert.Contains(Control<Label>("labelMcpStatus").Text, legacyVersion);
										var endpoint = Control<TextBox>("textSlotsEditMcpUrl");
										endpoint.Text = legacy.Url + "/draft";
										Assert.IsFalse(Control<Button>("butLoadSlot").Enabled);
										Assert.IsFalse(Control<Button>("butRefreshMcpTools").Enabled);
										endpoint.Text = legacy.Url;
										Interlocked.Exchange(ref extraLegacyTool, 1);
										Control<Button>("butRefreshMcpTools").PerformClick();
									});
									WaitFor(() => VisibleMcpTools().Contains("mcp_workflow_refreshed") && Control<Button>("butRefreshMcpTools").Enabled, "a manually refreshed tool list");
									OnForm(() => {
										Interlocked.Exchange(ref failLegacyRefresh, 1);
										Control<Button>("butRefreshMcpTools").PerformClick();
									});
									WaitFor(() => Control<Label>("labelMcpStatus").Text.Contains("503") && VisibleMcpTools().Contains(failureTool), "an inline refresh error with the last tool list");
									AddMcpSlot(modernName, modern.Url);
									WaitFor(() => VisibleMcpTools().Length == 1 && Control<Button>("butRefreshMcpTools").Enabled && Volatile.Read(ref subscriptions) > 0,
											"stateless MCP tools and notifications");
									var modernTool = OnForm(() => {
										StringAssert.Contains(Control<Label>("labelMcpStatus").Text, modernVersion);
										return VisibleMcpTools().Single();
									});
									Assert.AreNotEqual(pagedTool, modernTool);
									_upstream.Handle = context => {
										var request = ReadRequest(context);
										var results = request["input"].Where(item => item.GetString("type") == "function_call_output").ToArray();
										switch(results.Length){
											case 0:
												foreach(var name in new[]{ pagedTool, failureTool, modernTool }) Assert.IsTrue(request["tools"].Any(tool => tool.GetString("name") == name), name);
												Reply(context, ToolCall("legacy", pagedTool, Json.Object()));
												break;
											case 1:
												Assert.AreEqual("Legacy SSE worked", results[0].GetString("output"));
												releaseReply.Set();
												Reply(context, ToolCall("error", failureTool, Json.Object()));
												break;
											case 2:
												var error = Json.Parse(results[1].GetString("output"));
												Assert.AreEqual(true, error.GetBool("isError"));
												Assert.AreEqual("Workflow error", error["structuredContent"].GetString("message"));
												Reply(context, ToolCall("modern", modernTool, Json.Object(Json.P("input", Json.Object(Json.P("text", greeting))))));
												break;
											default:
												Assert.AreEqual("Modern tool worked", results[2].GetString("output"), modern.Error?.ToString());
												Reply(context, Message("Both MCP servers worked."));
												break;
										}
									};
									OnForm(() => Control<TabControl>("tabControlMain").SelectTab("tabPageChat"));
									Send("Check both MCP servers");
									WaitForReply("Both MCP servers worked.");
									Interlocked.Exchange(ref changed, 1);
									releaseChange.Set();
									WaitFor(() => VisibleMcpTools().Length == 1 && VisibleMcpTools()[0] != modernTool, "tool discovery after a change notification");
									var available = Tools.BuildApiToolsJson(Slot);
									Assert.IsFalse(available.Contains("\"name\":\"" + modernTool + "\""));
									StringAssert.Contains(available, OnForm(() => VisibleMcpTools().Single()));
									Interlocked.Exchange(ref expireNext, 1);
									var retry = Tools.ExecuteToolCall(new APIClient.ToolCall("expired", failureTool, "{}"), Slot);
									StringAssert.Contains(retry, "reconnected");
									Assert.AreEqual(1, Volatile.Read(ref expiredCalls), "A failed call must never be repeated on a fresh session.");
									Assert.AreEqual(2, legacySessions);
									DisconnectMcpSlot(modernName);
									DisconnectMcpSlot(legacyName);
									Assert.AreEqual(1, Volatile.Read(ref closedSessions));
									Assert.IsNull(legacy.Error, legacy.Error?.ToString());
									Assert.IsNull(modern.Error, modern.Error?.ToString());
								} finally{
									allowConnection.Set();
									releaseReply.Set();
									releaseChange.Set();
								}
							}
						}
					}
				}
			}
		}
		private static void SaveStdioSettingsThroughSlots(){
			const string name = "workflow-stdio";
			const string startFolder = @"C:\Example Folder";
			OnForm(() => {
				Control<TabControl>("tabControlMain").SelectTab("tabPageModels");
				Control<TabControl>("tabControlModelStuff").SelectTab("tabPageSlots");
				var source = Control<ComboBox>("comboSlotsEditSource");
				source.SelectedIndex = 0;
				Assert.IsTrue(Control<TextBox>("textSlotsEditSystemPrompt").Visible);
				source.SelectedIndex = 1;
				Assert.IsTrue(Control<TextBox>("textSlotsEditApiSystemPrompt").Visible);
				Assert.IsFalse(Control<TextBox>("textSlotsEditSystemPrompt").Visible);
				source.SelectedIndex = 2;
				var transport = Control<ComboBox>("comboSlotsEditMcpTransport");
				transport.SelectedIndex = 1;
				Control<TextBox>("textSlotsEditName").Text = name;
				Assert.IsTrue(Control<TextBox>("textSlotsEditMcpCommand").Visible);
				Assert.IsFalse(Control<TextBox>("textSlotsEditMcpUrl").Visible);
				Control<TextBox>("textSlotsEditMcpCommand").Text = "example-server";
				Control<TextBox>("textSlotsEditMcpDirectory").Text = startFolder;
				Control<NumericUpDown>("numMcpTimeout").Value = 8123;
				transport.SelectedIndex = 0;
				transport.SelectedIndex = 1;
				Control<CheckBox>("checkSlotsEditTool").Checked = false;
				Control<Button>("butSlotsAdd").PerformClick();
				Assert.AreEqual(startFolder, Control<TextBox>("textSlotsEditMcpDirectory").Text);
				Assert.AreEqual(8123m, Control<NumericUpDown>("numMcpTimeout").Value);
			});
			var saved = Json.Parse(File.ReadAllText(Path.Combine(_profile, "ModelSlots.json")))["Slots"].Single(slot => slot.GetString("Name") == name);
			Assert.AreEqual("example-server", saved.GetString("McpCommandLine"));
			Assert.AreEqual(startFolder, saved.GetString("McpWorkingDirectory"));
			Assert.AreEqual(8123, saved.GetInt("McpTimeoutMs"));
		}
		[TestMethod]
		public void LocalSlotsPersistModelOffloadMode(){
			const string name = "workflow-devices";
			OnForm(() => {
				Control<TabControl>("tabControlMain").SelectTab("tabPageModels");
				Control<TabControl>("tabControlModelStuff").SelectTab("tabPageSlots");
				Control<ComboBox>("comboSlotsEditSource").SelectedIndex = 0;
				var mode = Control<ComboBox>("comboSlotsEditLocalDevices");
				mode.SelectedIndex = 1;
				var devices = Json.Parse(NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.GetLocalOffloadDevices()) ?? "[]");
				var panel = Control<FlowLayoutPanel>("flowSlotsEditLocalDevices");
				CollectionAssert.AreEqual(devices.Select(device => device.GetString("id")).ToArray(), panel.Controls.OfType<CheckBox>().Select(checkbox => (string)checkbox.Tag).ToArray());
				Control<TextBox>("textSlotsEditName").Text = name;
				Control<CheckBox>("checkSlotsEditChat").Checked = false;
				mode.SelectedIndex = 2;
				Control<Button>("butSlotsAdd").PerformClick();
				Assert.AreEqual(2, mode.SelectedIndex);
				var saved = Json.Parse(File.ReadAllText(Path.Combine(_profile, "ModelSlots.json")))["Slots"].Single(slot => slot.GetString("Name") == name);
				Assert.IsTrue(saved["LocalOffloadDevices"].IsArray);
				Assert.AreEqual(0, saved["LocalOffloadDevices"].Count);
				var noOffload = ModelSlotManager.GetSlot(name);
				mode.SelectedIndex = 0;
				Control<Button>("butSlotsSave").PerformClick();
				var automatic = ModelSlotManager.GetSlot(name);
				Assert.IsNull(automatic.LocalOffloadDevices);
				Assert.IsTrue(Form1.SlotEditInvalidatesLoadedLocalSlot(noOffload, automatic, null));
			});
		}
		private static void AddMcpSlot(string name, string url){
			OnForm(() => {
				Control<TabControl>("tabControlMain").SelectTab("tabPageModels");
				Control<TabControl>("tabControlModelStuff").SelectTab("tabPageSlots");
				Control<TextBox>("textSlotsEditName").Text = name;
				Control<ComboBox>("comboSlotsEditSource").SelectedIndex = 2;
				Control<ComboBox>("comboSlotsEditMcpTransport").SelectedIndex = 0;
				Control<TextBox>("textSlotsEditMcpUrl").Text = url;
				Control<CheckBox>("checkSlotsEditTool").Checked = true;
				Control<Button>("butSlotsAdd").PerformClick();
			});
		}
		private static void DisconnectMcpSlot(string name){
			OnForm(() => {
				Control<TabControl>("tabControlMain").SelectTab("tabPageModels");
				Control<ListView>("listViewSlots").Items.Cast<ListViewItem>().Single(item => item.Text == name).Selected = true;
				Control<Button>("butUnloadSlot").PerformClick();
			});
			WaitFor(() => !McpServerManager.IsConnected(name) && Control<Button>("butLoadSlot").Enabled, "MCP disconnect");
		}
		private static string[] VisibleMcpTools(){return Control<ListBox>("listMcpTools").Items.Cast<string>().ToArray();}
		private static JsonNode RpcResult(JsonNode request, JsonNode result){return Json.Object(Json.P("jsonrpc", "2.0"), Json.P("id", request["id"]), Json.P("result", result));}
		private static JsonNode McpNotification(string method, params JsonMember[] arguments){
			return Json.Object(Json.P("jsonrpc", "2.0"), Json.P("method", method), Json.P("params", Json.Object(arguments)));
		}
		private static JsonNode McpToolCapability(bool changes){return Json.Object(Json.P("tools", Json.Object(Json.P("listChanged", changes))));}
		private static JsonNode McpTool(string name, JsonNode schema = default){
			return Json.Object(Json.P("name", name), Json.P("inputSchema", schema.IsNull ? Json.Object(Json.P("type", "object")) : schema));
		}
		private static JsonNode McpTextResult(string text){return Json.Object(Json.P("content", Json.Array(Json.Object(Json.P("type", "text"), Json.P("text", text)))));}
		[TestMethod]
		public void CacheTypeSelectorsPreserveSavedIndicesAndApplyIndependently(){
			OnForm(() => {
				Control<TabControl>("tabControlMain").SelectTab("tabPageSettings");
				var keys = Control<ComboBox>("comboKType");
				var values = Control<ComboBox>("comboVType");
				var formats = Enum.GetNames(typeof(NativeMethods.QuantType)).Skip(1).ToArray();
				CollectionAssert.AreEqual(new[]{ "Q4_0", "Q5_0", "Q8_0", "FP16" }, formats.Take(4).ToArray());
				foreach(var combo in new[]{ keys, values })
					CollectionAssert.AreEqual(formats, combo.Items.Cast<string>().Skip(1).ToArray());
				var previousK = keys.SelectedIndex;
				var previousV = values.SelectedIndex;
				try{
					keys.SelectedItem = "Q5_K";
					values.SelectedItem = "Q4_1";
					Control<Button>("butApply").PerformClick();
					Assert.AreEqual(NativeMethods.QuantType.Q5_K, Common.KType);
					Assert.AreEqual(NativeMethods.QuantType.Q4_1, Common.VType);
					var saved = new Settings();
					Assert.AreEqual((int)Common.KType, saved.KType);
					Assert.AreEqual((int)Common.VType, saved.VType);
				} finally{
					keys.SelectedIndex = previousK;
					values.SelectedIndex = previousV;
					Control<Button>("butApply").PerformClick();
				}
			});
		}
		[TestMethod]
		public void SpeechDeviceSelectionFollowsTheCardAndFallsBackToCpu(){
			JsonNode Gpu(string id, int index){
				return Json.Object(Json.P("id", id), Json.P("name", "CUDA" + index), Json.P("description", "Same GPU"), Json.P("speechIndex", index));
			}
			var accelerator = Json.Object(Json.P("id", "other"), Json.P("name", "ACCEL"));
			var twoCards = Json.Array(Gpu("first", 0), accelerator, Gpu("second", 1));
			OnForm(() => {
				Control<TabControl>("tabControlMain").SelectTab("tabPageSettings");
				var settings = Settings.Default;
				var oldId = settings.SpeechDeviceId;
				var oldGpu = settings.whisperUseGPU;
				var hardware = Json.Parse(NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.GetLocalOffloadDevices()) ?? "[]");
				var devices = Control<ComboBox>("comboSpeechDevice");
				var apply = Control<Button>("butApply");
				try{
					Assert.AreEqual(1 + hardware.Count(d => d.GetInt("speechIndex").HasValue), devices.Items.Count);
					settings.SpeechDeviceId = "";
					settings.whisperUseGPU = false;
					_form.PopulateSpeechDevices(twoCards);
					Assert.AreEqual("CPU", devices.Text);
					Assert.AreEqual(-1, Common.SpeechGpuIndex);
					settings.whisperUseGPU = true;
					_form.PopulateSpeechDevices(twoCards);
					Assert.AreEqual(3, devices.Items.Count);
					Assert.AreNotEqual(devices.Items[1].ToString(), devices.Items[2].ToString());
					Assert.AreEqual(0, Common.SpeechGpuIndex);
					apply.PerformClick();
					Assert.AreEqual("first", settings.SpeechDeviceId);
					devices.SelectedIndex = 2;
					Assert.AreEqual(0, Common.SpeechGpuIndex);
					apply.PerformClick();
					Assert.AreEqual(1, Common.SpeechGpuIndex);
					Assert.AreEqual("second", settings.SpeechDeviceId);
					_form.PopulateSpeechDevices(Json.Array(Gpu("second", 0), Gpu("first", 1)));
					Assert.AreEqual(0, Common.SpeechGpuIndex);
					Assert.AreEqual(1, devices.SelectedIndex);
					_form.PopulateSpeechDevices(Json.Array(Gpu("first", 0)));
					Assert.AreEqual("CPU", devices.Text);
					Assert.AreEqual(-1, Common.SpeechGpuIndex);
					apply.PerformClick();
					Assert.AreEqual("second", settings.SpeechDeviceId);
					_form.PopulateSpeechDevices(Json.Array());
					Assert.AreEqual(1, devices.Items.Count);
					_form.PopulateSpeechDevices(twoCards);
					Assert.AreEqual(1, Common.SpeechGpuIndex);
					devices.SelectedIndex = 0;
					apply.PerformClick();
					Assert.IsFalse(settings.whisperUseGPU);
					Assert.AreEqual("", settings.SpeechDeviceId);
					_form.PopulateSpeechDevices(twoCards);
					Assert.AreEqual("CPU", devices.Text);
				} finally{
					settings.SpeechDeviceId = oldId;
					settings.whisperUseGPU = oldGpu;
					_form.PopulateSpeechDevices(hardware);
					settings.Save();
				}
			});
		}
		[TestMethod]
		public void WhisperCatalogSeparatesDetectorsAndKeepsRepositoryPaths(){
			const string repo = "fixtures/whisper-en";
			const string file = "ggml-model.bin";
			var whisper = new[]{ 0x67676d6c, 51866, 1500, 1280, 20, 32, 448, 1280, 20, 4, 128, 1, 128, 201 }.SelectMany(BitConverter.GetBytes).ToArray();
			var silero = new byte[56];
			Encoding.ASCII.GetBytes("lmgg\n\0\0\0silero-16k").CopyTo(silero, 0);
			var other = Directory.CreateDirectory(Path.Combine(_models, "local")).FullName;
			File.WriteAllBytes(Path.Combine(other, file), whisper);
			File.WriteAllBytes(Path.Combine(other, "detector.bin"), silero);
			File.WriteAllBytes(Path.Combine(other, "incomplete.bin"), new byte[]{ 1, 2 });
			File.WriteAllBytes(Path.Combine(other, "unknown.bin"), new byte[64]);
			var files = Json.Array(Json.Object(Json.P("rfilename", file)), Json.Object(Json.P("rfilename", "dictation.bin")),
				Json.Object(Json.P("rfilename", "pytorch_model.bin")), Json.Object(Json.P("rfilename", "adapter_model.bin")));
			var model = Json.Object(Json.P("id", repo), Json.P("siblings", files), Json.P("sha", "test-revision"));
			var attempt = 0;
			_upstream.Handle = context => {
				switch(context.Request.Url.AbsolutePath){
					case "/api/models":
						Assert.AreEqual("true", context.Request.QueryString["full"]);
						Reply(context, Json.Array(model, Json.Object(Json.P("id", "fixtures/unsupported"), Json.P("siblings", files)),
							Json.Object(Json.P("id", "fixtures/whisper-pytorch"), Json.P("siblings", Json.Array(Json.Object(Json.P("rfilename", "pytorch_model.bin")))))));
						break;
					case "/api/models/ggerganov/whisper.cpp":
					case "/api/models/" + repo: Reply(context, model); break;
					case "/api/models/ggml-org/whisper-vad":
						Reply(context, Json.Object(Json.P("siblings", Json.Array(Json.Object(Json.P("rfilename", "ggml-silero.bin"))))));
						break;
					case "/" + repo + "/resolve/test-revision/" + file:
						Write(context, ++attempt == 1 ? whisper : new byte[64]);
						break;
					default: throw new InvalidOperationException(context.Request.RawUrl);
				}
			};
			var previousLanguage = Settings.Default.WhisperLanguage;
			var previousLanguageIndex = OnForm(() => Control<ComboBox>("comboWhisperLanguage").SelectedIndex);
			var previousModel = Common.WhisperModel;
			var previousVad = Common.VADModel;
			try{
				OnForm(() => {
					Control<TabControl>("tabControlMain").SelectTab("tabPageSettings");
					Control<Button>("butWhispDown").PerformClick();
					Assert.AreEqual(1, Control<ComboBox>("comboHugType").SelectedIndex);
					Assert.IsTrue(Control<ListView>("listViewHugSearch").Items.ContainsKey("distil-whisper/distil-large-v3.5-ggml"));
				});
				WaitFor(() => Control<ListView>("listViewHugFiles").Items.Count == 1, "Whisper shortcut");
				OnForm(() => {
					Control<TabControl>("tabControlMain").SelectTab("tabPageSettings");
					Control<Button>("butVADDown").PerformClick();
				});
				WaitFor(() => Control<ListView>("listViewHugFiles").Items.Cast<ListViewItem>().Any(i => i.Text == "ggml-silero.bin"), "VAD shortcut");
				OnForm(() => {
					Control<TextBox>("textSearchTerm").Text = "whisper-en";
					Control<Button>("butSearch").PerformClick();
				});
				WaitFor(() => Control<ListView>("listViewHugSearch").Items.Count == 1 && Control<ListView>("listViewHugSearch").Items.ContainsKey(repo), "filtered Whisper search");
				OnForm(() => {
					Control<ListView>("listViewHugSearch").Items[0].Selected = true;
				});
				WaitFor(() => Control<ListView>("listViewHugFiles").Items.Count == 1, "filtered Whisper filenames");
				OnForm(() => {
					Control<TextBox>("textSearchTerm").Text = "https://huggingface.co/" + repo + "/tree/main";
					Control<Button>("butSearch").PerformClick();
				});
				WaitFor(() => Control<ListView>("listViewHugFiles").Items.Count == 2, "direct repository lookup");
				OnForm(() => {
					var items = Control<ListView>("listViewHugFiles").Items.Cast<ListViewItem>().ToArray();
					Assert.IsTrue(items.Any(i => i.Text == "dictation.bin"));
					var item = items.Single(i => i.Text == file);
					item.Selected = true;
					_downloadNotice = MessageBoxIcon.None;
					Control<Button>("butDownload").PerformClick();
				});
				WaitFor(() => _downloadNotice == MessageBoxIcon.Information && Control<ComboBox>("comboWhisperModel").Items.Count == 2, "downloaded Whisper model");
				OnForm(() => {
					var speech = Control<ComboBox>("comboWhisperModel");
					var vad = Control<ComboBox>("comboVADModel");
					Assert.AreEqual(1, vad.Items.Count);
					Assert.AreEqual("detector.bin", vad.Items[0].ToString());
					Assert.AreNotEqual(speech.Items[0].ToString(), speech.Items[1].ToString());
					speech.SelectedIndex = speech.FindString("local");
					vad.SelectedIndex = 0;
					_downloadNotice = MessageBoxIcon.None;
					Control<Button>("butDownload").PerformClick();
				});
				WaitFor(() => _downloadNotice == MessageBoxIcon.Error, "invalid speech download rejection");
				CollectionAssert.AreEqual(whisper, File.ReadAllBytes(Path.Combine(_models, repo, file)));
				OnForm(() => {
					Control<TabControl>("tabControlMain").SelectTab("tabPageSettings");
					var speech = Control<ComboBox>("comboWhisperModel");
					var vad = Control<ComboBox>("comboVADModel");
					foreach(var combo in new[]{ speech, vad }){
						combo.DroppedDown = true;
						combo.DroppedDown = false;
					}
					Assert.IsTrue(speech.Text.StartsWith("local"));
					Assert.AreEqual("detector.bin", vad.Text);
					var language = Control<ComboBox>("comboWhisperLanguage");
					Assert.IsTrue(language.Items.Count > 90);
					language.SelectedIndex = 0;
					Control<Button>("butApply").PerformClick();
					Assert.AreEqual("auto", Settings.Default.WhisperLanguage);
					Assert.AreEqual(Path.Combine("local", file), Settings.Default.WhisperModel);
					Assert.AreEqual(Path.Combine("local", "detector.bin"), Settings.Default.VADModel);
					speech.SelectedIndex = -1;
					speech.DroppedDown = true;
					speech.DroppedDown = false;
					Assert.IsTrue(speech.Text.StartsWith("local"));
				});
			} finally{
				OnForm(() => {
					Control<ComboBox>("comboHugType").SelectedIndex = 0;
					Control<ComboBox>("comboWhisperLanguage").SelectedIndex = previousLanguageIndex;
					Control<ComboBox>("comboWhisperModel").SelectedIndex = -1;
					Control<ComboBox>("comboVADModel").SelectedIndex = -1;
					Settings.Default.WhisperLanguage = previousLanguage;
					NativeMethods.SetWhisperLanguage(previousLanguage);
					Settings.Default.WhisperModel = Common.WhisperModel = previousModel;
					Settings.Default.VADModel = Common.VADModel = previousVad;
					Settings.Default.Save();
					_downloadNotice = MessageBoxIcon.None;
				});
			}
		}
		[TestMethod]
		public void ParakeetDownloadSelectsTheEngineAndKeepsWhisperOptions(){
			const string repo = "ggml-org/parakeet-GGUF";
			const string file = "ggml-parakeet-tdt-0.6b-v3-q4_0.bin";
			var header = new[]{ 0x67676d6c, 8192, 5000, 1024, 8, 24, 128, 2002, 512, 8, 256, 9, 640, 2, 5, 10, 128, 257 };
			var whisper = new[]{ 0x67676d6c, 51864, 1500, 384, 6, 4, 448, 384, 6, 4, 80, 1, 80, 201 };
			var path = Path.Combine(_models, repo, file);
			var other = Path.Combine(_models, "switch-to-whisper.bin");
			var payload = header.SelectMany(BitConverter.GetBytes).Concat(new byte[64*1024]).ToArray();
			var lfs = Json.Object(Json.P("size", payload.Length), Json.P("sha256", Sha256(payload)));
			var model = Json.Object(Json.P("id", repo), Json.P("sha", "revision"),
				Json.P("siblings", Json.Array(Json.Object(Json.P("rfilename", file), Json.P("lfs", lfs)), Json.Object(Json.P("rfilename", "model.safetensors")))));
			_upstream.Handle = context => {
				switch(context.Request.Url.AbsolutePath){
					case "/api/models":
						Reply(context, Json.Array(Json.Object(Json.P("id", "fixtures/parakeet-ov"),
							Json.P("siblings", Json.Array(Json.Object(Json.P("rfilename", "parakeet_encoder.bin")))))));
						break;
					case "/api/models/" + repo: Reply(context, model); break;
					case "/" + repo + "/resolve/revision/" + file: Write(context, payload); break;
					default: throw new InvalidOperationException(context.Request.RawUrl);
				}
			};
			var previous = Common.WhisperModel;
			var previousVad = Common.VADModel;
			try{
				File.WriteAllBytes(other, whisper.SelectMany(BitConverter.GetBytes).ToArray());
				OnForm(() => {
					Control<TabControl>("tabControlMain").SelectTab("tabPageHuggingFace");
					Control<ComboBox>("comboHugType").SelectedIndex = 1;
					Assert.IsTrue(Control<ListView>("listViewHugSearch").Items.ContainsKey(repo));
					Control<TextBox>("textSearchTerm").Text = "parakeet";
					Control<Button>("butSearch").PerformClick();
				});
				WaitFor(() => Control<ListView>("listViewHugSearch").Items.Count == 1 && Control<ListView>("listViewHugSearch").Items.ContainsKey(repo), "Parakeet search");
				OnForm(() => { Control<ListView>("listViewHugSearch").Items[repo].Selected = true; });
				WaitFor(() => Control<ListView>("listViewHugFiles").Items.Count == 1, "Parakeet files");
				OnForm(() => {
					var item = Control<ListView>("listViewHugFiles").Items[0];
					Assert.AreEqual(file, item.Text);
					item.Selected = true;
					_downloadNotice = MessageBoxIcon.None;
					Control<Button>("butDownload").PerformClick();
				});
				WaitFor(() => _downloadNotice == MessageBoxIcon.Information && Control<ComboBox>("comboWhisperModel").FindStringExact(file) >= 0, "Parakeet download");
				CollectionAssert.AreEqual(payload, File.ReadAllBytes(path));
				Assert.AreEqual(NativeMethods.SpeechModelKind.Parakeet, NativeMethods.GetSpeechModelKind(path));
				OnForm(() => {
					Control<TabControl>("tabControlMain").SelectTab("tabPageSettings");
					var models = Control<ComboBox>("comboWhisperModel");
					var language = Control<ComboBox>("comboWhisperLanguage");
					var temp = Control<NumericUpDown>("numWhisperTemp");
					var savedLanguage = language.SelectedIndex;
					var savedTemp = temp.Value;
					models.SelectedIndex = models.FindStringExact(file);
					Assert.AreEqual(-1, Control<ComboBox>("comboVADModel").FindStringExact(file));
					Assert.IsFalse(language.Enabled);
					Assert.IsFalse(temp.Enabled);
					Assert.IsTrue(Control<ComboBox>("comboSpeechDevice").Enabled);
					Control<Button>("butApply").PerformClick();
					Assert.AreEqual(Path.GetFullPath(path), Path.GetFullPath(Path.Combine(_models, Settings.Default.WhisperModel)));
					models.SelectedIndex = -1;
					models.DroppedDown = true;
					models.DroppedDown = false;
					Assert.AreEqual(file, models.Text);
					Assert.IsFalse(language.Enabled);
					Control<Button>("butWhispDown").PerformClick();
					Assert.AreEqual(repo, Control<ListView>("listViewHugSearch").SelectedItems[0].Name);
					Control<TabControl>("tabControlMain").SelectTab("tabPageSettings");
					models.SelectedIndex = models.FindStringExact(Path.GetFileName(other));
					Assert.IsTrue(models.SelectedIndex >= 0 && language.Enabled && temp.Enabled);
					Assert.AreEqual(savedLanguage, language.SelectedIndex);
					Assert.AreEqual(savedTemp, temp.Value);
				});
				header[8] = 0;
				File.WriteAllBytes(other, header.SelectMany(BitConverter.GetBytes).ToArray());
				Assert.AreEqual(NativeMethods.SpeechModelKind.Unknown, NativeMethods.GetSpeechModelKind(other));
			} finally{
				File.Delete(path);
				File.Delete(other);
				OnForm(() => {
					Control<ComboBox>("comboHugType").SelectedIndex = 0;
					Control<ComboBox>("comboWhisperModel").SelectedIndex = -1;
					Settings.Default.WhisperModel = Common.WhisperModel = previous;
					Settings.Default.VADModel = Common.VADModel = previousVad;
					Settings.Default.Save();
					_downloadNotice = MessageBoxIcon.None;
				});
			}
		}
		[TestMethod]
		public void DownloadAndFindASplitModelInTheLibrary(){
			const string repo = "fixtures/split-model";
			const string folder = "nested variant/";
			const string first = folder + "model-00001-of-00002.gguf";
			const string second = folder + "model-00002-of-00002.gguf";
			var model = CreateSplitGgufFixture();
			var replacement = model.Concat(new byte[]{ 1 }).ToArray();
			var attempt = 0;
			var secondPartRequests = 0;
			var releaseCancelledRequest = 0;
			_upstream.Handle = context => {
				switch(Uri.UnescapeDataString(context.Request.Url.AbsolutePath)){
					case "/api/models":
						Reply(context, Json.Array(Json.Object(Json.P("id", repo))));
						break;
					case "/api/models/" + repo:
						Reply(context,
							Json.Object(Json.P("sha", "fixture-revision"), Json.P("siblings", Json.Array(Json.Object(Json.P("rfilename", first)), Json.Object(Json.P("rfilename", second))))));
						break;
					case "/" + repo + "/resolve/fixture-revision/" + first:
						Write(context, ++attempt == 1 ? model : replacement);
						break;
					case "/" + repo + "/resolve/fixture-revision/" + second:
						Interlocked.Increment(ref secondPartRequests);
						if(attempt == 5){
							SpinWait.SpinUntil(() => Volatile.Read(ref releaseCancelledRequest) != 0, TimeoutMs);
							context.Response.Abort();
						} else if(attempt == 1){ Write(context, model); } else if(attempt == 2){ context.Response.StatusCode = 404; } else{ Write(context, replacement); }
						break;
					default: throw new InvalidOperationException(context.Request.RawUrl);
				}
			};
			OnForm(() => {
				Control<TabControl>("tabControlMain").SelectTab("tabPageHuggingFace");
				Control<TextBox>("textSearchTerm").Text = "split-model";
				Control<Button>("butSearch").PerformClick();
			});
			WaitFor(() => Control<ListView>("listViewHugSearch").Items.Count == 1, "Hugging Face search results");
			OnForm(() => Control<ListView>("listViewHugSearch").Items[0].Selected = true);
			WaitFor(() => Control<ListView>("listViewHugFiles").Items.Count == 1, "one downloadable split model");
			OnForm(() => {
				Control<ListView>("listViewHugFiles").Items[0].Selected = true;
				Control<Button>("butDownload").PerformClick();
			});
			var destination = Path.Combine(_models, "fixtures", "split-model");
			var firstPath = Path.GetFullPath(Path.Combine(destination, first));
			var secondPath = Path.GetFullPath(Path.Combine(destination, second));
			WaitFor(() => _downloadNotice == MessageBoxIcon.Information
						&& _form.listViewModels.Items.Count == 1
						&& Path.GetFileName(_form.listViewModels.Items[0].SubItems[1].Text) == Path.GetFileName(first),
					"one downloaded model in the local library");
			OnForm(() => {
				var entry = _form.listViewModels.Items[0];
				var info = (Gguf)entry.Tag;
				Assert.AreEqual(firstPath, Gguf.FirstShard(secondPath));
				Assert.AreEqual(4096, info.ContextLength);
				Assert.AreEqual(13, info.OffloadLayers);
				Assert.AreEqual("{{ messages }}", info.ChatTemplate);
				Control<TabControl>("tabControlMain").SelectTab("tabPageModels");
				entry.Selected = true;
				var rows = Control<ListView>("listViewMeta").Items.Cast<ListViewItem>();
				StringAssert.Contains(rows.Single(row => row.Text == "tokenizer.ggml.tokens").SubItems[1].Text, "... (total 33 items)");
				Control<TabControl>("tabControlMain").SelectTab("tabPageHuggingFace");
			});
			OnForm(() => Control<Button>("butDownload").PerformClick());
			WaitFor(() => Volatile.Read(ref secondPartRequests) == 2 && _downloadNotice == MessageBoxIcon.Error, "the failed replacement to finish");
			AssertOriginalShards();
			_downloadNotice = MessageBoxIcon.None;
			using(File.Open(secondPath, FileMode.Open, FileAccess.Read, FileShare.Read)){
				OnForm(() => Control<Button>("butDownload").PerformClick());
				WaitFor(() => Volatile.Read(ref secondPartRequests) == 3 && _downloadNotice == MessageBoxIcon.Error, "the locked shard install to roll back");
				AssertOriginalShards();
			}
			var result = NativeMethods.DownloadHuggingFaceModel(_models, _upstream.Url, repo, "fixture-revision", first, fraction => fraction >= 1.0 ? 1 : 0, out var detail, out _);
			NativeMethods.ReadUtf8AndFreeOptional(detail);
			Assert.AreEqual(NativeMethods.HugDownloadResult.Cancelled, result);
			Assert.AreEqual(4, Volatile.Read(ref secondPartRequests));
			AssertOriginalShards();
			_downloadNotice = MessageBoxIcon.None;
			OnForm(() => Control<Button>("butDownload").PerformClick());
			try{
				WaitFor(() => Volatile.Read(ref secondPartRequests) == 5 && Control<ProgressBar>("progressBar1").Value == 500, "progress at the second shard");
				OnForm(() => Control<Button>("butDownload").PerformClick());
				WaitFor(() => Control<Button>("butDownload").Enabled && Control<Button>("butDownload").Text == Resources.Download, "cancellation of the in-progress download");
				Assert.AreEqual(MessageBoxIcon.None, _downloadNotice);
				AssertOriginalShards();
			} finally{ Volatile.Write(ref releaseCancelledRequest, 1); }
			void AssertOriginalShards(){
				CollectionAssert.AreEqual(model, File.ReadAllBytes(firstPath));
				CollectionAssert.AreEqual(model, File.ReadAllBytes(secondPath));
				Assert.IsFalse(Directory.EnumerateDirectories(destination, ".lmstud-download-*", SearchOption.AllDirectories).Any());
			}
		}
		[TestMethod]
		public void DownloadRejectsIncompleteAndCorruptShardsBeforeReplacingModels(){
			const string repo = "fixtures/verified-model";
			const string first = "verified-00001-of-00002.gguf";
			const string second = "verified-00002-of-00002.gguf";
			var original = CreateSplitGgufFixture();
			var replacement = original.Concat(new byte[]{ 1 }).ToArray();
			var corrupt = original.Concat(new byte[]{ 2 }).ToArray();
			var directory = Directory.CreateDirectory(Path.Combine(_models, repo)).FullName;
			var firstPath = Path.Combine(directory, first);
			var secondPath = Path.Combine(directory, second);
			File.WriteAllBytes(firstPath, original);
			File.WriteAllBytes(secondPath, original);
			var files = Json.Array(
				Json.Object(Json.P("rfilename", second), Json.P("size", original.Length)),
				Json.Object(Json.P("rfilename", first), Json.P("lfs", Json.Object(Json.P("size", replacement.Length), Json.P("sha256", Sha256(replacement))))));
			_upstream.Handle = context => {
				Assert.AreEqual("/api/models/" + repo, context.Request.Url.AbsolutePath);
				Reply(context, Json.Object(Json.P("sha", "revision"), Json.P("siblings", files)));
			};
			try{
				OnForm(() => {
					Control<TabControl>("tabControlMain").SelectTab("tabPageHuggingFace");
					Control<ComboBox>("comboHugType").SelectedIndex = 0;
					Control<TextBox>("textSearchTerm").Text = repo;
					Control<Button>("butSearch").PerformClick();
				});
				WaitFor(() => Control<ListView>("listViewHugFiles").Items.Count == 1, "the split model listing");
				OnForm(() => { Control<ListView>("listViewHugFiles").Items[0].Selected = true; });
				// All bodies have valid GGUF headers and matching HTTP Content-Length values.
				AssertRejected(replacement, original.Take(64).ToArray(), second, Resources.Download_Size_Mismatch);
				AssertRejected(corrupt, original, first, Resources.Download_Checksum_Mismatch);
				AssertRejected(replacement, replacement, second, Resources.Download_Size_Mismatch);
			} finally{
				File.Delete(firstPath);
				File.Delete(secondPath);
				_downloadNotice = MessageBoxIcon.None;
			}
			void AssertRejected(byte[] firstBody, byte[] secondBody, string rejected, string error){
				_upstream.Handle = context => {
					switch(context.Request.Url.AbsolutePath){
						case "/" + repo + "/resolve/revision/" + first: Write(context, firstBody); break;
						case "/" + repo + "/resolve/revision/" + second: Write(context, secondBody); break;
						default: throw new InvalidOperationException(context.Request.RawUrl);
					}
				};
				OnForm(() => {
					_downloadNotice = MessageBoxIcon.None;
					Control<Button>("butDownload").PerformClick();
				});
				WaitFor(() => _downloadNotice != MessageBoxIcon.None, "download verification");
				Assert.AreEqual(MessageBoxIcon.Error, _downloadNotice, _downloadMessage);
				StringAssert.Contains(_downloadMessage, string.Format(error, rejected));
				CollectionAssert.AreEqual(original, File.ReadAllBytes(firstPath));
				CollectionAssert.AreEqual(original, File.ReadAllBytes(secondPath));
				Assert.IsFalse(Directory.EnumerateDirectories(directory, ".lmstud-download-*").Any());
			}
		}
		private static string Sha256(byte[] bytes){
			using(var sha = SHA256.Create()){ return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
		}
		private static byte[] CreateSplitGgufFixture(){
			using(var stream = new MemoryStream()){
				using(var writer = new BinaryWriter(stream)){
					void WriteString(string value){
						var bytes = Encoding.UTF8.GetBytes(value);
						writer.Write((ulong)bytes.Length);
						writer.Write(bytes);
					}
					writer.Write(Encoding.ASCII.GetBytes("GGUF"));
					writer.Write(3u);
					writer.Write(0ul);
					writer.Write(5ul);
					WriteString("general.architecture");
					writer.Write(8u);
					WriteString("llama");
					WriteString("tokenizer.ggml.tokens");
					writer.Write(9u);
					writer.Write(8u);
					writer.Write(33ul);
					for(var i = 0; i < 33; i++) WriteString("token");
					WriteString("llama.block_count");
					writer.Write(4u);
					writer.Write(12u);
					WriteString("llama.context_length");
					writer.Write(4u);
					writer.Write(4096u);
					WriteString("tokenizer.chat_template");
					writer.Write(8u);
					WriteString("{{ messages }}");
					return stream.ToArray();
				}
			}
		}
		[TestMethod]
		public void TheRunningFormServesChatThroughItsConfiguredSlot(){
			const string token = "workflow-token";
			var original = ModelSlotManager.GetActiveChatSlot();
			var slot = original.Clone();
			slot.ApiStore = true;
			slot.ApiBaseUrl = _upstream.Url + "/gateway/openai/";
			var address = "http://127.0.0.1:" + LoopbackServer.FreePort();
			OnForm(() => {
				ModelSlotManager.AddOrUpdate(slot);
				Common.APIServerPort = new Uri(address).Port;
				Assert.IsTrue(_form.ApiServer.Start("localhost", token));
			});
			try{
				Assert.AreEqual(HttpStatusCode.Unauthorized, ReadApiError(() => ApiRequest(address + "/v1/models", null)));
				using(var models = ApiRequest(address + "/v1/models", token)){
					using(var reader = new StreamReader(models.GetResponseStream())){ Assert.IsTrue(Json.Parse(reader.ReadToEnd())["data"].Any(item => item.GetString("id") == "lmstud/" + Slot)); }
				}
				var prefix = address + "/v1/responses";
				var transcript = Json.Array(Json.Object(Json.P("role", "developer"), Json.P("content", "Use the supplied context.")),
											Json.Object(Json.P("role", "user"), Json.P("content", "Prior context")),
											Json.Object(Json.P("role", "assistant"), Json.P("content", "Acknowledged")),
											Json.Object(Json.P("role", "user"), Json.P("content", "Parent")));
				_upstream.Handle = context => {
					Assert.AreEqual("/gateway/openai/responses", context.Request.Url.AbsolutePath);
					var request = ReadRequest(context);
					var input = request["input"].Select(item => item["content"].IsString ? item.GetString("content") : item["content"][0].GetString("text")).ToArray();
					CollectionAssert.AreEqual(new[]{ "Use the supplied context.", "Prior context", "Acknowledged", "Parent" }, input.Take(4).ToArray());
					if(input.Last() == "Parent"){
						Assert.AreEqual(17, request.GetInt("max_output_tokens"));
						Assert.AreEqual(0.2d, request.GetDouble("temperature"));
					} else{
						Assert.AreEqual(6, input.Length, "A continuation should use the specified response snapshot.");
						Assert.AreEqual("From the slot", input[4]);
					}
					Assert.AreEqual(input.Last() != "Private branch", request.GetBool("store"));
					Reply(context, Message("From the slot"));
				};
				var parent = PostApi(prefix, token, Json.P("input", transcript), Json.P("max_output_tokens", 17), Json.P("temperature", 0.2));
				var id = parent.GetString("id");
				PostApi(prefix, token, Json.P("input", "First branch"), Json.P("previous_response_id", id));
				var privateBranch = PostApi(prefix, token, Json.P("input", "Private branch"), Json.P("previous_response_id", id), Json.P("store", false));
				Assert.AreEqual(HttpStatusCode.NotFound, ReadApiError(() => ApiRequest(prefix + "/" + privateBranch.GetString("id"), token)));
				PostApi(prefix, token, Json.P("input", "Third branch"), Json.P("previous_response_id", id));
				Assert.AreEqual(HttpStatusCode.NotFound, ReadApiError(() => PostApi(prefix, token, Json.P("input", "Missing parent"), Json.P("previous_response_id", "resp_missing"))));
				using(var finish = new ManualResetEventSlim()){
					_upstream.Handle = context => {
						var request = ReadRequest(context);
						Assert.AreEqual(true, request.GetBool("stream"));
						Assert.AreEqual(7, request.GetInt("max_output_tokens"));
						context.Response.ContentType = "text/event-stream";
						context.Response.SendChunked = true;
						WriteSse(context.Response,
								"{\"type\":\"response.output_item.added\",\"output_index\":0,\"item\":{\"id\":\"msg_stream\",\"type\":\"message\",\"role\":\"assistant\",\"status\":\"in_progress\",\"content\":[]}}");
						WriteSse(context.Response, "{\"type\":\"response.output_text.delta\",\"output_index\":0,\"content_index\":0,\"item_id\":\"msg_stream\",\"delta\":\"Streamed\"}");
						if(!finish.Wait(TimeoutMs)) throw new TimeoutException("The server buffered the upstream stream.");
						var item = Json.Object(Json.P("id", "msg_stream"),
												Json.P("type", "message"),
												Json.P("status", "incomplete"),
												Json.P("role", "assistant"),
												Json.P("content", Message("Streamed")["output"][0]["content"]));
						WriteSse(context.Response, Json.Object(Json.P("type", "response.output_item.done"), Json.P("output_index", 0), Json.P("item", item)).ToJson());
						WriteSse(context.Response,
								Json.Object(Json.P("type", "response.incomplete"),
											Json.P("response",
													Json.Object(Json.P("output", Json.Array(item)),
																Json.P("status", "incomplete"),
																Json.P("incomplete_details", Json.Object(Json.P("reason", "max_output_tokens"))),
																Json.P("usage", Json.Object(Json.P("input_tokens", 9), Json.P("output_tokens", 7), Json.P("total_tokens", 16)))))).ToJson());
					};
					try{
						using(var response = ApiRequest(prefix,
														token,
														Json.Object(Json.P("model", "lmstud/" + Slot), Json.P("input", "Stream"), Json.P("stream", true), Json.P("max_output_tokens", 7)))){
							using(var reader = new StreamReader(response.GetResponseStream())){
								StringAssert.StartsWith(response.ContentType, "text/event-stream");
								var delta = ReadApiEvent(reader, "response.output_text.delta");
								Assert.AreEqual("Streamed", delta.GetString("delta"));
								Assert.AreEqual("msg_stream", delta.GetString("item_id"));
								finish.Set();
								var completed = ReadApiEvent(reader, "response.incomplete")["response"];
								Assert.AreEqual("max_output_tokens", completed["incomplete_details"].GetString("reason"));
								Assert.AreEqual(16, completed["usage"].GetInt("total_tokens"));
								Assert.AreEqual("msg_stream", completed["output"][0].GetString("id"));
							}
						}
					} finally{ finish.Set(); }
				}
				CheckChatCompletionsFallback(address, token);
				slot.ApiModel = "gpt-6.2-sol";
				slot.ApiReasoningEffort = 1;
				OnForm(() => ModelSlotManager.AddOrUpdate(slot));
				_upstream.Handle = context => {
					Assert.AreEqual("/gateway/openai/responses", context.Request.Url.AbsolutePath);
					var request = ReadRequest(context);
					Assert.AreEqual("gpt-6.2-sol", request.GetString("model"));
					Assert.AreEqual("low", request["reasoning"].GetString("effort"));
					Assert.IsFalse(request["temperature"].Exists);
					context.Response.StatusCode = 400;
					Reply(context, Json.Object(Json.P("error", Json.Object(Json.P("code", "invalid_value"), Json.P("message", "Invalid input")))));
				};
				Assert.AreEqual(HttpStatusCode.BadRequest, ReadApiError(() => PostApi(prefix, token, Json.P("input", "No fallback on rejected input"), Json.P("temperature", 0.4))));
				Assert.IsNull(_upstream.Error, _upstream.Error?.ToString());
			} finally{
				OnForm(() => {
					_form.ApiServer.Stop();
					ModelSlotManager.AddOrUpdate(original);
				});
			}
			CheckClientStreamFailures();
		}
		private static void CheckChatCompletionsFallback(string address, string token){
			var tool = Json.Object(Json.P("name", "lookup"),
									Json.P("strict", true),
									Json.P("parameters",
											Json.Object(Json.P("type", "object"), Json.P("properties", Json.Object()), Json.P("additionalProperties", false), Json.P("required", Json.Array()))));
			var calls = NativeChat.BuildChatCompletionToolCalls(new[]{ new APIClient.ToolCall("call_a", "lookup", "{}"), new APIClient.ToolCall("call_b", "lookup", "{}") });
			var messages = Json.Array(Json.Object(Json.P("role", "user"), Json.P("content", "Look up both items.")),
									Json.Object(Json.P("role", "assistant"), Json.P("tool_calls", calls)),
									Json.Object(Json.P("role", "tool"), Json.P("tool_call_id", "call_a"), Json.P("content", "First result")),
									Json.Object(Json.P("role", "tool"), Json.P("tool_call_id", "call_b"), Json.P("content", "Second result")));
			var probes = 0;
			_upstream.Handle = context => {
				var request = ReadRequest(context);
				if(context.Request.Url.AbsolutePath == "/gateway/openai/responses"){
					Interlocked.Increment(ref probes);
					Assert.AreEqual(true, request["tools"][0].GetBool("strict"));
					Assert.AreEqual("lookup", request["tool_choice"].GetString("name"));
					context.Response.StatusCode = 404;
					return;
				}
				Assert.AreEqual("/gateway/openai/chat/completions", context.Request.Url.AbsolutePath);
				Assert.AreEqual("workflow-model", request.GetString("model"));
				CollectionAssert.AreEqual(new[]{ "user", "assistant", "tool", "tool" }, request["messages"].Select(item => item.GetString("role")).ToArray());
				Assert.AreEqual(2, request["messages"][1]["tool_calls"].Count);
				Assert.AreEqual(true, request["tools"][0]["function"].GetBool("strict"));
				Assert.AreEqual("lookup", request["tool_choice"]["function"].GetString("name"));
				Assert.AreEqual(false, request.GetBool("parallel_tool_calls"));
				Assert.AreEqual(true, request["stream_options"].GetBool("include_usage"));
				context.Response.ContentType = "text/event-stream";
				context.Response.SendChunked = true;
				WriteSse(context.Response, "{\"choices\":[{\"index\":0,\"delta\":{\"content\":\"Both items found\"},\"finish_reason\":null}]}");
				WriteSse(context.Response, "{\"choices\":[{\"index\":0,\"delta\":{},\"finish_reason\":\"stop\"}]}");
				WriteSse(context.Response, "{\"choices\":[],\"usage\":{\"prompt_tokens\":11,\"completion_tokens\":3,\"total_tokens\":14}}");
				WriteSse(context.Response, "[DONE]");
			};
			var body = Json.Object(Json.P("model", "lmstud/" + Slot),
									Json.P("messages", messages),
									Json.P("stream", true),
									Json.P("stream_options", Json.Object(Json.P("include_usage", true))),
									Json.P("parallel_tool_calls", false),
									Json.P("tools", Json.Array(Json.Object(Json.P("type", "function"), Json.P("function", tool)))),
									Json.P("tool_choice", Json.Object(Json.P("type", "function"), Json.P("function", Json.Object(Json.P("name", "lookup"))))));
			using(var response = ApiRequest(address + "/v1/chat/completions", token, body)){
				using(var reader = new StreamReader(response.GetResponseStream())){
					StringAssert.StartsWith(response.ContentType, "text/event-stream");
					var stream = reader.ReadToEnd();
					StringAssert.Contains(stream, "Both items found");
					StringAssert.Contains(stream, "\"finish_reason\":\"stop\"");
					StringAssert.Contains(stream, "\"total_tokens\":14");
					StringAssert.Contains(stream, "data: [DONE]");
				}
			}
			Assert.AreEqual(1, Volatile.Read(ref probes));
		}
		private static void CheckClientStreamFailures(){
			using(var release = new ManualResetEventSlim()){
				using(var finished = new ManualResetEventSlim()){
					_upstream.Handle = context => {
						context.Response.ContentType = "text/event-stream";
						context.Response.SendChunked = true;
						WriteEvent(context.Response, "Pending text");
						release.Wait(TimeoutMs);
						finished.Set();
					};
					Send("Stop this stream");
					try{
						WaitFor(() => Generation.Generating && VisibleReply() == "Pending text", "stream text before Stop");
						OnForm(() => _form.butGen.PerformClick());
						WaitFor(() => ChatIsIdle() && !_form.ChatMessages.Last().NativeBacked, "Stop to release the blocked response");
						Assert.IsFalse(release.IsSet);
					} finally{
						release.Set();
						Assert.IsTrue(finished.Wait(TimeoutMs));
					}
				}
			}
			_upstream.Handle = context => {
				context.Response.ContentType = "text/event-stream";
				context.Response.SendChunked = true;
				WriteEvent(context.Response, "Failed text");
				WriteSse(context.Response, "{\"type\":\"response.failed\",\"response\":{\"status\":\"failed\",\"error\":{\"message\":\"Workflow failure\"}}}");
			};
			Send("Fail this stream");
			WaitFor(() => ChatIsIdle() && VisibleReply() == "Failed text" && !_form.ChatMessages.Last().NativeBacked && _form.ChatMessages.Last().Speaker == Resources.Incomplete,
					"failed text to be marked incomplete and kept out of conversation history");
		}
		private static HttpWebResponse ApiRequest(string url, string token, JsonNode body = default){
			var request = (HttpWebRequest)WebRequest.Create(url);
			request.Proxy = null;
			request.Timeout = request.ReadWriteTimeout = TimeoutMs;
			if(token != null) request.Headers[HttpRequestHeader.Authorization] = "Bearer " + token;
			if(!body.IsNull){
				request.Method = "POST";
				request.ContentType = "application/json";
				var data = Encoding.UTF8.GetBytes(body.ToJson());
				request.ContentLength = data.Length;
				using(var stream = request.GetRequestStream()){ stream.Write(data, 0, data.Length); }
			}
			return (HttpWebResponse)request.GetResponse();
		}
		private static JsonNode PostApi(string url, string token, params JsonMember[] fields){
			var payload = Json.ObjectBuilder(fields);
			payload.Set("model", "lmstud/" + Slot);
			using(var response = ApiRequest(url, token, payload.ToNode())){
				using(var reader = new StreamReader(response.GetResponseStream())){ return Json.Parse(reader.ReadToEnd()); }
			}
		}
		private static HttpStatusCode ReadApiError(Action send){
			try{ send(); } catch(WebException ex) when(ex.Response is HttpWebResponse){
				using(var response = (HttpWebResponse)ex.Response){ return response.StatusCode; }
			}
			Assert.Fail("Expected an HTTP error.");
			return 0;
		}
		private static JsonNode ReadApiEvent(StreamReader reader, string type){
			string line;
			while((line = reader.ReadLine()) != null){
				if(!line.StartsWith("data: ", StringComparison.Ordinal)) continue;
				var item = Json.Parse(line.Substring(6));
				if(item.GetString("type") == type) return item;
			}
			Assert.Fail("The stream ended before " + type);
			return JsonNode.Missing;
		}
		private static T Control<T>(string name) where T : Control{return (T)_form.Controls.Find(name, true).Single();}
		private static T OnForm<T>(Func<T> action){
			Assert.IsNull(_uiError, _uiError?.ToString());
			var pending = _form.BeginInvoke(action);
			Assert.IsTrue(pending.AsyncWaitHandle.WaitOne(TimeoutMs), "The application window did not respond.");
			return (T)_form.EndInvoke(pending);
		}
		private static void OnForm(Action action){
			OnForm(() => {
				action();
				return true;
			});
		}
		private static void WaitFor(Func<bool> condition, string action){
			var watch = Stopwatch.StartNew();
			while(watch.ElapsedMilliseconds < TimeoutMs){
				Assert.IsNull(_upstream.Error, _upstream.Error?.ToString());
				if(OnForm(condition)) return;
				Thread.Sleep(15);
			}
			Assert.Fail("Timed out waiting for " + action + ".");
		}
		private static bool ChatIsIdle(){
			if(Generation.Generating || _form.ChatFileOperationActive) return false;
			using(var lease = ModelSlotManager.TryEnterSlot(Slot, 0)){ return lease != null; }
		}
		private static string VisibleReply(){return _form.panelChat.GetVisiblePlainText(_form.ChatMessages.LastOrDefault());}
		private static void ClickChatAction(int columnFromRight){
			var view = _form.panelChat;
			var size = Math.Max(18, 24*view.DeviceDpi/96);
			var x = Control<VScrollBar>("chatScrollBar").Left - 2 - size*columnFromRight + size/2;
			var point = (IntPtr)(((size/2) << 16) | (x & 0xffff));
			NativeMethods.SendMessage(view.Handle, 0x0201, (IntPtr)1, point);
			NativeMethods.SendMessage(view.Handle, 0x0202, IntPtr.Zero, point);
		}
		private static void PressChatKey(Keys key){
			var view = _form.panelChat;
			view.Focus();
			NativeMethods.SendMessage(view.Handle, 0x0100, (IntPtr)key, IntPtr.Zero);
		}
		private static void Send(string prompt){
			OnForm(() => {
				_form.textInput.Text = prompt;
				_form.butGen.PerformClick();
			});
		}
		private static void WaitForReply(string text){WaitFor(() => ChatIsIdle() && VisibleReply() == text, text);}
		private static JsonNode ReadRequest(HttpListenerContext context){
			using(var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8)){ return Json.Parse(reader.ReadToEnd()); }
		}
		private static JsonNode Message(string text){
			return Json.Object(Json.P("output",
									Json.Array(Json.Object(Json.P("type", "message"),
															Json.P("role", "assistant"),
															Json.P("content", Json.Array(Json.Object(Json.P("type", "output_text"), Json.P("text", text))))))));
		}
		private static JsonNode ToolCall(string id, string name, JsonNode arguments){
			return Json.Object(Json.P("output", Json.Array(Json.Object(Json.P("type", "function_call"), Json.P("call_id", id), Json.P("name", name), Json.P("arguments", arguments.ToJson())))));
		}
		private static void Reply(HttpListenerContext context, JsonNode body){Write(context, Encoding.UTF8.GetBytes(body.ToJson()), "application/json");}
		private static void Write(HttpListenerContext context, byte[] bytes, string type = "application/octet-stream"){
			context.Response.ContentType = type;
			context.Response.ContentLength64 = bytes.Length;
			context.Response.OutputStream.Write(bytes, 0, bytes.Length);
		}
		private static void WriteEvent(HttpListenerResponse response, string text){WriteSse(response, Json.Object(Json.P("type", "response.output_text.delta"), Json.P("delta", text)).ToJson());}
		private static void WriteSse(HttpListenerResponse response, string data){
			var bytes = Encoding.UTF8.GetBytes("data: " + data + "\n\n");
			response.OutputStream.Write(bytes, 0, bytes.Length);
			response.OutputStream.Flush();
		}
		private static void CloseDialog(){
			var dialog = FindDialog();
			if(dialog != IntPtr.Zero) PostMessage(dialog, 0x0010, IntPtr.Zero, IntPtr.Zero);
		}
		private static IntPtr FindDialog(){
			var dialog = IntPtr.Zero;
			EnumThreadWindows(GetCurrentThreadId(),
							(window, state) => {
								if(window == _form.Handle || GetDlgItem(window, 1) == IntPtr.Zero) return true;
								dialog = window;
								return false;
							},
							IntPtr.Zero);
			return dialog;
		}
		[DllImport("kernel32.dll")]
		private static extern uint GetCurrentThreadId();
		[DllImport("user32.dll")]
		private static extern bool EnumThreadWindows(uint threadId, EnumWindowCallback callback, IntPtr state);
		[DllImport("user32.dll")]
		private static extern IntPtr GetDlgItem(IntPtr window, int id);
		[DllImport("user32.dll")]
		private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
		private delegate bool EnumWindowCallback(IntPtr window, IntPtr state);
		private sealed class LoopbackServer : IDisposable{
			private readonly HttpListener _listener = new HttpListener();
			private readonly Thread _thread;
			private readonly CountdownEvent _workers;
			internal readonly string Url = "http://127.0.0.1:" + FreePort();
			internal volatile Exception Error;
			internal volatile Action<HttpListenerContext> Handle;
			internal LoopbackServer(bool parallel = false){
				if(parallel) _workers = new CountdownEvent(1);
				_listener.Prefixes.Add(Url + "/");
				_listener.Start();
				_thread = new Thread(Listen){ IsBackground = true };
				_thread.Start();
			}
			public void Dispose(){
				_listener.Close();
				Assert.IsTrue(_thread.Join(TimeoutMs), "The loopback server did not stop.");
				if(_workers != null){
					_workers.Signal();
					Assert.IsTrue(_workers.Wait(TimeoutMs), "A loopback request did not finish.");
					_workers.Dispose();
				}
			}
			private void Listen(){
				while(_listener.IsListening){
					HttpListenerContext context;
					try{ context = _listener.GetContext(); } catch(HttpListenerException){ return; } catch(ObjectDisposedException){ return; }
					if(_workers == null){ Serve(context); } else{
						_workers.AddCount();
						ThreadPool.QueueUserWorkItem(_ => {
							try{ Serve(context); } finally{ _workers.Signal(); }
						});
					}
				}
			}
			private void Serve(HttpListenerContext context){
				try{ Handle(context); } catch(Exception ex){
					Error = ex;
					try{ context.Response.StatusCode = 500; } catch(InvalidOperationException){}
				} finally{
					try{ context.Response.Close(); } catch(HttpListenerException){} catch(ObjectDisposedException){}
				}
			}
			internal static int FreePort(){
				var socket = new TcpListener(IPAddress.Loopback, 0);
				socket.Start();
				var port = ((IPEndPoint)socket.LocalEndpoint).Port;
				socket.Stop();
				return port;
			}
		}
	}
}