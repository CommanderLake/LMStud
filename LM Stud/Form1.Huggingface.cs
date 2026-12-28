using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using LMStud.Properties;
namespace LMStud{
	public partial class Form1{
		private const string WhisperRepository = "ggerganov/whisper.cpp";
		private const string ParakeetRepository = "ggml-org/parakeet-GGUF";
		private const string VadRepository = "ggml-org/whisper-vad";
		private static readonly string[] SpeechRepositories = {
			WhisperRepository,
			ParakeetRepository,
			VadRepository,
			"distil-whisper/distil-large-v3.5-ggml",
			"distil-whisper/distil-large-v3-ggml",
			"BELLE-2/Belle-whisper-large-v3-turbo-zh-ggml",
			"kotoba-tech/kotoba-whisper-v2.0-ggml",
			"akashmjn/tinydiarize-whisper.cpp"
		};
		private bool SearchingSpeech => comboHugType.SelectedIndex == 1;
		private readonly string _huggingFaceUrl;
		private readonly Action<string, MessageBoxIcon> _showDownloadNotification;
		private volatile bool _cancelDownload;
		private bool _downloading;
		private int _hugFileRequest;
		private string _hugRevision;
		private string _modelName;
		private string _uploader;
		private void ListViewHugFiles_MouseDown(object sender, MouseEventArgs args){
			if(args.Button != MouseButtons.Right) return;
			var item = listViewHugFiles.GetItemAt(args.X, args.Y);
			if(item == null){
				listViewHugFiles.SelectedItems.Clear();
				return;
			}
			item.Selected = true;
			item.Focused = true;
		}
		private void ContextHugFiles_Opening(object sender, CancelEventArgs e){e.Cancel = !CanCopyUrl();}
		private void CopyURLToolStripMenuItem_Click(object sender, EventArgs e){
			if(!CanCopyUrl()) return;
			var fileName = listViewHugFiles.SelectedItems[0].SubItems[0].Text;
			var url = NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.BuildHuggingFaceDownloadUrl(_huggingFaceUrl, $"{_uploader}/{_modelName}", null, fileName));
			if(url != null)
				try{ Clipboard.SetText(url); } catch(ExternalException){}
		}
		private bool CanCopyUrl(){return listViewHugFiles.SelectedItems.Count > 0 && !string.IsNullOrEmpty(_uploader) && !string.IsNullOrEmpty(_modelName);}
		private void TextSearchTerm_KeyDown(object sender, KeyEventArgs e){
			if(e.KeyCode != Keys.Enter) return;
			e.SuppressKeyPress = true;
			HugSearch(textSearchTerm.Text);
		}
		private void ButSearch_Click(object sender, EventArgs e){HugSearch(textSearchTerm.Text);}
		private void ButDownload_Click(object sender, EventArgs e){
			if(_downloading){
				_cancelDownload = true;
				butDownload.Enabled = false;
				return;
			}
			if(!CanCopyUrl()){
				MessageBox.Show(Resources.Please_select_an_item_from_both_lists_, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}
			var file = listViewHugFiles.SelectedItems[0];
			HugDownloadModel($"{_uploader}/{_modelName}", _hugRevision, file.Text, (NativeMethods.HugFileMetadata[])file.Tag);
		}
		private void ResetHugResults(){
			++_hugFileRequest;
			_uploader = _modelName = _hugRevision = null;
			listViewHugSearch.Items.Clear();
			listViewHugFiles.Items.Clear();
			butSearch.Enabled = true;
		}
		private static ListViewItem RepositoryItem(string id, JsonNode model = default){
			var parts = id.Split('/');
			var item = new ListViewItem(new[]{ parts[1], parts[0], model.GetString("likes"), model.GetString("downloads"), model.GetString("trendingScore"), model.GetString("createdAt") });
			item.Name = id;
			return item;
		}
		private void ComboHugType_SelectedIndexChanged(object sender, EventArgs e){
			if(SearchingSpeech) ShowSpeechRepositories();
			else{
				textSearchTerm.Clear();
				ResetHugResults();
			}
		}
		private void ShowSpeechRepositories(){
			textSearchTerm.Clear();
			ResetHugResults();
			listViewHugSearch.Items.AddRange(SpeechRepositories.Select(id => RepositoryItem(id)).ToArray());
		}
		private void SelectHugRepository(string id){
			var item = listViewHugSearch.Items[id];
			item.Selected = true;
			item.Focused = true;
			item.EnsureVisible();
		}
		private void OpenSpeechCatalog(string id){
			tabControlMain.SelectedTab = tabPageHuggingFace;
			if(SearchingSpeech) ShowSpeechRepositories();
			else comboHugType.SelectedIndex = 1;
			SelectHugRepository(id);
		}
		private static bool IsSpeechCandidate(string file, bool direct = false){
			if(file == null || !file.EndsWith(".bin", StringComparison.OrdinalIgnoreCase)) return false;
			var name = file.Substring(file.LastIndexOf('/') + 1);
			if(file.IndexOf(".mlmodelc/", StringComparison.OrdinalIgnoreCase) >= 0
				|| name.EndsWith("_encoder.bin", StringComparison.OrdinalIgnoreCase)
				|| name.EndsWith("_decoder.bin", StringComparison.OrdinalIgnoreCase)
				|| name.EndsWith("_joint.bin", StringComparison.OrdinalIgnoreCase)
				|| name.StartsWith("pytorch_model", StringComparison.OrdinalIgnoreCase)
				|| name.Equals("training_args.bin", StringComparison.OrdinalIgnoreCase)
				|| name.Equals("adapter_model.bin", StringComparison.OrdinalIgnoreCase)) return false;
			// A directly entered repository may use its own filenames. Check the actual header before installation.
			return direct || name.IndexOf("ggml", StringComparison.OrdinalIgnoreCase) >= 0
				|| name.IndexOf("whisper", StringComparison.OrdinalIgnoreCase) >= 0
				|| name.StartsWith("parakeet-tdt-", StringComparison.OrdinalIgnoreCase)
				|| name.IndexOf("silero", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		private static string RepositoryId(string text){
			if(Uri.TryCreate(text, UriKind.Absolute, out var url) && url.Host.Equals("huggingface.co", StringComparison.OrdinalIgnoreCase)){
				text = url.AbsolutePath.Trim('/');
				if(text.EndsWith("/tree/main", StringComparison.Ordinal)) text = text.Substring(0, text.Length - "/tree/main".Length);
			}
			return Regex.IsMatch(text, @"^[\w-]+/[\w-][\w.-]*$") && !text.Contains("..") ? text : null;
		}
		private ListViewItem[] SearchRepositories(string term, bool speech){
			var query = speech ? "full=true&limit=100" : "filter=gguf";
			var url = $"{_huggingFaceUrl}/api/models?{query}&search={Uri.EscapeDataString(term)}";
			var json = NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.PerformHttpGet(url));
			if(json == null || json.StartsWith("Error:") || json.StartsWith("{\"error\":")) throw new Exception(json);
			var items = new List<ListViewItem>();
			foreach(var model in Json.Parse(json)){
				if(!model.IsObject) continue;
				var id = model.GetString("id");
				if(string.IsNullOrEmpty(id) || id.Split('/').Length != 2) continue;
				if(speech){
					// Many unrelated GGML repositories also contain ggml-model.bin.
					if(id.IndexOf("whisper", StringComparison.OrdinalIgnoreCase) < 0 && id.IndexOf("silero", StringComparison.OrdinalIgnoreCase) < 0
						&& id.IndexOf("parakeet", StringComparison.OrdinalIgnoreCase) < 0
						&& model.GetString("pipeline_tag") != "automatic-speech-recognition") continue;
					if(!model["siblings"].Any(file => IsSpeechCandidate(file.GetString("rfilename")))) continue;
				}
				items.Add(RepositoryItem(id, model));
			}
			if(speech){
				// The first page of search results can omit the official model repository.
				var missing = SpeechRepositories.Where(id => id.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
					&& !items.Any(item => string.Equals(id, item.Name, StringComparison.OrdinalIgnoreCase)));
				items.InsertRange(0, missing.Select(id => RepositoryItem(id)).ToArray());
			}
			return items.ToArray();
		}
		private async void HugSearch(string term){
			term = term.Trim();
			var speech = SearchingSpeech;
			if(term.Length == 0){
				if(speech) ShowSpeechRepositories();
				return;
			}
			ResetHugResults();
			var repo = RepositoryId(term);
			if(repo != null){
				var item = RepositoryItem(repo);
				item.Tag = true;
				listViewHugSearch.Items.Add(item);
				SelectHugRepository(repo);
				return;
			}
			var request = _hugFileRequest;
			butSearch.Enabled = false;
			try{
				var items = await Task.Run(() => SearchRepositories(term, speech));
				if(request == _hugFileRequest && !IsDisposed) listViewHugSearch.Items.AddRange(items);
			} catch(Exception ex){
				if(request == _hugFileRequest && !IsDisposed)
					MessageBox.Show(this, string.Format(Resources.Model_search_error___0_, ex.Message), Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Error);
			} finally{
				if(request == _hugFileRequest && !IsDisposed) butSearch.Enabled = true;
			}
		}
		private void ListViewHugSearch_SelectedIndexChanged(object sender, EventArgs e){
			if(listViewHugSearch.SelectedItems.Count == 0){
				++_hugFileRequest;
				_uploader = _modelName = _hugRevision = null;
				listViewHugFiles.Items.Clear();
				return;
			}
			var selectedItem = listViewHugSearch.SelectedItems[0];
			HugLoadFiles(selectedItem.SubItems[1].Text, selectedItem.SubItems[0].Text, SearchingSpeech ? ".bin" : ".gguf", selectedItem.Tag is true);
		}
		private void HugLoadFiles(string uploader, string modelName, string fileExtension, bool direct){
			if(string.IsNullOrEmpty(uploader) || string.IsNullOrEmpty(modelName)) return;
			var request = ++_hugFileRequest;
			var repoId = $"{uploader}/{modelName}";
			_uploader = uploader;
			_modelName = modelName;
			_hugRevision = null;
			listViewHugFiles.Items.Clear();
			ThreadPool.QueueUserWorkItem(_ => {
				ListViewItem[] items = null;
				string revision = null;
				string error = null;
				try{
					var infoUrl = $"{_huggingFaceUrl}/api/models/{repoId}?blobs=true";
					var infoJson = NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.PerformHttpGet(infoUrl));
					if(infoJson == null) throw new ArgumentNullException();
					if(infoJson.StartsWith("Error:") || infoJson.StartsWith("{\"error\":")) throw new Exception(infoJson);
					var info = Json.Parse(infoJson);
					revision = info.GetString("sha");
					items = BuildHugModelFileItems(info["siblings"], fileExtension, direct).ToArray();
				} catch(Exception ex){ error = string.Format(Resources.Error_loading_files_for_ + Resources._0____1_, repoId, ex.Message); }
				try{
					BeginInvoke(new MethodInvoker(() => {
						if(request != _hugFileRequest) return;
						if(error != null){
							MessageBox.Show(this, error, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Error);
							return;
						}
						_hugRevision = revision;
						listViewHugFiles.BeginUpdate();
						try{
							listViewHugFiles.Items.Clear();
							listViewHugFiles.Items.AddRange(items);
						} finally{ listViewHugFiles.EndUpdate(); }
					}));
				} catch(ObjectDisposedException){} catch(InvalidOperationException){}
			});
		}
		internal static IEnumerable<ListViewItem> BuildHugModelFileItems(JsonNode siblings, string fileExtension = ".gguf", bool direct = false){
			var files = new Dictionary<string, NativeMethods.HugFileMetadata>(StringComparer.Ordinal);
			foreach(var file in siblings){
				if(!file.IsObject) continue;
				var name = file.GetString("rfilename") ?? file.GetString("filename");
				if(name == null || !name.EndsWith(fileExtension, StringComparison.OrdinalIgnoreCase)) continue;
				if(fileExtension == ".bin" && !IsSpeechCandidate(name, direct)) continue;
				var lfs = file["lfs"];
				files[name] = new NativeMethods.HugFileMetadata{
					Size = file.GetLong("size") ?? lfs.GetLong("size") ?? -1,
					Sha256 = lfs.GetString("sha256")
				};
			}
			foreach(var file in files.Keys){
				var paths = Gguf.ShardPaths(file, files.Count);
				if(paths == null || !paths.All(files.ContainsKey)) continue;
				var parts = paths.Select(path => files[path]).ToArray();
				var size = parts.All(part => part.Size >= 0) ? $"{parts.Sum(part => part.Size/1048576.0):F2} MB" : "";
				yield return new ListViewItem(new[]{ file, size }){ Tag = parts };
			}
		}
		private void HugDownloadModel(string repo, string revision, string file, NativeMethods.HugFileMetadata[] parts){
			var modelsDirectory = Common.ModelsDir;
			_cancelDownload = false;
			_downloading = true;
			butDownload.Text = Resources.Cancel;
			progressBar1.Value = 0;
			progressBar1.Maximum = 1000;
			var lastProgress = -1;
			int ReportProgress(double fraction){
				if(_cancelDownload || IsDisposed || Disposing) return 1;
				var progress = (int)(fraction*1000);
				if(progress != lastProgress){
					try{ Invoke(new MethodInvoker(() => {progressBar1.Value = progress;})); } catch(ObjectDisposedException){ return 1; } catch(InvalidOperationException){ return 1; }
					lastProgress = progress;
				}
				return _cancelDownload ? 1 : 0;
			}
			ThreadPool.QueueUserWorkItem(_ => {
				string targetPath = null;
				string error = null;
				var cancelled = false;
				try{
					var result = NativeMethods.DownloadHuggingFaceModel(modelsDirectory, _huggingFaceUrl, repo, revision, file, ReportProgress, out var text, out var transferError, parts);
					var detail = NativeMethods.ReadUtf8AndFreeOptional(text);
					switch(result){
						case NativeMethods.HugDownloadResult.Success:
							targetPath = detail;
							break;
						case NativeMethods.HugDownloadResult.Cancelled:
							cancelled = true;
							break;
						case NativeMethods.HugDownloadResult.InvalidPath:
							error = string.Format(Resources.Download_Invalid_Path, detail);
							break;
						case NativeMethods.HugDownloadResult.InvalidGguf:
							error = string.Format(Resources.Download_Invalid_GGUF, detail);
							break;
						case NativeMethods.HugDownloadResult.InvalidSpeechModel:
							error = string.Format(Resources.Download_Invalid_Speech_Model, detail);
							break;
						case NativeMethods.HugDownloadResult.SizeMismatch:
							error = string.Format(Resources.Download_Size_Mismatch, detail);
							break;
						case NativeMethods.HugDownloadResult.ChecksumMismatch:
							error = string.Format(Resources.Download_Checksum_Mismatch, detail);
							break;
						case NativeMethods.HugDownloadResult.TransferFailed:
							error = detail + "\r\n" + string.Format(Resources.Download_failed_with_error_code___0_, transferError);
							break;
						default:
							error = detail;
							break;
					}
				} catch(Exception ex){ error = ex.Message; }
				try{
					BeginInvoke(new MethodInvoker(() => {
						progressBar1.Value = 0;
						butDownload.Text = Resources.Download;
						butDownload.Enabled = true;
						_downloading = false;
						if(targetPath != null){
							var message = parts.Length == 1 ? string.Format(Resources.Downloaded__0__to___1_, file, targetPath)
								: string.Format(Resources.Downloaded_GGUF_Parts, parts.Length, Path.GetDirectoryName(targetPath));
							_showDownloadNotification(message, MessageBoxIcon.Information);
							if(file.EndsWith(".bin", StringComparison.OrdinalIgnoreCase)) PopulateSpeechModels(true, true);
							else PopulateModels();
						} else if(!cancelled){ _showDownloadNotification(string.Format(Resources.Download_failed___0_, error), MessageBoxIcon.Error); }
					}));
				} catch(ObjectDisposedException){} catch(InvalidOperationException){}
			});
		}
	}
}