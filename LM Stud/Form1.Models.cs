using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using LMStud.Properties;
namespace LMStud{
	public partial class Form1{
		private const string DefaultPrompt = "Assist the user to the best of your ability.";
		private const string FetchPrompt =
			"\nAfter calling the web_search tool you must subsequently call the get_webpage tool with a url followed by the get_webpage_text tool with the id of any relevant preview.";
		private int _modelOperations;
		internal volatile SemaphoreSlim PopulateLock = new SemaphoreSlim(1, 1);
		private bool ModelActionsBusy => _modelOperations > 0 || Volatile.Read(ref _retokenizeCount) > 0;
		private void CheckLoadAuto_CheckedChanged(object sender, EventArgs e){
			if(checkLoadAuto.Checked && GGUFSplit.FindMissingPart(Common.ModelsDir + Settings.Default.LastModel) == null) Settings.Default.LoadAuto = true;
			else Settings.Default.LoadAuto = false;
			Settings.Default.Save();
		}
		private void ListViewModels_ItemSelectionChanged(object sender, ListViewItemSelectionChangedEventArgs e){
			if(listViewModels.SelectedItems.Count == 1){
				var model = listViewModels.SelectedItems[0];
				PopulateMeta((List<GGUFMetadataManager.GGUFMetadataEntry>)model.Tag);
				PopulateModelSettings(model);
				UpdateModelSelectionControls();
			} else{
				if(!IsHandleCreated || IsDisposed) return;
				BeginInvoke(new MethodInvoker(() => {
					if(IsDisposed || listViewModels.SelectedItems.Count != 0) return;
					listViewMeta.Items.Clear();
					UpdateModelSelectionControls();
				}));
			}
		}
		private void UpdateModelSelectionControls(){
			var hasSelection = listViewModels.SelectedItems.Count == 1;
			UpdateModelSettingsControls();
			UpdateMainModelButtons();
			listViewMeta.Enabled = hasSelection;
			if(!hasSelection && tabControlModelStuff.SelectedTab != tabPageSlots) tabControlModelStuff.SelectedTab = tabPageSlots;
		}
		private void ListViewModels_KeyDown(object sender, KeyEventArgs e){
			if(e.KeyCode != Keys.F5) return;
			PopulateModels();
		}
		private void ListViewModels_ColumnClick(object sender, EventArgs e){PopulateSlotsEditLocalModelItems();}
		private void ListViewModels_DoubleClick(object sender, EventArgs e){ButLoad_Click(null, null);}
		private void ButLoad_Click(object sender, EventArgs e){
			if(ModelActionsBusy) return;
			if(listViewModels.SelectedItems.Count == 1){
				LoadModel(ModelSlotManager.MainSlotName, listViewModels.SelectedItems[0], false);
				return;
			}
			ShowError(Resources.Load_main, Resources.Select_a_model_first_, false);
		}
		private void ButUnload_Click(object sender, EventArgs e){UnloadModel(true, ModelSlotManager.MainSlotName);}
		private void ButExtract_Click(object sender, EventArgs e){
			const string action = "Extract Template";
			if(listViewModels.SelectedItems.Count == 0){
				ShowError(action, Resources.Select_a_model_first_, false);
				return;
			}
			var selected = listViewModels.SelectedItems[0];
			var modelPath = selected.SubItems[1].Text;
			var meta = selected.Tag as List<GGUFMetadataManager.GGUFMetadataEntry>;
			if(meta == null){
				if(!File.Exists(modelPath)){
					ShowError(action, Resources.Model_File_Not_Found + modelPath, false);
					return;
				}
				meta = GGUFMetadataManager.LoadGGUFMetadata(modelPath);
			}
			string template = null;
			foreach(var entry in meta){
				if(!string.Equals(entry.Key, "tokenizer.chat_template", StringComparison.Ordinal)) continue;
				template = entry.Val.Value as string;
				break;
			}
			if(string.IsNullOrWhiteSpace(template))
				foreach(var entry in meta){
					if(entry.Key == null || !entry.Key.EndsWith(".chat_template", StringComparison.Ordinal)) continue;
					template = entry.Val.Value as string;
					if(!string.IsNullOrWhiteSpace(template)) break;
				}
			if(string.IsNullOrWhiteSpace(template)){
				MessageBox.Show(this, Resources.No_Jinja_chat_template_was_found_in_the_selected_model_, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Information);
				return;
			}
			saveFileDialog1.Title = action;
			if(saveFileDialog1.ShowDialog(this) != DialogResult.OK) return;
			try{ File.WriteAllText(saveFileDialog1.FileName, template, new UTF8Encoding(false)); } catch(Exception ex){ ShowError(action, ex.Message, false); }
		}
		private bool ModelsFolderExists(bool showError){
			if(!Directory.Exists(Common.ModelsDir)){
				if(showError) MessageBox.Show(this, Resources.Models_folder_not_found_, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Error);
				tabControlMain.SelectTab(1);
				textModelsDir.Focus();
				return false;
			}
			return true;
		}
		private void PopulateModels(){
			if(!ModelsFolderExists(true) || !PopulateLock.Wait(0)) return;
			var modelsDirectory = Common.ModelsDir;
			ThreadPool.QueueUserWorkItem(_ => {
				try{
					var files = Directory.EnumerateFiles(modelsDirectory, "*.gguf", SearchOption.AllDirectories).Where(file => !IsVisionProjectorFile(file) && GGUFSplit.IsCompleteModel(file));
					var items = new List<ListViewItem>();
					foreach(var file in files){
						var meta = GGUFMetadataManager.LoadGGUFMetadataPreview(file, out var checkMtpHead);
						if(GGUFMetadataManager.IsExternalDraftModel(meta) || checkMtpHead && NativeMethods.IsStandaloneMtpHead(file)) continue;
						var name = Path.GetFileNameWithoutExtension(file);
						var lvi = new ListViewItem(name){ Name = name };
						lvi.SubItems.Add(file);
						lvi.Tag = meta;
						items.Add(lvi);
					}
					Invoke(new MethodInvoker(() => {
						try{
							listViewModels.BeginUpdate();
							listViewModels.Items.Clear();
							listViewModels.Items.AddRange(items.ToArray());
							listViewModels.Sort();
						} finally{ listViewModels.EndUpdate(); }
						PopulateSlotsEditLocalModelItems();
					}));
				} catch(Exception ex){ Invoke(new MethodInvoker(() => {MessageBox.Show(this, ex.ToString(), Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Error);})); } finally{
					PopulateLock.Release();
				}
			});
		}
		internal void ShowError(string action, NativeMethods.StudError error){
			string detail;
			switch(error){
				case NativeMethods.StudError.CantLoadModel:
					detail = Resources.The_model_could_not_be_loaded_;
					break;
				case NativeMethods.StudError.ModelNotLoaded:
					detail = Resources.No_model_has_been_loaded_;
					break;
				case NativeMethods.StudError.CantCreateContext:
					detail = Resources.Failed_to_create_the_model_context_;
					break;
				case NativeMethods.StudError.CantCreateSampler:
					detail = Resources.Failed_to_create_the_sampler_;
					break;
				case NativeMethods.StudError.CantApplyTemplate:
					detail = Resources.The_chat_template_could_not_be_applied_;
					break;
				case NativeMethods.StudError.ContextFull:
					detail = Resources.Context_full;
					break;
				case NativeMethods.StudError.LlamaDecodeError:
					detail = Resources.The_model_backend_returned_a_decode_error_;
					break;
				case NativeMethods.StudError.IndexOutOfRange:
					detail = Resources.An_index_was_out_of_range_;
					break;
				case NativeMethods.StudError.CantTokenizePrompt:
					detail = Resources.Failed_to_tokenize_the_prompt_;
					break;
				case NativeMethods.StudError.CantConvertToken:
					detail = Resources.Failed_to_convert_a_token_;
					break;
				case NativeMethods.StudError.ChatParseError:
					detail = Resources.Unable_to_parse_the_chat_message_;
					break;
				case NativeMethods.StudError.GpuOutOfMemory:
					detail = Resources.The_GPU_is_out_of_memory_;
					break;
				case NativeMethods.StudError.CantLoadWhisperModel:
					detail = Resources.Error_loading_Whisper_model_;
					break;
				case NativeMethods.StudError.CantLoadVADModel:
					detail = Resources.Error_loading_VAD_model_;
					break;
				case NativeMethods.StudError.CantInitAudioCapture:
					detail = Resources.Error_initializing_audio_capture_;
					break;
				case NativeMethods.StudError.Generic:
					detail = "";
					break;
				case NativeMethods.StudError.CantLoadVisionProjector:
					detail = Resources.The_multimodal_projector_could_not_be_loaded_;
					break;
				case NativeMethods.StudError.VisionProjectorNotLoaded:
					detail = Resources.This_local_model_slot_has_no_multimodal_projector_loaded_;
					break;
				case NativeMethods.StudError.CantDecodeImage:
					detail = Resources.The_image_could_not_be_decoded_for_local_vision_input_;
					break;
				default:
					detail = error.ToString();
					break;
			}
			var extra = NativeMethods.GetLastError();
			NativeMethods.ClearLastErrorMessage();
			detail = CombineErrorDetails(detail, extra);
			ShowError(action, detail, false);
		}
		internal static string CombineErrorDetails(string detail, string extra){
			detail = (detail ?? "").Trim();
			extra = (extra ?? "").Trim();
			if(detail.Length == 0) return extra;
			if(extra.Length == 0) return detail;
			if(detail.IndexOf(extra, StringComparison.OrdinalIgnoreCase) >= 0) return detail;
			if(extra.IndexOf(detail, StringComparison.OrdinalIgnoreCase) >= 0) return extra;
			return detail + "\r\n\r\n" + extra;
		}
		internal void ShowError(string action, string error, bool addNativeMsg){
			if(addNativeMsg){
				var extra = NativeMethods.GetLastError();
				NativeMethods.ClearLastErrorMessage();
				error = CombineErrorDetails(error, extra);
			}
			void ShowMessage(){MessageBox.Show(this, string.Format(Resources._0____1_, action, error), Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Error);}
			if(InvokeRequired) Invoke(new MethodInvoker(ShowMessage));
			else ShowMessage();
		}
		private void SetSystemPromptForSlot(string slotName, bool acquireSlotLock = true){
			if(string.IsNullOrWhiteSpace(slotName)) slotName = NativeChat.GetActiveSlotName();
			ModelSlotLockLease slotLock = null;
			if(acquireSlotLock){
				slotLock = ModelSlotManager.TryEnterSlot(slotName, 0);
				if(slotLock == null) return;
			}
			try{
				var systemPrompt = GetDefaultSystemPromptForSlot(slotName);
				var error = NativeChat.SetSystemPrompt(slotName, systemPrompt, Common.GoogleSearchEnable && Common.WebpageFetchEnable ? FetchPrompt : "");
				if(error != NativeMethods.StudError.ModelNotLoaded && error != NativeMethods.StudError.Success) ShowError(Resources.Error_setting_system_prompt, error);
			} finally{ slotLock?.Dispose(); }
		}
		private void SetSystemPromptsForSlots(IEnumerable<string> slotNames){
			foreach(var slotName in (slotNames ?? Enumerable.Empty<string>()).Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.OrdinalIgnoreCase))
				SetSystemPromptForSlot(slotName);
		}
		private void PopulateSlotsEditLocalModelItems(){
			var selectedModel = GetSlotsEditLocalModelPath();
			comboSlotsEditLocalModel.Items.Clear();
			comboSlotsEditLocalModel.DisplayMember = "Text";
			foreach(var item in GetListViewModelItemsInDisplaySortOrder()) comboSlotsEditLocalModel.Items.Add(item);
			SetSlotsEditLocalModel(selectedModel);
		}
		private IEnumerable<ListViewItem> GetListViewModelItemsInDisplaySortOrder(){
			var items = listViewModels.Items.Cast<ListViewItem>().ToList();
			var sorter = listViewModels.ListViewItemSorter;
			if(sorter != null) items.Sort((x, y) => sorter.Compare(x, y));
			return items;
		}
		private SystemPromptResolution GetSystemPromptResolutionForSlot(string slotName){
			var slot = ModelSlotManager.GetSlot(slotName);
			if(slot?.OverrideSystemPrompt == true) return new SystemPromptResolution(slot.Instructions ?? "", true);
			if(!string.IsNullOrWhiteSpace(slotName) && Common.LoadedLocalSlots.TryGetValue(slotName, out var loadedModel) && loadedModel?.SubItems.Count > 1)
				if(TryGetEnabledModelSettings(loadedModel.SubItems[1].Text, out var overrides))
					return new SystemPromptResolution(overrides.SystemPrompt ?? "", true);
			return new SystemPromptResolution(Common.SystemPrompt ?? "", false);
		}
		internal string GetDefaultSystemPromptForSlot(string slotName){
			var prompt = GetSystemPromptResolutionForSlot(slotName);
			return prompt.Text.Length > 0 || prompt.IsOverride ? prompt.Text : DefaultPrompt;
		}
		private bool SlotUsesInheritedSystemPrompt(string slotName){return !(ModelSlotManager.GetSlot(slotName)?.OverrideSystemPrompt ?? false);}
		private string GetSystemPromptForModel(string modelPathOrName){
			return TryGetEnabledModelSettings(ResolveModelPath(modelPathOrName), out var overrides) ? overrides.SystemPrompt ?? "" : Common.SystemPrompt ?? "";
		}
		private string ResolveModelPath(string modelPathOrName){
			if(string.IsNullOrWhiteSpace(modelPathOrName)) return "";
			var value = modelPathOrName.Trim();
			var item = FindModelItem(value);
			if(item?.SubItems.Count > 1) return item.SubItems[1].Text;
			if(Path.IsPathRooted(value)) return value;
			var modelsDir = Common.ModelsDir ?? "";
			return string.IsNullOrWhiteSpace(modelsDir) ? value : Path.Combine(modelsDir, value);
		}
		private ListViewItem FindModelItem(string modelPathOrName){
			if(string.IsNullOrWhiteSpace(modelPathOrName)) return null;
			var value = modelPathOrName.Trim();
			return listViewModels.Items.Cast<ListViewItem>().FirstOrDefault(item => item.SubItems.Count > 1
																					&& (SameModelPath(item.SubItems[1].Text, value)
																						|| string.Equals(item.Name, value, StringComparison.OrdinalIgnoreCase)
																						|| string.Equals(item.Text, value, StringComparison.OrdinalIgnoreCase)
																						|| string.Equals(Path.GetFileNameWithoutExtension(item.SubItems[1].Text),
																										value,
																										StringComparison.OrdinalIgnoreCase)));
		}
		private static bool SameModelPath(string a, string b){
			if(string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
			try{
				a = GGUFSplit.FirstPath(Path.GetFullPath(Path.IsPathRooted(a) ? a : Path.Combine(Common.ModelsDir ?? "", a)).TrimEnd('\\', '/'));
				b = GGUFSplit.FirstPath(Path.GetFullPath(Path.IsPathRooted(b) ? b : Path.Combine(Common.ModelsDir ?? "", b)).TrimEnd('\\', '/'));
			} catch{}
			return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
		}
		private void SetModelStatus(){
			var activeSlot = ModelSlotManager.GetActiveChatSlot();
			var loadedSlot = ModelSlotManager.GetLoadedLocalSlot();
			var activeLoadedModel = GetLoadedModelForSlot(activeSlot);
			var activeLocalLoaded = activeLoadedModel != null;
			var activeApiReady = ModelSlotManager.CanServeApiSlot(activeSlot);
			if(activeLocalLoaded) Common.LoadedModel = activeLoadedModel;
			butGen.Enabled = (activeApiReady || activeLocalLoaded) && !Generation.Generating;
			butReset.Enabled = !Generation.Generating;
			UpdateMainModelButtons();
			if(checkDialectic.Checked && Generation.DialecticRelayEnabled) toolStripStatusLabel1.Text = Resources.Dialectic_relay__ + Generation.DialPriSlotName + " <-> " + Generation.DialSecSlotName;
			else if(activeApiReady) toolStripStatusLabel1.Text = Resources.Using_slot_ + activeSlot.Name + Resources.colon + activeSlot.DisplayModel();
			else if(activeLocalLoaded && activeSlot != null)
				toolStripStatusLabel1.Text =
					Resources.Using_slot_ + activeSlot.Name + Resources.colon + activeLoadedModel.Text + (NativeMethods.HasVisionProjector(activeSlot.Name) ? " [vision]" : "");
			else if(Common.LlModelLoaded && Common.LoadedModel != null) toolStripStatusLabel1.Text = Resources.Using_Model_ + Common.LoadedModel.Text;
			else toolStripStatusLabel1.Text = Resources.No_model_loaded;
			if(activeApiReady && loadedSlot != null) toolStripStatusLabel1.Text += Resources.___Loaded__ + loadedSlot.Name;
		}
		private static ListViewItem GetLoadedModelForSlot(ModelSlot slot){
			if(slot == null || slot.Source != ModelSlotSource.Local) return null;
			if(!Common.LoadedLocalSlots.TryGetValue(slot.Name, out var loadedModel)) return null;
			return ModelSlotManager.CanServeLocalSlot(slot) ? loadedModel : null;
		}
		private NativeMethods.StudError LoadModel(string slotName, string filename, string jinjaTemplate, int nGPULayers, bool mMap, bool mLock, NativeMethods.GgmlNumaStrategy numaStrategy){
			var result = NativeMethods.LoadModel(slotName, filename, jinjaTemplate, nGPULayers, mMap, mLock, numaStrategy);
			if(result != NativeMethods.StudError.Success) ShowError(Resources.Error_loading_model, result);
			return result;
		}
		private static bool IsVisionProjectorFile(string path){
			return !string.IsNullOrWhiteSpace(path) && Path.GetFileNameWithoutExtension(path).IndexOf("mmproj", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		private static string FindVisionProjector(string modelPath){
			var directory = Path.GetDirectoryName(modelPath);
			if(string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) return null;
			var candidates = Directory.GetFiles(directory, "*.gguf", SearchOption.TopDirectoryOnly).Where(IsVisionProjectorFile).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList();
			return candidates.Count == 1 ? candidates[0] : null;
		}
		private void ClearFailedLocalSlot(string slotName){
			Common.LoadedLocalSlots.Remove(slotName);
			Common.LlModelLoaded = Common.LoadedLocalSlots.Count > 0;
			if(Common.LlModelLoaded && string.Equals(Common.ActiveModelSlotName, slotName, StringComparison.OrdinalIgnoreCase)){
				var fallback = Common.LoadedLocalSlots.FirstOrDefault(kv => kv.Value != null && kv.Value.SubItems.Count > 1);
				if(!string.IsNullOrWhiteSpace(fallback.Key)) ModelSlotManager.LoadLocalIntoSlot(fallback.Key, fallback.Value.SubItems[1].Text, true);
			}
			Common.LoadedModel = Common.LoadedLocalSlots.TryGetValue(Common.ActiveModelSlotName ?? "", out var activeLoaded) ? activeLoaded : Common.LoadedLocalSlots.Values.FirstOrDefault();
		}
		private NativeMethods.StudError CreateContext(string slotName,
													int nCtx,
													int nBatch,
													CheckState flashAttn,
													bool offloadKQV,
													bool offloadOP,
													int nThreads,
													int nThreadsBatch,
													NativeMethods.QuantType kType,
													NativeMethods.QuantType vType,
													ModelSettings modelSettings){
			var slotLock = ModelSlotManager.EnterSlot(slotName);
			NativeMethods.StudError result;
			try{
				result = NativeMethods.CreateContextWithDraftModel(slotName, nCtx, nBatch, (uint)flashAttn, offloadKQV, offloadOP, nThreads, nThreadsBatch, (int)kType, (int)vType,
					Common.MtpDraftTokens, Common.SwaFull, modelSettings?.DraftModelPath, modelSettings?.DraftTokens ?? 0);
			} finally{ slotLock.Dispose(); }
			return ReportContextResult(result);
		}
		private NativeMethods.StudError ReportContextResult(NativeMethods.StudError result){
			if(result == NativeMethods.StudError.DraftUnavailable){
				var detail = NativeMethods.GetLastError();
				NativeMethods.ClearLastErrorMessage();
				RunOnUiThread(() => MessageBox.Show(this, detail, groupDraftModel.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning));
				return NativeMethods.StudError.Success;
			}
			if(result != NativeMethods.StudError.Success) ShowError(Resources.Error_creating_context, result);
			return result;
		}
		private NativeMethods.StudError CreateSampler(string slotName, float minP, float topP, int topK, float temp, float repeatPenalty){
			var slotLock = ModelSlotManager.EnterSlot(slotName);
			NativeMethods.StudError result;
			try{ result = NativeMethods.CreateSampler(slotName, minP, topP, topK, temp, repeatPenalty); } finally{ slotLock.Dispose(); }
			if(result != NativeMethods.StudError.Success) ShowError(Resources.Error_creating_sampler, result);
			return result;
		}
		private NativeMethods.StudError LoadWhisperModel(string modelPath, int nThreads, bool useGPU, bool useVAD, string vadModel){
			var result = NativeMethods.LoadWhisperModel(modelPath, nThreads, useGPU, useVAD, vadModel);
			if(result != NativeMethods.StudError.Success) ShowError(Resources.Error_initialising_voice_input, result);
			return result;
		}
		internal void LoadModel(ListViewItem modelLvi, bool autoLoad){LoadModel(ModelSlotManager.MainSlotName, modelLvi, autoLoad);}
		private void LoadModel(string slotName, ListViewItem modelLvi, bool autoLoad){
			var modelPath = modelLvi.SubItems[1].Text;
			var missingPart = GGUFSplit.FindMissingPart(modelPath);
			if(missingPart != null){
				ShowError(Resources.Load_Model, Resources.Model_File_Not_Found + missingPart, false);
				checkLoadAuto.Checked = false;
				return;
			}
			BeginModelOperation();
			var fileName = Path.GetFileName(modelPath);
			var meta = (List<GGUFMetadataManager.GGUFMetadataEntry>)modelLvi.Tag;
			var activeChatSlot = ModelSlotManager.GetActiveChatSlot();
			var loadingActiveChatSlot = activeChatSlot != null && string.Equals(activeChatSlot.Name, slotName, StringComparison.OrdinalIgnoreCase);
			var activeChatSlotLoaded = activeChatSlot?.Source == ModelSlotSource.Local && ModelSlotManager.CanServeLocalSlot(activeChatSlot);
			var makeSlotChat = string.Equals(slotName, ModelSlotManager.MainSlotName, StringComparison.OrdinalIgnoreCase) || (activeChatSlot?.Source == ModelSlotSource.Local && !activeChatSlotLoaded);
			if(activeChatSlotLoaded && !loadingActiveChatSlot && !string.Equals(slotName, ModelSlotManager.MainSlotName, StringComparison.OrdinalIgnoreCase)) makeSlotChat = false;
			ThreadPool.QueueUserWorkItem(o => {
				var slotLock = ModelSlotManager.EnterSlot(slotName);
				try{
					var overrideSettings = TryGetEnabledModelSettings(modelPath, out var overrides);
					var ctxSize = overrideSettings ? overrides.CtxSize : Common.CtxSize;
					var gpuLayers = overrideSettings ? overrides.GPULayers : Common.GPULayers;
					var temp = overrideSettings ? overrides.Temp : Common.Temp;
					var minP = overrideSettings ? overrides.MinP : Common.MinP;
					var topP = overrideSettings ? overrides.TopP : Common.TopP;
					var topK = overrideSettings ? overrides.TopK : Common.TopK;
					var flashAttn = overrideSettings ? overrides.FlashAttn : Common.FlashAttn;
					var offloadKQV = overrideSettings ? overrides.OffloadKQV : Common.OffloadKQV;
					var offloadOP = overrideSettings ? overrides.OffloadOP : Common.OffloadOP;
					string jinjaTmpl = null;
					if(overrideSettings && overrides.OverrideJinja){
						var templatePath = overrides.JinjaTemplate;
						if(string.IsNullOrWhiteSpace(templatePath) || !File.Exists(templatePath)){
							ShowError(Resources.Error_loading_model, Resources.Jinja_template_file_not_found__ + (templatePath ?? ""), false);
							return;
						}
						try{ jinjaTmpl = File.ReadAllText(templatePath); } catch(Exception ex){
							ShowError(Resources.Error_loading_model, ex.Message, false);
							return;
						}
					}
					Invoke(new MethodInvoker(() => {toolStripStatusLabel1.Text = Resources.Loading__ + fileName;}));
					var result = LoadModel(slotName, modelPath, jinjaTmpl, gpuLayers, Common.MMap, Common.MLock, Common.NumaStrat);
					if(result != NativeMethods.StudError.Success){
						Settings.Default.LoadAuto = false;
						Settings.Default.Save();
						if(!NativeMethods.IsModelSlotLoaded(slotName)) ClearFailedLocalSlot(slotName);
						return;
					}
					var visionProjector = FindVisionProjector(modelPath);
					if(!string.IsNullOrWhiteSpace(visionProjector)){
						result = NativeMethods.LoadVisionProjector(slotName, visionProjector, gpuLayers != 0, Common.NThreads, (uint)flashAttn);
						if(result != NativeMethods.StudError.Success){
							ShowError(Resources.Error_loading_model, result);
							Settings.Default.LoadAuto = false;
							Settings.Default.Save();
							NativeMethods.FreeModelSlot(slotName);
							ClearFailedLocalSlot(slotName);
							return;
						}
					}
					Common.LlModelLoaded = true;
					Common.LoadedModel = modelLvi;
					var modelCtxMax = GetModelContextMax(modelLvi);
					var contextSize = ClampContextSize(modelLvi, ctxSize);
					Common.ModelCtxMax = modelCtxMax;
					Common.CntCtxMax = contextSize;
					result = NativeMethods.CreateContextWithDraftModel(slotName,
														contextSize,
														Common.BatchSize,
														(uint)flashAttn,
														offloadKQV,
														offloadOP,
														Common.NThreads,
														Common.NThreadsBatch,
														(int)Common.KType,
														(int)Common.VType,
														Common.MtpDraftTokens,
														Common.SwaFull,
														overrides?.DraftModelPath,
														overrides?.DraftTokens ?? 0);
					result = ReportContextResult(result);
					if(result == NativeMethods.StudError.Success){
						result = NativeMethods.CreateSampler(slotName, minP, topP, topK, temp, Common.RepPen);
						if(result != NativeMethods.StudError.Success) ShowError(Resources.Error_creating_sampler, result);
					}
					if(result != NativeMethods.StudError.Success){
						Settings.Default.LoadAuto = false;
						Settings.Default.Save();
						NativeMethods.FreeModelSlot(slotName);
						ClearFailedLocalSlot(slotName);
						return;
					}
					NativeMethods.SetTokenCallback(Generation.TokenCallbackFn);
					Tools.RegisterTools(slotName);
					Common.LoadedLocalSlots[slotName] = modelLvi;
					SetSystemPromptForSlot(slotName, false);
					ModelSlotManager.LoadLocalIntoSlot(slotName, modelPath, makeSlotChat);
					ApplyActiveSlotToModel();
					try{
						BeginInvoke(new MethodInvoker(() => {
							Settings.Default.LastModel = Common.GetPathRelativeToModelsDir(modelPath);
							if(checkLoadAuto.Checked && !autoLoad){
								Settings.Default.LoadAuto = true;
								Settings.Default.Save();
							}
							toolTip1.SetToolTip(numCtxSize, _numCtxSizeToolTip + "\r\n" + Resources.Max_context_size_of_last_loaded_model__ + Common.ModelCtxMax);
						}));
					} catch(ObjectDisposedException){}
				} finally{
					slotLock.Dispose();
					BeginInvoke(new MethodInvoker(EndModelOperation));
				}
			});
		}
		private void UnloadModelInternal(bool genLock, string slotName, Action completed = null){
			ModelSlotLockLease slotLock = null;
			try{
				Generation.StopActiveGeneration();
				if(string.IsNullOrWhiteSpace(slotName)) slotName = Common.ActiveModelSlotName ?? ModelSlotManager.MainSlotName;
				if(genLock) slotLock = ModelSlotManager.EnterSlot(slotName);
				NativeMethods.FreeModelSlot(slotName);
			} finally{
				if(!string.IsNullOrWhiteSpace(slotName)) Common.LoadedLocalSlots.Remove(slotName);
				Common.LlModelLoaded = Common.LoadedLocalSlots.Count > 0;
				Common.LoadedModel = Common.LoadedLocalSlots.TryGetValue(Common.ActiveModelSlotName ?? "", out var activeLoaded) ? activeLoaded : Common.LoadedLocalSlots.Values.FirstOrDefault();
				slotLock?.Dispose();
				try{
					BeginInvoke(new MethodInvoker(() => {
						toolTip1.SetToolTip(numCtxSize, _numCtxSizeToolTip);
						EndModelOperation();
						completed?.Invoke();
					}));
				} catch(ObjectDisposedException){}
			}
		}
		private void UnloadModel(bool genLock, string slotName, Action completed = null){
			BeginModelOperation();
			ThreadPool.QueueUserWorkItem(o => UnloadModelInternal(genLock, slotName, completed));
		}
		private void BeginModelOperation(){
			_modelOperations++;
			UpdateModelActionControls();
		}
		private void EndModelOperation(){
			_modelOperations--;
			SetModelStatus();
			PopulateSlotsList();
			UpdateModelSettingsControls();
		}
		private void UpdateModelActionControls(){
			UpdateMainModelButtons();
			UpdateSlotButtons();
			UpdateModelSettingsControls();
		}
		private void UpdateMainModelButtons(){
			var available = !ModelActionsBusy;
			butLoadMain.Enabled = available && listViewModels.SelectedItems.Count == 1;
			butUnloadMain.Enabled = available && Common.LoadedLocalSlots.ContainsKey(ModelSlotManager.MainSlotName) && NativeMethods.IsModelSlotLoaded(ModelSlotManager.MainSlotName);
		}
		private static string ConvertValueToString(GGUFMetadataManager.GGUFMetaValue metaVal){
			switch(metaVal.Type){
				case GGUFMetadataManager.GGUFType.ARRAY:
					if(!(metaVal.Value is List<object> list)) return "[]";
					const int limit = GGUFMetadataManager.ArrayPreviewLimit;
					var truncated = list.Count > limit ? list.GetRange(0, limit) : list;
					var joined = string.Join(", ", truncated);
					var total = Math.Max(metaVal.ArrayCount, (ulong)list.Count);
					return total > limit ? $"[ {joined}, ... (total {total} items) ]" : $"[ {joined} ]";
				default: return metaVal.Value?.ToString() ?? "";
			}
		}
		private void PopulateMeta(List<GGUFMetadataManager.GGUFMetadataEntry> meta){
			listViewMeta.Items.Clear();
			foreach(var entry in meta){
				var key = entry.Key ?? "";
				var valueStr = ConvertValueToString(entry.Val);
				var lvi = new ListViewItem(key);
				lvi.SubItems.Add(valueStr);
				listViewMeta.Items.Add(lvi);
			}
		}
		private sealed class SystemPromptResolution{
			internal readonly bool IsOverride;
			internal readonly string Text;
			internal SystemPromptResolution(string text, bool isOverride){
				Text = text ?? "";
				IsOverride = isOverride;
			}
		}
	}
}
