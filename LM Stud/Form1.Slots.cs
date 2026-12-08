using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using LMStud.Properties;
namespace LMStud{
	public partial class Form1{
		private int _apiModelListRequest;
		private bool _populatingSlotEditor;
		private JsonNode _slotDeviceCatalog = JsonNode.Missing;
		private string _slotEditorAutoToolName;
		private string _slotLoadButtonText;
		private bool _slotSelectionChanged;
		private string _slotUnloadButtonText;
		private void ListViewSlots_DoubleClick(object sender, EventArgs e){
			if(listViewSlots.SelectedItems.Count != 1) return;
			var slot = (ModelSlot)listViewSlots.SelectedItems[0].Tag;
			if(slot.Source == ModelSlotSource.Mcp){
				TryLoadSelectedSlot();
				return;
			}
			if(!ModelSlotManager.SetActiveChatSlot(slot.Name)) return;
			ApplyActiveSlotToModel();
			PopulateSlotsList();
			SelectSlot(slot.Name);
		}
		private void ListViewSlots_Click(object sender, EventArgs e){
			if(_slotSelectionChanged){
				_slotSelectionChanged = false;
				return;
			}
			PopulateSlotEditorFromSelection();
			UpdateSlotButtons();
		}
		private void ListViewSlots_SelectedIndexChanged(object sender, EventArgs e){
			PopulateSlotEditorFromSelection();
			UpdateSlotButtons();
			_slotSelectionChanged = true;
		}
		private void ListViewSlots_KeyDown(object sender, KeyEventArgs e){
			if(e.KeyCode == Keys.Enter){
				e.SuppressKeyPress = true;
				SaveSelectedSlot();
			} else if(e.KeyCode == Keys.Delete){
				e.SuppressKeyPress = true;
				ButSlotsRemove_Click(sender, EventArgs.Empty);
			} else if(e.KeyCode == Keys.F5){ PopulateSlotsList(); }
		}
		private void TextSlotsEditName_TextChanged(object sender, EventArgs e){
			if(_populatingSlotEditor) return;
			UpdateAutoToolNamesForNameChange();
			McpSettingChanged(sender, e);
		}
		private void ComboSlotsEditSource_SelectedIndexChanged(object sender, EventArgs e){
			if(comboSlotsEditSource.SelectedIndex < 0) comboSlotsEditSource.SelectedIndex = 0;
			var source = GetSlotEditorSource();
			var local = source == ModelSlotSource.Local;
			var mcp = source == ModelSlotSource.Mcp;
			checkSlotsEditChat.Enabled = !mcp;
			checkSlotsEditDialectic.Enabled = local;
			checkSlotsEditServer.Enabled = !mcp;
			checkSlotsEditTool.Enabled = true;
			UpdateAutoToolNameForCurrentSource();
			if(!_populatingSlotEditor && mcp){
				checkSlotsEditChat.Checked = false;
				checkSlotsEditDialectic.Checked = false;
				checkSlotsEditServer.Checked = false;
				checkSlotsEditTool.Checked = true;
			}
			if(!_populatingSlotEditor && !local) checkSlotsEditDialectic.Checked = false;
			UpdateSlotSystemPromptUi();
			McpSettingChanged(sender, e);
		}
		private void ComboSlotsEditLocalModel_SelectedIndexChanged(object sender, EventArgs e){
			if(!_populatingSlotEditor && GetSlotEditorSource() == ModelSlotSource.Local && !checkSlotsEditLocalOverride.Checked)
				textSlotsEditSystemPrompt.Text = GetSystemPromptForModel(GetSlotsEditLocalModelPath());
		}
		private void CheckSlotsEditLocalOverride_CheckedChanged(object sender, EventArgs e){UpdateSlotSystemPromptUi();}
		private void ButSlotsAdd_Click(object sender, EventArgs e){
			if(!TryReadSlotEditor(null, true, out var slot)) return;
			ModelSlotManager.AddOrUpdate(slot);
			ApplyMcpSlotConnectionState(slot);
			ApplyActiveSlotToModel(slot.Source != ModelSlotSource.Mcp);
			PopulateSlotsList();
			SelectSlot(slot.Name);
		}
		private void ButSlotsSave_Click(object sender, EventArgs e){SaveSelectedSlot();}
		private void ButSlotsRemove_Click(object sender, EventArgs e){
			if(listViewSlots.SelectedItems.Count != 1) return;
			var slot = (ModelSlot)listViewSlots.SelectedItems[0].Tag;
			if(_mcpOperations.ContainsKey(slot.Name)) return;
			if(MessageBox.Show(this, string.Format(Resources.Remove_the__0__slot_, slot.Name), Resources.LM_Stud, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
			var unloadLocalSlot = SlotHasLoadedLocalModel(slot.Name);
			if(slot.Source == ModelSlotSource.Mcp) QueueMcpDisconnect(slot.Name);
			if(!ModelSlotManager.Remove(slot.Name))
				MessageBox.Show(this, Resources.The_main_slot_cannot_be_removed__Edit_it_instead_, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Information);
			else if(unloadLocalSlot) UnloadModel(slot.Name);
			ApplyActiveSlotToModel(slot.Source != ModelSlotSource.Mcp);
			PopulateSlotsList();
		}
		private void ButLoadSlot_Click(object sender, EventArgs e){
			if(!TryLoadSelectedSlot()) ShowError(Resources.Load_Slot, Resources.Select_a_local_or_MCP_slot_first_, false);
		}
		private void ButUnloadSlot_Click(object sender, EventArgs e){
			if(listViewSlots.SelectedItems.Count != 1){
				ShowError(Resources.Unload_Slot, Resources.Select_a_slot_first_, false);
				return;
			}
			var slot = (ModelSlot)listViewSlots.SelectedItems[0].Tag;
			if(slot.Source == ModelSlotSource.Mcp){
				QueueMcpDisconnect(slot.Name);
				return;
			}
			if(slot.Source != ModelSlotSource.Local){
				ShowError(Resources.Unload_Slot, Resources.Only_local_slots_can_be_unloaded_, false);
				return;
			}
			UnloadModel(slot.Name);
		}
		private void ComboSlotsEditApiModel_DropDown(object sender, EventArgs e){
			if(GetSlotEditorSource() != ModelSlotSource.Api) return;
			var url = textSlotsEditApiUrl.Text.Trim();
			var key = textSlotsEditApiKey.Text;
			if(string.IsNullOrWhiteSpace(url)) return;
			var mode = (ApiMode)GetComboSelectedIndex(comboSlotsEditApiMode);
			var request = ++_apiModelListRequest;
			ThreadPool.QueueUserWorkItem(_ => {
				List<string> models = null;
				Exception error = null;
				try{ models = new APIClient(url, key, "", false, mode: mode).GetModels(CancellationToken.None); } catch(Exception ex){ error = ex; }
				try{
					BeginInvoke(new MethodInvoker(() => {
						if(request != _apiModelListRequest || url != textSlotsEditApiUrl.Text.Trim() || key != textSlotsEditApiKey.Text || GetSlotEditorSource() != ModelSlotSource.Api) return;
						if(error != null){
							APIClient.ShowApiClientError(Resources.API_Client, error);
							return;
						}
						comboSlotsEditApiModel.BeginUpdate();
						try{
							comboSlotsEditApiModel.Items.Clear();
							comboSlotsEditApiModel.Items.AddRange(models.ToArray());
						} finally{ comboSlotsEditApiModel.EndUpdate(); }
					}));
				} catch(InvalidOperationException){}
			});
		}
		private void ComboSlotsEditMcpTransport_SelectedIndexChanged(object sender, EventArgs e){McpSettingChanged(sender, e);}
		private void ButSlotsEditUseSelectedModel_Click(object sender, EventArgs e){
			if(listViewModels.SelectedItems.Count == 0) return;
			SetSlotsEditLocalModel(listViewModels.SelectedItems[0].SubItems[1].Text);
			comboSlotsEditSource.SelectedIndex = 0;
		}
		private void InitSlotUi(){
			_slotLoadButtonText = butLoadSlot.Text;
			_slotUnloadButtonText = butUnloadSlot.Text;
			if(comboSlotsEditMcpTransport.SelectedIndex < 0) SetMcpTransportCombo(McpSlotTransport.Stdio);
			ComboSlotsEditSource_SelectedIndexChanged(null, null);
			UpdateSlotButtons();
		}
		private void ComboSlotsEditLocalDevices_SelectedIndexChanged(object sender, EventArgs e){
			if(!_populatingSlotEditor) UpdateSlotDeviceChoices(null);
		}
		private void PopulateSlotDeviceEditor(string[] selected){
			foreach(var checkbox in flowSlotsEditLocalDevices.Controls.OfType<CheckBox>().ToArray()) checkbox.Dispose();
			var mode = selected == null ? SlotDeviceMode.Automatic : selected.Length == 0 ? SlotDeviceMode.NoOffload : SlotDeviceMode.SelectedDevices;
			comboSlotsEditLocalDevices.SelectedIndex = (int)mode;
			UpdateSlotDeviceChoices(selected);
		}
		private void UpdateSlotDeviceChoices(string[] selected){
			var manual = comboSlotsEditLocalDevices.SelectedIndex == (int)SlotDeviceMode.SelectedDevices;
			var checkboxes = flowSlotsEditLocalDevices.Controls.OfType<CheckBox>();
			flowSlotsEditLocalDevices.SuspendLayout();
			try{
				if(manual && !checkboxes.Any()){
					if(!_slotDeviceCatalog.Exists) _slotDeviceCatalog = Json.Parse(NativeMethods.ReadUtf8AndFreeOptional(NativeMethods.GetLocalOffloadDevices()) ?? "[]");
					var pending = new HashSet<string>(selected ?? Array.Empty<string>(), StringComparer.Ordinal);
					foreach(var device in _slotDeviceCatalog){
						var id = device.GetString("id");
						var name = device.GetString("name");
						var description = device.GetString("description");
						var title = string.IsNullOrEmpty(description) || description == name ? name : description + " (" + name + ")";
						var memory = device.GetLong("memory") ?? 0;
						var tooltip = memory > 0 ? title + Environment.NewLine + string.Format(Resources.LocalSlotDeviceMemory, memory/(1024d*1024*1024)) : title;
						AddSlotDeviceCheckbox(id, title, pending.Remove(id), tooltip);
					}
					foreach(var id in selected ?? Array.Empty<string>())
						if(pending.Remove(id))
							AddSlotDeviceCheckbox(id, string.Format(Resources.LocalSlotDeviceUnavailable, id), true, null);
				}
				foreach(var checkbox in checkboxes) checkbox.Visible = manual;
				labelSlotsEditLocalDevicesEmpty.Visible = manual && !checkboxes.Any();
			} finally{ flowSlotsEditLocalDevices.ResumeLayout(); }
		}
		private void AddSlotDeviceCheckbox(string id, string title, bool isChecked, string tooltip){
			var checkbox = new CheckBox{
				Tag = id,
				Text = title,
				Checked = isChecked,
				AutoSize = true,
				MaximumSize = new Size(Math.Max(1, flowSlotsEditLocalDevices.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 6), 0),
				UseVisualStyleBackColor = true,
				TabIndex = flowSlotsEditLocalDevices.Controls.Count
			};
			toolTip1.SetToolTip(checkbox, tooltip ?? title);
			flowSlotsEditLocalDevices.Controls.Add(checkbox);
		}
		private void PopulateSlotsList(){
			if(listViewSlots == null) return;
			var selectedName = listViewSlots.SelectedItems.Count == 1 ? ((ModelSlot)listViewSlots.SelectedItems[0].Tag).Name : null;
			listViewSlots.BeginUpdate();
			try{
				listViewSlots.Items.Clear();
				foreach(var slot in ModelSlotManager.Slots){
					var item = new ListViewItem(slot.Name);
					item.SubItems.Add(FormatSlotSource(slot.Source));
					item.SubItems.Add(slot.DisplayModel());
					item.SubItems.Add(GetSlotDisplayState(slot));
					item.SubItems.Add(ModelSlotManager.FormatUse(slot));
					item.Tag = slot;
					if(slot.HasUse(ModelSlotUse.Chat)) item.Font = new Font(listViewSlots.Font, FontStyle.Bold);
					listViewSlots.Items.Add(item);
					if(string.Equals(slot.Name, selectedName, StringComparison.OrdinalIgnoreCase)) item.Selected = true;
				}
			} finally{ listViewSlots.EndUpdate(); }
			if(listViewSlots.SelectedItems.Count == 1) PopulateSlotEditorFromSelection();
			UpdateSlotButtons();
		}
		private void PopulateSlotEditorFromSelection(){
			if(listViewSlots.SelectedItems.Count != 1) return;
			PopulateSlotEditor((ModelSlot)listViewSlots.SelectedItems[0].Tag);
		}
		private void PopulateSlotEditor(ModelSlot slot){
			if(slot == null) return;
			_populatingSlotEditor = true;
			try{
				textSlotsEditName.Text = slot.Name ?? "";
				comboSlotsEditSource.SelectedIndex = GetSlotSourceIndex(slot.Source);
				var mcp = slot.Source == ModelSlotSource.Mcp;
				SetMcpTransportCombo(mcp ? slot.McpTransport : McpSlotTransport.Stdio);
				textSlotsEditMcpUrl.Text = mcp ? slot.McpUrl ?? "" : "";
				textSlotsEditMcpHeader.Text = mcp ? slot.McpAuthHeader ?? "" : "";
				textSlotsEditMcpCommand.Text = mcp ? slot.McpCommandLine ?? "" : "";
				textSlotsEditMcpDirectory.Text = mcp ? slot.McpWorkingDirectory ?? "" : "";
				numMcpTimeout.Value = mcp && slot.McpTimeoutMs > 0 ? slot.McpTimeoutMs : McpServerManager.DefaultTimeoutMs;
				SetSlotsEditLocalModel(slot.Source == ModelSlotSource.Local ? slot.LocalPath ?? "" : "");
				PopulateSlotDeviceEditor(slot.LocalOffloadDevices);
				textSlotsEditApiUrl.Text = slot.Source == ModelSlotSource.Api ? slot.ApiBaseUrl ?? "" : "";
				textSlotsEditApiKey.Text = slot.Source == ModelSlotSource.Api ? slot.ApiKey ?? "" : "";
				comboSlotsEditApiModel.Text = slot.Source == ModelSlotSource.Api ? slot.ApiModel ?? "" : "";
				checkSlotsEditStore.Checked = slot.ApiStore;
				SetComboSelectedIndex(comboSlotEditReasonEffort, slot.ApiReasoningEffort);
				SetComboSelectedIndex(comboSlotEditReasonSummary, slot.ApiReasoningSummary);
				SetComboSelectedIndex(comboSlotsEditApiMode, (int)slot.ApiMode);
				checkSlotsEditLocalOverride.Checked = slot.Source == ModelSlotSource.Local && slot.OverrideSystemPrompt;
				textSlotsEditSystemPrompt.Text = slot.Source == ModelSlotSource.Local && slot.OverrideSystemPrompt ? slot.Instructions ?? "" : GetSystemPromptForModel(GetSlotsEditLocalModelPath());
				textSlotsEditApiSystemPrompt.Text = slot.Source == ModelSlotSource.Api ? slot.Instructions ?? "" : "";
				_slotEditorAutoToolName = string.IsNullOrWhiteSpace(slot.ToolName) ? ModelSlotManager.BuildToolName(slot.Name) : slot.ToolName;
				textSlotsEditLocalToolName.Text = slot.Source == ModelSlotSource.Local ? _slotEditorAutoToolName : "";
				textSlotsEditApiToolName.Text = slot.Source == ModelSlotSource.Api ? _slotEditorAutoToolName : "";
				checkSlotsEditChat.Checked = slot.Source != ModelSlotSource.Mcp && slot.HasUse(ModelSlotUse.Chat);
				checkSlotsEditDialectic.Checked = slot.Source == ModelSlotSource.Local && slot.HasUse(ModelSlotUse.Dialectic);
				checkSlotsEditTool.Checked = slot.HasUse(ModelSlotUse.Tool);
				checkSlotsEditServer.Checked = slot.Source != ModelSlotSource.Mcp && slot.HasUse(ModelSlotUse.Server);
				ComboSlotsEditSource_SelectedIndexChanged(null, null);
			} finally{ _populatingSlotEditor = false; }
		}
		private void UpdateSlotButtons(){
			var hasSelection = listViewSlots != null && listViewSlots.SelectedItems.Count == 1;
			var slot = hasSelection ? (ModelSlot)listViewSlots.SelectedItems[0].Tag : null;
			var busy = hasSelection && _mcpOperations.ContainsKey(slot.Name);
			butSlotsSave.Enabled = hasSelection && !busy;
			butSlotsRemove.Enabled = hasSelection && !busy && !string.Equals(slot.Name, ModelSlotManager.MainSlotName, StringComparison.OrdinalIgnoreCase);
			butLoadSlot.Text = hasSelection && slot.Source == ModelSlotSource.Mcp ? Resources.Connect : _slotLoadButtonText;
			butUnloadSlot.Text = hasSelection && slot.Source == ModelSlotSource.Mcp ? Resources.Disconnect : _slotUnloadButtonText;
			var available = hasSelection && !busy && !ModelActionsBusy;
			butLoadSlot.Enabled = available && (slot.Source == ModelSlotSource.Local || McpSettingsMatch(slot));
			var localSlotLoaded = available && slot.Source == ModelSlotSource.Local && (ModelSlotManager.CanServeLocalSlot(slot) || SlotHasLoadedLocalModel(slot.Name));
			butUnloadSlot.Enabled = available && (localSlotLoaded || ModelSlotManager.CanServeMcpSlot(slot));
			UpdateMcpEditorStatus(slot);
		}
		private void SaveSelectedSlot(){
			if(listViewSlots.SelectedItems.Count != 1) return;
			var original = (ModelSlot)listViewSlots.SelectedItems[0].Tag;
			if(_mcpOperations.ContainsKey(original.Name)) return;
			if(!TryReadSlotEditor(original.Name, false, out var slot)) return;
			Common.LoadedLocalSlots.TryGetValue(original.Name, out var loadedModel);
			var unloadStaleLocalSlot = SlotEditInvalidatesLoadedLocalSlot(original, slot, loadedModel) && SlotHasLoadedLocalModel(original.Name);
			ModelSlotManager.AddOrUpdate(slot, original.Name);
			if(original.Source == ModelSlotSource.Mcp && (slot.Source != ModelSlotSource.Mcp || !string.Equals(original.Name, slot.Name, StringComparison.OrdinalIgnoreCase)))
				QueueMcpDisconnect(original.Name);
			ApplyMcpSlotConnectionState(slot);
			if(unloadStaleLocalSlot){
				UnloadModel(original.Name,
							() => {
								ApplyActiveSlotToModel();
								PopulateSlotsList();
								SelectSlot(slot.Name);
							});
				return;
			}
			if(slot.Source == ModelSlotSource.Local && SlotHasLoadedLocalModel(slot.Name) && SlotSystemPromptChanged(original, slot))
				ThreadPool.QueueUserWorkItem(o => SetSystemPromptForSlot(slot.Name));
			ApplyActiveSlotToModel(slot.Source != ModelSlotSource.Mcp);
			PopulateSlotsList();
			SelectSlot(slot.Name);
		}
		internal static bool SlotEditInvalidatesLoadedLocalSlot(ModelSlot original, ModelSlot updated, ListViewItem loadedModel){
			if(original == null || updated == null) return false;
			var path = loadedModel?.SubItems.Count >= 2 ? loadedModel.SubItems[1].Text : null;
			if(path == null && original.Source != ModelSlotSource.Local) return false;
			var previousDevices = original.LocalOffloadDevices;
			var updatedDevices = updated.LocalOffloadDevices;
			var devicesChanged = previousDevices == null ? updatedDevices != null : updatedDevices == null || !previousDevices.SequenceEqual(updatedDevices, StringComparer.Ordinal);
			return updated.Source != ModelSlotSource.Local
					|| !string.Equals(original.Name, updated.Name, StringComparison.OrdinalIgnoreCase)
					|| devicesChanged
					|| !SameModelPath(path ?? original.ResolveLocalPath(), updated.ResolveLocalPath());
		}
		private static bool SlotHasLoadedLocalModel(string slotName){
			return !string.IsNullOrWhiteSpace(slotName) && (Common.LoadedLocalSlots.ContainsKey(slotName) || NativeMethods.IsModelSlotLoaded(slotName));
		}
		private static bool SlotSystemPromptChanged(ModelSlot original, ModelSlot updated){
			if(original == null || updated == null) return false;
			return original.OverrideSystemPrompt != updated.OverrideSystemPrompt || !string.Equals(original.Instructions ?? "", updated.Instructions ?? "", StringComparison.Ordinal);
		}
		private bool TryReadSlotEditor(string originalName, bool adding, out ModelSlot slot){
			slot = null;
			var name = textSlotsEditName.Text.Trim();
			if(string.IsNullOrWhiteSpace(name)){
				MessageBox.Show(this, Resources.Slot_name_is_required_, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				textSlotsEditName.Focus();
				return false;
			}
			var duplicate = ModelSlotManager.Slots.Any(existing => string.Equals(existing.Name, name, StringComparison.OrdinalIgnoreCase)
																	&& (adding || !string.Equals(existing.Name, originalName, StringComparison.OrdinalIgnoreCase)));
			if(duplicate){
				MessageBox.Show(this, Resources.Another_slot_already_uses_that_name_, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				textSlotsEditName.Focus();
				return false;
			}
			var use = ModelSlotUse.None;
			var source = GetSlotEditorSource();
			if(string.Equals(name, ModelSlotManager.MainSlotName, StringComparison.OrdinalIgnoreCase) && source == ModelSlotSource.Mcp){
				MessageBox.Show(this, Resources.The_main_slot_must_be_a_local_or_API_chat_slot__, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				comboSlotsEditSource.Focus();
				return false;
			}
			if(source != ModelSlotSource.Mcp && checkSlotsEditChat.Checked) use |= ModelSlotUse.Chat;
			if(source == ModelSlotSource.Local && checkSlotsEditDialectic.Checked) use |= ModelSlotUse.Dialectic;
			if(checkSlotsEditTool.Checked) use |= ModelSlotUse.Tool;
			if(source != ModelSlotSource.Mcp && checkSlotsEditServer.Checked) use |= ModelSlotUse.Server;
			string[] offloadDevices = null;
			if(source == ModelSlotSource.Local)
				switch((SlotDeviceMode)comboSlotsEditLocalDevices.SelectedIndex){
					case SlotDeviceMode.NoOffload:
						offloadDevices = Array.Empty<string>();
						break;
					case SlotDeviceMode.SelectedDevices:
						offloadDevices = flowSlotsEditLocalDevices.Controls.OfType<CheckBox>().Where(checkbox => checkbox.Checked).Select(checkbox => (string)checkbox.Tag).ToArray();
						if(offloadDevices.Length != 0) break;
						MessageBox.Show(this, Resources.LocalSlotDevicesRequired, Resources.LM_Stud, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
						comboSlotsEditLocalDevices.Focus();
						return false;
				}
			var mcpTransport = GetMcpEditorTransport();
			var localModel = GetSlotsEditLocalModelPath();
			var apiBaseUrl = textSlotsEditApiUrl.Text.Trim();
			var mcpEndpointField = mcpTransport == McpSlotTransport.Http ? textSlotsEditMcpUrl : textSlotsEditMcpCommand;
			var mcpEndpoint = mcpEndpointField.Text.Trim();
			if(source == ModelSlotSource.Mcp && checkSlotsEditTool.Checked && string.IsNullOrWhiteSpace(mcpEndpoint)){
				MessageBox.Show(this,
								mcpTransport == McpSlotTransport.Http ? Resources.MCP_URL_is_required_when_the_MCP_slot_is_enabled_as_a_tool_
									: Resources.MCP_command_is_required_when_the_MCP_slot_is_enabled_as_a_tool_,
								Resources.LM_Stud,
								MessageBoxButtons.OK,
								MessageBoxIcon.Exclamation);
				mcpEndpointField.Focus();
				return false;
			}
			var localSystemPromptOverride = source == ModelSlotSource.Local && checkSlotsEditLocalOverride.Checked;
			var apiSystemPromptOverride = source == ModelSlotSource.Api && !string.IsNullOrWhiteSpace(textSlotsEditApiSystemPrompt.Text);
			slot = new ModelSlot{
				Name = name,
				Source = source,
				LocalOffloadDevices = offloadDevices,
				LocalPath = source == ModelSlotSource.Local ? localModel : "",
				ApiBaseUrl = source == ModelSlotSource.Api ? apiBaseUrl : "",
				ApiKey = source == ModelSlotSource.Api ? textSlotsEditApiKey.Text.Trim() : "",
				ApiModel = source == ModelSlotSource.Api ? comboSlotsEditApiModel.Text.Trim() : "",
				ApiMode = (ApiMode)GetComboSelectedIndex(comboSlotsEditApiMode),
				ApiReasoningEffort = GetComboSelectedIndex(comboSlotEditReasonEffort),
				ApiReasoningSummary = GetComboSelectedIndex(comboSlotEditReasonSummary),
				ApiStore = checkSlotsEditStore.Checked,
				Instructions = localSystemPromptOverride ? textSlotsEditSystemPrompt.Text.Trim() : apiSystemPromptOverride ? textSlotsEditApiSystemPrompt.Text.Trim() : "",
				McpAuthHeader = source == ModelSlotSource.Mcp && mcpTransport == McpSlotTransport.Http ? textSlotsEditMcpHeader.Text.Trim() : "",
				McpCommandLine = source == ModelSlotSource.Mcp && mcpTransport == McpSlotTransport.Stdio ? mcpEndpoint : "",
				McpTimeoutMs = source == ModelSlotSource.Mcp ? (int)numMcpTimeout.Value : McpServerManager.DefaultTimeoutMs,
				McpTransport = mcpTransport,
				McpUrl = source == ModelSlotSource.Mcp && mcpTransport == McpSlotTransport.Http ? mcpEndpoint : "",
				McpWorkingDirectory = source == ModelSlotSource.Mcp && mcpTransport == McpSlotTransport.Stdio ? textSlotsEditMcpDirectory.Text.Trim() : "",
				OverrideSystemPrompt = localSystemPromptOverride || apiSystemPromptOverride,
				ToolName = source == ModelSlotSource.Local ? textSlotsEditLocalToolName.Text.Trim() : source == ModelSlotSource.Api ? textSlotsEditApiToolName.Text.Trim() : "",
				Use = use
			};
			return true;
		}
		private void UpdateSlotSystemPromptUi(){
			textSlotsEditSystemPrompt.Enabled = checkSlotsEditLocalOverride.Checked;
			if(!_populatingSlotEditor && GetSlotEditorSource() == ModelSlotSource.Local && !checkSlotsEditLocalOverride.Checked)
				textSlotsEditSystemPrompt.Text = GetSystemPromptForModel(GetSlotsEditLocalModelPath());
		}
		private TextBox GetToolNameTextBox(ModelSlotSource source){
			switch(source){
				case ModelSlotSource.Local: return textSlotsEditLocalToolName;
				case ModelSlotSource.Api: return textSlotsEditApiToolName;
				default: return null;
			}
		}
		private void UpdateAutoToolNameForCurrentSource(){
			if(_populatingSlotEditor) return;
			var box = GetToolNameTextBox(GetSlotEditorSource());
			if(box == null) return;
			var generated = ModelSlotManager.BuildToolName(textSlotsEditName.Text);
			UpdateAutoToolNameBox(box, _slotEditorAutoToolName, generated);
			_slotEditorAutoToolName = generated;
		}
		private void UpdateAutoToolNamesForNameChange(){
			var previous = _slotEditorAutoToolName;
			var generated = ModelSlotManager.BuildToolName(textSlotsEditName.Text);
			UpdateAutoToolNameBox(textSlotsEditLocalToolName, previous, generated);
			UpdateAutoToolNameBox(textSlotsEditApiToolName, previous, generated);
			_slotEditorAutoToolName = generated;
		}
		private static void UpdateAutoToolNameBox(TextBox box, string previousAutoToolName, string generatedToolName){
			if(box == null) return;
			if(!string.IsNullOrWhiteSpace(box.Text) && !string.Equals(box.Text, previousAutoToolName, StringComparison.OrdinalIgnoreCase)) return;
			box.Text = generatedToolName;
		}
		private void SelectSlot(string slotName){
			foreach(ListViewItem item in listViewSlots.Items){
				var slot = item.Tag as ModelSlot;
				item.Selected = slot != null && string.Equals(slot.Name, slotName, StringComparison.OrdinalIgnoreCase);
				if(item.Selected) item.EnsureVisible();
			}
		}
		private void ApplyActiveSlotToModel(bool registerTools = true){
			var slot = ModelSlotManager.GetActiveChatSlot();
			if(slot == null) return;
			Common.ActiveModelSlotName = slot.Name;
			if(registerTools) Tools.RegisterTools(slot.Name);
			else Tools.InvalidateToolsJsonCache();
			RunOnUiThread(SetModelStatus);
		}
		private bool TryLoadSelectedSlot(){
			if(tabControlModelStuff.SelectedTab != tabPageSlots || listViewSlots.SelectedItems.Count != 1) return false;
			if(ModelActionsBusy) return true;
			var slot = (ModelSlot)listViewSlots.SelectedItems[0].Tag;
			if(slot.Source == ModelSlotSource.Mcp){
				if(McpSettingsMatch(slot)) QueueMcpConnect(slot);
				return true;
			}
			if(slot.Source == ModelSlotSource.Api){
				slot.Use |= ModelSlotUse.Chat;
				ModelSlotManager.AddOrUpdate(slot);
				ApplyActiveSlotToModel();
				PopulateSlotsList();
				return true;
			}
			var path = slot.ResolveLocalPath();
			var missingPart = Gguf.MissingShard(path);
			if(missingPart != null){
				ShowError(Resources.Load_Slot, Resources.Model_File_Not_Found + missingPart, false);
				return true;
			}
			var item = listViewModels.Items.Cast<ListViewItem>().FirstOrDefault(lvi => SameModelPath(lvi.SubItems[1].Text, path));
			if(item == null){
				ShowError(Resources.Load_Slot, Resources.The_model_is_not_in_the_current_models_list__ + path, false);
				return true;
			}
			LoadModel(slot.Name, item, false);
			return true;
		}
		private static int GetComboSelectedIndex(ComboBox combo){return combo.SelectedIndex > 0 && combo.SelectedIndex < combo.Items.Count ? combo.SelectedIndex : 0;}
		private static void SetComboSelectedIndex(ComboBox combo, int selectedIndex){combo.SelectedIndex = selectedIndex > 0 && selectedIndex < combo.Items.Count ? selectedIndex : 0;}
		private string GetSlotsEditLocalModelPath(){
			if(comboSlotsEditLocalModel.SelectedItem is ListViewItem item && item.SubItems.Count > 1) return item.SubItems[1].Text;
			return ResolveModelPath(comboSlotsEditLocalModel.Text);
		}
		private void SetSlotsEditLocalModel(string modelPathOrName){
			if(string.IsNullOrWhiteSpace(modelPathOrName)){
				comboSlotsEditLocalModel.SelectedIndex = -1;
				return;
			}
			var item = FindModelItem(modelPathOrName);
			if(item != null){
				comboSlotsEditLocalModel.SelectedItem = item;
				return;
			}
			var modelPath = ResolveModelPath(modelPathOrName);
			var missingItem = new ListViewItem(Path.GetFileNameWithoutExtension(modelPath));
			missingItem.SubItems.Add(modelPath);
			comboSlotsEditLocalModel.Items.Add(missingItem);
			comboSlotsEditLocalModel.SelectedItem = missingItem;
		}
		private McpSlotTransport GetMcpEditorTransport(){return comboSlotsEditMcpTransport.SelectedIndex == 0 ? McpSlotTransport.Http : McpSlotTransport.Stdio;}
		private void SetMcpTransportCombo(McpSlotTransport transport){comboSlotsEditMcpTransport.SelectedIndex = transport == McpSlotTransport.Http ? 0 : 1;}
		private ModelSlotSource GetSlotEditorSource(){
			switch(comboSlotsEditSource.SelectedIndex){
				case 1: return ModelSlotSource.Api;
				case 2: return ModelSlotSource.Mcp;
				default: return ModelSlotSource.Local;
			}
		}
		private static int GetSlotSourceIndex(ModelSlotSource source){
			switch(source){
				case ModelSlotSource.Api: return 1;
				case ModelSlotSource.Mcp: return 2;
				default: return 0;
			}
		}
		private static string FormatSlotSource(ModelSlotSource source){
			switch(source){
				case ModelSlotSource.Api: return Resources.API;
				case ModelSlotSource.Mcp: return Resources.MCP;
				default: return Resources.Local;
			}
		}
		private enum SlotDeviceMode{
			Automatic,
			SelectedDevices,
			NoOffload
		}
	}
}