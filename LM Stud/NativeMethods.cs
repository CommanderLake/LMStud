using System;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
namespace LMStud{
	internal static class NativeMethods{
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		public delegate IntPtr ManagedToolCallback([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
													[MarshalAs(UnmanagedType.LPUTF8Str)] string name,
													[MarshalAs(UnmanagedType.LPUTF8Str)] string argsJson);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		public delegate void RetokenizationCallback([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName, int active);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		public delegate void SpeechEndCallback();
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		public delegate void TokenCallback([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
											[MarshalAs(UnmanagedType.LPUTF8Str)] string think,
											[MarshalAs(UnmanagedType.LPUTF8Str)] string message,
											int tokenCount,
											int tokensTotal,
											double ftTime,
											int tool);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		public delegate void WhisperCallback([MarshalAs(UnmanagedType.LPUTF8Str)] string transcription);
		public enum GgmlNumaStrategy{
			Disabled = 0,
			Distribute = 1,
			Isolate = 2,
			Numactl = 3,
			Mirror = 4,
			Count
		}
		public enum QuantType{
			Default = 0,
			Q4_0 = 1,
			Q5_0 = 2,
			Q8_0 = 3,
			FP16 = 4,
			Q4_1 = 5,
			Q5_1 = 6,
			IQ4_NL = 7,
			F8_E4M3 = 8,
			BF16 = 9,
			FP32 = 10,
			Q2_K = 11,
			Q3_K = 12,
			Q4_K = 13,
			Q5_K = 14,
			Q6_K = 15
		}
		public enum StudError{
			Success = 0,
			CantLoadModel = -1,
			ModelNotLoaded = -2,
			CantCreateContext = -3,
			CantCreateSampler = -4,
			CantApplyTemplate = -5,
			ContextFull = -6,
			LlamaDecodeError = -7,
			IndexOutOfRange = -8,
			CantTokenizePrompt = -9,
			CantConvertToken = -10,
			ChatParseError = -11,
			GpuOutOfMemory = -12,
			CantLoadWhisperModel = -13,
			CantLoadVADModel = -14,
			CantInitAudioCapture = -15,
			Generic = -16,
			CantLoadVisionProjector = -17,
			VisionProjectorNotLoaded = -18,
			CantDecodeImage = -19,
			DraftUnavailable = -20,
			Cancelled = -21,
			CantLoadParakeetModel = -22,
			ParakeetUnavailable = -23
		}
		private const string DllName = "Stud.dll";
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr RequestOutboundApi([MarshalAs(UnmanagedType.LPUTF8Str)] string request, ref int chatFallback, OutboundApiCallback callback, IntPtr userData);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr ParseApiResponse([MarshalAs(UnmanagedType.LPUTF8Str)] string json);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr PrepareLocalApiHistory([MarshalAs(UnmanagedType.LPUTF8Str)] string history);
		public static string GetLastError(){
			var ptr = GetLastErrorMessage();
			if(ptr == IntPtr.Zero) return string.Empty;
			return ReadUtf8(ptr);
		}
		internal static string ReadUtf8AndFree(IntPtr ptr){
			if(ptr == IntPtr.Zero) return string.Empty;
			try{ return ReadUtf8(ptr); } finally{ FreeMemory(ptr); }
		}
		internal static string ReadUtf8AndFreeOptional(IntPtr ptr){
			if(ptr == IntPtr.Zero) return null;
			try{ return ReadUtf8(ptr); } finally{ FreeMemory(ptr); }
		}
		internal static string ReadUtf8(IntPtr ptr){
			if(ptr == IntPtr.Zero) return string.Empty;
			var length = 0;
			while(Marshal.ReadByte(ptr, length) != 0) length++;
			return ReadUtf8(ptr, length);
		}
		internal static string ReadUtf8(IntPtr ptr, int length){
			var buffer = new byte[length];
			Marshal.Copy(ptr, buffer, 0, length);
			return Encoding.UTF8.GetString(buffer);
		}
		internal static string FormatJsonDisplay(string json){return ReadUtf8AndFree(FormatJsonForDisplay(json ?? ""));}
		internal static string FormatToolOutputDisplay(string result){return ReadUtf8AndFree(FormatToolOutputForDisplay(result ?? ""));}
		internal static string FormatToolCallDisplay(string message){return ReadUtf8AndFree(FormatToolCallForDisplay(message ?? ""));}
		internal static string JsonPrettyNative(string json){return ReadUtf8AndFree(JsonPretty(json ?? ""));}
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetHWnd(IntPtr hWnd);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void BackendInit();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr GetLocalOffloadDevices();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError LoadLocalSlotWithDevices([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
																[MarshalAs(UnmanagedType.LPUTF8Str)] string filename,
																[MarshalAs(UnmanagedType.LPUTF8Str)] string jinjaTemplate,
																[MarshalAs(UnmanagedType.LPUTF8Str)] string draftPath,
																[MarshalAs(UnmanagedType.LPUTF8Str)] string devicesJson,
																in LocalModelOptions model,
																in LocalContextOptions context,
																in SamplingOptions sampling,
																out LocalSlotStage stage,
																out IntPtr detail);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern unsafe StudError UpdateLocalSlot([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
																[MarshalAs(UnmanagedType.LPUTF8Str)] string draftPath,
																LocalContextOptions* context,
																SamplingOptions* sampling,
																out LocalSlotStage stage,
																out IntPtr detail);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		private static extern IntPtr GetLoadedLocalModelPath([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);
		internal static string LoadedLocalModelPath(string slotName){return ReadUtf8AndFreeOptional(GetLoadedLocalModelPath(slotName));}
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern int GetLocalSlotContextLength([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		[return: MarshalAs(UnmanagedType.I1)]
		internal static extern bool IsModelSlotLoaded([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void FreeModelSlot([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void FreeAllModelSlots();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr InspectGguf([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out int contextLength, out int offloadLayers);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr GetFirstGgufShard([MarshalAs(UnmanagedType.LPUTF8Str)] string path);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr GetMissingGgufShard([MarshalAs(UnmanagedType.LPUTF8Str)] string path);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr GetGgufShardPaths([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int maxShards);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		[return: MarshalAs(UnmanagedType.I1)]
		internal static extern bool HasVisionProjector([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError ResetChat([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError CompactChatReasoning([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName, out int keepLatestTurn);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetTokenCallback(TokenCallback cb);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetRetokenizationCallback(RetokenizationCallback cb);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetManagedToolCallback(ManagedToolCallback cb);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void StreamManagedToolOutput([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName, [MarshalAs(UnmanagedType.LPUTF8Str)] string text);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr FormatJsonForDisplay([MarshalAs(UnmanagedType.LPUTF8Str)] string json);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr FormatToolOutputForDisplay([MarshalAs(UnmanagedType.LPUTF8Str)] string result);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr FormatToolCallForDisplay([MarshalAs(UnmanagedType.LPUTF8Str)] string message);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr JsonPretty([MarshalAs(UnmanagedType.LPUTF8Str)] string json);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern int JsonGetKind([MarshalAs(UnmanagedType.LPUTF8Str)] string json);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr JsonGetProperty([MarshalAs(UnmanagedType.LPUTF8Str)] string objectJson, [MarshalAs(UnmanagedType.LPUTF8Str)] string key);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr JsonObjectKeys([MarshalAs(UnmanagedType.LPUTF8Str)] string objectJson);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern int JsonArrayCount([MarshalAs(UnmanagedType.LPUTF8Str)] string arrayJson);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr JsonArrayItem([MarshalAs(UnmanagedType.LPUTF8Str)] string arrayJson, int index);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr JsonReadStringValue([MarshalAs(UnmanagedType.LPUTF8Str)] string rawValue);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr JsonMakeString([MarshalAs(UnmanagedType.LPUTF8Str)] string value);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetLocalSlotThreads([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName, int threads, int batchThreads);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern int LlamaMemSize([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError DialecticRelaySwap([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
															[MarshalAs(UnmanagedType.LPUTF8Str)] string fromSlotName,
															[MarshalAs(UnmanagedType.LPUTF8Str)] string toSlotName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError SetSystemPrompt([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
														[MarshalAs(UnmanagedType.LPUTF8Str)] string prompt,
														[MarshalAs(UnmanagedType.LPUTF8Str)] string toolsPrompt);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError SetMessageAt([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
													int index,
													[MarshalAs(UnmanagedType.LPUTF8Str)] string think,
													[MarshalAs(UnmanagedType.LPUTF8Str)] string message);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError SetMessageAtJson([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
														int index,
														[MarshalAs(UnmanagedType.LPUTF8Str)] string think,
														[MarshalAs(UnmanagedType.LPUTF8Str)] string contentJson);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError RemoveMessageAt([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName, int index);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError RemoveMessagesStartingAt([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName, int index);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError AddMessage([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
													MessageRole role,
													[MarshalAs(UnmanagedType.LPUTF8Str)] string think,
													[MarshalAs(UnmanagedType.LPUTF8Str)] string message);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError SyncChatMessagesJson([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName, [MarshalAs(UnmanagedType.LPUTF8Str)] string messagesJson);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr GetChatMessagesJson([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError GenerateWithTools([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
															MessageRole role,
															[MarshalAs(UnmanagedType.LPUTF8Str)] string prompt,
															int nPredict,
															bool callback);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError GenerateWithToolsJson([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
																MessageRole role,
																[MarshalAs(UnmanagedType.LPUTF8Str)] string contentJson,
																int nPredict,
																bool callback);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError GenerateLocalApi([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
														[MarshalAs(UnmanagedType.LPUTF8Str)] string messageJson,
														[MarshalAs(UnmanagedType.LPUTF8Str)] string historyJson,
														[MarshalAs(UnmanagedType.LPUTF8Str)] string instructions,
														[MarshalAs(UnmanagedType.LPUTF8Str)] string toolsJson,
														int maxTokens,
														float temperature,
														float topP,
														LocalApiSnapshot prior,
														[MarshalAs(UnmanagedType.I1)] bool captureSnapshot,
														out LocalApiSnapshot snapshot,
														LocalApiText text,
														LocalApiCancel cancel,
														IntPtr userData,
														out IntPtr responseJson,
														out int tokenCount,
														out IntPtr detail);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void FreeLocalApiSnapshot(IntPtr snapshot);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void MCPStart();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void MCPAbortAll();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern uint MCPGetCatalogRevision();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		[return: MarshalAs(UnmanagedType.I1)]
		internal static extern bool MCPIsConnected([MarshalAs(UnmanagedType.LPUTF8Str)] string serverId);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr MCPConnectStdio([MarshalAs(UnmanagedType.LPUTF8Str)] string serverId,
													[MarshalAs(UnmanagedType.LPUTF8Str)] string commandLine,
													[MarshalAs(UnmanagedType.LPUTF8Str)] string workingDirectory,
													int timeoutMs);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr MCPConnectHttp([MarshalAs(UnmanagedType.LPUTF8Str)] string serverId,
													[MarshalAs(UnmanagedType.LPUTF8Str)] string url,
													[MarshalAs(UnmanagedType.LPUTF8Str)] string customHeader,
													int timeoutMs);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr MCPDisconnect([MarshalAs(UnmanagedType.LPUTF8Str)] string serverId);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void MCPDisconnectAll();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr MCPRefreshTools([MarshalAs(UnmanagedType.LPUTF8Str)] string serverId);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr MCPBuildToolsJson();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void MCPRegisterToolsForSlot([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		[return: MarshalAs(UnmanagedType.I1)]
		internal static extern bool MCPHasTool([MarshalAs(UnmanagedType.LPUTF8Str)] string exposedName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr MCPExecuteTool([MarshalAs(UnmanagedType.LPUTF8Str)] string exposedName, [MarshalAs(UnmanagedType.LPUTF8Str)] string argumentsJson);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr MCPListServers();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void StopGeneration([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr ExecuteTool([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
												[MarshalAs(UnmanagedType.LPUTF8Str)] string name,
												[MarshalAs(UnmanagedType.LPUTF8Str)] string argsJson);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr GetToolsJson([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName, out int length);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetGoogle([MarshalAs(UnmanagedType.LPUTF8Str)] string apiKey, [MarshalAs(UnmanagedType.LPUTF8Str)] string searchEngineID, int resultCount);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetFileBaseDir([MarshalAs(UnmanagedType.LPUTF8Str)] string dir);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void RegisterTools([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
												bool dateTime,
												bool googleSearch,
												bool webpageFetch,
												bool fileList,
												bool fileCreate,
												bool fileRead,
												bool fileWrite,
												bool commandPrompt);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void AddTool([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName,
											[MarshalAs(UnmanagedType.LPUTF8Str)] string name,
											[MarshalAs(UnmanagedType.LPUTF8Str)] string description,
											[MarshalAs(UnmanagedType.LPUTF8Str)] string parameters,
											IntPtr handler);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void ClearTools([MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr GetLastErrorMessage();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void ClearLastErrorMessage();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void CloseCommandPrompt();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void ClearWebCache();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetWhisperCallback(WhisperCallback cb);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetSpeechEndCallback(SpeechEndCallback cb);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern SpeechModelKind GetSpeechModelKind([MarshalAs(UnmanagedType.LPUTF8Str)] string path);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern IntPtr GetWhisperLanguage(int id, out IntPtr name);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetWhisperLanguage([MarshalAs(UnmanagedType.LPUTF8Str)] string language);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern StudError LoadSpeechModel([MarshalAs(UnmanagedType.LPUTF8Str)] string modelPath,
														int nThreads,
														int gpuDevice,
														[MarshalAs(UnmanagedType.I1)] bool useVAD,
														[MarshalAs(UnmanagedType.LPUTF8Str)] string vadModel);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void UnloadWhisperModel();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		[return: MarshalAs(UnmanagedType.I1)]
		internal static extern bool StartSpeechTranscription();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void StopSpeechTranscription();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetWakeCommand([MarshalAs(UnmanagedType.LPUTF8Str)] string wakeCmd);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetVADThresholds(float threshold, float freq);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetWakeWordSimilarity(float similarity);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetWhisperTemp(float temp);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetSilenceTimeout(int milliseconds);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void SetCommandPromptTimeout(int milliseconds);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
		internal static extern void SetCommittedText([MarshalAs(UnmanagedType.LPUTF8Str)] string text);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
		internal static extern IntPtr PerformHttpGet([MarshalAs(UnmanagedType.LPUTF8Str)] string url);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
		internal static extern IntPtr BuildHuggingFaceDownloadUrl([MarshalAs(UnmanagedType.LPUTF8Str)] string baseUrl,
																[MarshalAs(UnmanagedType.LPUTF8Str)] string repo,
																[MarshalAs(UnmanagedType.LPUTF8Str)] string revision,
																[MarshalAs(UnmanagedType.LPUTF8Str)] string file);
		[StructLayout(LayoutKind.Sequential)]
		internal struct HugFileMetadata{
			internal long Size;
			[MarshalAs(UnmanagedType.LPStr)] internal string Sha256;
		}
		internal static HugDownloadResult DownloadHuggingFaceModel(string modelsDirectory, string baseUrl, string repo, string revision, string file,
			HugDownloadProgress progress, out IntPtr detail, out int transferError, HugFileMetadata[] parts = null){
			return DownloadHuggingFaceModelWithMetadata(modelsDirectory, baseUrl, repo, revision, file, parts, parts?.Length ?? 0, progress, out detail, out transferError);
		}
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		private static extern HugDownloadResult DownloadHuggingFaceModelWithMetadata(
			[MarshalAs(UnmanagedType.LPUTF8Str)] string modelsDirectory,
			[MarshalAs(UnmanagedType.LPUTF8Str)] string baseUrl,
			[MarshalAs(UnmanagedType.LPUTF8Str)] string repo,
			[MarshalAs(UnmanagedType.LPUTF8Str)] string revision,
			[MarshalAs(UnmanagedType.LPUTF8Str)] string file,
			[In] HugFileMetadata[] parts, int partCount, HugDownloadProgress progress, out IntPtr detail, out int transferError);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
		internal static extern void FreeMemory(IntPtr ptr);
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void CurlGlobalInit();
		[DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
		internal static extern void CurlGlobalCleanup();
		[DllImport("user32.dll")]
		internal static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal delegate int HugDownloadProgress(double fraction);
		internal enum SpeechModelKind{ Unknown, Whisper, Silero, Parakeet }
		internal enum HugDownloadResult{
			Success,
			Cancelled,
			InvalidPath,
			InvalidGguf,
			TransferFailed,
			InstallFailed,
			InvalidSpeechModel,
			SizeMismatch,
			ChecksumMismatch
		}
		internal enum OutboundApiEvent{
			Poll,
			Text,
			Response
		}
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal delegate int OutboundApiCallback(OutboundApiEvent kind, IntPtr data, UIntPtr length, IntPtr userData);
		internal enum LocalSlotStage{
			Model,
			Context,
			Sampler
		}
		[StructLayout(LayoutKind.Sequential)]
		internal struct LocalModelOptions{
			internal int GpuLayers, NumaStrategy, MemoryMap, MemoryLock;
		}
		[StructLayout(LayoutKind.Sequential)]
		internal struct LocalContextOptions{
			internal int ContextSize, BatchSize, FlashAttn, OffloadKqv, OffloadOp, Threads, BatchThreads, KType, VType, MtpTokens, SwaFull, DraftTokens;
		}
		[StructLayout(LayoutKind.Sequential)]
		internal struct SamplingOptions{
			internal float MinP, TopP;
			internal int TopK;
			internal float Temperature, RepeatPenalty;
		}
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal delegate int LocalApiText([MarshalAs(UnmanagedType.LPUTF8Str)] string delta, IntPtr userData);
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal delegate int LocalApiCancel(IntPtr userData);
	}
	internal sealed class LocalApiSnapshot : SafeHandleZeroOrMinusOneIsInvalid{
		internal static readonly LocalApiSnapshot Empty = new LocalApiSnapshot();
		internal LocalApiSnapshot() : base(true){}
		protected override bool ReleaseHandle(){
			NativeMethods.FreeLocalApiSnapshot(handle);
			return true;
		}
	}
}