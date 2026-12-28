using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using LMStud.Properties;
namespace LMStud{
	public partial class Form1{
		private sealed class SpeechChoice{
			internal readonly string Value;
			private readonly string _caption;
			internal readonly NativeMethods.SpeechModelKind Kind;
			internal SpeechChoice(string value, string caption, NativeMethods.SpeechModelKind kind = NativeMethods.SpeechModelKind.Unknown){
				Kind = kind;
				Value = value;
				_caption = caption;
			}
			public override string ToString(){return _caption;}
		}
		private sealed class SpeechDevice{
			internal readonly string Id;
			internal readonly int Index;
			private readonly string _caption;
			internal SpeechDevice(string id, int index, string caption){
				Id = id;
				Index = index;
				_caption = caption;
			}
			public override string ToString(){return _caption;}
		}
		internal void PopulateSpeechDevices(JsonNode catalog){
			// Keep the designer's CPU item first. GPU indices come from the speech backends.
			while(comboSpeechDevice.Items.Count > 1) comboSpeechDevice.Items.RemoveAt(1);
			comboSpeechDevice.SelectedIndex = 0;
			var saved = Settings.Default.SpeechDeviceId;
			var gpus = catalog.Where(device => device.GetInt("speechIndex").HasValue).ToArray();
			foreach(var device in gpus){
				var id = device.GetString("id");
				var index = device.GetInt("speechIndex").Value;
				var name = device.GetString("name");
				var description = device.GetString("description");
				var caption = string.IsNullOrEmpty(description) || description == name ? name
					: gpus.Length == 1 ? description : name + " - " + description;
				var choice = new SpeechDevice(id, index, caption);
				comboSpeechDevice.Items.Add(choice);
				if(string.IsNullOrEmpty(saved) ? Settings.Default.whisperUseGPU && index == 0 : id == saved)
					comboSpeechDevice.SelectedItem = choice;
			}
			Common.SpeechGpuIndex = (comboSpeechDevice.SelectedItem as SpeechDevice)?.Index ?? -1;
		}
		private string WhisperLanguage => (comboWhisperLanguage.SelectedItem as SpeechChoice)?.Value ?? "auto";
		private void LoadWhisperLanguages(){
			var languages = new List<SpeechChoice>();
			for(var i = 0;; i++){
				var ptr = NativeMethods.GetWhisperLanguage(i, out var name);
				if(ptr == IntPtr.Zero) break;
				var code = NativeMethods.ReadUtf8(ptr);
				string caption;
				try{ caption = CultureInfo.GetCultureInfo(code).DisplayName; }
				catch(CultureNotFoundException){ caption = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(NativeMethods.ReadUtf8(name)); }
				languages.Add(new SpeechChoice(code, $"{caption} ({code})"));
			}
			comboWhisperLanguage.Items.AddRange(languages.OrderBy(item => item.ToString()).ToArray());
			var saved = Settings.Default.WhisperLanguage;
			if(saved == "auto") comboWhisperLanguage.SelectedIndex = 0;
			else comboWhisperLanguage.SelectedItem = languages.Find(item => item.Value == saved) ?? languages.Find(item => item.Value == "en");
			NativeMethods.SetWhisperLanguage(WhisperLanguage);
		}
		private void LoadConfig(){
			var mp = Settings.Default.ModelsDir;
			mp = mp[mp.Length - 1] == '\\' || mp[mp.Length - 1] == '/' ? mp : mp + '\\';
			Common.ModelsDir = textModelsDir.Text = mp;
			Common.SystemPrompt = textSystemPrompt.Text = Settings.Default.SystemPrompt;
			Common.CtxSize = (int)(numCtxSize.Value = Settings.Default.CtxSize);
			Common.GPULayers = (int)(numGPULayers.Value = Settings.Default.GPULayers);
			Common.Temp = (float)(numTemp.Value = Settings.Default.Temp);
			Common.NGen = (int)(numNGen.Value = Settings.Default.NGen);
			Common.NumaStrat = (NativeMethods.GgmlNumaStrategy)(comboNUMAStrat.SelectedIndex = Settings.Default.NUMAStrat);
			if(Settings.Default.RepPen <= 0) Settings.Default.RepPen = 1;
			Common.RepPen = (float)(numRepPen.Value = Math.Max(numRepPen.Minimum, Math.Min(numRepPen.Maximum, Settings.Default.RepPen)));
			Common.TopK = (int)(numTopK.Value = Settings.Default.TopK);
			Common.TopP = (float)(numTopP.Value = Settings.Default.TopP);
			Common.MinP = (float)(numMinP.Value = Settings.Default.MinP);
			Common.BatchSize = (int)(numBatchSize.Value = Settings.Default.BatchSize);
			Common.KType = (NativeMethods.QuantType)(comboKType.SelectedIndex = Settings.Default.KType);
			Common.VType = (NativeMethods.QuantType)(comboVType.SelectedIndex = Settings.Default.VType);
			Common.MMap = checkMMap.Checked = Settings.Default.MMap;
			Common.MLock = checkMLock.Checked = Settings.Default.MLock;
			Common.OffloadKQV = checkOffloadKQV.Checked = Settings.Default.OffloadKQV;
			Common.OffloadOP = checkOffloadOP.Checked = Settings.Default.OffloadOP;
			Common.SwaFull = checkSwaFull.Checked = Settings.Default.SwaFull;
			Common.MtpDraftTokens = (int)(numMtpDraftTokens.Value = Math.Min(numMtpDraftTokens.Maximum, Math.Max(numMtpDraftTokens.Minimum, Settings.Default.MtpDraftTokens)));
			Common.NThreads = (int)(numThreads.Value = Settings.Default.Threads);
			Common.NThreadsBatch = (int)(numThreadsBatch.Value = Settings.Default.ThreadsBatch);
			LoadWhisperLanguages();
			Common.WhisperModel = Settings.Default.WhisperModel;
			Common.VADModel = Settings.Default.VADModel;
			Common.WakeWord = textWakeWord.Text = Settings.Default.WakeWord;
			Common.WakeWordSimilarity = (float)(numWakeWordSimilarity.Value = Settings.Default.WakeWordSimilarity);
			try{ Common.VADThreshold = (float)(numVadThreshold.Value = Settings.Default.VadThreshold); } catch(ArgumentOutOfRangeException){ Common.VADThreshold = (float)numVadThreshold.Value; }
			Common.FreqThreshold = (float)(numFreqThreshold.Value = Settings.Default.FreqThreshold);
			Common.WhisperTemp = (float)(numWhisperTemp.Value = Settings.Default.WhisperTemp);
			Common.UseWhisperVAD = radioWhisperVAD.Checked = Settings.Default.UseWhisperVAD;
			Common.Speak = checkSpeak.Checked = Settings.Default.Speak;
			Common.FlashAttn = checkFlashAttn.CheckState = (CheckState)Settings.Default.FlashAttn;
			Common.GoogleAPIKey = textGoogleApiKey.Text = Settings.Default.GoogleAPIKey;
			Common.GoogleSearchID = textGoogleSearchID.Text = Settings.Default.GoogleSearchID;
			Common.GoogleSearchResultCount = (int)(numGoogleResults.Value = Settings.Default.GoogleSearchResultCount);
			Common.GoogleSearchEnable = checkGoogleEnable.Checked = Settings.Default.GoogleSearchEnable;
			Common.WebpageFetchEnable = checkWebpageFetchEnable.Checked = Settings.Default.WebpageFetchEnable;
			Common.FileBaseDir = textFileBasePath.Text = Settings.Default.FileBaseDir;
			Common.FileListEnable = checkFileListEnable.Checked = Settings.Default.FileListEnable;
			Common.FileCreateEnable = checkFileCreateEnable.Checked = Settings.Default.FileCreateEnable;
			Common.FileReadEnable = checkFileReadEnable.Checked = Settings.Default.FileReadEnable;
			Common.FileWriteEnable = checkFileWriteEnable.Checked = Settings.Default.FileWriteEnable;
			Common.DateTimeEnable = checkDateTimeEnable.Checked = Settings.Default.DateTimeEnable;
			Common.CMDEnable = checkCMDEnable.Checked = Settings.Default.CMDToolEnable;
			Common.CMDTimeoutMs = (int)(numCmdTimeout.Value = Settings.Default.CMDToolTimeoutMs);
			Common.APIServerEnable = checkApiServerEnable.Checked = Settings.Default.APIServerEnable;
			Common.APIServerPort = (int)(numApiServerPort.Value = Settings.Default.APIServerPort);
			textApiServerHost.Text = Settings.Default.APIServerHost;
			textApiServerToken.Text = Settings.Default.APIServerToken;
			Common.GenDelay = (int)(numGenDelay.Value = Settings.Default.GenDelay);
			NativeMethods.SetSilenceTimeout(Common.GenDelay);
			NativeMethods.SetFileBaseDir(Common.FileBaseDir);
			NativeMethods.SetWakeCommand(Common.WakeWord);
			NativeMethods.SetVADThresholds(Common.VADThreshold, Common.FreqThreshold);
			NativeMethods.SetWakeWordSimilarity(Common.WakeWordSimilarity);
			NativeMethods.SetWhisperTemp(Common.WhisperTemp);
			NativeMethods.SetGoogle(Common.GoogleAPIKey, Common.GoogleSearchID, Common.GoogleSearchResultCount);
			NativeMethods.SetCommandPromptTimeout(Common.CMDTimeoutMs);
		}
		private static void UpdateSetting<T>(ref T currentValue, T newValue, Action<T> updateAction){
			if(EqualityComparer<T>.Default.Equals(currentValue, newValue)) return;
			currentValue = newValue;
			updateAction(newValue);
		}
		private void ApplyApiServerSettings(){
			var settings = Settings.Default;
			var host = textApiServerHost.Text.Trim();
			if(host.Length == 0) host = "localhost";
			var token = textApiServerToken.Text.Trim();
			var port = (int)numApiServerPort.Value;
			var enabled = checkApiServerEnable.Checked;
			if(enabled == Common.APIServerEnable && port == Common.APIServerPort && host == settings.APIServerHost && token == settings.APIServerToken) return;
			var previousPort = Common.APIServerPort;
			ApiServer.Stop();
			Common.APIServerPort = port;
			if(enabled && !ApiServer.Start(host, token)){
				Common.APIServerPort = previousPort;
				Common.APIServerEnable = Common.APIServerEnable && ApiServer.Start();
				checkApiServerEnable.Checked = Common.APIServerEnable;
				settings.APIServerEnable = Common.APIServerEnable;
				return;
			}
			Common.APIServerEnable = settings.APIServerEnable = enabled;
			settings.APIServerPort = port;
			settings.APIServerHost = host;
			settings.APIServerToken = token;
		}
		private void ButApply_Click(object sender, EventArgs e){
			var popModels = false;
			var reloadModelForAllSlots = false;
			var reloadModelForDefaultSlots = false;
			var reloadCtxForAllSlots = false;
			var reloadCtxForDefaultSlots = false;
			var reloadSmplForAllSlots = false;
			var reloadSmplForDefaultSlots = false;
			var reloadSpeech = false;
			var setVAD = false;
			var setWWS = false;
			var setGoogle = false;
			var registerTools = false;
			var setSystemPrompt = false;
			var modelOverrideChanged = false;
			UpdateSetting(ref Common.SystemPrompt,
						textSystemPrompt.Text,
						value => {
							Settings.Default.SystemPrompt = value;
							setSystemPrompt = true;
						});
			if(Directory.Exists(textModelsDir.Text)){
				UpdateSetting(ref Common.ModelsDir,
							textModelsDir.Text,
							mp => {
								mp = mp[mp.Length - 1] == '\\' || mp[mp.Length - 1] == '/' ? mp : mp + '\\';
								textModelsDir.Text = Common.ModelsDir = Settings.Default.ModelsDir = mp;
								popModels = true;
							});
			} else{
				MessageBox.Show(this, Resources.Models_folder_not_found, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				textModelsDir.Text = Common.ModelsDir = Settings.Default.ModelsDir;
			}
			UpdateSetting(ref Common.CtxSize,
						(int)numCtxSize.Value,
						value => {
							Settings.Default.CtxSize = value;
							reloadCtxForDefaultSlots = true;
						});
			UpdateSetting(ref Common.GPULayers,
						(int)numGPULayers.Value,
						value => {
							Settings.Default.GPULayers = value;
							reloadModelForDefaultSlots = true;
						});
			UpdateSetting(ref Common.Temp,
						(float)numTemp.Value,
						value => {
							Settings.Default.Temp = numTemp.Value;
							reloadSmplForDefaultSlots = true;
						});
			UpdateSetting(ref Common.NGen, (int)numNGen.Value, value => {Settings.Default.NGen = value;});
			var newNumaIndex = comboNUMAStrat.SelectedIndex;
			UpdateSetting(ref Common.NumaStrat,
						(NativeMethods.GgmlNumaStrategy)newNumaIndex,
						value => {
							Settings.Default.NUMAStrat = newNumaIndex;
							reloadModelForAllSlots = true;
						});
			UpdateSetting(ref Common.RepPen,
						(float)numRepPen.Value,
						value => {
							Settings.Default.RepPen = numRepPen.Value;
							reloadSmplForAllSlots = true;
						});
			UpdateSetting(ref Common.TopK,
						(int)numTopK.Value,
						value => {
							Settings.Default.TopK = value;
							reloadSmplForDefaultSlots = true;
						});
			UpdateSetting(ref Common.TopP,
						(float)numTopP.Value,
						value => {
							Settings.Default.TopP = numTopP.Value;
							reloadSmplForDefaultSlots = true;
						});
			UpdateSetting(ref Common.MinP,
						(float)numMinP.Value,
						value => {
							Settings.Default.MinP = numMinP.Value;
							reloadSmplForDefaultSlots = true;
						});
			UpdateSetting(ref Common.BatchSize,
						(int)numBatchSize.Value,
						value => {
							Settings.Default.BatchSize = value;
							reloadCtxForAllSlots = true;
						});
			UpdateSetting(ref Common.SwaFull,
						checkSwaFull.Checked,
						value => {
							Settings.Default.SwaFull = value;
							reloadCtxForAllSlots = true;
						});
			UpdateSetting(ref Common.MtpDraftTokens,
						(int)Math.Min(numMtpDraftTokens.Maximum, Math.Max(numMtpDraftTokens.Minimum, numMtpDraftTokens.Value)),
						value => {
							Settings.Default.MtpDraftTokens = value;
							reloadCtxForAllSlots = true;
						});
			var newKType = comboKType.SelectedIndex;
			UpdateSetting(ref Common.KType,
						(NativeMethods.QuantType)newKType,
						value => {
							Settings.Default.KType = newKType;
							reloadCtxForAllSlots = true;
						});
			var newVType = comboVType.SelectedIndex;
			UpdateSetting(ref Common.VType,
						(NativeMethods.QuantType)newVType,
						value => {
							Settings.Default.VType = newVType;
							reloadCtxForAllSlots = true;
						});
			UpdateSetting(ref Common.MMap,
						checkMMap.Checked,
						value => {
							Settings.Default.MMap = value;
							reloadModelForAllSlots = true;
						});
			UpdateSetting(ref Common.MLock,
						checkMLock.Checked,
						value => {
							Settings.Default.MLock = value;
							reloadModelForAllSlots = true;
						});
			UpdateSetting(ref Common.OffloadKQV,
						checkOffloadKQV.Checked,
						value => {
							Settings.Default.OffloadKQV = value;
							reloadModelForAllSlots = true;
						});
			UpdateSetting(ref Common.OffloadOP,
						checkOffloadOP.Checked,
						value => {
							Settings.Default.OffloadOP = value;
							reloadModelForAllSlots = true;
						});
			var updateThreads = Common.NThreads != (int)numThreads.Value || Common.NThreadsBatch != (int)numThreadsBatch.Value;
			if(updateThreads){
				UpdateSetting(ref Common.NThreads, (int)numThreads.Value, value => {
					Settings.Default.Threads = value;
					reloadSpeech = true;
				});
				UpdateSetting(ref Common.NThreadsBatch, (int)numThreadsBatch.Value, value => {Settings.Default.ThreadsBatch = value;});
			}
			if(popModels){
				PopulateSpeechModels(true, true);
				reloadSpeech = true;
			}
			if(Settings.Default.WhisperLanguage != WhisperLanguage){
				Settings.Default.WhisperLanguage = WhisperLanguage;
				NativeMethods.SetWhisperLanguage(WhisperLanguage);
			}
			UpdateSetting(ref Common.WhisperModel,
						(comboWhisperModel.SelectedItem as SpeechChoice)?.Value ?? "",
						value => {
							Settings.Default.WhisperModel = value;
							reloadSpeech = true;
						});
			UpdateSetting(ref Common.VADModel,
						(comboVADModel.SelectedItem as SpeechChoice)?.Value ?? "",
						value => {
							Settings.Default.VADModel = value;
							reloadSpeech = true;
						});
			UpdateSetting(ref Common.WakeWord,
						textWakeWord.Text,
						value => {
							Settings.Default.WakeWord = value;
							NativeMethods.SetWakeCommand(value);
						});
			UpdateSetting(ref Common.WakeWordSimilarity,
						(float)numWakeWordSimilarity.Value,
						value => {
							Settings.Default.WakeWordSimilarity = numWakeWordSimilarity.Value;
							setWWS = true;
						});
			UpdateSetting(ref Common.FreqThreshold,
						(float)numFreqThreshold.Value,
						value => {
							Settings.Default.FreqThreshold = numFreqThreshold.Value;
							setVAD = true;
						});
			UpdateSetting(ref Common.WhisperTemp,
						(float)numWhisperTemp.Value,
						value => {
							Settings.Default.WhisperTemp = numWhisperTemp.Value;
							NativeMethods.SetWhisperTemp(value);
						});
			var speechDevice = comboSpeechDevice.SelectedItem as SpeechDevice;
			// Preserve a temporarily unavailable card when applying unrelated settings on CPU.
			if(speechDevice != null || Common.SpeechGpuIndex >= 0){
				Settings.Default.SpeechDeviceId = speechDevice?.Id ?? "";
				Settings.Default.whisperUseGPU = speechDevice != null;
			}
			UpdateSetting(ref Common.SpeechGpuIndex, speechDevice?.Index ?? -1, _ => reloadSpeech = true);
			UpdateSetting(ref Common.UseWhisperVAD,
						radioWhisperVAD.Checked,
						value => {
							Settings.Default.UseWhisperVAD = value;
							reloadSpeech = true;
						});
			UpdateSetting(ref Common.VADThreshold,
						(float)numVadThreshold.Value,
						value => {
							Settings.Default.VadThreshold = numVadThreshold.Value;
							setVAD = true;
						});
			UpdateSetting(ref Common.FlashAttn,
						checkFlashAttn.CheckState,
						value => {
							Settings.Default.FlashAttn = (uint)value;
							reloadCtxForDefaultSlots = true;
						});
			UpdateSetting(ref Common.GoogleAPIKey,
						textGoogleApiKey.Text,
						value => {
							Settings.Default.GoogleAPIKey = value;
							setGoogle = true;
						});
			UpdateSetting(ref Common.GoogleSearchID,
						textGoogleSearchID.Text,
						value => {
							Settings.Default.GoogleSearchID = value;
							setGoogle = true;
						});
			UpdateSetting(ref Common.GoogleSearchResultCount,
						(int)numGoogleResults.Value,
						value => {
							Settings.Default.GoogleSearchResultCount = value;
							setGoogle = true;
						});
			UpdateSetting(ref Common.GoogleSearchEnable,
						checkGoogleEnable.Checked,
						value => {
							Settings.Default.GoogleSearchEnable = value;
							registerTools = true;
						});
			UpdateSetting(ref Common.WebpageFetchEnable,
						checkWebpageFetchEnable.Checked,
						value => {
							Settings.Default.WebpageFetchEnable = value;
							registerTools = true;
						});
			UpdateSetting(ref Common.FileBaseDir,
						textFileBasePath.Text,
						value => {
							Settings.Default.FileBaseDir = value;
							NativeMethods.SetFileBaseDir(value);
						});
			UpdateSetting(ref Common.FileListEnable,
						checkFileListEnable.Checked,
						value => {
							Settings.Default.FileListEnable = value;
							registerTools = true;
						});
			UpdateSetting(ref Common.FileCreateEnable,
						checkFileCreateEnable.Checked,
						value => {
							Settings.Default.FileCreateEnable = value;
							registerTools = true;
						});
			UpdateSetting(ref Common.FileReadEnable,
						checkFileReadEnable.Checked,
						value => {
							Settings.Default.FileReadEnable = value;
							registerTools = true;
						});
			UpdateSetting(ref Common.FileWriteEnable,
						checkFileWriteEnable.Checked,
						value => {
							Settings.Default.FileWriteEnable = value;
							registerTools = true;
						});
			UpdateSetting(ref Common.DateTimeEnable,
						checkDateTimeEnable.Checked,
						value => {
							Settings.Default.DateTimeEnable = value;
							registerTools = true;
						});
			UpdateSetting(ref Common.CMDEnable,
						checkCMDEnable.Checked,
						value => {
							Settings.Default.CMDToolEnable = value;
							registerTools = true;
						});
			UpdateSetting(ref Common.CMDTimeoutMs,
						(int)numCmdTimeout.Value,
						value => {
							Settings.Default.CMDToolTimeoutMs = value;
							NativeMethods.SetCommandPromptTimeout(value);
						});
			ApplyApiServerSettings();
			UpdateSetting(ref Common.GenDelay,
						(int)numGenDelay.Value,
						value => {
							Settings.Default.GenDelay = value;
							NativeMethods.SetSilenceTimeout(value);
						});
			if(popModels) PopulateModels();
			var defaultModelSettingChanged = setSystemPrompt || reloadModelForDefaultSlots || reloadCtxForDefaultSlots || reloadSmplForDefaultSlots;
			var reloads = new List<ReloadRequest>();
			if(Common.LlModelLoaded){
				var slots = GetLoadedLocalSlotItems();
				if(defaultModelSettingChanged && slots.Any(slot => slot.HasOverrides)) modelOverrideChanged = true;
				if(setSystemPrompt && slots.Any(slot => !SlotUsesInheritedSystemPrompt(slot.SlotName))) modelOverrideChanged = true;
				var anyReloadModel = slots.Any(slot => reloadModelForAllSlots || (reloadModelForDefaultSlots && !slot.HasOverrides));
				var reloadLoadedModels = anyReloadModel
										&& MessageBox.Show(this,
															Resources.A_changed_setting_requires_the_model_to_be_reloaded__reload_now_,
															Resources.LM_Stud,
															MessageBoxButtons.YesNo,
															MessageBoxIcon.Question)
										== DialogResult.Yes;
				foreach(var slot in slots){
					var reloadModel = reloadModelForAllSlots || (reloadModelForDefaultSlots && !slot.HasOverrides);
					var reloadCtx = reloadCtxForAllSlots || (reloadCtxForDefaultSlots && !slot.HasOverrides);
					var reloadSmpl = reloadSmplForAllSlots || (reloadSmplForDefaultSlots && !slot.HasOverrides);
					if(reloadModel && reloadLoadedModels){
						LoadModel(slot.SlotName, slot.LoadedModel, false);
						continue;
					}
					var settings = slot.Overrides;
					var ctxSize = slot.HasOverrides ? settings.CtxSize : Common.CtxSize;
					var flash = slot.HasOverrides ? settings.FlashAttn : Common.FlashAttn;
					var minP = slot.HasOverrides ? settings.MinP : Common.MinP;
					var topP = slot.HasOverrides ? settings.TopP : Common.TopP;
					var topK = slot.HasOverrides ? settings.TopK : Common.TopK;
					var temp = slot.HasOverrides ? settings.Temp : Common.Temp;
					var contextSize = ClampContextSize(slot.LoadedModel, ctxSize);
					if(reloadCtx)
						reloads.Add(new ReloadRequest{
							SlotName = slot.SlotName,
							ReloadContext = true,
							Settings = settings,
							ContextSize = contextSize,
							FlashAttn = flash,
							OffloadKQV = slot.HasOverrides ? settings.OffloadKQV : Common.OffloadKQV,
							OffloadOP = slot.HasOverrides ? settings.OffloadOP : Common.OffloadOP
						});
					if(reloadSmpl){
						var reload = reloads.FirstOrDefault(item => string.Equals(item.SlotName, slot.SlotName, StringComparison.OrdinalIgnoreCase));
						if(reload == null){
							reload = new ReloadRequest{ SlotName = slot.SlotName };
							reloads.Add(reload);
						}
						reload.ReloadSampler = true;
						reload.MinP = minP;
						reload.TopP = topP;
						reload.TopK = topK;
						reload.Temp = temp;
					}
				}
			}
			if(setVAD) NativeMethods.SetVADThresholds(Common.VADThreshold, Common.FreqThreshold);
			if(setWWS) NativeMethods.SetWakeWordSimilarity(Common.WakeWordSimilarity);
			if(reloadSpeech && _speechLoaded){
				NativeMethods.UnloadWhisperModel();
				_speechLoaded = false;
				if(checkVoiceInput.Checked) StartVoiceInput();
			}
			if(setGoogle) NativeMethods.SetGoogle(Common.GoogleAPIKey, Common.GoogleSearchID, Common.GoogleSearchResultCount);
			if(registerTools) Tools.RegisterToolsForAllSlots();
			if(modelOverrideChanged) MessageBox.Show(this, Resources.The_modified_settings_are_overridden_, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Information);
			Settings.Default.Save();
			void AfterReload(){
				var activeSlot = ModelSlotManager.GetActiveChatSlot();
				if(activeSlot?.Source != ModelSlotSource.Api && Common.LlModelLoaded){
					ApplyActiveSlotToModel();
					PopulateSlotsList();
				}
				if(registerTools || setSystemPrompt)
					ThreadPool.QueueUserWorkItem(o => {
						var promptSlots = ModelSlotManager.GetLoadedLocalSlotNames();
						if(setSystemPrompt && !registerTools) promptSlots = promptSlots.Where(SlotUsesInheritedSystemPrompt).ToList();
						SetSystemPromptsForSlots(promptSlots);
					});
			}
			QueueReloads(reloads, AfterReload, updateThreads);
		}
		private void ButBrowse_Click(object sender, EventArgs e){
			if(folderBrowserDialog1.ShowDialog(this) == DialogResult.OK) textModelsDir.Text = folderBrowserDialog1.SelectedPath;
		}
		private void TextModelsPath_KeyDown(object sender, KeyEventArgs e){
			if(e.KeyCode != Keys.Enter) return;
			var path = textModelsDir.Text.Trim();
			if(Directory.Exists(path)) textModelsDir.Text = path;
			else MessageBox.Show(this, Resources.Folder_not_found, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
		private bool ParakeetSelected => (comboWhisperModel.SelectedItem as SpeechChoice)?.Kind == NativeMethods.SpeechModelKind.Parakeet;
		private void ComboWhisperModel_SelectedIndexChanged(object sender, EventArgs e){
			var whisperOptions = !ParakeetSelected;
			comboWhisperLanguage.Enabled = labelWhisperLanguage.Enabled = whisperOptions;
			numWhisperTemp.Enabled = label24.Enabled = whisperOptions;
		}
		private void ComboWhisperModel_DropDown(object sender, EventArgs e){
			if(!Directory.Exists(Common.ModelsDir)) return;
			PopulateSpeechModels(true, false);
		}
		private void ButWhispDown_Click(object sender, EventArgs e){
			OpenSpeechCatalog(ParakeetSelected ? ParakeetRepository : WhisperRepository);
		}
		private void ButDownloadVADModel_Click(object sender, EventArgs e){
			OpenSpeechCatalog(VadRepository);
		}
		private void ComboVADModel_DropDown(object sender, EventArgs e){
			if(!Directory.Exists(Common.ModelsDir)) return;
			PopulateSpeechModels(false, true);
		}
		private static IEnumerable<string> SpeechFiles(string root){
			var folders = new Stack<string>();
			folders.Push(root);
			while(folders.Count > 0){
				var folder = folders.Pop();
				string[] files;
				try{
					files = Directory.GetFiles(folder, "*.bin");
					foreach(var child in new DirectoryInfo(folder).GetDirectories())
						if((child.Attributes & FileAttributes.ReparsePoint) == 0) folders.Push(child.FullName);
				} catch(UnauthorizedAccessException){ continue; } catch(IOException){ continue; }
				foreach(var file in files) yield return file;
			}
		}
		private static void UpdateSpeechChoices(ComboBox combo, Dictionary<string, NativeMethods.SpeechModelKind> paths, string saved){
			var selected = (combo.SelectedItem as SpeechChoice)?.Value ?? saved;
			var choices = new List<SpeechChoice>();
			foreach(var group in paths.Keys.GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)){
				foreach(var path in group){
					var caption = group.Key;
					var folder = Path.GetDirectoryName(path);
					if(!string.IsNullOrEmpty(folder) && (group.Count() > 1 || string.Equals(group.Key, "ggml-model.bin", StringComparison.OrdinalIgnoreCase)))
						caption = folder + " - " + caption;
					var kind = paths[path];
					if(kind == NativeMethods.SpeechModelKind.Parakeet && caption.IndexOf("parakeet", StringComparison.OrdinalIgnoreCase) < 0)
						caption = "Parakeet - " + caption;
					choices.Add(new SpeechChoice(path, caption, kind));
				}
			}
			combo.BeginUpdate();
			try{
				combo.Items.Clear();
				combo.Items.AddRange(choices.OrderBy(item => item.ToString()).ToArray());
				combo.SelectedItem = choices.Find(item => string.Equals(item.Value, selected, StringComparison.OrdinalIgnoreCase));
			} finally{ combo.EndUpdate(); }
		}
		private void PopulateSpeechModels(bool transcription, bool vad){
			if(!ModelsFolderExists(false)) return;
			UseWaitCursor = true;
			try{
				var models = new Dictionary<string, NativeMethods.SpeechModelKind>();
				var detectors = new Dictionary<string, NativeMethods.SpeechModelKind>();
				foreach(var file in SpeechFiles(Common.ModelsDir)){
					var kind = NativeMethods.GetSpeechModelKind(file);
					if(kind == NativeMethods.SpeechModelKind.Unknown) continue;
					var choices = kind == NativeMethods.SpeechModelKind.Silero ? detectors : models;
					choices[Common.GetPathRelativeToModelsDir(file)] = kind;
				}
				if(transcription) UpdateSpeechChoices(comboWhisperModel, models, Common.WhisperModel);
				if(vad) UpdateSpeechChoices(comboVADModel, detectors, Common.VADModel);
			} finally{ UseWaitCursor = false; }
		}
	}
}