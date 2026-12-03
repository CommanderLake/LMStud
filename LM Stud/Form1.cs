using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using LMStud.Properties;
namespace LMStud{
	public partial class Form1 : Form{
		private static readonly NativeMethods.WhisperCallback WhisperCallback = STT.WhisperCallback;
		private static readonly NativeMethods.SpeechEndCallback SpeechEndCallback = STT.SpeechEndCallback;
		private static readonly NativeMethods.RetokenizationCallback RetokenizationCallback = NativeRetokenizationCallback;
		private readonly string _numCtxSizeToolTip;
		private readonly Font _defaultInputFont;
		private Font _inputFont;
		internal readonly List<ChatMessageControl> ChatMessages = new List<ChatMessageControl>();
		private LVColumnClickHandler _columnClickHandler;
		private int _retokenizeCount;
		private List<ModelSlotLockLease> _retokSlotLocks;
		private volatile bool _shutdownPending;
		private bool _shutdownReady;
		private List<ModelSlotLockLease> _shutdownSlotLocks;
		private bool _whisperLoaded;
		internal APIServer ApiServer;
		internal CheckState CheckVoiceInputLast = CheckState.Unchecked;
		internal string InputEditOldText = "";
		internal bool IsEditing;
		internal volatile bool Rendering;
		internal Form1() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LM Stud"), "https://huggingface.co"){}
		internal Form1(string profileDirectory, string huggingFaceUrl, Action<string, MessageBoxIcon> downloadNotification = null){
			//var culture = new CultureInfo("zh-CN");
			//Thread.CurrentThread.CurrentUICulture = culture;
			//Thread.CurrentThread.CurrentCulture = culture;
			_modelSettingsFile = Path.Combine(profileDirectory, "ModelSettings.json");
			_huggingFaceUrl = huggingFaceUrl.TrimEnd('/');
			_showDownloadNotification = downloadNotification ?? ((message, icon) => MessageBox.Show(this, message, Resources.LM_Stud, MessageBoxButtons.OK, icon));
			InitializeComponent();
			_defaultInputFont = textInput.Font;
			InitTextViewSettings();
			Icon = Resources.LM_Stud_256;
			Generation.MainForm = this;
			STT.MainForm = this;
			TTS.MainForm = this;
			TTS.SetHandlers();
			InitSlotUi();
			InitializeListViews();
			_numCtxSizeToolTip = toolTip1.GetToolTip(numCtxSize);
			LoadConfig();
			ModelSlotManager.Load(profileDirectory);
			ApplyActiveSlotToModel(false);
			LoadModelSettings();
			PopulateSlotsList();
			UpdateModelSelectionControls();
			comboSlotEditReasonEffort.SelectedIndex = 0;
			comboSlotEditReasonSummary.SelectedIndex = 0;
			comboSlotsEditApiMode.SelectedIndex = 0;
			viewToolStripMenuItem.DropDown.Closing += DropDownOnClosing;
		}
		private void Form1_Load(object sender, EventArgs e){
			NativeMethods.SetHWnd(Handle);
			NativeMethods.SetRetokenizationCallback(RetokenizationCallback);
			NativeMethods.CurlGlobalInit();
			PopulateModels();
			PopulateWhisperModels(true, true);
			NativeMethods.BackendInit();
			StartMcpServers();
			Tools.RegisterToolsForAllSlots();
			SetModelStatus();
			ApiServer = new APIServer();
			if(Common.APIServerEnable && !ApiServer.Start()) Common.APIServerEnable = checkApiServerEnable.Checked = false;
			if(!Settings.Default.LoadAuto) return;
			checkLoadAuto.Checked = true;
			ThreadPool.QueueUserWorkItem(o => {
				try{
					PopulateLock.Wait(-1);
					var modelPath = GGUFSplit.FirstPath(Common.ModelsDir + Settings.Default.LastModel);
					try{
						Invoke(new MethodInvoker(() => {
							if(IsDisposed) return;
							var modelLvi = listViewModels.Items.Cast<ListViewItem>().FirstOrDefault(item => SameModelPath(item.SubItems[1].Text, modelPath));
							if(modelLvi != null) LoadModel(modelLvi, true);
						}));
					} catch(ObjectDisposedException){} catch(InvalidOperationException){}
				} finally{ PopulateLock.Release(); }
			});
		}
		private void InitializeListViews(){
			_columnClickHandler = new LVColumnClickHandler();
			var columnDataTypesHugSearch = new[]{
				SortDataType.String,// Name
				SortDataType.String,// Uploader
				SortDataType.Integer,// Likes
				SortDataType.Integer,// Downloads
				SortDataType.Double,// Trending
				SortDataType.DateTime,// Created
				SortDataType.DateTime// Modified
			};
			var columnDataTypesHugFiles = new[]{
				SortDataType.String,// FileName
				SortDataType.Double// Size
			};
			_columnClickHandler.RegisterListView(listViewModels);
			_columnClickHandler.RegisterListView(listViewMeta);
			_columnClickHandler.RegisterListView(listViewSlots);
			_columnClickHandler.RegisterListView(listViewHugSearch, columnDataTypesHugSearch, 4, SortOrder.Descending);
			_columnClickHandler.RegisterListView(listViewHugFiles, columnDataTypesHugFiles);
		}
		private void Form1_FormClosing(object sender, FormClosingEventArgs e){
			if(!_shutdownReady){
				e.Cancel = true;
				if(_shutdownPending) return;
				_shutdownPending = true;
				Enabled = false;
				_mcpTimer?.Dispose();
				NativeMethods.MCPAbortAll();
				Generation.StopAllGeneration();
				ApiServer?.Stop();
				var slotNames = ModelSlotManager.Slots.Select(slot => slot.Name).Concat(Common.LoadedLocalSlots.Keys).ToList();
				_mcpWorkers.Signal();
				ThreadPool.QueueUserWorkItem(_ => {
					_mcpWorkers.Wait();
					NativeMethods.MCPDisconnectAll();
					WaitForSlotOperationsThenClose(slotNames);
				});
				return;
			}
			try{
				ApiServer?.Stop();
				ApiServer?.Sessions.Clear();
				if(_whisperLoaded){
					NativeMethods.StopSpeechTranscription();
					NativeMethods.UnloadWhisperModel();
				}
				NativeMethods.CloseCommandPrompt();
				NativeMethods.FreeAllModelSlots();
				Common.LoadedLocalSlots.Clear();
				Common.LlModelLoaded = false;
				Common.LoadedModel = null;
				NativeMethods.CurlGlobalCleanup();
				_mcpWorkers.Dispose();
			} finally{
				ModelSlotManager.ReleaseSlots(_shutdownSlotLocks);
				_shutdownSlotLocks = null;
			}
		}
		private static void DropDownOnClosing(object sender, ToolStripDropDownClosingEventArgs e){
			if(e.CloseReason == ToolStripDropDownCloseReason.ItemClicked) e.Cancel = true;
		}
		private void WaitForSlotOperationsThenClose(List<string> slotNames){
			List<ModelSlotLockLease> slotLocks = null;
			while(slotLocks == null) slotLocks = ModelSlotManager.TryEnterSlots(slotNames, 100);
			try{
				var acquiredSlotLocks = slotLocks;
				BeginInvoke(new MethodInvoker(() => {
					_shutdownSlotLocks = acquiredSlotLocks;
					_shutdownReady = true;
					Close();
				}));
				slotLocks = null;
			} catch(ObjectDisposedException){} catch(InvalidOperationException){} finally{ ModelSlotManager.ReleaseSlots(slotLocks); }
		}
		private void Form1_KeyDown(object sender, KeyEventArgs e){
			if(e.KeyCode != Keys.Escape) return;
			TTS.CancelPendingSpeech();
			if(!Generation.Generating) return;
			Generation.StopActiveGeneration();
		}
		private void Form1_ResizeBegin(object sender, EventArgs e){panelChat.AutoScrollEnable = false;}
		private void Form1_ResizeEnd(object sender, EventArgs e){panelChat.AutoScrollEnable = checkAutoScroll.Checked;}
		private void ButCodeBlock_Click(object sender, EventArgs e){
			textInput.Paste("```\r\n\r\n```");
			textInput.Focus();
			textInput.Select(5, 0);
		}
		private void CheckAutoScroll_CheckedChanged(object sender, EventArgs e){panelChat.AutoScrollEnable = checkAutoScroll.Checked;}
		internal void CheckMarkdown_CheckedChanged(object sender, EventArgs e){
			foreach(var message in ChatMessages) message.Markdown = ShouldUseMarkdown(message);
		}
		private void WordWrapToolStripMenuItem_Click(object sender, EventArgs e){
			textInput.WordWrap = inputWordWrapToolStripMenuItem.Checked;
			Settings.Default.InputWordWrap = textInput.WordWrap;
			Settings.Default.Save();
		}
		private void ChatWordWrapToolStripMenuItem_Click(object sender, EventArgs e){
			var wrap = chatWordWrapToolStripMenuItem.Checked;
			foreach(var message in ChatMessages) message.WordWrap = wrap;
			Settings.Default.ChatWordWrap = wrap;
			Settings.Default.Save();
		}
		private void InitTextViewSettings(){
			_ = inputFontSizeToolStripMenuItem.DropDown.Handle;
			_ = chatFontSizeToolStripMenuItem.DropDown.Handle;
			textInput.WordWrap = inputWordWrapToolStripMenuItem.Checked = Settings.Default.InputWordWrap;
			chatWordWrapToolStripMenuItem.Checked = Settings.Default.ChatWordWrap;
			SelectFontSize(toolStripComboInputFontSize, Settings.Default.InputFontSize);
			SelectFontSize(toolStripComboChatFontSize, Settings.Default.ChatFontSize);
			ApplyInputFontSize(SelectedFontSize(toolStripComboInputFontSize));
			toolStripComboInputFontSize.SelectedIndexChanged += InputFontSizeChanged;
			toolStripComboChatFontSize.SelectedIndexChanged += ChatFontSizeChanged;
		}
		private static void SelectFontSize(ToolStripComboBox combo, int size){
			var index = combo.FindStringExact(size.ToString(CultureInfo.InvariantCulture));
			combo.SelectedIndex = Math.Max(0, index);
		}
		private static int SelectedFontSize(ToolStripComboBox combo){
			return int.TryParse(combo.SelectedItem as string, NumberStyles.None, CultureInfo.InvariantCulture, out var size) ? size : 0;
		}
		private void ApplyInputFontSize(int size){
			var previousFont = _inputFont;
			_inputFont = size == 0 ? null : new Font(_defaultInputFont.FontFamily, size, _defaultInputFont.Style);
			textInput.Font = _inputFont ?? _defaultInputFont;
			previousFont?.Dispose();
		}
		private void InputFontSizeChanged(object sender, EventArgs e){
			var size = SelectedFontSize(toolStripComboInputFontSize);
			ApplyInputFontSize(size);
			Settings.Default.InputFontSize = size;
			Settings.Default.Save();
		}
		private void ChatFontSizeChanged(object sender, EventArgs e){
			var size = SelectedFontSize(toolStripComboChatFontSize);
			foreach(var message in ChatMessages) message.SetTextFontSize(size);
			Settings.Default.ChatFontSize = size;
			Settings.Default.Save();
		}
		private bool ShouldUseMarkdown(ChatMessageControl message){
			return checkMarkdown.Checked && message.Role != MessageRole.Tool && (message.ApiToolCalls == null || message.ApiToolCalls.Count == 0);
		}
		private void CheckVoiceInput_CheckedChanged(object sender, EventArgs e){
			try{
				if(checkVoiceInput.CheckState != CheckState.Unchecked && CheckVoiceInputLast == CheckState.Unchecked){
					var vadModelPath = Common.ModelsDir + Common.VADModel;
					var whisperModelPath = Common.ModelsDir + Common.WhisperModel;
					if(!File.Exists(whisperModelPath)){
						checkVoiceInput.Checked = false;
						MessageBox.Show(this, Resources.Error_Whisper_model_not_found, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Error);
						tabControlMain.SelectTab(1);
						comboWhisperModel.Focus();
						return;
					}
					if(Common.UseWhisperVAD)
						if(!File.Exists(vadModelPath)){
							if(MessageBox.Show(this, Resources.VAD_model_not_found__use_Basic_VAD_, Resources.LM_Stud, MessageBoxButtons.OKCancel, MessageBoxIcon.Exclamation) != DialogResult.OK){
								checkVoiceInput.Checked = false;
								return;
							}
							radioBasicVAD.Checked = true;
							Common.UseWhisperVAD = Settings.Default.UseWhisperVAD = false;
							Settings.Default.Save();
						}
					if(!_whisperLoaded){
						var result = LoadWhisperModel(whisperModelPath, Common.NThreads, Common.WhisperUseGPU, Common.UseWhisperVAD, Common.UseWhisperVAD ? vadModelPath : "");
						if(result == NativeMethods.StudError.Success){
							_whisperLoaded = true;
							NativeMethods.SetWhisperCallback(WhisperCallback);
							NativeMethods.SetSpeechEndCallback(SpeechEndCallback);
						} else{
							_whisperLoaded = false;
							MessageBox.Show(this, Resources.Error_initialising_voice_input, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Error);
							checkVoiceInput.Checked = false;
							return;
						}
					}
					STT.RequestStart(true);
				} else{ NativeMethods.StopSpeechTranscription(); }
			} finally{ CheckVoiceInputLast = checkVoiceInput.CheckState; }
		}
		private void CheckSpeak_CheckedChanged(object sender, EventArgs e){
			UpdateSetting(ref Common.Speak, checkSpeak.Checked, value => {Settings.Default.Speak = value;});
			Settings.Default.Save();
		}
		private bool InitDialectic(){
			var slots = ModelSlotManager.ResolveDialecticLocalSlots();
			if(slots.Count < 2){
				MessageBox.Show(this, Resources.Load_a_local_chat_slot_and_a_, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				return false;
			}
			var err = NativeMethods.ResetChat(slots[1].Name);
			if(err != NativeMethods.StudError.Success){
				ShowError(Resources.Dialectic_enable, err);
				return false;
			}
			Generation.ConfigureDialecticSlots(slots);
			return true;
		}
		internal void CheckDialectic_CheckedChanged(object sender, EventArgs e){
			if(checkDialectic.Checked){
				if(!Generation.DialecticRelayEnabled && !InitDialectic()){
					checkDialectic.Checked = false;
					return;
				}
			} else{ Generation.ClearDialecticSlots(); }
			Generation.DialPaused = false;
			SetModelStatus();
		}
		internal void ButGen_Click(object sender, EventArgs e){
			if(Generation.Generating){
				Generation.DialPaused = true;
				Generation.StopActiveGeneration();
			} else{ Generation.Generate(); }
		}
		internal void ButReset_Click(object sender, EventArgs e){
			if(!TryEnterRetokenizationLocks()) return;
			panelChat.SuspendLayout();
			try{
				foreach(var message in ChatMessages) message.Dispose();
				ChatMessages.Clear();
			} finally{ panelChat.ResumeLayout(); }
			ThreadPool.QueueUserWorkItem(_ => {
				try{
					var result = NativeChat.ResetState();
					NativeMethods.CloseCommandPrompt();
					NativeMethods.ClearWebCache();
					Invoke(new MethodInvoker(() => {
						if(result != NativeMethods.StudError.Success && result != NativeMethods.StudError.ModelNotLoaded) ShowError(Resources.Reset_chat, result);
						labelTokens.Text = NativeMethods.LlamaMemSize(NativeChat.GetActiveSlotName()) + Resources._Tokens;
					}));
				} finally{ ReleaseRetokenizationLocks(); }
			});
		}
		private void TextInput_KeyDown(object sender, KeyEventArgs e){
			if(e.Control && e.KeyCode == Keys.V && Clipboard.ContainsImage()){
				e.SuppressKeyPress = true;
				try{
					using(var image = Clipboard.GetImage()){
						var path = MarkdownImages.SaveClipboardImage(image);
						MarkdownImages.AddFileReference(textInput, path, "Clipboard image");
					}
				} catch(Exception ex){ MessageBox.Show(string.Format(Resources.Error_reading_file___0_, ex.Message)); }
				return;
			}
			if(IsEditing){
				if(e.KeyCode == Keys.Enter && !e.Control && !e.Shift){
					e.SuppressKeyPress = true;
					NativeMethods.SetCommittedText(textInput.Text);
					FinishEditing();
				} else if(e.KeyCode == Keys.Escape){
					e.SuppressKeyPress = true;
					CancelEditing();
				}
			} else if(e.KeyCode != Keys.Enter && e.KeyCode != Keys.Escape && checkVoiceInput.CheckState != CheckState.Unchecked){ StartEditing(); } else if
				(e.KeyCode == Keys.Enter && !e.Control && !e.Shift && butGen.Enabled){
				e.SuppressKeyPress = true;
				ButGen_Click(null, null);
			}
		}
		private void TextInput_MouseDown(object sender, MouseEventArgs e){
			if(checkVoiceInput.CheckState != CheckState.Unchecked && !IsEditing) StartEditing();
		}
		private void PanelChat_Layout(object sender, LayoutEventArgs e){
			panelChat.SuspendLayout();
			try{
				for(var i = 0; i < panelChat.Controls.Count; ++i) panelChat.Controls[i].Width = panelChat.ClientSize.Width;
			} finally{ panelChat.ResumeLayout(true); }
		}
		private int GetNativeMessageIndex(ChatMessageControl cm){
			var id = ChatMessages.IndexOf(cm);
			if(id < 0 || !cm.NativeBacked) return -1;
			var nativeIndex = 0;
			for(var i = 0; i < id; i++)
				if(ChatMessages[i].NativeBacked)
					nativeIndex++;
			return nativeIndex;
		}
		private void RemoveChatMessage(ChatMessageControl cm){
			var id = ChatMessages.IndexOf(cm);
			if(id < 0) return;
			cm.Dispose();
			ChatMessages.RemoveAt(id);
		}
		internal void MsgButDeleteOnClick(ChatMessageControl cm){
			if(Generation.Generating) return;
			if(!cm.NativeBacked){
				RemoveChatMessage(cm);
				return;
			}
			var useLegacyIndexMutation = Generation.DialecticRelayEnabled;
			var nativeIndex = useLegacyIndexMutation ? GetNativeMessageIndex(cm) : -1;
			if(useLegacyIndexMutation && nativeIndex < 0) return;
			if(!TryEnterRetokenizationLocks()) return;
			var desiredMessages = useLegacyIndexMutation ? null : NativeChat.CaptureMessages(ChatMessages.Where(msg => msg != cm));
			ThreadPool.QueueUserWorkItem(_ => {
				NativeMethods.StudError result;
				try{
					result = useLegacyIndexMutation ? NativeChat.RemoveMessageAt(nativeIndex) : NativeChat.SyncActiveMessages(desiredMessages);
					Invoke(new MethodInvoker(() => {
						if(result == NativeMethods.StudError.Success) RemoveChatMessage(cm);
						if(result != NativeMethods.StudError.Success) ShowError(Resources.Error_deleting_message, result);
					}));
				} finally{ ReleaseRetokenizationLocks(); }
			});
		}
		internal void MsgButRegenOnClick(ChatMessageControl cm){
			if(Generation.Generating) return;
			var idx = ChatMessages.IndexOf(cm);
			if(idx < 0) return;
			while(ChatMessages[idx].Role == MessageRole.Assistant)
				if(--idx < 0)
					return;
			var useLegacyIndexMutation = Generation.DialecticRelayEnabled;
			var nativeIdx = useLegacyIndexMutation ? GetNativeMessageIndex(ChatMessages[idx]) : -1;
			if(useLegacyIndexMutation && nativeIdx < 0) return;
			if(!TryEnterRetokenizationLocks()) return;
			var role = ChatMessages[idx].Role;
			var msg = ChatMessages[idx].Message;
			var desiredMessages = useLegacyIndexMutation ? null : NativeChat.CaptureMessages(ChatMessages.Take(idx));
			var resetDialecticSeed = checkDialectic.Checked && idx == 0 && role == MessageRole.User;
			ThreadPool.QueueUserWorkItem(_ => {
				NativeMethods.StudError result;
				var regenerate = false;
				try{
					result = useLegacyIndexMutation ? NativeChat.RemoveMessagesStartingAt(nativeIdx) : NativeChat.SyncActiveMessages(desiredMessages);
					Invoke(new MethodInvoker(() => {
						var activeApiSlot = ModelSlotManager.GetActiveChatSlot()?.Source == ModelSlotSource.Api;
						var removed = result == NativeMethods.StudError.Success || (activeApiSlot && result == NativeMethods.StudError.ModelNotLoaded);
						if(removed)
							for(var i = ChatMessages.Count - 1; i >= idx; i--){
								ChatMessages[i].Dispose();
								ChatMessages.RemoveAt(i);
							}
						if(removed) regenerate = true;
						else ShowError(Resources.Error_regenerating_message, result);
					}));
				} finally{ ReleaseRetokenizationLocks(); }
				if(regenerate)
					BeginInvoke(new MethodInvoker(() => {
						if(IsDisposed) return;
						if(resetDialecticSeed){
							if(!InitDialectic()){
								checkDialectic.Checked = false;
								return;
							}
							Generation.DialPaused = false;
						}
						Generation.Generate(role, msg, true);
					}));
			});
		}
		private void MsgButEditOnClick(ChatMessageControl cm){
			if(Generation.Generating || cm.Editing) return;
			foreach(var msg in ChatMessages.Where(msg => msg != cm && msg.Editing)) MsgButEditCancelOnClick(msg);
			cm.Editing = true;
			panelChat.AutoScrollEnable = false;
			cm.richTextMsg.Focus();
		}
		internal void MsgButEditCancelOnClick(ChatMessageControl cm){
			if(Generation.Generating || !cm.Editing) return;
			cm.Editing = false;
			cm.Markdown = ShouldUseMarkdown(cm);
			if(ChatMessages.All(msg => !msg.Editing)) panelChat.AutoScrollEnable = checkAutoScroll.Checked;
		}
		internal void MsgButEditApplyOnClick(ChatMessageControl cm){
			if(Generation.Generating || !cm.Editing) return;
			var useLegacyIndexMutation = Generation.DialecticRelayEnabled;
			var idx = GetNativeMessageIndex(cm);
			if(idx < 0 || !TryEnterRetokenizationLocks()) return;
			var oldThink = cm.Think;
			var oldMessage = cm.Message;
			var newText = cm.richTextMsg.Text;
			var newThink = cm.checkThink.Checked ? newText : oldThink;
			var newMessage = cm.checkThink.Checked ? oldMessage : newText;
			var desiredMessages = useLegacyIndexMutation ? null : NativeChat.CaptureMessages(ChatMessages);
			if(!useLegacyIndexMutation) desiredMessages[idx] = desiredMessages[idx].WithText(newThink, newMessage);
			ThreadPool.QueueUserWorkItem(_ => {
				NativeMethods.StudError result;
				try{
					result = useLegacyIndexMutation ? NativeChat.SetMessageAt(idx, cm.Role, newThink, newMessage) : NativeChat.SyncActiveMessages(desiredMessages);
					Invoke(new MethodInvoker(() => {
						if(result == NativeMethods.StudError.Success){
							cm.Think = newThink;
							cm.Message = newMessage;
							cm.ApiContent = null;
							foreach(var message in ChatMessages.SkipWhile(message => message != cm)){
								message.ApiOutputItems = JsonNode.Missing;
								message.ApiReplayKey = null;
							}
							cm.Editing = false;
							cm.Markdown = ShouldUseMarkdown(cm);
							if(ChatMessages.All(msg => !msg.Editing)) panelChat.AutoScrollEnable = checkAutoScroll.Checked;
						} else{ MessageBox.Show(this, Resources.Context_full, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Exclamation); }
					}));
				} finally{ ReleaseRetokenizationLocks(); }
			});
		}
		private void RichTextMsgOnMouseWheel(object sender, MouseEventArgs e){NativeMethods.SendMessage(panelChat.Handle, 0x020A, (IntPtr)(((e.Delta/8) << 16) & 0xffff0000), IntPtr.Zero);}
		internal void MarkIncompleteApiReply(ChatMessageControl message, string detail){
			message.SetRoleText(Resources.Incomplete);
			toolTip1.SetToolTip(message.labelRole, detail);
		}
		internal ChatMessageControl AddMessage(MessageRole role, string think, string message, List<APIClient.ToolCall> toolCalls = null, string toolCallId = null, bool nativeBacked = true){
			var useMarkdown = checkMarkdown.Checked && role != MessageRole.Tool && (toolCalls == null || toolCalls.Count == 0);
			var cm = new ChatMessageControl(role, think, message ?? "", useMarkdown){ ApiToolCalls = toolCalls, ApiToolCallId = toolCallId, NativeBacked = nativeBacked };
			cm.Width = panelChat.ClientSize.Width;
			cm.SetTextFontSize(SelectedFontSize(toolStripComboChatFontSize));
			cm.WordWrap = chatWordWrapToolStripMenuItem.Checked;
			if(!nativeBacked){
				cm.butEdit.Enabled = false;
				cm.butEdit.Visible = false;
				cm.butRegen.Enabled = false;
				cm.butRegen.Visible = false;
			}
			cm.butDelete.Click += (o, args) => MsgButDeleteOnClick(cm);
			cm.butRegen.Click += (o, args) => MsgButRegenOnClick(cm);
			cm.butEdit.Click += (o, args) => MsgButEditOnClick(cm);
			cm.butCancelEdit.Click += (o, args) => MsgButEditCancelOnClick(cm);
			cm.butApplyEdit.Click += (o, args) => MsgButEditApplyOnClick(cm);
			cm.richTextMsg.MouseWheel += RichTextMsgOnMouseWheel;
			panelChat.Controls.Add(cm);
			panelChat.ScrollToEnd();
			ChatMessages.Add(cm);
			return cm;
		}
		private void SetStatusMessageVisible(bool visible, string message){
			if(message != null) labelStatusMsg.Text = message;
			toolStripStatusLabel1.Visible = labelTokens.Visible = labelTPS.Visible = labelPreGen.Visible = !visible;
			labelStatusMsg.Visible = visible;
		}
		private void UpdateStatusMessage(){
			if(_retokenizeCount > 0 && !Generation.Generating) SetStatusMessageVisible(true, Resources.Retokenizing_chat___);
			else if(IsEditing) SetStatusMessageVisible(true, Resources.Editing_transcription_);
			else SetStatusMessageVisible(false, null);
		}
		internal void RunOnUiThread(Action action){
			if(IsDisposed) return;
			if(InvokeRequired) Invoke(action);
			else action();
		}
		private static void NativeRetokenizationCallback(string slotName, int active){
			try{
				var form = Program.MainForm;
				if(form == null || form.IsDisposed) return;
				if(active != 0) form.BeginRetokenization();
				else form.EndRetokenization();
			} catch{}
		}
		private void BeginRetokenization(){
			if(Interlocked.Increment(ref _retokenizeCount) != 1) return;
			RunOnUiThread(() => {
				FormControlStates.ButApplyEnabled = butApply.Enabled;
				FormControlStates.ButGenEnabled = butGen.Enabled;
				FormControlStates.ListViewModelsEnabled = listViewModels.Enabled;
				butApply.Enabled = false;
				butGen.Enabled = Generation.Generating;
				butReset.Enabled = false;
				listViewModels.Enabled = false;
				UpdateModelActionControls();
				UpdateStatusMessage();
			});
		}
		private void EndRetokenization(){
			int current;
			int updated;
			do{
				current = Volatile.Read(ref _retokenizeCount);
				if(current <= 0) return;
				updated = current - 1;
			} while(Interlocked.CompareExchange(ref _retokenizeCount, updated, current) != current);
			if(updated != 0) return;
			RunOnUiThread(() => {
				butApply.Enabled = FormControlStates.ButApplyEnabled;
				butGen.Enabled = FormControlStates.ButGenEnabled;
				butReset.Enabled = !Generation.Generating;
				listViewModels.Enabled = FormControlStates.ListViewModelsEnabled;
				UpdateModelActionControls();
				UpdateStatusMessage();
			});
		}
		private bool TryEnterRetokenizationLocks(){
			if(Volatile.Read(ref _retokenizeCount) > 0) return false;
			var slotLocks = ModelSlotManager.TryEnterSlots(NativeChat.GetActiveSlotNames(), 0);
			if(slotLocks == null) return false;
			if(Volatile.Read(ref _retokenizeCount) > 0){
				ModelSlotManager.ReleaseSlots(slotLocks);
				return false;
			}
			_retokSlotLocks = slotLocks;
			return true;
		}
		private void ReleaseRetokenizationLocks(){
			ModelSlotManager.ReleaseSlots(_retokSlotLocks);
			_retokSlotLocks = null;
		}
		internal void StartEditing(){
			if(IsEditing) return;
			InputEditOldText = textInput.Text;
			IsEditing = true;
			UpdateStatusMessage();
			if(checkVoiceInput.CheckState == CheckState.Checked) NativeMethods.StopSpeechTranscription();
		}
		internal void FinishEditing(){
			IsEditing = false;
			UpdateStatusMessage();
			if(checkVoiceInput.CheckState != CheckState.Checked) return;
			STT.RequestStart(true);
		}
		internal void CancelEditing(){
			textInput.Text = InputEditOldText;
			textInput.SelectionStart = textInput.Text.Length;
			FinishEditing();
		}
		internal void FinishedGenerating(){
			butGen.Text = Resources.Generate;
			Generation.EndUiGeneration();
			if(Volatile.Read(ref _retokenizeCount) > 0){
				FormControlStates.ButApplyEnabled = true;
				FormControlStates.ButGenEnabled = true;
				butGen.Enabled = false;
				butReset.Enabled = butApply.Enabled = false;
			} else{ butReset.Enabled = butApply.Enabled = true; }
			foreach(var message in ChatMessages) message.Generating = false;
			UpdateStatusMessage();
			if(checkVoiceInput.CheckState == CheckState.Checked) STT.RequestStart(false);
		}
		private void TextInput_DragEnter(object sender, DragEventArgs e){
			if(e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.Bitmap)) e.Effect = DragDropEffects.Copy;
		}
		private void TextInput_DragDrop(object sender, DragEventArgs e){
			if(e.Data.GetDataPresent(DataFormats.Bitmap)){
				try{
					using(var image = (Image)e.Data.GetData(DataFormats.Bitmap)){
						var path = MarkdownImages.SaveClipboardImage(image);
						MarkdownImages.AddFileReference(textInput, path, "Dropped image");
					}
				} catch(Exception ex){ MessageBox.Show(string.Format(Resources.Error_reading_file___0_, ex.Message)); }
				return;
			}
			var files = (string[])e.Data.GetData(DataFormats.FileDrop);
			foreach(var filePath in files)
				try{
					var fileName = Path.GetFileName(filePath);
					if(MarkdownImages.IsImageFile(filePath)){
						MarkdownImages.AddFileReference(textInput, filePath, fileName);
						continue;
					}
					var fileContent = File.ReadAllText(filePath);
					string contentType;
					switch(Path.GetExtension(filePath)){
						case ".h":// C/C++ header
						case ".cpp":// C++ source
						case ".cc":// C++ source
						case ".cxx":// C++ source
						case ".c":// C source
							contentType = "cpp";
							break;
						case ".cs":// C#
							contentType = "csharp";
							break;
						case ".py":// Python
							contentType = "python";
							break;
						case ".java":// Java
							contentType = "java";
							break;
						case ".js":// JavaScript
						case ".jsx":// React/JSX
							contentType = "javascript";
							break;
						case ".html":// HTML
						case ".htm":// HTML
							contentType = "html";
							break;
						case ".css":// CSS
							contentType = "css";
							break;
						case ".xml":// XML
							contentType = "xml";
							break;
						case ".json":// JSON
							contentType = "json";
							break;
						case ".md":// Markdown
							contentType = "markdown";
							break;
						case ".rb":// Ruby
							contentType = "ruby";
							break;
						case ".php":// PHP
							contentType = "php";
							break;
						case ".swift":// Swift
							contentType = "swift";
							break;
						case ".go":// Go
							contentType = "go";
							break;
						case ".rs":// Rust
							contentType = "rust";
							break;
						case ".ts":// TypeScript
						case ".tsx":// TypeScript React
							contentType = "typescript";
							break;
						case ".sql":// SQL
							contentType = "sql";
							break;
						case ".sh":// Shell script
							contentType = "bash";
							break;
						default:// Fallback for unknown files
							contentType = "";
							break;
					}
					textInput.AppendText($"[FILE] {fileName}\r\n```{contentType}\r\n{fileContent}\r\n```\r\n\r\n");
				} catch(Exception ex){ MessageBox.Show(string.Format(Resources.Error_reading_file___0_, ex.Message)); }
		}
		private struct FormControlStates{
			internal static bool ButApplyEnabled;
			internal static bool ButGenEnabled;
			internal static bool ListViewModelsEnabled;
		}
	}
}
