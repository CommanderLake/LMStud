using System;
using System.Collections.Concurrent;
using System.Linq;
using System.IO;
using System.Windows.Forms;
namespace LMStud{
	internal static class Common{
		internal static string ActiveModelSlotName;
		internal static bool APIServerEnable;
		internal static int APIServerPort;
		internal static int BatchSize;
		internal static bool CMDEnable;
		internal static int CMDTimeoutMs;
		internal static int CtxSize;
		internal static bool DateTimeEnable;
		internal static string FileBaseDir;
		internal static bool FileCreateEnable;
		internal static bool FileListEnable;
		internal static bool FileReadEnable;
		internal static bool FileWriteEnable;
		internal static CheckState FlashAttn;
		internal static float FreqThreshold;
		internal static int GenDelay;
		internal static string GoogleAPIKey;
		internal static bool GoogleSearchEnable;
		internal static string GoogleSearchID;
		internal static int GoogleSearchResultCount;
		internal static int GPULayers;
		internal static float MinP;
		internal static bool MLock;
		internal static bool MMap;
		internal static bool OffloadKQV;
		internal static bool OffloadOP;
		internal static bool SwaFull;
		internal static string ModelsDir;
		internal static int MtpDraftTokens;
		internal static int NGen;
		internal static int NThreads;
		internal static int NThreadsBatch;
		internal static NativeMethods.GgmlNumaStrategy NumaStrat;
		internal static float RepPen;
		internal static bool Speak;
		internal static string SystemPrompt;
		internal static float Temp;
		internal static int TopK;
		internal static float TopP;
		internal static NativeMethods.QuantType KType;
		internal static NativeMethods.QuantType VType;
		internal static bool UseWhisperVAD;
		internal static string VADModel;
		internal static float VADThreshold;
		internal static string WakeWord;
		internal static float WakeWordSimilarity;
		internal static bool WebpageFetchEnable;
		internal static string WhisperModel;
		internal static float WhisperTemp;
		internal static bool WhisperUseGPU;
		internal static bool LlModelLoaded => LoadedLocalSlots.Keys.Any(NativeMethods.IsModelSlotLoaded);
		internal static ListViewItem LoadedModel;
		internal static readonly ConcurrentDictionary<string, ListViewItem> LoadedLocalSlots = new ConcurrentDictionary<string, ListViewItem>(StringComparer.OrdinalIgnoreCase);
		internal static readonly string[] ReasoningEffortValues ={ null, "none", "low", "medium", "high", "xhigh" };
		internal static readonly string[] ReasoningSummaryValues ={ null, "auto", "concise", "detailed" };
		internal static string GetReasoningEffort(int index){return GetReasoningValue(ReasoningEffortValues, index);}
		internal static string GetReasoningSummaryType(int index){return GetReasoningValue(ReasoningSummaryValues, index);}
		private static string GetReasoningValue(string[] values, int index){return index > 0 && index < values.Length ? values[index] : null;}
		internal static string GetPathRelativeToModelsDir(string path){
			if(string.IsNullOrWhiteSpace(path)) return "";
			if(string.IsNullOrWhiteSpace(ModelsDir)) return path;
			try{
				var fullPath = Path.GetFullPath(path).TrimEnd('\\', '/');
				var fullModelsDir = Path.GetFullPath(ModelsDir).TrimEnd('\\', '/');
				var isInsideModelsDir = string.Equals(fullPath, fullModelsDir, StringComparison.OrdinalIgnoreCase)
										|| (fullPath.StartsWith(fullModelsDir, StringComparison.OrdinalIgnoreCase)
											&& fullPath.Length > fullModelsDir.Length
											&& (fullPath[fullModelsDir.Length] == '\\' || fullPath[fullModelsDir.Length] == '/'));
				if(!isInsideModelsDir) return path;
				if(fullPath.Length == fullModelsDir.Length) return "";
				return fullPath.Substring(fullModelsDir.Length).TrimStart('\\', '/');
			} catch{
				var modelsDir = ModelsDir.TrimEnd('\\', '/');
				var isInsideModelsDir = string.Equals(path, modelsDir, StringComparison.OrdinalIgnoreCase)
										|| (path.StartsWith(modelsDir, StringComparison.OrdinalIgnoreCase)
											&& path.Length > modelsDir.Length
											&& (path[modelsDir.Length] == '\\' || path[modelsDir.Length] == '/'));
				return isInsideModelsDir ? path.Substring(modelsDir.Length).TrimStart('\\', '/') : path;
			}
		}
	}
}