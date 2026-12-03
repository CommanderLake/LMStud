using System.Collections.Generic;
using System.Linq;
namespace LMStud{
	internal sealed class Gguf{
		private readonly JsonNode _inspection;
		internal readonly int ContextLength;
		internal readonly int OffloadLayers;
		internal IEnumerable<JsonProperty> Metadata => _inspection["metadata"].Properties();
		internal string ChatTemplate => _inspection.GetString("chatTemplate");
		private Gguf(string json, int contextLength, int offloadLayers){
			_inspection = new JsonNode(json);
			ContextLength = contextLength;
			OffloadLayers = offloadLayers;
		}
		internal static Gguf Inspect(string path){
			var json = NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.InspectGguf(path, out var contextLength, out var offloadLayers));
			return json == null ? null : new Gguf(json, contextLength, offloadLayers);
		}
		internal static string FirstShard(string path){return NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.GetFirstGgufShard(path)) ?? path;}
		internal static string MissingShard(string path){return NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.GetMissingGgufShard(path));}
		internal static string FindVisionProjector(string path){return NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.FindGgufVisionProjector(path));}
		internal static string[] ShardPaths(string path, int maxShards){
			var json = NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.GetGgufShardPaths(path, maxShards));
			return json == null ? null : new JsonNode(json).Select(part => part.AsString()).ToArray();
		}
	}
}
