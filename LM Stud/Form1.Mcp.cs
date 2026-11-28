using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using LMStud.Properties;
using Timer = System.Threading.Timer;
namespace LMStud{
	public partial class Form1{
		private readonly Dictionary<string, string> _mcpErrors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		private readonly Dictionary<string, string> _mcpOperations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		private readonly CountdownEvent _mcpWorkers = new CountdownEvent(1);
		private string _displayedMcpTools;
		private int _mcpPollPosted;
		private bool _mcpRegistrationPending;
		private Dictionary<string, JsonNode> _mcpStatuses = new Dictionary<string, JsonNode>(StringComparer.OrdinalIgnoreCase);
		private Timer _mcpTimer;
		private uint _registeredMcpRevision;
		private void StartMcpServers(){
			NativeMethods.MCPStart();
			_registeredMcpRevision = NativeMethods.MCPGetCatalogRevision();
			foreach(var slot in ModelSlotManager.Slots.Where(slot => slot.Source == ModelSlotSource.Mcp && slot.HasUse(ModelSlotUse.Tool))) QueueMcpConnect(slot);
			_mcpTimer = new Timer(_ => {
									if(_shutdownPending || Interlocked.Exchange(ref _mcpPollPosted, 1) != 0) return;
									PostMcpUpdate(() => {
										Interlocked.Exchange(ref _mcpPollPosted, 0);
										UpdateMcpServers();
									});
								},
								null,
								500,
								500);
		}
		private void QueueMcpConnect(ModelSlot slot){QueueMcpOperation(slot.Name, Resources.McpConnecting, () => McpServerManager.Connect(slot));}
		private void QueueMcpDisconnect(string name){QueueMcpOperation(name, Resources.McpDisconnecting, () => McpServerManager.Disconnect(name));}
		private void QueueMcpRefresh(string name){QueueMcpOperation(name, Resources.McpRefreshingTools, () => McpServerManager.Refresh(name));}
		private void ApplyMcpSlotConnectionState(ModelSlot slot){
			if(slot.Source != ModelSlotSource.Mcp) return;
			if(slot.HasUse(ModelSlotUse.Tool)) QueueMcpConnect(slot);
			else QueueMcpDisconnect(slot.Name);
		}
		private void QueueMcpOperation(string name, string progress, Func<string> operation){
			if(_shutdownPending || _mcpOperations.ContainsKey(name)) return;
			_mcpErrors.Remove(name);
			_mcpOperations.Add(name, progress);
			UpdateMcpStatusRows();
			QueueMcpWorker(() => {
				var error = McpServerManager.GetError(operation());
				PostMcpUpdate(() => {
					_mcpOperations.Remove(name);
					if(!string.IsNullOrEmpty(error)) _mcpErrors[name] = error;
					UpdateMcpServers();
				});
			});
		}
		private void QueueMcpWorker(Action action){
			_mcpWorkers.AddCount();
			ThreadPool.QueueUserWorkItem(_ => {
				try{ action(); } finally{ _mcpWorkers.Signal(); }
			});
		}
		private void PostMcpUpdate(Action action){
			try{
				BeginInvoke(new MethodInvoker(() => {
					if(!_shutdownPending) action();
				}));
			} catch(InvalidOperationException){}
		}
		private void UpdateMcpServers(){
			_mcpStatuses = McpServerManager.GetStatuses();
			UpdateMcpStatusRows();
			foreach(var status in _mcpStatuses)
				if(status.Value.GetBool("refresh") == true)
					QueueMcpRefresh(status.Key);
			var revision = NativeMethods.MCPGetCatalogRevision();
			if(_registeredMcpRevision == revision || _mcpRegistrationPending) return;
			_mcpRegistrationPending = true;
			QueueMcpWorker(() => {
				try{
					foreach(var name in ModelSlotManager.GetLoadedLocalSlotNames())
						using(var lease = ModelSlotManager.EnterSlot(name)){
							if(_shutdownPending) break;
							if(!SlotHasLoadedLocalModel(name)) continue;
							Tools.RegisterMcpTools(name);
							SetSystemPromptForSlot(name, false);
						}
				} finally{
					PostMcpUpdate(() => {
						_registeredMcpRevision = revision;
						_mcpRegistrationPending = false;
					});
				}
			});
		}
		private void UpdateMcpStatusRows(){
			foreach(ListViewItem item in listViewSlots.Items){
				if(!(item.Tag is ModelSlot slot) || slot.Source != ModelSlotSource.Mcp) continue;
				var state = GetSlotDisplayState(slot);
				if(item.SubItems[3].Text != state) item.SubItems[3].Text = state;
			}
			if(SelectedEditorSlot()?.Source == ModelSlotSource.Mcp) UpdateSlotButtons();
		}
		private string GetSlotDisplayState(ModelSlot slot){
			if(slot.Source != ModelSlotSource.Mcp) return ModelSlotManager.GetSlotState(slot);
			if(_mcpOperations.TryGetValue(slot.Name, out var progress)) return progress;
			_mcpStatuses.TryGetValue(slot.Name, out var status);
			if(status.GetBool("initialized") == true) return Resources.Connected;
			return string.IsNullOrEmpty(GetMcpError(slot.Name, status)) ? ModelSlotManager.GetSlotState(slot) : Resources.McpConnectionError;
		}
		private string GetMcpError(string name, JsonNode status){return _mcpErrors.TryGetValue(name, out var error) ? error : status.GetString("error");}
		private ModelSlot SelectedEditorSlot(){return listViewSlots.SelectedItems.Count == 1 ? (ModelSlot)listViewSlots.SelectedItems[0].Tag : null;}
		private void McpSettingChanged(object sender, EventArgs e){
			if(_populatingSlotEditor) return;
			var slot = SelectedEditorSlot();
			if(slot?.Source == ModelSlotSource.Mcp) UpdateSlotButtons();
			else UpdateMcpEditorStatus(slot);
		}
		private void ButRefreshMcpTools_Click(object sender, EventArgs e){
			var slot = SelectedEditorSlot();
			if(McpSettingsMatch(slot) && ModelSlotManager.CanServeMcpSlot(slot)) QueueMcpRefresh(slot.Name);
		}
		private bool McpSettingsMatch(ModelSlot slot){
			if(slot?.Source != ModelSlotSource.Mcp
				|| GetSlotEditorSource() != ModelSlotSource.Mcp
				|| !string.Equals(textSlotsEditName.Text.Trim(), slot.Name, StringComparison.OrdinalIgnoreCase)
				|| GetMcpEditorTransport() != slot.McpTransport
				|| (int)numMcpTimeout.Value != slot.McpTimeoutMs) return false;
			return slot.McpTransport == McpSlotTransport.Http ? textSlotsEditMcpUrl.Text.Trim() == (slot.McpUrl ?? "") && textSlotsEditMcpHeader.Text.Trim() == (slot.McpAuthHeader ?? "")
				: textSlotsEditMcpCommand.Text.Trim() == (slot.McpCommandLine ?? "") && textSlotsEditMcpDirectory.Text.Trim() == (slot.McpWorkingDirectory ?? "");
		}
		private void UpdateMcpEditorStatus(ModelSlot slot){
			if(GetSlotEditorSource() != ModelSlotSource.Mcp) return;
			if(!McpSettingsMatch(slot)){
				butRefreshMcpTools.Enabled = false;
				labelMcpStatus.Text = slot?.Source == ModelSlotSource.Mcp ? Resources.McpSaveChanges : Resources.McpSaveToConnect;
				UpdateMcpStatusTooltip(null);
				ShowMcpTools(JsonNode.Missing);
				return;
			}
			_mcpStatuses.TryGetValue(slot.Name, out var info);
			var connected = info.GetBool("initialized") == true;
			var busy = _mcpOperations.ContainsKey(slot.Name);
			var summary = GetSlotDisplayState(slot);
			var error = busy ? null : GetMcpError(slot.Name, info);
			if(connected && !busy) summary = string.Format(Resources.McpConnectedSummary, info.GetString("protocol_version"), info.GetInt("tool_count") ?? 0);
			var explanation = string.IsNullOrWhiteSpace(error) ? "" : error.Trim().Split('\n')[0].TrimEnd();
			labelMcpStatus.Text = explanation.Length == 0 ? summary : connected ? summary + Environment.NewLine + explanation : explanation;
			UpdateMcpStatusTooltip(error ?? info.GetString("name"));
			butRefreshMcpTools.Enabled = connected && !busy;
			ShowMcpTools(connected ? info["tools"] : JsonNode.Missing);
		}
		private void UpdateMcpStatusTooltip(string text){
			if(toolTip1.GetToolTip(labelMcpStatus) != (text ?? "")) toolTip1.SetToolTip(labelMcpStatus, text);
		}
		private void ShowMcpTools(JsonNode tools){
			if(_displayedMcpTools == tools.Raw) return;
			_displayedMcpTools = tools.Raw;
			var selected = listMcpTools.SelectedItem;
			listMcpTools.BeginUpdate();
			try{
				listMcpTools.Items.Clear();
				listMcpTools.Items.AddRange(tools.Select(tool => tool.AsString()).ToArray());
				if(selected != null) listMcpTools.SelectedItem = selected;
			} finally{ listMcpTools.EndUpdate(); }
		}
	}
}