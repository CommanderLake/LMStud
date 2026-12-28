using LMStud.Properties;
namespace LMStud
{
	public partial class Form1
	{
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing){
				_columnClickHandler?.UnregisterListView(listViewModels);
				_columnClickHandler?.UnregisterListView(listViewMeta);
				_columnClickHandler?.UnregisterListView(listViewSlots);
				_columnClickHandler?.UnregisterListView(listViewHugSearch);
				_columnClickHandler?.UnregisterListView(listViewHugFiles);
				openChatDialog?.Dispose();
				saveChatDialog?.Dispose();
				if(components != null){ components.Dispose(); }
			}
			base.Dispose(disposing);
			if(disposing) _inputFont?.Dispose();
		}

		#region Windows Form Designer generated code

		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			this.components = new System.ComponentModel.Container();
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
			this.splitContainer1 = new System.Windows.Forms.SplitContainer();
			this.panelChat = new LMStud.VirtualChatView();
			this.textInput = new System.Windows.Forms.TextBox();
			this.splitContainer2 = new System.Windows.Forms.SplitContainer();
			this.checkLoadAuto = new System.Windows.Forms.CheckBox();
			this.butExtract = new System.Windows.Forms.Button();
			this.listViewModels = new System.Windows.Forms.ListView();
			this.columnHeader1 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnHeader2 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.butUnloadMain = new System.Windows.Forms.Button();
			this.butLoadMain = new System.Windows.Forms.Button();
			this.tabControlModelStuff = new System.Windows.Forms.TabControl();
			this.tabPageModelSettings = new System.Windows.Forms.TabPage();
			this.groupJinjaTmplModel = new System.Windows.Forms.GroupBox();
			this.label30 = new System.Windows.Forms.Label();
			this.butBrowseJinjaTmplModel = new System.Windows.Forms.Button();
			this.textJinjaTmplModel = new System.Windows.Forms.TextBox();
			this.checkOverrideJinjaModel = new System.Windows.Forms.CheckBox();
			this.labelSystemPromptModel = new System.Windows.Forms.Label();
			this.textSystemPromptModel = new System.Windows.Forms.TextBox();
			this.butApplyModelSettings = new System.Windows.Forms.Button();
			this.checkOverrideSettings = new System.Windows.Forms.CheckBox();
			this.groupAdvancedModel = new System.Windows.Forms.GroupBox();
			this.checkOffloadOPModel = new System.Windows.Forms.CheckBox();
			this.checkOffloadKQVModel = new System.Windows.Forms.CheckBox();
			this.numMinPModel = new System.Windows.Forms.NumericUpDown();
			this.numTopKModel = new System.Windows.Forms.NumericUpDown();
			this.numTopPModel = new System.Windows.Forms.NumericUpDown();
			this.label27 = new System.Windows.Forms.Label();
			this.checkFlashAttnModel = new System.Windows.Forms.CheckBox();
			this.label31 = new System.Windows.Forms.Label();
			this.label32 = new System.Windows.Forms.Label();
			this.groupCommonModel = new System.Windows.Forms.GroupBox();
			this.numCtxSizeModel = new System.Windows.Forms.NumericUpDown();
			this.numGPULayersModel = new System.Windows.Forms.NumericUpDown();
			this.numTempModel = new System.Windows.Forms.NumericUpDown();
			this.label33 = new System.Windows.Forms.Label();
			this.label34 = new System.Windows.Forms.Label();
			this.label35 = new System.Windows.Forms.Label();
			this.groupDraftModel = new System.Windows.Forms.GroupBox();
			this.textDraftModelPath = new System.Windows.Forms.TextBox();
			this.butBrowseDraftModel = new System.Windows.Forms.Button();
			this.labelDraftTokensModel = new System.Windows.Forms.Label();
			this.numDraftTokensModel = new System.Windows.Forms.NumericUpDown();
			this.tabPageMetadata = new System.Windows.Forms.TabPage();
			this.listViewMeta = new System.Windows.Forms.ListView();
			this.columnHeader3 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnHeader4 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.tabPageSlots = new System.Windows.Forms.TabPage();
			this.butLoadSlot = new System.Windows.Forms.Button();
			this.butUnloadSlot = new System.Windows.Forms.Button();
			this.groupBoxSlotConfig = new System.Windows.Forms.GroupBox();
			this.comboTabSlotSources = new LMStud.ComboTabControl();
			this.comboSlotsEditSource = new System.Windows.Forms.ComboBox();
			this.pageSlotLocal = new LMStud.ComboTabPage();
			this.flowSlotsEditLocalDevices = new System.Windows.Forms.FlowLayoutPanel();
			this.labelSlotsEditLocalDevicesEmpty = new System.Windows.Forms.Label();
			this.comboSlotsEditLocalModel = new System.Windows.Forms.ComboBox();
			this.label44 = new System.Windows.Forms.Label();
			this.butSlotsEditUseSelectedModel = new System.Windows.Forms.Button();
			this.textSlotsEditLocalToolName = new System.Windows.Forms.TextBox();
			this.label54 = new System.Windows.Forms.Label();
			this.checkSlotsEditLocalOverride = new System.Windows.Forms.CheckBox();
			this.textSlotsEditSystemPrompt = new System.Windows.Forms.TextBox();
			this.label48 = new System.Windows.Forms.Label();
			this.pageSlotApi = new LMStud.ComboTabPage();
			this.textSlotsEditApiUrl = new System.Windows.Forms.TextBox();
			this.label53 = new System.Windows.Forms.Label();
			this.label52 = new System.Windows.Forms.Label();
			this.textSlotsEditApiKey = new System.Windows.Forms.TextBox();
			this.label51 = new System.Windows.Forms.Label();
			this.comboSlotsEditApiModel = new System.Windows.Forms.ComboBox();
			this.comboSlotEditReasonSummary = new System.Windows.Forms.ComboBox();
			this.label46 = new System.Windows.Forms.Label();
			this.label49 = new System.Windows.Forms.Label();
			this.comboSlotEditReasonEffort = new System.Windows.Forms.ComboBox();
			this.label47 = new System.Windows.Forms.Label();
			this.checkSlotsEditStore = new System.Windows.Forms.CheckBox();
			this.labelSlotsEditApiMode = new System.Windows.Forms.Label();
			this.comboSlotsEditApiMode = new System.Windows.Forms.ComboBox();
			this.textSlotsEditApiToolName = new System.Windows.Forms.TextBox();
			this.textSlotsEditApiSystemPrompt = new System.Windows.Forms.TextBox();
			this.labelApiSystemPrompt = new System.Windows.Forms.Label();
			this.pageSlotMcp = new LMStud.ComboTabPage();
			this.comboSlotsEditMcpTransport = new System.Windows.Forms.ComboBox();
			this.label40 = new System.Windows.Forms.Label();
			this.comboTabMcpTransport = new LMStud.ComboTabControl();
			this.pageMcpHttp = new LMStud.ComboTabPage();
			this.textSlotsEditMcpUrl = new System.Windows.Forms.TextBox();
			this.label41 = new System.Windows.Forms.Label();
			this.textSlotsEditMcpHeader = new System.Windows.Forms.TextBox();
			this.label45 = new System.Windows.Forms.Label();
			this.pageMcpStdio = new LMStud.ComboTabPage();
			this.textSlotsEditMcpCommand = new System.Windows.Forms.TextBox();
			this.labelMcpCommand = new System.Windows.Forms.Label();
			this.textSlotsEditMcpDirectory = new System.Windows.Forms.TextBox();
			this.labelMcpDirectory = new System.Windows.Forms.Label();
			this.numMcpTimeout = new System.Windows.Forms.NumericUpDown();
			this.labelMcpTimeout = new System.Windows.Forms.Label();
			this.labelMcpStatus = new System.Windows.Forms.Label();
			this.butRefreshMcpTools = new System.Windows.Forms.Button();
			this.listMcpTools = new System.Windows.Forms.ListBox();
			this.labelMcpTools = new System.Windows.Forms.Label();
			this.label50 = new System.Windows.Forms.Label();
			this.textSlotsEditName = new System.Windows.Forms.TextBox();
			this.butSlotsSave = new System.Windows.Forms.Button();
			this.butSlotsAdd = new System.Windows.Forms.Button();
			this.label43 = new System.Windows.Forms.Label();
			this.checkSlotsEditChat = new System.Windows.Forms.CheckBox();
			this.label42 = new System.Windows.Forms.Label();
			this.checkSlotsEditDialectic = new System.Windows.Forms.CheckBox();
			this.checkSlotsEditServer = new System.Windows.Forms.CheckBox();
			this.checkSlotsEditTool = new System.Windows.Forms.CheckBox();
			this.butSlotsRemove = new System.Windows.Forms.Button();
			this.listViewSlots = new System.Windows.Forms.ListView();
			this.columnSlotsName = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnSlotsSource = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnSlotsModel = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnSlotsState = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnSlotsUse = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.splitContainer3 = new System.Windows.Forms.SplitContainer();
			this.listViewHugSearch = new System.Windows.Forms.ListView();
			this.columnHeader5 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnHeader6 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnHeader7 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnHeader11 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnHeader12 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnHeader13 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.listViewHugFiles = new System.Windows.Forms.ListView();
			this.columnHeader8 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnHeader10 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.contextHugFiles = new System.Windows.Forms.ContextMenuStrip(this.components);
			this.copyURLToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.checkSpeak = new System.Windows.Forms.CheckBox();
			this.checkVoiceInput = new System.Windows.Forms.CheckBox();
			this.butCodeBlock = new System.Windows.Forms.Button();
			this.butReset = new System.Windows.Forms.Button();
			this.butGen = new System.Windows.Forms.Button();
			this.comboHugType = new System.Windows.Forms.ComboBox();
			this.butSearch = new System.Windows.Forms.Button();
			this.textSearchTerm = new System.Windows.Forms.TextBox();
			this.label13 = new System.Windows.Forms.Label();
			this.progressBar1 = new System.Windows.Forms.ProgressBar();
			this.butDownload = new System.Windows.Forms.Button();
			this.tabControlMain = new System.Windows.Forms.TabControl();
			this.tabPageChat = new System.Windows.Forms.TabPage();
			this.checkDialectic = new System.Windows.Forms.CheckBox();
			this.tabPageSettings = new System.Windows.Forms.TabPage();
			this.groupContext = new System.Windows.Forms.GroupBox();
			this.numCtxSize = new System.Windows.Forms.NumericUpDown();
			this.label5 = new System.Windows.Forms.Label();
			this.numBatchSize = new System.Windows.Forms.NumericUpDown();
			this.label11 = new System.Windows.Forms.Label();
			this.comboVType = new System.Windows.Forms.ComboBox();
			this.label38 = new System.Windows.Forms.Label();
			this.label39 = new System.Windows.Forms.Label();
			this.comboKType = new System.Windows.Forms.ComboBox();
			this.checkSwaFull = new System.Windows.Forms.CheckBox();
			this.groupSampler = new System.Windows.Forms.GroupBox();
			this.numTemp = new System.Windows.Forms.NumericUpDown();
			this.label7 = new System.Windows.Forms.Label();
			this.numRepPen = new System.Windows.Forms.NumericUpDown();
			this.label9 = new System.Windows.Forms.Label();
			this.label8 = new System.Windows.Forms.Label();
			this.label6 = new System.Windows.Forms.Label();
			this.label23 = new System.Windows.Forms.Label();
			this.numTopP = new System.Windows.Forms.NumericUpDown();
			this.numMinP = new System.Windows.Forms.NumericUpDown();
			this.numTopK = new System.Windows.Forms.NumericUpDown();
			this.groupBox8 = new System.Windows.Forms.GroupBox();
			this.numCmdTimeout = new System.Windows.Forms.NumericUpDown();
			this.label36 = new System.Windows.Forms.Label();
			this.checkCMDEnable = new System.Windows.Forms.CheckBox();
			this.groupBox7 = new System.Windows.Forms.GroupBox();
			this.numApiServerPort = new System.Windows.Forms.NumericUpDown();
			this.label28 = new System.Windows.Forms.Label();
			this.checkApiServerEnable = new System.Windows.Forms.CheckBox();
			this.labelApiServerHost = new System.Windows.Forms.Label();
			this.textApiServerHost = new System.Windows.Forms.TextBox();
			this.labelApiServerToken = new System.Windows.Forms.Label();
			this.textApiServerToken = new System.Windows.Forms.TextBox();
			this.textModelsDir = new System.Windows.Forms.TextBox();
			this.groupBox6 = new System.Windows.Forms.GroupBox();
			this.numGenDelay = new System.Windows.Forms.NumericUpDown();
			this.label29 = new System.Windows.Forms.Label();
			this.numVadThreshold = new System.Windows.Forms.NumericUpDown();
			this.butVADDown = new System.Windows.Forms.Button();
			this.radioBasicVAD = new System.Windows.Forms.RadioButton();
			this.radioWhisperVAD = new System.Windows.Forms.RadioButton();
			this.label17 = new System.Windows.Forms.Label();
			this.comboVADModel = new System.Windows.Forms.ComboBox();
			this.label26 = new System.Windows.Forms.Label();
			this.groupBox5 = new System.Windows.Forms.GroupBox();
			this.checkDateTimeEnable = new System.Windows.Forms.CheckBox();
			this.groupBox4 = new System.Windows.Forms.GroupBox();
			this.textFileBasePath = new System.Windows.Forms.TextBox();
			this.label22 = new System.Windows.Forms.Label();
			this.checkFileWriteEnable = new System.Windows.Forms.CheckBox();
			this.checkFileCreateEnable = new System.Windows.Forms.CheckBox();
			this.checkFileReadEnable = new System.Windows.Forms.CheckBox();
			this.checkFileListEnable = new System.Windows.Forms.CheckBox();
			this.groupBox3 = new System.Windows.Forms.GroupBox();
			this.checkWebpageFetchEnable = new System.Windows.Forms.CheckBox();
			this.groupBox2 = new System.Windows.Forms.GroupBox();
			this.numGoogleResults = new System.Windows.Forms.NumericUpDown();
			this.textGoogleSearchID = new System.Windows.Forms.TextBox();
			this.textGoogleApiKey = new System.Windows.Forms.TextBox();
			this.label21 = new System.Windows.Forms.Label();
			this.checkGoogleEnable = new System.Windows.Forms.CheckBox();
			this.label20 = new System.Windows.Forms.Label();
			this.label19 = new System.Windows.Forms.Label();
			this.groupBox1 = new System.Windows.Forms.GroupBox();
			this.numWakeWordSimilarity = new System.Windows.Forms.NumericUpDown();
			this.numWhisperTemp = new System.Windows.Forms.NumericUpDown();
			this.numFreqThreshold = new System.Windows.Forms.NumericUpDown();
			this.textWakeWord = new System.Windows.Forms.TextBox();
			this.label25 = new System.Windows.Forms.Label();
			this.label24 = new System.Windows.Forms.Label();
			this.label18 = new System.Windows.Forms.Label();
			this.comboSpeechDevice = new System.Windows.Forms.ComboBox();
			this.labelSpeechDevice = new System.Windows.Forms.Label();
			this.label16 = new System.Windows.Forms.Label();
			this.butWhispDown = new System.Windows.Forms.Button();
			this.comboWhisperLanguage = new System.Windows.Forms.ComboBox();
			this.labelWhisperLanguage = new System.Windows.Forms.Label();
			this.comboWhisperModel = new System.Windows.Forms.ComboBox();
			this.label15 = new System.Windows.Forms.Label();
			this.groupCPUParams = new System.Windows.Forms.GroupBox();
			this.numThreadsBatch = new System.Windows.Forms.NumericUpDown();
			this.label14 = new System.Windows.Forms.Label();
			this.numThreads = new System.Windows.Forms.NumericUpDown();
			this.label2 = new System.Windows.Forms.Label();
			this.groupPerformance = new System.Windows.Forms.GroupBox();
			this.checkOffloadOP = new System.Windows.Forms.CheckBox();
			this.checkOffloadKQV = new System.Windows.Forms.CheckBox();
			this.numMtpDraftTokens = new System.Windows.Forms.NumericUpDown();
			this.label55 = new System.Windows.Forms.Label();
			this.comboNUMAStrat = new System.Windows.Forms.ComboBox();
			this.checkFlashAttn = new System.Windows.Forms.CheckBox();
			this.checkMLock = new System.Windows.Forms.CheckBox();
			this.checkMMap = new System.Windows.Forms.CheckBox();
			this.label12 = new System.Windows.Forms.Label();
			this.groupCommon = new System.Windows.Forms.GroupBox();
			this.numGPULayers = new System.Windows.Forms.NumericUpDown();
			this.numNGen = new System.Windows.Forms.NumericUpDown();
			this.label10 = new System.Windows.Forms.Label();
			this.label4 = new System.Windows.Forms.Label();
			this.label3 = new System.Windows.Forms.Label();
			this.butBrowse = new System.Windows.Forms.Button();
			this.butApply = new System.Windows.Forms.Button();
			this.label1 = new System.Windows.Forms.Label();
			this.textSystemPrompt = new System.Windows.Forms.TextBox();
			this.tabPageModels = new System.Windows.Forms.TabPage();
			this.tabPageHuggingFace = new System.Windows.Forms.TabPage();
			this.folderBrowserDialog1 = new System.Windows.Forms.FolderBrowserDialog();
			this.statusStrip1 = new System.Windows.Forms.StatusStrip();
			this.toolStripStatusLabel1 = new System.Windows.Forms.ToolStripStatusLabel();
			this.labelTokens = new System.Windows.Forms.ToolStripStatusLabel();
			this.labelTPS = new System.Windows.Forms.ToolStripStatusLabel();
			this.labelPreGen = new System.Windows.Forms.ToolStripStatusLabel();
			this.labelStatusMsg = new System.Windows.Forms.ToolStripStatusLabel();
			this.toolTip1 = new System.Windows.Forms.ToolTip(this.components);
			this.menuStrip1 = new System.Windows.Forms.MenuStrip();
			this.chatToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.compactReasoningToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.exportChatToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.restoreChatToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.viewToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.chatBoxToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.chatWordWrapToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.chatFontSizeToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.toolStripComboChatFontSize = new System.Windows.Forms.ToolStripComboBox();
			this.inputBoxToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.inputWordWrapToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.inputFontSizeToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.toolStripComboInputFontSize = new System.Windows.Forms.ToolStripComboBox();
			this.checkAutoScroll = new System.Windows.Forms.ToolStripMenuItem();
			this.checkStream = new System.Windows.Forms.ToolStripMenuItem();
			this.checkMarkdown = new System.Windows.Forms.ToolStripMenuItem();
			this.openFileDialog1 = new System.Windows.Forms.OpenFileDialog();
			this.openDraftModelDialog = new System.Windows.Forms.OpenFileDialog();
			this.saveFileDialog1 = new System.Windows.Forms.SaveFileDialog();
			this.openChatDialog = new System.Windows.Forms.OpenFileDialog();
			this.saveChatDialog = new System.Windows.Forms.SaveFileDialog();
			this.label37 = new System.Windows.Forms.Label();
			this.comboSlotsEditLocalDevices = new System.Windows.Forms.ComboBox();
			((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
			this.splitContainer1.Panel1.SuspendLayout();
			this.splitContainer1.Panel2.SuspendLayout();
			this.splitContainer1.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.splitContainer2)).BeginInit();
			this.splitContainer2.Panel1.SuspendLayout();
			this.splitContainer2.Panel2.SuspendLayout();
			this.splitContainer2.SuspendLayout();
			this.tabControlModelStuff.SuspendLayout();
			this.tabPageModelSettings.SuspendLayout();
			this.groupJinjaTmplModel.SuspendLayout();
			this.groupAdvancedModel.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numMinPModel)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numTopKModel)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numTopPModel)).BeginInit();
			this.groupCommonModel.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numCtxSizeModel)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numGPULayersModel)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numTempModel)).BeginInit();
			this.groupDraftModel.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numDraftTokensModel)).BeginInit();
			this.tabPageMetadata.SuspendLayout();
			this.tabPageSlots.SuspendLayout();
			this.groupBoxSlotConfig.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.comboTabSlotSources)).BeginInit();
			this.pageSlotLocal.SuspendLayout();
			this.flowSlotsEditLocalDevices.SuspendLayout();
			this.pageSlotApi.SuspendLayout();
			this.pageSlotMcp.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.comboTabMcpTransport)).BeginInit();
			this.pageMcpHttp.SuspendLayout();
			this.pageMcpStdio.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numMcpTimeout)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.splitContainer3)).BeginInit();
			this.splitContainer3.Panel1.SuspendLayout();
			this.splitContainer3.Panel2.SuspendLayout();
			this.splitContainer3.SuspendLayout();
			this.contextHugFiles.SuspendLayout();
			this.tabControlMain.SuspendLayout();
			this.tabPageChat.SuspendLayout();
			this.tabPageSettings.SuspendLayout();
			this.groupContext.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numCtxSize)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numBatchSize)).BeginInit();
			this.groupSampler.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numTemp)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numRepPen)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numTopP)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numMinP)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numTopK)).BeginInit();
			this.groupBox8.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numCmdTimeout)).BeginInit();
			this.groupBox7.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numApiServerPort)).BeginInit();
			this.groupBox6.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numGenDelay)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numVadThreshold)).BeginInit();
			this.groupBox5.SuspendLayout();
			this.groupBox4.SuspendLayout();
			this.groupBox3.SuspendLayout();
			this.groupBox2.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numGoogleResults)).BeginInit();
			this.groupBox1.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numWakeWordSimilarity)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numWhisperTemp)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numFreqThreshold)).BeginInit();
			this.groupCPUParams.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numThreadsBatch)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numThreads)).BeginInit();
			this.groupPerformance.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numMtpDraftTokens)).BeginInit();
			this.groupCommon.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.numGPULayers)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.numNGen)).BeginInit();
			this.tabPageModels.SuspendLayout();
			this.tabPageHuggingFace.SuspendLayout();
			this.statusStrip1.SuspendLayout();
			this.menuStrip1.SuspendLayout();
			this.SuspendLayout();
			// 
			// splitContainer1
			// 
			resources.ApplyResources(this.splitContainer1, "splitContainer1");
			this.splitContainer1.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
			this.splitContainer1.FixedPanel = System.Windows.Forms.FixedPanel.Panel2;
			this.splitContainer1.Name = "splitContainer1";
			// 
			// splitContainer1.Panel1
			// 
			this.splitContainer1.Panel1.Controls.Add(this.panelChat);
			// 
			// splitContainer1.Panel2
			// 
			this.splitContainer1.Panel2.Controls.Add(this.textInput);
			// 
			// panelChat
			// 
			resources.ApplyResources(this.panelChat, "panelChat");
			this.panelChat.AccessibleRole = System.Windows.Forms.AccessibleRole.Pane;
			this.panelChat.CausesValidation = false;
			this.panelChat.Name = "panelChat";
			this.panelChat.MessageAction += new System.EventHandler<LMStud.ChatMessageActionEventArgs>(this.OnChatMessageAction);
			// 
			// textInput
			// 
			this.textInput.AllowDrop = true;
			resources.ApplyResources(this.textInput, "textInput");
			this.textInput.Name = "textInput";
			this.textInput.DragDrop += new System.Windows.Forms.DragEventHandler(this.TextInput_DragDrop);
			this.textInput.DragEnter += new System.Windows.Forms.DragEventHandler(this.TextInput_DragEnter);
			this.textInput.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TextInput_KeyDown);
			this.textInput.MouseDown += new System.Windows.Forms.MouseEventHandler(this.TextInput_MouseDown);
			// 
			// splitContainer2
			// 
			resources.ApplyResources(this.splitContainer2, "splitContainer2");
			this.splitContainer2.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
			this.splitContainer2.Name = "splitContainer2";
			// 
			// splitContainer2.Panel1
			// 
			this.splitContainer2.Panel1.Controls.Add(this.checkLoadAuto);
			this.splitContainer2.Panel1.Controls.Add(this.butExtract);
			this.splitContainer2.Panel1.Controls.Add(this.listViewModels);
			this.splitContainer2.Panel1.Controls.Add(this.butUnloadMain);
			this.splitContainer2.Panel1.Controls.Add(this.butLoadMain);
			// 
			// splitContainer2.Panel2
			// 
			this.splitContainer2.Panel2.Controls.Add(this.tabControlModelStuff);
			// 
			// checkLoadAuto
			// 
			resources.ApplyResources(this.checkLoadAuto, "checkLoadAuto");
			this.checkLoadAuto.Name = "checkLoadAuto";
			this.checkLoadAuto.UseVisualStyleBackColor = true;
			this.checkLoadAuto.CheckedChanged += new System.EventHandler(this.CheckLoadAuto_CheckedChanged);
			// 
			// butExtract
			// 
			resources.ApplyResources(this.butExtract, "butExtract");
			this.butExtract.Name = "butExtract";
			this.butExtract.UseVisualStyleBackColor = true;
			this.butExtract.Click += new System.EventHandler(this.ButExtract_Click);
			// 
			// listViewModels
			// 
			resources.ApplyResources(this.listViewModels, "listViewModels");
			this.listViewModels.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeader1,
            this.columnHeader2});
			this.listViewModels.GridLines = true;
			this.listViewModels.HideSelection = false;
			this.listViewModels.MultiSelect = false;
			this.listViewModels.Name = "listViewModels";
			this.listViewModels.UseCompatibleStateImageBehavior = false;
			this.listViewModels.View = System.Windows.Forms.View.Details;
			this.listViewModels.ItemSelectionChanged += new System.Windows.Forms.ListViewItemSelectionChangedEventHandler(this.ListViewModels_ItemSelectionChanged);
			this.listViewModels.Click += new System.EventHandler(this.ListViewModels_ColumnClick);
			this.listViewModels.DoubleClick += new System.EventHandler(this.ListViewModels_DoubleClick);
			this.listViewModels.KeyDown += new System.Windows.Forms.KeyEventHandler(this.ListViewModels_KeyDown);
			// 
			// columnHeader1
			// 
			resources.ApplyResources(this.columnHeader1, "columnHeader1");
			// 
			// columnHeader2
			// 
			resources.ApplyResources(this.columnHeader2, "columnHeader2");
			// 
			// butUnloadMain
			// 
			resources.ApplyResources(this.butUnloadMain, "butUnloadMain");
			this.butUnloadMain.Name = "butUnloadMain";
			this.butUnloadMain.UseVisualStyleBackColor = true;
			this.butUnloadMain.Click += new System.EventHandler(this.ButUnload_Click);
			// 
			// butLoadMain
			// 
			resources.ApplyResources(this.butLoadMain, "butLoadMain");
			this.butLoadMain.Name = "butLoadMain";
			this.butLoadMain.UseVisualStyleBackColor = true;
			this.butLoadMain.Click += new System.EventHandler(this.ButLoad_Click);
			// 
			// tabControlModelStuff
			// 
			this.tabControlModelStuff.Controls.Add(this.tabPageModelSettings);
			this.tabControlModelStuff.Controls.Add(this.tabPageMetadata);
			this.tabControlModelStuff.Controls.Add(this.tabPageSlots);
			resources.ApplyResources(this.tabControlModelStuff, "tabControlModelStuff");
			this.tabControlModelStuff.Name = "tabControlModelStuff";
			this.tabControlModelStuff.SelectedIndex = 0;
			// 
			// tabPageModelSettings
			// 
			this.tabPageModelSettings.Controls.Add(this.groupJinjaTmplModel);
			this.tabPageModelSettings.Controls.Add(this.labelSystemPromptModel);
			this.tabPageModelSettings.Controls.Add(this.textSystemPromptModel);
			this.tabPageModelSettings.Controls.Add(this.butApplyModelSettings);
			this.tabPageModelSettings.Controls.Add(this.checkOverrideSettings);
			this.tabPageModelSettings.Controls.Add(this.groupAdvancedModel);
			this.tabPageModelSettings.Controls.Add(this.groupCommonModel);
			this.tabPageModelSettings.Controls.Add(this.groupDraftModel);
			resources.ApplyResources(this.tabPageModelSettings, "tabPageModelSettings");
			this.tabPageModelSettings.Name = "tabPageModelSettings";
			this.tabPageModelSettings.UseVisualStyleBackColor = true;
			// 
			// groupJinjaTmplModel
			// 
			this.groupJinjaTmplModel.Controls.Add(this.label30);
			this.groupJinjaTmplModel.Controls.Add(this.butBrowseJinjaTmplModel);
			this.groupJinjaTmplModel.Controls.Add(this.textJinjaTmplModel);
			this.groupJinjaTmplModel.Controls.Add(this.checkOverrideJinjaModel);
			resources.ApplyResources(this.groupJinjaTmplModel, "groupJinjaTmplModel");
			this.groupJinjaTmplModel.Name = "groupJinjaTmplModel";
			this.groupJinjaTmplModel.TabStop = false;
			// 
			// label30
			// 
			resources.ApplyResources(this.label30, "label30");
			this.label30.Name = "label30";
			// 
			// butBrowseJinjaTmplModel
			// 
			resources.ApplyResources(this.butBrowseJinjaTmplModel, "butBrowseJinjaTmplModel");
			this.butBrowseJinjaTmplModel.Name = "butBrowseJinjaTmplModel";
			this.butBrowseJinjaTmplModel.UseVisualStyleBackColor = true;
			this.butBrowseJinjaTmplModel.Click += new System.EventHandler(this.ButBrowseJinjaTmplModel_Click);
			// 
			// textJinjaTmplModel
			// 
			resources.ApplyResources(this.textJinjaTmplModel, "textJinjaTmplModel");
			this.textJinjaTmplModel.Name = "textJinjaTmplModel";
			this.toolTip1.SetToolTip(this.textJinjaTmplModel, resources.GetString("textJinjaTmplModel.ToolTip"));
			// 
			// checkOverrideJinjaModel
			// 
			resources.ApplyResources(this.checkOverrideJinjaModel, "checkOverrideJinjaModel");
			this.checkOverrideJinjaModel.Name = "checkOverrideJinjaModel";
			this.checkOverrideJinjaModel.UseVisualStyleBackColor = true;
			// 
			// labelSystemPromptModel
			// 
			resources.ApplyResources(this.labelSystemPromptModel, "labelSystemPromptModel");
			this.labelSystemPromptModel.Name = "labelSystemPromptModel";
			// 
			// textSystemPromptModel
			// 
			resources.ApplyResources(this.textSystemPromptModel, "textSystemPromptModel");
			this.textSystemPromptModel.Name = "textSystemPromptModel";
			// 
			// butApplyModelSettings
			// 
			resources.ApplyResources(this.butApplyModelSettings, "butApplyModelSettings");
			this.butApplyModelSettings.Name = "butApplyModelSettings";
			this.butApplyModelSettings.UseVisualStyleBackColor = true;
			this.butApplyModelSettings.Click += new System.EventHandler(this.ButApplyModelSettings_Click);
			// 
			// checkOverrideSettings
			// 
			resources.ApplyResources(this.checkOverrideSettings, "checkOverrideSettings");
			this.checkOverrideSettings.Name = "checkOverrideSettings";
			this.checkOverrideSettings.UseVisualStyleBackColor = true;
			this.checkOverrideSettings.CheckedChanged += new System.EventHandler(this.CheckUseModelSettings_CheckedChanged);
			// 
			// groupAdvancedModel
			// 
			this.groupAdvancedModel.Controls.Add(this.checkOffloadOPModel);
			this.groupAdvancedModel.Controls.Add(this.checkOffloadKQVModel);
			this.groupAdvancedModel.Controls.Add(this.numMinPModel);
			this.groupAdvancedModel.Controls.Add(this.numTopKModel);
			this.groupAdvancedModel.Controls.Add(this.numTopPModel);
			this.groupAdvancedModel.Controls.Add(this.label27);
			this.groupAdvancedModel.Controls.Add(this.checkFlashAttnModel);
			this.groupAdvancedModel.Controls.Add(this.label31);
			this.groupAdvancedModel.Controls.Add(this.label32);
			resources.ApplyResources(this.groupAdvancedModel, "groupAdvancedModel");
			this.groupAdvancedModel.Name = "groupAdvancedModel";
			this.groupAdvancedModel.TabStop = false;
			// 
			// checkOffloadOPModel
			// 
			resources.ApplyResources(this.checkOffloadOPModel, "checkOffloadOPModel");
			this.checkOffloadOPModel.Checked = true;
			this.checkOffloadOPModel.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkOffloadOPModel.Name = "checkOffloadOPModel";
			this.toolTip1.SetToolTip(this.checkOffloadOPModel, resources.GetString("checkOffloadOPModel.ToolTip"));
			this.checkOffloadOPModel.UseVisualStyleBackColor = true;
			// 
			// checkOffloadKQVModel
			// 
			resources.ApplyResources(this.checkOffloadKQVModel, "checkOffloadKQVModel");
			this.checkOffloadKQVModel.Checked = true;
			this.checkOffloadKQVModel.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkOffloadKQVModel.Name = "checkOffloadKQVModel";
			this.toolTip1.SetToolTip(this.checkOffloadKQVModel, resources.GetString("checkOffloadKQVModel.ToolTip"));
			this.checkOffloadKQVModel.UseVisualStyleBackColor = true;
			// 
			// numMinPModel
			// 
			resources.ApplyResources(this.numMinPModel, "numMinPModel");
			this.numMinPModel.DecimalPlaces = 2;
			this.numMinPModel.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
			this.numMinPModel.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.numMinPModel.Name = "numMinPModel";
			this.numMinPModel.Value = new decimal(new int[] {
            5,
            0,
            0,
            131072});
			// 
			// numTopKModel
			// 
			resources.ApplyResources(this.numTopKModel, "numTopKModel");
			this.numTopKModel.Maximum = new decimal(new int[] {
            100000,
            0,
            0,
            0});
			this.numTopKModel.Name = "numTopKModel";
			this.numTopKModel.Value = new decimal(new int[] {
            32,
            0,
            0,
            0});
			// 
			// numTopPModel
			// 
			resources.ApplyResources(this.numTopPModel, "numTopPModel");
			this.numTopPModel.DecimalPlaces = 2;
			this.numTopPModel.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
			this.numTopPModel.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.numTopPModel.Name = "numTopPModel";
			this.numTopPModel.Value = new decimal(new int[] {
            95,
            0,
            0,
            131072});
			// 
			// label27
			// 
			resources.ApplyResources(this.label27, "label27");
			this.label27.Name = "label27";
			// 
			// checkFlashAttnModel
			// 
			resources.ApplyResources(this.checkFlashAttnModel, "checkFlashAttnModel");
			this.checkFlashAttnModel.Checked = true;
			this.checkFlashAttnModel.CheckState = System.Windows.Forms.CheckState.Indeterminate;
			this.checkFlashAttnModel.Name = "checkFlashAttnModel";
			this.checkFlashAttnModel.ThreeState = true;
			this.toolTip1.SetToolTip(this.checkFlashAttnModel, resources.GetString("checkFlashAttnModel.ToolTip"));
			this.checkFlashAttnModel.UseVisualStyleBackColor = true;
			// 
			// label31
			// 
			resources.ApplyResources(this.label31, "label31");
			this.label31.Name = "label31";
			// 
			// label32
			// 
			resources.ApplyResources(this.label32, "label32");
			this.label32.Name = "label32";
			// 
			// groupCommonModel
			// 
			this.groupCommonModel.Controls.Add(this.numCtxSizeModel);
			this.groupCommonModel.Controls.Add(this.numGPULayersModel);
			this.groupCommonModel.Controls.Add(this.numTempModel);
			this.groupCommonModel.Controls.Add(this.label33);
			this.groupCommonModel.Controls.Add(this.label34);
			this.groupCommonModel.Controls.Add(this.label35);
			resources.ApplyResources(this.groupCommonModel, "groupCommonModel");
			this.groupCommonModel.Name = "groupCommonModel";
			this.groupCommonModel.TabStop = false;
			// 
			// numCtxSizeModel
			// 
			resources.ApplyResources(this.numCtxSizeModel, "numCtxSizeModel");
			this.numCtxSizeModel.Maximum = new decimal(new int[] {
            1048576,
            0,
            0,
            0});
			this.numCtxSizeModel.Name = "numCtxSizeModel";
			this.numCtxSizeModel.Value = new decimal(new int[] {
            8192,
            0,
            0,
            0});
			// 
			// numGPULayersModel
			// 
			resources.ApplyResources(this.numGPULayersModel, "numGPULayersModel");
			this.numGPULayersModel.Maximum = new decimal(new int[] {
            1024,
            0,
            0,
            0});
			this.numGPULayersModel.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            -2147483648});
			this.numGPULayersModel.Name = "numGPULayersModel";
			this.numGPULayersModel.Value = new decimal(new int[] {
            1,
            0,
            0,
            -2147483648});
			// 
			// numTempModel
			// 
			resources.ApplyResources(this.numTempModel, "numTempModel");
			this.numTempModel.DecimalPlaces = 2;
			this.numTempModel.Increment = new decimal(new int[] {
            1,
            0,
            0,
            65536});
			this.numTempModel.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.numTempModel.Name = "numTempModel";
			this.numTempModel.Value = new decimal(new int[] {
            5,
            0,
            0,
            65536});
			// 
			// label33
			// 
			resources.ApplyResources(this.label33, "label33");
			this.label33.Name = "label33";
			// 
			// label34
			// 
			resources.ApplyResources(this.label34, "label34");
			this.label34.Name = "label34";
			// 
			// label35
			// 
			resources.ApplyResources(this.label35, "label35");
			this.label35.Name = "label35";
			// 
			// groupDraftModel
			// 
			resources.ApplyResources(this.groupDraftModel, "groupDraftModel");
			this.groupDraftModel.Controls.Add(this.textDraftModelPath);
			this.groupDraftModel.Controls.Add(this.butBrowseDraftModel);
			this.groupDraftModel.Controls.Add(this.labelDraftTokensModel);
			this.groupDraftModel.Controls.Add(this.numDraftTokensModel);
			this.groupDraftModel.Name = "groupDraftModel";
			this.groupDraftModel.TabStop = false;
			// 
			// textDraftModelPath
			// 
			resources.ApplyResources(this.textDraftModelPath, "textDraftModelPath");
			this.textDraftModelPath.Name = "textDraftModelPath";
			this.toolTip1.SetToolTip(this.textDraftModelPath, resources.GetString("textDraftModelPath.ToolTip"));
			// 
			// butBrowseDraftModel
			// 
			resources.ApplyResources(this.butBrowseDraftModel, "butBrowseDraftModel");
			this.butBrowseDraftModel.Name = "butBrowseDraftModel";
			this.butBrowseDraftModel.UseVisualStyleBackColor = true;
			this.butBrowseDraftModel.Click += new System.EventHandler(this.ButBrowseDraftModel_Click);
			// 
			// labelDraftTokensModel
			// 
			resources.ApplyResources(this.labelDraftTokensModel, "labelDraftTokensModel");
			this.labelDraftTokensModel.Name = "labelDraftTokensModel";
			// 
			// numDraftTokensModel
			// 
			resources.ApplyResources(this.numDraftTokensModel, "numDraftTokensModel");
			this.numDraftTokensModel.Maximum = new decimal(new int[] {
            62,
            0,
            0,
            0});
			this.numDraftTokensModel.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.numDraftTokensModel.Name = "numDraftTokensModel";
			this.toolTip1.SetToolTip(this.numDraftTokensModel, resources.GetString("numDraftTokensModel.ToolTip"));
			this.numDraftTokensModel.Value = new decimal(new int[] {
            4,
            0,
            0,
            0});
			// 
			// tabPageMetadata
			// 
			this.tabPageMetadata.Controls.Add(this.listViewMeta);
			resources.ApplyResources(this.tabPageMetadata, "tabPageMetadata");
			this.tabPageMetadata.Name = "tabPageMetadata";
			this.tabPageMetadata.UseVisualStyleBackColor = true;
			// 
			// listViewMeta
			// 
			this.listViewMeta.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeader3,
            this.columnHeader4});
			resources.ApplyResources(this.listViewMeta, "listViewMeta");
			this.listViewMeta.GridLines = true;
			this.listViewMeta.HideSelection = false;
			this.listViewMeta.MultiSelect = false;
			this.listViewMeta.Name = "listViewMeta";
			this.listViewMeta.UseCompatibleStateImageBehavior = false;
			this.listViewMeta.View = System.Windows.Forms.View.Details;
			// 
			// columnHeader3
			// 
			resources.ApplyResources(this.columnHeader3, "columnHeader3");
			// 
			// columnHeader4
			// 
			resources.ApplyResources(this.columnHeader4, "columnHeader4");
			// 
			// tabPageSlots
			// 
			resources.ApplyResources(this.tabPageSlots, "tabPageSlots");
			this.tabPageSlots.Controls.Add(this.butLoadSlot);
			this.tabPageSlots.Controls.Add(this.butUnloadSlot);
			this.tabPageSlots.Controls.Add(this.groupBoxSlotConfig);
			this.tabPageSlots.Controls.Add(this.butSlotsRemove);
			this.tabPageSlots.Controls.Add(this.listViewSlots);
			this.tabPageSlots.Name = "tabPageSlots";
			this.tabPageSlots.UseVisualStyleBackColor = true;
			// 
			// butLoadSlot
			// 
			resources.ApplyResources(this.butLoadSlot, "butLoadSlot");
			this.butLoadSlot.Name = "butLoadSlot";
			this.butLoadSlot.UseVisualStyleBackColor = true;
			this.butLoadSlot.Click += new System.EventHandler(this.ButLoadSlot_Click);
			// 
			// butUnloadSlot
			// 
			resources.ApplyResources(this.butUnloadSlot, "butUnloadSlot");
			this.butUnloadSlot.Name = "butUnloadSlot";
			this.butUnloadSlot.UseVisualStyleBackColor = true;
			this.butUnloadSlot.Click += new System.EventHandler(this.ButUnloadSlot_Click);
			// 
			// groupBoxSlotConfig
			// 
			resources.ApplyResources(this.groupBoxSlotConfig, "groupBoxSlotConfig");
			this.groupBoxSlotConfig.Controls.Add(this.comboTabSlotSources);
			this.groupBoxSlotConfig.Controls.Add(this.label50);
			this.groupBoxSlotConfig.Controls.Add(this.textSlotsEditName);
			this.groupBoxSlotConfig.Controls.Add(this.butSlotsSave);
			this.groupBoxSlotConfig.Controls.Add(this.comboSlotsEditSource);
			this.groupBoxSlotConfig.Controls.Add(this.butSlotsAdd);
			this.groupBoxSlotConfig.Controls.Add(this.label43);
			this.groupBoxSlotConfig.Controls.Add(this.checkSlotsEditChat);
			this.groupBoxSlotConfig.Controls.Add(this.label42);
			this.groupBoxSlotConfig.Controls.Add(this.checkSlotsEditDialectic);
			this.groupBoxSlotConfig.Controls.Add(this.checkSlotsEditServer);
			this.groupBoxSlotConfig.Controls.Add(this.checkSlotsEditTool);
			this.groupBoxSlotConfig.Name = "groupBoxSlotConfig";
			this.groupBoxSlotConfig.TabStop = false;
			this.toolTip1.SetToolTip(this.groupBoxSlotConfig, resources.GetString("groupBoxSlotConfig.ToolTip"));
			// 
			// comboTabSlotSources
			// 
			resources.ApplyResources(this.comboTabSlotSources, "comboTabSlotSources");
			this.comboTabSlotSources.Name = "comboTabSlotSources";
			this.comboTabSlotSources.SelectedIndex = 0;
			this.comboTabSlotSources.Selector = this.comboSlotsEditSource;
			this.comboTabSlotSources.TabPages.AddRange(new LMStud.ComboTabPage[] {
            this.pageSlotLocal,
            this.pageSlotApi,
            this.pageSlotMcp});
			this.comboTabSlotSources.TabStop = false;
			// 
			// comboSlotsEditSource
			// 
			resources.ApplyResources(this.comboSlotsEditSource, "comboSlotsEditSource");
			this.comboSlotsEditSource.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboSlotsEditSource.FormattingEnabled = true;
			this.comboSlotsEditSource.Items.AddRange(new object[] {
            resources.GetString("comboSlotsEditSource.Items"),
            resources.GetString("comboSlotsEditSource.Items1"),
            resources.GetString("comboSlotsEditSource.Items2")});
			this.comboSlotsEditSource.Name = "comboSlotsEditSource";
			this.toolTip1.SetToolTip(this.comboSlotsEditSource, resources.GetString("comboSlotsEditSource.ToolTip"));
			this.comboSlotsEditSource.SelectedIndexChanged += new System.EventHandler(this.ComboSlotsEditSource_SelectedIndexChanged);
			// 
			// pageSlotLocal
			// 
			this.pageSlotLocal.Controls.Add(this.comboSlotsEditLocalDevices);
			this.pageSlotLocal.Controls.Add(this.label37);
			this.pageSlotLocal.Controls.Add(this.flowSlotsEditLocalDevices);
			this.pageSlotLocal.Controls.Add(this.comboSlotsEditLocalModel);
			this.pageSlotLocal.Controls.Add(this.label44);
			this.pageSlotLocal.Controls.Add(this.butSlotsEditUseSelectedModel);
			this.pageSlotLocal.Controls.Add(this.textSlotsEditLocalToolName);
			this.pageSlotLocal.Controls.Add(this.label54);
			this.pageSlotLocal.Controls.Add(this.checkSlotsEditLocalOverride);
			this.pageSlotLocal.Controls.Add(this.textSlotsEditSystemPrompt);
			this.pageSlotLocal.Controls.Add(this.label48);
			resources.ApplyResources(this.pageSlotLocal, "pageSlotLocal");
			this.pageSlotLocal.Name = "pageSlotLocal";
			// 
			// flowSlotsEditLocalDevices
			// 
			resources.ApplyResources(this.flowSlotsEditLocalDevices, "flowSlotsEditLocalDevices");
			this.flowSlotsEditLocalDevices.AutoScroll = true;
			this.flowSlotsEditLocalDevices.Controls.Add(this.labelSlotsEditLocalDevicesEmpty);
			this.flowSlotsEditLocalDevices.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
			this.flowSlotsEditLocalDevices.Name = "flowSlotsEditLocalDevices";
			this.flowSlotsEditLocalDevices.WrapContents = false;
			// 
			// labelSlotsEditLocalDevicesEmpty
			// 
			resources.ApplyResources(this.labelSlotsEditLocalDevicesEmpty, "labelSlotsEditLocalDevicesEmpty");
			this.labelSlotsEditLocalDevicesEmpty.Name = "labelSlotsEditLocalDevicesEmpty";
			this.labelSlotsEditLocalDevicesEmpty.Visible = false;
			// 
			// comboSlotsEditLocalModel
			// 
			resources.ApplyResources(this.comboSlotsEditLocalModel, "comboSlotsEditLocalModel");
			this.comboSlotsEditLocalModel.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboSlotsEditLocalModel.FormattingEnabled = true;
			this.comboSlotsEditLocalModel.Name = "comboSlotsEditLocalModel";
			this.toolTip1.SetToolTip(this.comboSlotsEditLocalModel, resources.GetString("comboSlotsEditLocalModel.ToolTip"));
			this.comboSlotsEditLocalModel.SelectedIndexChanged += new System.EventHandler(this.ComboSlotsEditLocalModel_SelectedIndexChanged);
			// 
			// label44
			// 
			resources.ApplyResources(this.label44, "label44");
			this.label44.Name = "label44";
			// 
			// butSlotsEditUseSelectedModel
			// 
			resources.ApplyResources(this.butSlotsEditUseSelectedModel, "butSlotsEditUseSelectedModel");
			this.butSlotsEditUseSelectedModel.Name = "butSlotsEditUseSelectedModel";
			this.toolTip1.SetToolTip(this.butSlotsEditUseSelectedModel, resources.GetString("butSlotsEditUseSelectedModel.ToolTip"));
			this.butSlotsEditUseSelectedModel.UseVisualStyleBackColor = true;
			this.butSlotsEditUseSelectedModel.Click += new System.EventHandler(this.ButSlotsEditUseSelectedModel_Click);
			// 
			// textSlotsEditLocalToolName
			// 
			resources.ApplyResources(this.textSlotsEditLocalToolName, "textSlotsEditLocalToolName");
			this.textSlotsEditLocalToolName.Name = "textSlotsEditLocalToolName";
			this.toolTip1.SetToolTip(this.textSlotsEditLocalToolName, resources.GetString("textSlotsEditLocalToolName.ToolTip"));
			// 
			// label54
			// 
			resources.ApplyResources(this.label54, "label54");
			this.label54.Name = "label54";
			// 
			// checkSlotsEditLocalOverride
			// 
			resources.ApplyResources(this.checkSlotsEditLocalOverride, "checkSlotsEditLocalOverride");
			this.checkSlotsEditLocalOverride.Name = "checkSlotsEditLocalOverride";
			this.toolTip1.SetToolTip(this.checkSlotsEditLocalOverride, resources.GetString("checkSlotsEditLocalOverride.ToolTip"));
			this.checkSlotsEditLocalOverride.UseVisualStyleBackColor = true;
			this.checkSlotsEditLocalOverride.CheckedChanged += new System.EventHandler(this.CheckSlotsEditLocalOverride_CheckedChanged);
			// 
			// textSlotsEditSystemPrompt
			// 
			resources.ApplyResources(this.textSlotsEditSystemPrompt, "textSlotsEditSystemPrompt");
			this.textSlotsEditSystemPrompt.Name = "textSlotsEditSystemPrompt";
			this.toolTip1.SetToolTip(this.textSlotsEditSystemPrompt, resources.GetString("textSlotsEditSystemPrompt.ToolTip"));
			// 
			// label48
			// 
			resources.ApplyResources(this.label48, "label48");
			this.label48.Name = "label48";
			// 
			// pageSlotApi
			// 
			this.pageSlotApi.Controls.Add(this.textSlotsEditApiUrl);
			this.pageSlotApi.Controls.Add(this.label53);
			this.pageSlotApi.Controls.Add(this.label52);
			this.pageSlotApi.Controls.Add(this.textSlotsEditApiKey);
			this.pageSlotApi.Controls.Add(this.label51);
			this.pageSlotApi.Controls.Add(this.comboSlotsEditApiModel);
			this.pageSlotApi.Controls.Add(this.comboSlotEditReasonSummary);
			this.pageSlotApi.Controls.Add(this.label46);
			this.pageSlotApi.Controls.Add(this.label49);
			this.pageSlotApi.Controls.Add(this.comboSlotEditReasonEffort);
			this.pageSlotApi.Controls.Add(this.label47);
			this.pageSlotApi.Controls.Add(this.checkSlotsEditStore);
			this.pageSlotApi.Controls.Add(this.labelSlotsEditApiMode);
			this.pageSlotApi.Controls.Add(this.comboSlotsEditApiMode);
			this.pageSlotApi.Controls.Add(this.textSlotsEditApiToolName);
			this.pageSlotApi.Controls.Add(this.textSlotsEditApiSystemPrompt);
			this.pageSlotApi.Controls.Add(this.labelApiSystemPrompt);
			resources.ApplyResources(this.pageSlotApi, "pageSlotApi");
			this.pageSlotApi.Name = "pageSlotApi";
			// 
			// textSlotsEditApiUrl
			// 
			resources.ApplyResources(this.textSlotsEditApiUrl, "textSlotsEditApiUrl");
			this.textSlotsEditApiUrl.Name = "textSlotsEditApiUrl";
			this.toolTip1.SetToolTip(this.textSlotsEditApiUrl, resources.GetString("textSlotsEditApiUrl.ToolTip"));
			// 
			// label53
			// 
			resources.ApplyResources(this.label53, "label53");
			this.label53.Name = "label53";
			// 
			// label52
			// 
			resources.ApplyResources(this.label52, "label52");
			this.label52.Name = "label52";
			// 
			// textSlotsEditApiKey
			// 
			resources.ApplyResources(this.textSlotsEditApiKey, "textSlotsEditApiKey");
			this.textSlotsEditApiKey.Name = "textSlotsEditApiKey";
			this.toolTip1.SetToolTip(this.textSlotsEditApiKey, resources.GetString("textSlotsEditApiKey.ToolTip"));
			// 
			// label51
			// 
			resources.ApplyResources(this.label51, "label51");
			this.label51.Name = "label51";
			// 
			// comboSlotsEditApiModel
			// 
			resources.ApplyResources(this.comboSlotsEditApiModel, "comboSlotsEditApiModel");
			this.comboSlotsEditApiModel.FormattingEnabled = true;
			this.comboSlotsEditApiModel.Name = "comboSlotsEditApiModel";
			this.comboSlotsEditApiModel.Sorted = true;
			this.toolTip1.SetToolTip(this.comboSlotsEditApiModel, resources.GetString("comboSlotsEditApiModel.ToolTip"));
			this.comboSlotsEditApiModel.DropDown += new System.EventHandler(this.ComboSlotsEditApiModel_DropDown);
			// 
			// comboSlotEditReasonSummary
			// 
			resources.ApplyResources(this.comboSlotEditReasonSummary, "comboSlotEditReasonSummary");
			this.comboSlotEditReasonSummary.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboSlotEditReasonSummary.Items.AddRange(new object[] {
            resources.GetString("comboSlotEditReasonSummary.Items"),
            resources.GetString("comboSlotEditReasonSummary.Items1"),
            resources.GetString("comboSlotEditReasonSummary.Items2"),
            resources.GetString("comboSlotEditReasonSummary.Items3")});
			this.comboSlotEditReasonSummary.Name = "comboSlotEditReasonSummary";
			this.toolTip1.SetToolTip(this.comboSlotEditReasonSummary, resources.GetString("comboSlotEditReasonSummary.ToolTip"));
			// 
			// label46
			// 
			resources.ApplyResources(this.label46, "label46");
			this.label46.Name = "label46";
			// 
			// label49
			// 
			resources.ApplyResources(this.label49, "label49");
			this.label49.Name = "label49";
			// 
			// comboSlotEditReasonEffort
			// 
			resources.ApplyResources(this.comboSlotEditReasonEffort, "comboSlotEditReasonEffort");
			this.comboSlotEditReasonEffort.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboSlotEditReasonEffort.Items.AddRange(new object[] {
            resources.GetString("comboSlotEditReasonEffort.Items"),
            resources.GetString("comboSlotEditReasonEffort.Items1"),
            resources.GetString("comboSlotEditReasonEffort.Items2"),
            resources.GetString("comboSlotEditReasonEffort.Items3"),
            resources.GetString("comboSlotEditReasonEffort.Items4"),
            resources.GetString("comboSlotEditReasonEffort.Items5")});
			this.comboSlotEditReasonEffort.Name = "comboSlotEditReasonEffort";
			this.toolTip1.SetToolTip(this.comboSlotEditReasonEffort, resources.GetString("comboSlotEditReasonEffort.ToolTip"));
			// 
			// label47
			// 
			resources.ApplyResources(this.label47, "label47");
			this.label47.Name = "label47";
			// 
			// checkSlotsEditStore
			// 
			resources.ApplyResources(this.checkSlotsEditStore, "checkSlotsEditStore");
			this.checkSlotsEditStore.Name = "checkSlotsEditStore";
			this.toolTip1.SetToolTip(this.checkSlotsEditStore, resources.GetString("checkSlotsEditStore.ToolTip"));
			this.checkSlotsEditStore.UseVisualStyleBackColor = true;
			// 
			// labelSlotsEditApiMode
			// 
			resources.ApplyResources(this.labelSlotsEditApiMode, "labelSlotsEditApiMode");
			this.labelSlotsEditApiMode.Name = "labelSlotsEditApiMode";
			// 
			// comboSlotsEditApiMode
			// 
			this.comboSlotsEditApiMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboSlotsEditApiMode.FormattingEnabled = true;
			this.comboSlotsEditApiMode.Items.AddRange(new object[] {
            resources.GetString("comboSlotsEditApiMode.Items"),
            resources.GetString("comboSlotsEditApiMode.Items1"),
            resources.GetString("comboSlotsEditApiMode.Items2")});
			resources.ApplyResources(this.comboSlotsEditApiMode, "comboSlotsEditApiMode");
			this.comboSlotsEditApiMode.Name = "comboSlotsEditApiMode";
			this.toolTip1.SetToolTip(this.comboSlotsEditApiMode, resources.GetString("comboSlotsEditApiMode.ToolTip"));
			// 
			// textSlotsEditApiToolName
			// 
			resources.ApplyResources(this.textSlotsEditApiToolName, "textSlotsEditApiToolName");
			this.textSlotsEditApiToolName.Name = "textSlotsEditApiToolName";
			this.toolTip1.SetToolTip(this.textSlotsEditApiToolName, resources.GetString("textSlotsEditApiToolName.ToolTip"));
			// 
			// textSlotsEditApiSystemPrompt
			// 
			resources.ApplyResources(this.textSlotsEditApiSystemPrompt, "textSlotsEditApiSystemPrompt");
			this.textSlotsEditApiSystemPrompt.Name = "textSlotsEditApiSystemPrompt";
			this.toolTip1.SetToolTip(this.textSlotsEditApiSystemPrompt, resources.GetString("textSlotsEditApiSystemPrompt.ToolTip"));
			// 
			// labelApiSystemPrompt
			// 
			resources.ApplyResources(this.labelApiSystemPrompt, "labelApiSystemPrompt");
			this.labelApiSystemPrompt.Name = "labelApiSystemPrompt";
			// 
			// pageSlotMcp
			// 
			this.pageSlotMcp.Controls.Add(this.comboSlotsEditMcpTransport);
			this.pageSlotMcp.Controls.Add(this.label40);
			this.pageSlotMcp.Controls.Add(this.comboTabMcpTransport);
			this.pageSlotMcp.Controls.Add(this.numMcpTimeout);
			this.pageSlotMcp.Controls.Add(this.labelMcpTimeout);
			this.pageSlotMcp.Controls.Add(this.labelMcpStatus);
			this.pageSlotMcp.Controls.Add(this.butRefreshMcpTools);
			this.pageSlotMcp.Controls.Add(this.listMcpTools);
			this.pageSlotMcp.Controls.Add(this.labelMcpTools);
			resources.ApplyResources(this.pageSlotMcp, "pageSlotMcp");
			this.pageSlotMcp.Name = "pageSlotMcp";
			// 
			// comboSlotsEditMcpTransport
			// 
			resources.ApplyResources(this.comboSlotsEditMcpTransport, "comboSlotsEditMcpTransport");
			this.comboSlotsEditMcpTransport.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboSlotsEditMcpTransport.FormattingEnabled = true;
			this.comboSlotsEditMcpTransport.Items.AddRange(new object[] {
            resources.GetString("comboSlotsEditMcpTransport.Items"),
            resources.GetString("comboSlotsEditMcpTransport.Items1")});
			this.comboSlotsEditMcpTransport.Name = "comboSlotsEditMcpTransport";
			this.toolTip1.SetToolTip(this.comboSlotsEditMcpTransport, resources.GetString("comboSlotsEditMcpTransport.ToolTip"));
			this.comboSlotsEditMcpTransport.SelectedIndexChanged += new System.EventHandler(this.ComboSlotsEditMcpTransport_SelectedIndexChanged);
			// 
			// label40
			// 
			resources.ApplyResources(this.label40, "label40");
			this.label40.Name = "label40";
			// 
			// comboTabMcpTransport
			// 
			resources.ApplyResources(this.comboTabMcpTransport, "comboTabMcpTransport");
			this.comboTabMcpTransport.Name = "comboTabMcpTransport";
			this.comboTabMcpTransport.SelectedIndex = 1;
			this.comboTabMcpTransport.Selector = this.comboSlotsEditMcpTransport;
			this.comboTabMcpTransport.TabPages.AddRange(new LMStud.ComboTabPage[] {
            this.pageMcpHttp,
            this.pageMcpStdio});
			this.comboTabMcpTransport.TabStop = false;
			// 
			// pageMcpHttp
			// 
			this.pageMcpHttp.Controls.Add(this.textSlotsEditMcpUrl);
			this.pageMcpHttp.Controls.Add(this.label41);
			this.pageMcpHttp.Controls.Add(this.textSlotsEditMcpHeader);
			this.pageMcpHttp.Controls.Add(this.label45);
			resources.ApplyResources(this.pageMcpHttp, "pageMcpHttp");
			this.pageMcpHttp.Name = "pageMcpHttp";
			// 
			// textSlotsEditMcpUrl
			// 
			resources.ApplyResources(this.textSlotsEditMcpUrl, "textSlotsEditMcpUrl");
			this.textSlotsEditMcpUrl.Name = "textSlotsEditMcpUrl";
			this.toolTip1.SetToolTip(this.textSlotsEditMcpUrl, resources.GetString("textSlotsEditMcpUrl.ToolTip"));
			this.textSlotsEditMcpUrl.TextChanged += new System.EventHandler(this.McpSettingChanged);
			// 
			// label41
			// 
			resources.ApplyResources(this.label41, "label41");
			this.label41.Name = "label41";
			// 
			// textSlotsEditMcpHeader
			// 
			resources.ApplyResources(this.textSlotsEditMcpHeader, "textSlotsEditMcpHeader");
			this.textSlotsEditMcpHeader.Name = "textSlotsEditMcpHeader";
			this.toolTip1.SetToolTip(this.textSlotsEditMcpHeader, resources.GetString("textSlotsEditMcpHeader.ToolTip"));
			this.textSlotsEditMcpHeader.UseSystemPasswordChar = true;
			this.textSlotsEditMcpHeader.TextChanged += new System.EventHandler(this.McpSettingChanged);
			// 
			// label45
			// 
			resources.ApplyResources(this.label45, "label45");
			this.label45.Name = "label45";
			// 
			// pageMcpStdio
			// 
			this.pageMcpStdio.Controls.Add(this.textSlotsEditMcpCommand);
			this.pageMcpStdio.Controls.Add(this.labelMcpCommand);
			this.pageMcpStdio.Controls.Add(this.textSlotsEditMcpDirectory);
			this.pageMcpStdio.Controls.Add(this.labelMcpDirectory);
			resources.ApplyResources(this.pageMcpStdio, "pageMcpStdio");
			this.pageMcpStdio.Name = "pageMcpStdio";
			// 
			// textSlotsEditMcpCommand
			// 
			resources.ApplyResources(this.textSlotsEditMcpCommand, "textSlotsEditMcpCommand");
			this.textSlotsEditMcpCommand.Name = "textSlotsEditMcpCommand";
			this.toolTip1.SetToolTip(this.textSlotsEditMcpCommand, resources.GetString("textSlotsEditMcpCommand.ToolTip"));
			this.textSlotsEditMcpCommand.TextChanged += new System.EventHandler(this.McpSettingChanged);
			// 
			// labelMcpCommand
			// 
			resources.ApplyResources(this.labelMcpCommand, "labelMcpCommand");
			this.labelMcpCommand.Name = "labelMcpCommand";
			// 
			// textSlotsEditMcpDirectory
			// 
			resources.ApplyResources(this.textSlotsEditMcpDirectory, "textSlotsEditMcpDirectory");
			this.textSlotsEditMcpDirectory.Name = "textSlotsEditMcpDirectory";
			this.toolTip1.SetToolTip(this.textSlotsEditMcpDirectory, resources.GetString("textSlotsEditMcpDirectory.ToolTip"));
			this.textSlotsEditMcpDirectory.TextChanged += new System.EventHandler(this.McpSettingChanged);
			// 
			// labelMcpDirectory
			// 
			resources.ApplyResources(this.labelMcpDirectory, "labelMcpDirectory");
			this.labelMcpDirectory.Name = "labelMcpDirectory";
			// 
			// numMcpTimeout
			// 
			this.numMcpTimeout.Increment = new decimal(new int[] {
            1000,
            0,
            0,
            0});
			resources.ApplyResources(this.numMcpTimeout, "numMcpTimeout");
			this.numMcpTimeout.Maximum = new decimal(new int[] {
            2147483647,
            0,
            0,
            0});
			this.numMcpTimeout.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.numMcpTimeout.Name = "numMcpTimeout";
			this.toolTip1.SetToolTip(this.numMcpTimeout, resources.GetString("numMcpTimeout.ToolTip"));
			this.numMcpTimeout.Value = new decimal(new int[] {
            30000,
            0,
            0,
            0});
			this.numMcpTimeout.ValueChanged += new System.EventHandler(this.McpSettingChanged);
			// 
			// labelMcpTimeout
			// 
			resources.ApplyResources(this.labelMcpTimeout, "labelMcpTimeout");
			this.labelMcpTimeout.Name = "labelMcpTimeout";
			// 
			// labelMcpStatus
			// 
			resources.ApplyResources(this.labelMcpStatus, "labelMcpStatus");
			this.labelMcpStatus.AutoEllipsis = true;
			this.labelMcpStatus.Name = "labelMcpStatus";
			this.labelMcpStatus.UseMnemonic = false;
			// 
			// butRefreshMcpTools
			// 
			resources.ApplyResources(this.butRefreshMcpTools, "butRefreshMcpTools");
			this.butRefreshMcpTools.Name = "butRefreshMcpTools";
			this.toolTip1.SetToolTip(this.butRefreshMcpTools, resources.GetString("butRefreshMcpTools.ToolTip"));
			this.butRefreshMcpTools.UseVisualStyleBackColor = true;
			this.butRefreshMcpTools.Click += new System.EventHandler(this.ButRefreshMcpTools_Click);
			// 
			// listMcpTools
			// 
			resources.ApplyResources(this.listMcpTools, "listMcpTools");
			this.listMcpTools.FormattingEnabled = true;
			this.listMcpTools.Name = "listMcpTools";
			this.toolTip1.SetToolTip(this.listMcpTools, resources.GetString("listMcpTools.ToolTip"));
			// 
			// labelMcpTools
			// 
			resources.ApplyResources(this.labelMcpTools, "labelMcpTools");
			this.labelMcpTools.Name = "labelMcpTools";
			// 
			// label50
			// 
			resources.ApplyResources(this.label50, "label50");
			this.label50.Name = "label50";
			// 
			// textSlotsEditName
			// 
			resources.ApplyResources(this.textSlotsEditName, "textSlotsEditName");
			this.textSlotsEditName.Name = "textSlotsEditName";
			this.toolTip1.SetToolTip(this.textSlotsEditName, resources.GetString("textSlotsEditName.ToolTip"));
			this.textSlotsEditName.TextChanged += new System.EventHandler(this.TextSlotsEditName_TextChanged);
			// 
			// butSlotsSave
			// 
			resources.ApplyResources(this.butSlotsSave, "butSlotsSave");
			this.butSlotsSave.Name = "butSlotsSave";
			this.toolTip1.SetToolTip(this.butSlotsSave, resources.GetString("butSlotsSave.ToolTip"));
			this.butSlotsSave.UseVisualStyleBackColor = true;
			this.butSlotsSave.Click += new System.EventHandler(this.ButSlotsSave_Click);
			// 
			// butSlotsAdd
			// 
			resources.ApplyResources(this.butSlotsAdd, "butSlotsAdd");
			this.butSlotsAdd.Name = "butSlotsAdd";
			this.toolTip1.SetToolTip(this.butSlotsAdd, resources.GetString("butSlotsAdd.ToolTip"));
			this.butSlotsAdd.UseVisualStyleBackColor = true;
			this.butSlotsAdd.Click += new System.EventHandler(this.ButSlotsAdd_Click);
			// 
			// label43
			// 
			resources.ApplyResources(this.label43, "label43");
			this.label43.Name = "label43";
			// 
			// checkSlotsEditChat
			// 
			resources.ApplyResources(this.checkSlotsEditChat, "checkSlotsEditChat");
			this.checkSlotsEditChat.Name = "checkSlotsEditChat";
			this.toolTip1.SetToolTip(this.checkSlotsEditChat, resources.GetString("checkSlotsEditChat.ToolTip"));
			this.checkSlotsEditChat.UseVisualStyleBackColor = true;
			// 
			// label42
			// 
			resources.ApplyResources(this.label42, "label42");
			this.label42.Name = "label42";
			// 
			// checkSlotsEditDialectic
			// 
			resources.ApplyResources(this.checkSlotsEditDialectic, "checkSlotsEditDialectic");
			this.checkSlotsEditDialectic.Name = "checkSlotsEditDialectic";
			this.toolTip1.SetToolTip(this.checkSlotsEditDialectic, resources.GetString("checkSlotsEditDialectic.ToolTip"));
			this.checkSlotsEditDialectic.UseVisualStyleBackColor = true;
			// 
			// checkSlotsEditServer
			// 
			resources.ApplyResources(this.checkSlotsEditServer, "checkSlotsEditServer");
			this.checkSlotsEditServer.Name = "checkSlotsEditServer";
			this.toolTip1.SetToolTip(this.checkSlotsEditServer, resources.GetString("checkSlotsEditServer.ToolTip"));
			this.checkSlotsEditServer.UseVisualStyleBackColor = true;
			// 
			// checkSlotsEditTool
			// 
			resources.ApplyResources(this.checkSlotsEditTool, "checkSlotsEditTool");
			this.checkSlotsEditTool.Name = "checkSlotsEditTool";
			this.toolTip1.SetToolTip(this.checkSlotsEditTool, resources.GetString("checkSlotsEditTool.ToolTip"));
			this.checkSlotsEditTool.UseVisualStyleBackColor = true;
			// 
			// butSlotsRemove
			// 
			resources.ApplyResources(this.butSlotsRemove, "butSlotsRemove");
			this.butSlotsRemove.Name = "butSlotsRemove";
			this.toolTip1.SetToolTip(this.butSlotsRemove, resources.GetString("butSlotsRemove.ToolTip"));
			this.butSlotsRemove.UseVisualStyleBackColor = true;
			this.butSlotsRemove.Click += new System.EventHandler(this.ButSlotsRemove_Click);
			// 
			// listViewSlots
			// 
			resources.ApplyResources(this.listViewSlots, "listViewSlots");
			this.listViewSlots.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnSlotsName,
            this.columnSlotsSource,
            this.columnSlotsModel,
            this.columnSlotsState,
            this.columnSlotsUse});
			this.listViewSlots.GridLines = true;
			this.listViewSlots.HideSelection = false;
			this.listViewSlots.MultiSelect = false;
			this.listViewSlots.Name = "listViewSlots";
			this.toolTip1.SetToolTip(this.listViewSlots, resources.GetString("listViewSlots.ToolTip"));
			this.listViewSlots.UseCompatibleStateImageBehavior = false;
			this.listViewSlots.View = System.Windows.Forms.View.Details;
			this.listViewSlots.SelectedIndexChanged += new System.EventHandler(this.ListViewSlots_SelectedIndexChanged);
			this.listViewSlots.Click += new System.EventHandler(this.ListViewSlots_Click);
			this.listViewSlots.DoubleClick += new System.EventHandler(this.ListViewSlots_DoubleClick);
			this.listViewSlots.KeyDown += new System.Windows.Forms.KeyEventHandler(this.ListViewSlots_KeyDown);
			// 
			// columnSlotsName
			// 
			resources.ApplyResources(this.columnSlotsName, "columnSlotsName");
			// 
			// columnSlotsSource
			// 
			resources.ApplyResources(this.columnSlotsSource, "columnSlotsSource");
			// 
			// columnSlotsModel
			// 
			resources.ApplyResources(this.columnSlotsModel, "columnSlotsModel");
			// 
			// columnSlotsState
			// 
			resources.ApplyResources(this.columnSlotsState, "columnSlotsState");
			// 
			// columnSlotsUse
			// 
			resources.ApplyResources(this.columnSlotsUse, "columnSlotsUse");
			// 
			// splitContainer3
			// 
			resources.ApplyResources(this.splitContainer3, "splitContainer3");
			this.splitContainer3.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
			this.splitContainer3.Name = "splitContainer3";
			// 
			// splitContainer3.Panel1
			// 
			this.splitContainer3.Panel1.Controls.Add(this.listViewHugSearch);
			// 
			// splitContainer3.Panel2
			// 
			this.splitContainer3.Panel2.Controls.Add(this.listViewHugFiles);
			// 
			// listViewHugSearch
			// 
			this.listViewHugSearch.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeader5,
            this.columnHeader6,
            this.columnHeader7,
            this.columnHeader11,
            this.columnHeader12,
            this.columnHeader13});
			resources.ApplyResources(this.listViewHugSearch, "listViewHugSearch");
			this.listViewHugSearch.GridLines = true;
			this.listViewHugSearch.HideSelection = false;
			this.listViewHugSearch.MultiSelect = false;
			this.listViewHugSearch.Name = "listViewHugSearch";
			this.listViewHugSearch.UseCompatibleStateImageBehavior = false;
			this.listViewHugSearch.View = System.Windows.Forms.View.Details;
			this.listViewHugSearch.SelectedIndexChanged += new System.EventHandler(this.ListViewHugSearch_SelectedIndexChanged);
			// 
			// columnHeader5
			// 
			resources.ApplyResources(this.columnHeader5, "columnHeader5");
			// 
			// columnHeader6
			// 
			resources.ApplyResources(this.columnHeader6, "columnHeader6");
			// 
			// columnHeader7
			// 
			resources.ApplyResources(this.columnHeader7, "columnHeader7");
			// 
			// columnHeader11
			// 
			resources.ApplyResources(this.columnHeader11, "columnHeader11");
			// 
			// columnHeader12
			// 
			resources.ApplyResources(this.columnHeader12, "columnHeader12");
			// 
			// columnHeader13
			// 
			resources.ApplyResources(this.columnHeader13, "columnHeader13");
			// 
			// listViewHugFiles
			// 
			this.listViewHugFiles.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeader8,
            this.columnHeader10});
			this.listViewHugFiles.ContextMenuStrip = this.contextHugFiles;
			resources.ApplyResources(this.listViewHugFiles, "listViewHugFiles");
			this.listViewHugFiles.GridLines = true;
			this.listViewHugFiles.HideSelection = false;
			this.listViewHugFiles.MultiSelect = false;
			this.listViewHugFiles.Name = "listViewHugFiles";
			this.listViewHugFiles.UseCompatibleStateImageBehavior = false;
			this.listViewHugFiles.View = System.Windows.Forms.View.Details;
			this.listViewHugFiles.MouseDown += new System.Windows.Forms.MouseEventHandler(this.ListViewHugFiles_MouseDown);
			// 
			// columnHeader8
			// 
			resources.ApplyResources(this.columnHeader8, "columnHeader8");
			// 
			// columnHeader10
			// 
			resources.ApplyResources(this.columnHeader10, "columnHeader10");
			// 
			// contextHugFiles
			// 
			this.contextHugFiles.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.copyURLToolStripMenuItem});
			this.contextHugFiles.Name = "contextHugFiles";
			resources.ApplyResources(this.contextHugFiles, "contextHugFiles");
			this.contextHugFiles.Opening += new System.ComponentModel.CancelEventHandler(this.ContextHugFiles_Opening);
			// 
			// copyURLToolStripMenuItem
			// 
			this.copyURLToolStripMenuItem.Name = "copyURLToolStripMenuItem";
			resources.ApplyResources(this.copyURLToolStripMenuItem, "copyURLToolStripMenuItem");
			this.copyURLToolStripMenuItem.Click += new System.EventHandler(this.CopyURLToolStripMenuItem_Click);
			// 
			// checkSpeak
			// 
			resources.ApplyResources(this.checkSpeak, "checkSpeak");
			this.checkSpeak.Name = "checkSpeak";
			this.toolTip1.SetToolTip(this.checkSpeak, resources.GetString("checkSpeak.ToolTip"));
			this.checkSpeak.UseVisualStyleBackColor = true;
			this.checkSpeak.CheckedChanged += new System.EventHandler(this.CheckSpeak_CheckedChanged);
			// 
			// checkVoiceInput
			// 
			resources.ApplyResources(this.checkVoiceInput, "checkVoiceInput");
			this.checkVoiceInput.Name = "checkVoiceInput";
			this.checkVoiceInput.ThreeState = true;
			this.toolTip1.SetToolTip(this.checkVoiceInput, resources.GetString("checkVoiceInput.ToolTip"));
			this.checkVoiceInput.UseVisualStyleBackColor = true;
			this.checkVoiceInput.CheckedChanged += new System.EventHandler(this.CheckVoiceInput_CheckedChanged);
			// 
			// butCodeBlock
			// 
			resources.ApplyResources(this.butCodeBlock, "butCodeBlock");
			this.butCodeBlock.Name = "butCodeBlock";
			this.butCodeBlock.UseVisualStyleBackColor = true;
			this.butCodeBlock.Click += new System.EventHandler(this.ButCodeBlock_Click);
			// 
			// butReset
			// 
			resources.ApplyResources(this.butReset, "butReset");
			this.butReset.Name = "butReset";
			this.butReset.UseVisualStyleBackColor = true;
			this.butReset.Click += new System.EventHandler(this.ButReset_Click);
			// 
			// butGen
			// 
			resources.ApplyResources(this.butGen, "butGen");
			this.butGen.Name = "butGen";
			this.butGen.Text = global::LMStud.Properties.Resources.Generate;
			this.butGen.UseVisualStyleBackColor = true;
			this.butGen.Click += new System.EventHandler(this.ButGen_Click);
			// 
			// comboHugType
			//
			resources.ApplyResources(this.comboHugType, "comboHugType");
			this.comboHugType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboHugType.FormattingEnabled = true;
			this.comboHugType.Items.AddRange(new object[] {
            resources.GetString("comboHugType.Items"),
            resources.GetString("comboHugType.Items1")});
			this.comboHugType.Name = "comboHugType";
			this.toolTip1.SetToolTip(this.comboHugType, resources.GetString("comboHugType.ToolTip"));
			this.comboHugType.SelectedIndex = 0;
			this.comboHugType.SelectedIndexChanged += new System.EventHandler(this.ComboHugType_SelectedIndexChanged);
			//
			// butSearch
			// 
			resources.ApplyResources(this.butSearch, "butSearch");
			this.butSearch.Name = "butSearch";
			this.butSearch.UseVisualStyleBackColor = true;
			this.butSearch.Click += new System.EventHandler(this.ButSearch_Click);
			// 
			// textSearchTerm
			// 
			resources.ApplyResources(this.textSearchTerm, "textSearchTerm");
			this.toolTip1.SetToolTip(this.textSearchTerm, resources.GetString("textSearchTerm.ToolTip"));
			this.textSearchTerm.Name = "textSearchTerm";
			this.textSearchTerm.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TextSearchTerm_KeyDown);
			// 
			// label13
			// 
			resources.ApplyResources(this.label13, "label13");
			this.label13.Name = "label13";
			// 
			// progressBar1
			// 
			resources.ApplyResources(this.progressBar1, "progressBar1");
			this.progressBar1.Name = "progressBar1";
			// 
			// butDownload
			// 
			resources.ApplyResources(this.butDownload, "butDownload");
			this.butDownload.Name = "butDownload";
			this.butDownload.UseVisualStyleBackColor = true;
			this.butDownload.Click += new System.EventHandler(this.ButDownload_Click);
			// 
			// tabControlMain
			// 
			resources.ApplyResources(this.tabControlMain, "tabControlMain");
			this.tabControlMain.Controls.Add(this.tabPageChat);
			this.tabControlMain.Controls.Add(this.tabPageSettings);
			this.tabControlMain.Controls.Add(this.tabPageModels);
			this.tabControlMain.Controls.Add(this.tabPageHuggingFace);
			this.tabControlMain.Name = "tabControlMain";
			this.tabControlMain.SelectedIndex = 0;
			// 
			// tabPageChat
			// 
			this.tabPageChat.Controls.Add(this.checkDialectic);
			this.tabPageChat.Controls.Add(this.checkSpeak);
			this.tabPageChat.Controls.Add(this.splitContainer1);
			this.tabPageChat.Controls.Add(this.checkVoiceInput);
			this.tabPageChat.Controls.Add(this.butReset);
			this.tabPageChat.Controls.Add(this.butGen);
			this.tabPageChat.Controls.Add(this.butCodeBlock);
			resources.ApplyResources(this.tabPageChat, "tabPageChat");
			this.tabPageChat.Name = "tabPageChat";
			this.tabPageChat.UseVisualStyleBackColor = true;
			// 
			// checkDialectic
			// 
			resources.ApplyResources(this.checkDialectic, "checkDialectic");
			this.checkDialectic.Name = "checkDialectic";
			this.checkDialectic.UseVisualStyleBackColor = true;
			this.checkDialectic.CheckedChanged += new System.EventHandler(this.CheckDialectic_CheckedChanged);
			// 
			// tabPageSettings
			// 
			this.tabPageSettings.Controls.Add(this.groupContext);
			this.tabPageSettings.Controls.Add(this.groupSampler);
			this.tabPageSettings.Controls.Add(this.groupBox8);
			this.tabPageSettings.Controls.Add(this.groupBox7);
			this.tabPageSettings.Controls.Add(this.textModelsDir);
			this.tabPageSettings.Controls.Add(this.groupBox6);
			this.tabPageSettings.Controls.Add(this.groupBox5);
			this.tabPageSettings.Controls.Add(this.groupBox4);
			this.tabPageSettings.Controls.Add(this.groupBox3);
			this.tabPageSettings.Controls.Add(this.groupBox2);
			this.tabPageSettings.Controls.Add(this.groupBox1);
			this.tabPageSettings.Controls.Add(this.groupCPUParams);
			this.tabPageSettings.Controls.Add(this.groupPerformance);
			this.tabPageSettings.Controls.Add(this.groupCommon);
			this.tabPageSettings.Controls.Add(this.label3);
			this.tabPageSettings.Controls.Add(this.butBrowse);
			this.tabPageSettings.Controls.Add(this.butApply);
			this.tabPageSettings.Controls.Add(this.label1);
			this.tabPageSettings.Controls.Add(this.textSystemPrompt);
			resources.ApplyResources(this.tabPageSettings, "tabPageSettings");
			this.tabPageSettings.Name = "tabPageSettings";
			this.tabPageSettings.UseVisualStyleBackColor = true;
			// 
			// groupContext
			// 
			this.groupContext.Controls.Add(this.numCtxSize);
			this.groupContext.Controls.Add(this.label5);
			this.groupContext.Controls.Add(this.numBatchSize);
			this.groupContext.Controls.Add(this.label11);
			this.groupContext.Controls.Add(this.comboVType);
			this.groupContext.Controls.Add(this.label38);
			this.groupContext.Controls.Add(this.label39);
			this.groupContext.Controls.Add(this.comboKType);
			this.groupContext.Controls.Add(this.checkSwaFull);
			resources.ApplyResources(this.groupContext, "groupContext");
			this.groupContext.Name = "groupContext";
			this.groupContext.TabStop = false;
			// 
			// numCtxSize
			// 
			resources.ApplyResources(this.numCtxSize, "numCtxSize");
			this.numCtxSize.Maximum = new decimal(new int[] {
            1048576,
            0,
            0,
            0});
			this.numCtxSize.Name = "numCtxSize";
			this.toolTip1.SetToolTip(this.numCtxSize, resources.GetString("numCtxSize.ToolTip"));
			this.numCtxSize.Value = new decimal(new int[] {
            8192,
            0,
            0,
            0});
			// 
			// label5
			// 
			resources.ApplyResources(this.label5, "label5");
			this.label5.Name = "label5";
			// 
			// numBatchSize
			// 
			resources.ApplyResources(this.numBatchSize, "numBatchSize");
			this.numBatchSize.Maximum = new decimal(new int[] {
            1048576,
            0,
            0,
            0});
			this.numBatchSize.Name = "numBatchSize";
			this.toolTip1.SetToolTip(this.numBatchSize, resources.GetString("numBatchSize.ToolTip"));
			this.numBatchSize.Value = new decimal(new int[] {
            2048,
            0,
            0,
            0});
			// 
			// label11
			// 
			resources.ApplyResources(this.label11, "label11");
			this.label11.Name = "label11";
			// 
			// comboVType
			// 
			resources.ApplyResources(this.comboVType, "comboVType");
			this.comboVType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboVType.DropDownWidth = 100;
			this.comboVType.FormattingEnabled = true;
			this.comboVType.Items.AddRange(new object[] {
            resources.GetString("comboVType.Items"),
            resources.GetString("comboVType.Items1"),
            resources.GetString("comboVType.Items2"),
            resources.GetString("comboVType.Items3"),
            resources.GetString("comboVType.Items4"),
            resources.GetString("comboVType.Items5"),
            resources.GetString("comboVType.Items6"),
            resources.GetString("comboVType.Items7"),
            resources.GetString("comboVType.Items8"),
            resources.GetString("comboVType.Items9"),
            resources.GetString("comboVType.Items10"),
            resources.GetString("comboVType.Items11"),
            resources.GetString("comboVType.Items12"),
            resources.GetString("comboVType.Items13"),
            resources.GetString("comboVType.Items14"),
            resources.GetString("comboVType.Items15")});
			this.comboVType.MaxDropDownItems = 16;
			this.comboVType.Name = "comboVType";
			this.toolTip1.SetToolTip(this.comboVType, resources.GetString("comboVType.ToolTip"));
			// 
			// label38
			// 
			resources.ApplyResources(this.label38, "label38");
			this.label38.Name = "label38";
			// 
			// label39
			// 
			resources.ApplyResources(this.label39, "label39");
			this.label39.Name = "label39";
			// 
			// comboKType
			// 
			resources.ApplyResources(this.comboKType, "comboKType");
			this.comboKType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboKType.DropDownWidth = 100;
			this.comboKType.FormattingEnabled = true;
			this.comboKType.Items.AddRange(new object[] {
            resources.GetString("comboKType.Items"),
            resources.GetString("comboKType.Items1"),
            resources.GetString("comboKType.Items2"),
            resources.GetString("comboKType.Items3"),
            resources.GetString("comboKType.Items4"),
            resources.GetString("comboKType.Items5"),
            resources.GetString("comboKType.Items6"),
            resources.GetString("comboKType.Items7"),
            resources.GetString("comboKType.Items8"),
            resources.GetString("comboKType.Items9"),
            resources.GetString("comboKType.Items10"),
            resources.GetString("comboKType.Items11"),
            resources.GetString("comboKType.Items12"),
            resources.GetString("comboKType.Items13"),
            resources.GetString("comboKType.Items14"),
            resources.GetString("comboKType.Items15")});
			this.comboKType.MaxDropDownItems = 16;
			this.comboKType.Name = "comboKType";
			this.toolTip1.SetToolTip(this.comboKType, resources.GetString("comboKType.ToolTip"));
			// 
			// checkSwaFull
			// 
			resources.ApplyResources(this.checkSwaFull, "checkSwaFull");
			this.checkSwaFull.Checked = true;
			this.checkSwaFull.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkSwaFull.Name = "checkSwaFull";
			this.toolTip1.SetToolTip(this.checkSwaFull, resources.GetString("checkSwaFull.ToolTip"));
			this.checkSwaFull.UseVisualStyleBackColor = true;
			// 
			// groupSampler
			// 
			this.groupSampler.Controls.Add(this.numTemp);
			this.groupSampler.Controls.Add(this.label7);
			this.groupSampler.Controls.Add(this.numRepPen);
			this.groupSampler.Controls.Add(this.label9);
			this.groupSampler.Controls.Add(this.label8);
			this.groupSampler.Controls.Add(this.label6);
			this.groupSampler.Controls.Add(this.label23);
			this.groupSampler.Controls.Add(this.numTopP);
			this.groupSampler.Controls.Add(this.numMinP);
			this.groupSampler.Controls.Add(this.numTopK);
			resources.ApplyResources(this.groupSampler, "groupSampler");
			this.groupSampler.Name = "groupSampler";
			this.groupSampler.TabStop = false;
			// 
			// numTemp
			// 
			resources.ApplyResources(this.numTemp, "numTemp");
			this.numTemp.DecimalPlaces = 2;
			this.numTemp.Increment = new decimal(new int[] {
            1,
            0,
            0,
            65536});
			this.numTemp.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.numTemp.Name = "numTemp";
			this.toolTip1.SetToolTip(this.numTemp, resources.GetString("numTemp.ToolTip"));
			this.numTemp.Value = new decimal(new int[] {
            5,
            0,
            0,
            65536});
			// 
			// label7
			// 
			resources.ApplyResources(this.label7, "label7");
			this.label7.Name = "label7";
			// 
			// numRepPen
			// 
			resources.ApplyResources(this.numRepPen, "numRepPen");
			this.numRepPen.DecimalPlaces = 2;
			this.numRepPen.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
			this.numRepPen.Maximum = new decimal(new int[] {
            10,
            0,
            0,
            0});
			this.numRepPen.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            131072});
			this.numRepPen.Name = "numRepPen";
			this.toolTip1.SetToolTip(this.numRepPen, resources.GetString("numRepPen.ToolTip"));
			this.numRepPen.Value = new decimal(new int[] {
            11,
            0,
            0,
            65536});
			// 
			// label9
			// 
			resources.ApplyResources(this.label9, "label9");
			this.label9.Name = "label9";
			// 
			// label8
			// 
			resources.ApplyResources(this.label8, "label8");
			this.label8.Name = "label8";
			// 
			// label6
			// 
			resources.ApplyResources(this.label6, "label6");
			this.label6.Name = "label6";
			// 
			// label23
			// 
			resources.ApplyResources(this.label23, "label23");
			this.label23.Name = "label23";
			// 
			// numTopP
			// 
			resources.ApplyResources(this.numTopP, "numTopP");
			this.numTopP.DecimalPlaces = 2;
			this.numTopP.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
			this.numTopP.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.numTopP.Name = "numTopP";
			this.toolTip1.SetToolTip(this.numTopP, resources.GetString("numTopP.ToolTip"));
			this.numTopP.Value = new decimal(new int[] {
            95,
            0,
            0,
            131072});
			// 
			// numMinP
			// 
			resources.ApplyResources(this.numMinP, "numMinP");
			this.numMinP.DecimalPlaces = 2;
			this.numMinP.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
			this.numMinP.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.numMinP.Name = "numMinP";
			this.toolTip1.SetToolTip(this.numMinP, resources.GetString("numMinP.ToolTip"));
			this.numMinP.Value = new decimal(new int[] {
            5,
            0,
            0,
            131072});
			// 
			// numTopK
			// 
			resources.ApplyResources(this.numTopK, "numTopK");
			this.numTopK.Maximum = new decimal(new int[] {
            100000,
            0,
            0,
            0});
			this.numTopK.Name = "numTopK";
			this.toolTip1.SetToolTip(this.numTopK, resources.GetString("numTopK.ToolTip"));
			this.numTopK.Value = new decimal(new int[] {
            32,
            0,
            0,
            0});
			// 
			// groupBox8
			// 
			this.groupBox8.Controls.Add(this.numCmdTimeout);
			this.groupBox8.Controls.Add(this.label36);
			this.groupBox8.Controls.Add(this.checkCMDEnable);
			resources.ApplyResources(this.groupBox8, "groupBox8");
			this.groupBox8.Name = "groupBox8";
			this.groupBox8.TabStop = false;
			// 
			// numCmdTimeout
			// 
			resources.ApplyResources(this.numCmdTimeout, "numCmdTimeout");
			this.numCmdTimeout.Increment = new decimal(new int[] {
            1000,
            0,
            0,
            0});
			this.numCmdTimeout.Maximum = new decimal(new int[] {
            1000000,
            0,
            0,
            0});
			this.numCmdTimeout.Name = "numCmdTimeout";
			this.toolTip1.SetToolTip(this.numCmdTimeout, resources.GetString("numCmdTimeout.ToolTip"));
			this.numCmdTimeout.Value = new decimal(new int[] {
            60000,
            0,
            0,
            0});
			// 
			// label36
			// 
			resources.ApplyResources(this.label36, "label36");
			this.label36.Name = "label36";
			// 
			// checkCMDEnable
			// 
			resources.ApplyResources(this.checkCMDEnable, "checkCMDEnable");
			this.checkCMDEnable.Name = "checkCMDEnable";
			this.checkCMDEnable.UseVisualStyleBackColor = true;
			// 
			// groupBox7
			// 
			this.groupBox7.Controls.Add(this.numApiServerPort);
			this.groupBox7.Controls.Add(this.label28);
			this.groupBox7.Controls.Add(this.checkApiServerEnable);
			this.groupBox7.Controls.Add(this.labelApiServerHost);
			this.groupBox7.Controls.Add(this.textApiServerHost);
			this.groupBox7.Controls.Add(this.labelApiServerToken);
			this.groupBox7.Controls.Add(this.textApiServerToken);
			resources.ApplyResources(this.groupBox7, "groupBox7");
			this.groupBox7.Name = "groupBox7";
			this.groupBox7.TabStop = false;
			// 
			// numApiServerPort
			// 
			resources.ApplyResources(this.numApiServerPort, "numApiServerPort");
			this.numApiServerPort.Maximum = new decimal(new int[] {
            65535,
            0,
            0,
            0});
			this.numApiServerPort.Name = "numApiServerPort";
			this.numApiServerPort.Value = new decimal(new int[] {
            11434,
            0,
            0,
            0});
			// 
			// label28
			// 
			resources.ApplyResources(this.label28, "label28");
			this.label28.Name = "label28";
			// 
			// checkApiServerEnable
			// 
			resources.ApplyResources(this.checkApiServerEnable, "checkApiServerEnable");
			this.checkApiServerEnable.Name = "checkApiServerEnable";
			this.checkApiServerEnable.UseVisualStyleBackColor = true;
			// 
			// labelApiServerHost
			// 
			resources.ApplyResources(this.labelApiServerHost, "labelApiServerHost");
			this.labelApiServerHost.Name = "labelApiServerHost";
			// 
			// textApiServerHost
			// 
			resources.ApplyResources(this.textApiServerHost, "textApiServerHost");
			this.textApiServerHost.Name = "textApiServerHost";
			this.toolTip1.SetToolTip(this.textApiServerHost, resources.GetString("textApiServerHost.ToolTip"));
			// 
			// labelApiServerToken
			// 
			resources.ApplyResources(this.labelApiServerToken, "labelApiServerToken");
			this.labelApiServerToken.Name = "labelApiServerToken";
			// 
			// textApiServerToken
			// 
			resources.ApplyResources(this.textApiServerToken, "textApiServerToken");
			this.textApiServerToken.Name = "textApiServerToken";
			this.toolTip1.SetToolTip(this.textApiServerToken, resources.GetString("textApiServerToken.ToolTip"));
			// 
			// textModelsDir
			// 
			resources.ApplyResources(this.textModelsDir, "textModelsDir");
			this.textModelsDir.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.Suggest;
			this.textModelsDir.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.FileSystem;
			this.textModelsDir.Name = "textModelsDir";
			this.toolTip1.SetToolTip(this.textModelsDir, resources.GetString("textModelsDir.ToolTip"));
			this.textModelsDir.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TextModelsPath_KeyDown);
			// 
			// groupBox6
			// 
			this.groupBox6.Controls.Add(this.numGenDelay);
			this.groupBox6.Controls.Add(this.label29);
			this.groupBox6.Controls.Add(this.numVadThreshold);
			this.groupBox6.Controls.Add(this.butVADDown);
			this.groupBox6.Controls.Add(this.radioBasicVAD);
			this.groupBox6.Controls.Add(this.radioWhisperVAD);
			this.groupBox6.Controls.Add(this.label17);
			this.groupBox6.Controls.Add(this.comboVADModel);
			this.groupBox6.Controls.Add(this.label26);
			resources.ApplyResources(this.groupBox6, "groupBox6");
			this.groupBox6.Name = "groupBox6";
			this.groupBox6.TabStop = false;
			// 
			// numGenDelay
			// 
			resources.ApplyResources(this.numGenDelay, "numGenDelay");
			this.numGenDelay.Increment = new decimal(new int[] {
            100,
            0,
            0,
            0});
			this.numGenDelay.Maximum = new decimal(new int[] {
            10000,
            0,
            0,
            0});
			this.numGenDelay.Name = "numGenDelay";
			this.toolTip1.SetToolTip(this.numGenDelay, resources.GetString("numGenDelay.ToolTip"));
			this.numGenDelay.Value = new decimal(new int[] {
            2000,
            0,
            0,
            0});
			// 
			// label29
			// 
			resources.ApplyResources(this.label29, "label29");
			this.label29.Name = "label29";
			// 
			// numVadThreshold
			// 
			resources.ApplyResources(this.numVadThreshold, "numVadThreshold");
			this.numVadThreshold.DecimalPlaces = 2;
			this.numVadThreshold.Increment = new decimal(new int[] {
            5,
            0,
            0,
            131072});
			this.numVadThreshold.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.numVadThreshold.Name = "numVadThreshold";
			this.toolTip1.SetToolTip(this.numVadThreshold, resources.GetString("numVadThreshold.ToolTip"));
			this.numVadThreshold.Value = new decimal(new int[] {
            6,
            0,
            0,
            65536});
			// 
			// butVADDown
			// 
			resources.ApplyResources(this.butVADDown, "butVADDown");
			this.butVADDown.Name = "butVADDown";
			this.toolTip1.SetToolTip(this.butVADDown, resources.GetString("butVADDown.ToolTip"));
			this.butVADDown.UseVisualStyleBackColor = true;
			this.butVADDown.Click += new System.EventHandler(this.ButDownloadVADModel_Click);
			// 
			// radioBasicVAD
			// 
			resources.ApplyResources(this.radioBasicVAD, "radioBasicVAD");
			this.radioBasicVAD.Checked = true;
			this.radioBasicVAD.Name = "radioBasicVAD";
			this.radioBasicVAD.TabStop = true;
			this.toolTip1.SetToolTip(this.radioBasicVAD, resources.GetString("radioBasicVAD.ToolTip"));
			this.radioBasicVAD.UseVisualStyleBackColor = true;
			// 
			// radioWhisperVAD
			// 
			resources.ApplyResources(this.radioWhisperVAD, "radioWhisperVAD");
			this.radioWhisperVAD.Name = "radioWhisperVAD";
			this.toolTip1.SetToolTip(this.radioWhisperVAD, resources.GetString("radioWhisperVAD.ToolTip"));
			this.radioWhisperVAD.UseVisualStyleBackColor = true;
			// 
			// label17
			// 
			resources.ApplyResources(this.label17, "label17");
			this.label17.Name = "label17";
			// 
			// comboVADModel
			// 
			resources.ApplyResources(this.comboVADModel, "comboVADModel");
			this.comboVADModel.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboVADModel.DropDownWidth = 440;
			this.comboVADModel.FormattingEnabled = true;
			this.comboVADModel.Name = "comboVADModel";
			this.toolTip1.SetToolTip(this.comboVADModel, resources.GetString("comboVADModel.ToolTip"));
			this.comboVADModel.DropDown += new System.EventHandler(this.ComboVADModel_DropDown);
			// 
			// label26
			// 
			resources.ApplyResources(this.label26, "label26");
			this.label26.Name = "label26";
			// 
			// groupBox5
			// 
			this.groupBox5.Controls.Add(this.checkDateTimeEnable);
			resources.ApplyResources(this.groupBox5, "groupBox5");
			this.groupBox5.Name = "groupBox5";
			this.groupBox5.TabStop = false;
			// 
			// checkDateTimeEnable
			// 
			resources.ApplyResources(this.checkDateTimeEnable, "checkDateTimeEnable");
			this.checkDateTimeEnable.Name = "checkDateTimeEnable";
			this.checkDateTimeEnable.UseVisualStyleBackColor = true;
			// 
			// groupBox4
			// 
			this.groupBox4.Controls.Add(this.textFileBasePath);
			this.groupBox4.Controls.Add(this.label22);
			this.groupBox4.Controls.Add(this.checkFileWriteEnable);
			this.groupBox4.Controls.Add(this.checkFileCreateEnable);
			this.groupBox4.Controls.Add(this.checkFileReadEnable);
			this.groupBox4.Controls.Add(this.checkFileListEnable);
			resources.ApplyResources(this.groupBox4, "groupBox4");
			this.groupBox4.Name = "groupBox4";
			this.groupBox4.TabStop = false;
			// 
			// textFileBasePath
			// 
			resources.ApplyResources(this.textFileBasePath, "textFileBasePath");
			this.textFileBasePath.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.Suggest;
			this.textFileBasePath.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.FileSystemDirectories;
			this.textFileBasePath.Name = "textFileBasePath";
			this.toolTip1.SetToolTip(this.textFileBasePath, resources.GetString("textFileBasePath.ToolTip"));
			// 
			// label22
			// 
			resources.ApplyResources(this.label22, "label22");
			this.label22.Name = "label22";
			// 
			// checkFileWriteEnable
			// 
			resources.ApplyResources(this.checkFileWriteEnable, "checkFileWriteEnable");
			this.checkFileWriteEnable.Name = "checkFileWriteEnable";
			this.toolTip1.SetToolTip(this.checkFileWriteEnable, resources.GetString("checkFileWriteEnable.ToolTip"));
			this.checkFileWriteEnable.UseVisualStyleBackColor = true;
			// 
			// checkFileCreateEnable
			// 
			resources.ApplyResources(this.checkFileCreateEnable, "checkFileCreateEnable");
			this.checkFileCreateEnable.Name = "checkFileCreateEnable";
			this.toolTip1.SetToolTip(this.checkFileCreateEnable, resources.GetString("checkFileCreateEnable.ToolTip"));
			this.checkFileCreateEnable.UseVisualStyleBackColor = true;
			// 
			// checkFileReadEnable
			// 
			resources.ApplyResources(this.checkFileReadEnable, "checkFileReadEnable");
			this.checkFileReadEnable.Name = "checkFileReadEnable";
			this.toolTip1.SetToolTip(this.checkFileReadEnable, resources.GetString("checkFileReadEnable.ToolTip"));
			this.checkFileReadEnable.UseVisualStyleBackColor = true;
			// 
			// checkFileListEnable
			// 
			resources.ApplyResources(this.checkFileListEnable, "checkFileListEnable");
			this.checkFileListEnable.Name = "checkFileListEnable";
			this.toolTip1.SetToolTip(this.checkFileListEnable, resources.GetString("checkFileListEnable.ToolTip"));
			this.checkFileListEnable.UseVisualStyleBackColor = true;
			// 
			// groupBox3
			// 
			this.groupBox3.Controls.Add(this.checkWebpageFetchEnable);
			resources.ApplyResources(this.groupBox3, "groupBox3");
			this.groupBox3.Name = "groupBox3";
			this.groupBox3.TabStop = false;
			// 
			// checkWebpageFetchEnable
			// 
			resources.ApplyResources(this.checkWebpageFetchEnable, "checkWebpageFetchEnable");
			this.checkWebpageFetchEnable.Name = "checkWebpageFetchEnable";
			this.checkWebpageFetchEnable.UseVisualStyleBackColor = true;
			// 
			// groupBox2
			// 
			this.groupBox2.Controls.Add(this.numGoogleResults);
			this.groupBox2.Controls.Add(this.textGoogleSearchID);
			this.groupBox2.Controls.Add(this.textGoogleApiKey);
			this.groupBox2.Controls.Add(this.label21);
			this.groupBox2.Controls.Add(this.checkGoogleEnable);
			this.groupBox2.Controls.Add(this.label20);
			this.groupBox2.Controls.Add(this.label19);
			resources.ApplyResources(this.groupBox2, "groupBox2");
			this.groupBox2.Name = "groupBox2";
			this.groupBox2.TabStop = false;
			// 
			// numGoogleResults
			// 
			resources.ApplyResources(this.numGoogleResults, "numGoogleResults");
			this.numGoogleResults.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.numGoogleResults.Name = "numGoogleResults";
			this.numGoogleResults.Value = new decimal(new int[] {
            5,
            0,
            0,
            0});
			// 
			// textGoogleSearchID
			// 
			resources.ApplyResources(this.textGoogleSearchID, "textGoogleSearchID");
			this.textGoogleSearchID.Name = "textGoogleSearchID";
			this.toolTip1.SetToolTip(this.textGoogleSearchID, resources.GetString("textGoogleSearchID.ToolTip"));
			// 
			// textGoogleApiKey
			// 
			resources.ApplyResources(this.textGoogleApiKey, "textGoogleApiKey");
			this.textGoogleApiKey.Name = "textGoogleApiKey";
			this.toolTip1.SetToolTip(this.textGoogleApiKey, resources.GetString("textGoogleApiKey.ToolTip"));
			// 
			// label21
			// 
			resources.ApplyResources(this.label21, "label21");
			this.label21.Name = "label21";
			// 
			// checkGoogleEnable
			// 
			resources.ApplyResources(this.checkGoogleEnable, "checkGoogleEnable");
			this.checkGoogleEnable.Name = "checkGoogleEnable";
			this.checkGoogleEnable.UseVisualStyleBackColor = true;
			// 
			// label20
			// 
			resources.ApplyResources(this.label20, "label20");
			this.label20.Name = "label20";
			// 
			// label19
			// 
			resources.ApplyResources(this.label19, "label19");
			this.label19.Name = "label19";
			// 
			// groupBox1
			// 
			this.groupBox1.Controls.Add(this.numWakeWordSimilarity);
			this.groupBox1.Controls.Add(this.numWhisperTemp);
			this.groupBox1.Controls.Add(this.numFreqThreshold);
			this.groupBox1.Controls.Add(this.textWakeWord);
			this.groupBox1.Controls.Add(this.label25);
			this.groupBox1.Controls.Add(this.label24);
			this.groupBox1.Controls.Add(this.label18);
			this.groupBox1.Controls.Add(this.comboSpeechDevice);
			this.groupBox1.Controls.Add(this.label16);
			this.groupBox1.Controls.Add(this.butWhispDown);
			this.groupBox1.Controls.Add(this.comboWhisperModel);
			this.groupBox1.Controls.Add(this.label15);
			this.groupBox1.Controls.Add(this.comboWhisperLanguage);
			this.groupBox1.Controls.Add(this.labelWhisperLanguage);
			this.groupBox1.Controls.Add(this.labelSpeechDevice);
			resources.ApplyResources(this.groupBox1, "groupBox1");
			this.groupBox1.Name = "groupBox1";
			this.groupBox1.TabStop = false;
			// 
			// numWakeWordSimilarity
			// 
			resources.ApplyResources(this.numWakeWordSimilarity, "numWakeWordSimilarity");
			this.numWakeWordSimilarity.DecimalPlaces = 1;
			this.numWakeWordSimilarity.Increment = new decimal(new int[] {
            1,
            0,
            0,
            65536});
			this.numWakeWordSimilarity.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.numWakeWordSimilarity.Name = "numWakeWordSimilarity";
			this.toolTip1.SetToolTip(this.numWakeWordSimilarity, resources.GetString("numWakeWordSimilarity.ToolTip"));
			this.numWakeWordSimilarity.Value = new decimal(new int[] {
            8,
            0,
            0,
            65536});
			// 
			// numWhisperTemp
			// 
			resources.ApplyResources(this.numWhisperTemp, "numWhisperTemp");
			this.numWhisperTemp.DecimalPlaces = 1;
			this.numWhisperTemp.Increment = new decimal(new int[] {
            1,
            0,
            0,
            65536});
			this.numWhisperTemp.Maximum = new decimal(new int[] {
            10,
            0,
            0,
            0});
			this.numWhisperTemp.Name = "numWhisperTemp";
			// 
			// numFreqThreshold
			// 
			resources.ApplyResources(this.numFreqThreshold, "numFreqThreshold");
			this.numFreqThreshold.Increment = new decimal(new int[] {
            10,
            0,
            0,
            0});
			this.numFreqThreshold.Maximum = new decimal(new int[] {
            300,
            0,
            0,
            0});
			this.numFreqThreshold.Name = "numFreqThreshold";
			this.toolTip1.SetToolTip(this.numFreqThreshold, resources.GetString("numFreqThreshold.ToolTip"));
			this.numFreqThreshold.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
			// 
			// textWakeWord
			// 
			resources.ApplyResources(this.textWakeWord, "textWakeWord");
			this.textWakeWord.Name = "textWakeWord";
			this.toolTip1.SetToolTip(this.textWakeWord, resources.GetString("textWakeWord.ToolTip"));
			// 
			// label25
			// 
			resources.ApplyResources(this.label25, "label25");
			this.label25.Name = "label25";
			// 
			// label24
			// 
			resources.ApplyResources(this.label24, "label24");
			this.label24.Name = "label24";
			// 
			// label18
			// 
			resources.ApplyResources(this.label18, "label18");
			this.label18.Name = "label18";
			// 
			// comboSpeechDevice
			//
			resources.ApplyResources(this.comboSpeechDevice, "comboSpeechDevice");
			this.comboSpeechDevice.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboSpeechDevice.DropDownWidth = 320;
			this.comboSpeechDevice.FormattingEnabled = true;
			this.comboSpeechDevice.Items.AddRange(new object[] {
            resources.GetString("comboSpeechDevice.Items")});
			this.comboSpeechDevice.Name = "comboSpeechDevice";
			this.toolTip1.SetToolTip(this.comboSpeechDevice, resources.GetString("comboSpeechDevice.ToolTip"));
			//
			// labelSpeechDevice
			//
			resources.ApplyResources(this.labelSpeechDevice, "labelSpeechDevice");
			this.labelSpeechDevice.Name = "labelSpeechDevice";
			//
			// label16
			// 
			resources.ApplyResources(this.label16, "label16");
			this.label16.Name = "label16";
			// 
			// butWhispDown
			// 
			resources.ApplyResources(this.butWhispDown, "butWhispDown");
			this.butWhispDown.Name = "butWhispDown";
			this.butWhispDown.UseVisualStyleBackColor = true;
			this.butWhispDown.Click += new System.EventHandler(this.ButWhispDown_Click);
			// 
			// labelWhisperLanguage
			//
			resources.ApplyResources(this.labelWhisperLanguage, "labelWhisperLanguage");
			this.labelWhisperLanguage.Name = "labelWhisperLanguage";
			//
			// comboWhisperLanguage
			//
			resources.ApplyResources(this.comboWhisperLanguage, "comboWhisperLanguage");
			this.comboWhisperLanguage.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboWhisperLanguage.DropDownWidth = 230;
			this.comboWhisperLanguage.FormattingEnabled = true;
			this.comboWhisperLanguage.Items.AddRange(new object[] {
            resources.GetString("comboWhisperLanguage.Items")});
			this.comboWhisperLanguage.Name = "comboWhisperLanguage";
			this.toolTip1.SetToolTip(this.comboWhisperLanguage, resources.GetString("comboWhisperLanguage.ToolTip"));
			//
			// comboWhisperModel
			// 
			resources.ApplyResources(this.comboWhisperModel, "comboWhisperModel");
			this.comboWhisperModel.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboWhisperModel.DropDownWidth = 440;
			this.comboWhisperModel.FormattingEnabled = true;
			this.toolTip1.SetToolTip(this.comboWhisperModel, resources.GetString("comboWhisperModel.ToolTip"));
			this.comboWhisperModel.Name = "comboWhisperModel";
			this.comboWhisperModel.SelectedIndexChanged += new System.EventHandler(this.ComboWhisperModel_SelectedIndexChanged);
			this.comboWhisperModel.DropDown += new System.EventHandler(this.ComboWhisperModel_DropDown);
			// 
			// label15
			// 
			resources.ApplyResources(this.label15, "label15");
			this.label15.Name = "label15";
			// 
			// groupCPUParams
			// 
			this.groupCPUParams.Controls.Add(this.numThreadsBatch);
			this.groupCPUParams.Controls.Add(this.label14);
			this.groupCPUParams.Controls.Add(this.numThreads);
			this.groupCPUParams.Controls.Add(this.label2);
			resources.ApplyResources(this.groupCPUParams, "groupCPUParams");
			this.groupCPUParams.Name = "groupCPUParams";
			this.groupCPUParams.TabStop = false;
			this.toolTip1.SetToolTip(this.groupCPUParams, resources.GetString("groupCPUParams.ToolTip"));
			// 
			// numThreadsBatch
			// 
			resources.ApplyResources(this.numThreadsBatch, "numThreadsBatch");
			this.numThreadsBatch.Maximum = new decimal(new int[] {
            512,
            0,
            0,
            0});
			this.numThreadsBatch.Name = "numThreadsBatch";
			this.toolTip1.SetToolTip(this.numThreadsBatch, resources.GetString("numThreadsBatch.ToolTip"));
			this.numThreadsBatch.Value = new decimal(new int[] {
            8,
            0,
            0,
            0});
			// 
			// label14
			// 
			resources.ApplyResources(this.label14, "label14");
			this.label14.Name = "label14";
			// 
			// numThreads
			// 
			resources.ApplyResources(this.numThreads, "numThreads");
			this.numThreads.Maximum = new decimal(new int[] {
            512,
            0,
            0,
            0});
			this.numThreads.Name = "numThreads";
			this.toolTip1.SetToolTip(this.numThreads, resources.GetString("numThreads.ToolTip"));
			this.numThreads.Value = new decimal(new int[] {
            8,
            0,
            0,
            0});
			// 
			// label2
			// 
			resources.ApplyResources(this.label2, "label2");
			this.label2.Name = "label2";
			// 
			// groupPerformance
			// 
			this.groupPerformance.Controls.Add(this.checkOffloadOP);
			this.groupPerformance.Controls.Add(this.checkOffloadKQV);
			this.groupPerformance.Controls.Add(this.numMtpDraftTokens);
			this.groupPerformance.Controls.Add(this.label55);
			this.groupPerformance.Controls.Add(this.comboNUMAStrat);
			this.groupPerformance.Controls.Add(this.checkFlashAttn);
			this.groupPerformance.Controls.Add(this.checkMLock);
			this.groupPerformance.Controls.Add(this.checkMMap);
			this.groupPerformance.Controls.Add(this.label12);
			resources.ApplyResources(this.groupPerformance, "groupPerformance");
			this.groupPerformance.Name = "groupPerformance";
			this.groupPerformance.TabStop = false;
			// 
			// checkOffloadOP
			// 
			resources.ApplyResources(this.checkOffloadOP, "checkOffloadOP");
			this.checkOffloadOP.Checked = true;
			this.checkOffloadOP.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkOffloadOP.Name = "checkOffloadOP";
			this.toolTip1.SetToolTip(this.checkOffloadOP, resources.GetString("checkOffloadOP.ToolTip"));
			this.checkOffloadOP.UseVisualStyleBackColor = true;
			// 
			// checkOffloadKQV
			// 
			resources.ApplyResources(this.checkOffloadKQV, "checkOffloadKQV");
			this.checkOffloadKQV.Checked = true;
			this.checkOffloadKQV.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkOffloadKQV.Name = "checkOffloadKQV";
			this.toolTip1.SetToolTip(this.checkOffloadKQV, resources.GetString("checkOffloadKQV.ToolTip"));
			this.checkOffloadKQV.UseVisualStyleBackColor = true;
			// 
			// numMtpDraftTokens
			// 
			resources.ApplyResources(this.numMtpDraftTokens, "numMtpDraftTokens");
			this.numMtpDraftTokens.Maximum = new decimal(new int[] {
            62,
            0,
            0,
            0});
			this.numMtpDraftTokens.Name = "numMtpDraftTokens";
			this.toolTip1.SetToolTip(this.numMtpDraftTokens, resources.GetString("numMtpDraftTokens.ToolTip"));
			// 
			// label55
			// 
			resources.ApplyResources(this.label55, "label55");
			this.label55.Name = "label55";
			// 
			// comboNUMAStrat
			// 
			resources.ApplyResources(this.comboNUMAStrat, "comboNUMAStrat");
			this.comboNUMAStrat.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboNUMAStrat.FormattingEnabled = true;
			this.comboNUMAStrat.Items.AddRange(new object[] {
            resources.GetString("comboNUMAStrat.Items"),
            resources.GetString("comboNUMAStrat.Items1"),
            resources.GetString("comboNUMAStrat.Items2"),
            resources.GetString("comboNUMAStrat.Items3"),
            resources.GetString("comboNUMAStrat.Items4"),
            resources.GetString("comboNUMAStrat.Items5")});
			this.comboNUMAStrat.Name = "comboNUMAStrat";
			this.toolTip1.SetToolTip(this.comboNUMAStrat, resources.GetString("comboNUMAStrat.ToolTip"));
			// 
			// checkFlashAttn
			// 
			resources.ApplyResources(this.checkFlashAttn, "checkFlashAttn");
			this.checkFlashAttn.Checked = true;
			this.checkFlashAttn.CheckState = System.Windows.Forms.CheckState.Indeterminate;
			this.checkFlashAttn.Name = "checkFlashAttn";
			this.checkFlashAttn.ThreeState = true;
			this.toolTip1.SetToolTip(this.checkFlashAttn, resources.GetString("checkFlashAttn.ToolTip"));
			this.checkFlashAttn.UseVisualStyleBackColor = true;
			// 
			// checkMLock
			// 
			resources.ApplyResources(this.checkMLock, "checkMLock");
			this.checkMLock.Name = "checkMLock";
			this.toolTip1.SetToolTip(this.checkMLock, resources.GetString("checkMLock.ToolTip"));
			this.checkMLock.UseVisualStyleBackColor = true;
			// 
			// checkMMap
			// 
			resources.ApplyResources(this.checkMMap, "checkMMap");
			this.checkMMap.Name = "checkMMap";
			this.toolTip1.SetToolTip(this.checkMMap, resources.GetString("checkMMap.ToolTip"));
			this.checkMMap.UseVisualStyleBackColor = true;
			// 
			// label12
			// 
			resources.ApplyResources(this.label12, "label12");
			this.label12.Name = "label12";
			// 
			// groupCommon
			// 
			this.groupCommon.Controls.Add(this.numGPULayers);
			this.groupCommon.Controls.Add(this.numNGen);
			this.groupCommon.Controls.Add(this.label10);
			this.groupCommon.Controls.Add(this.label4);
			resources.ApplyResources(this.groupCommon, "groupCommon");
			this.groupCommon.Name = "groupCommon";
			this.groupCommon.TabStop = false;
			// 
			// numGPULayers
			// 
			resources.ApplyResources(this.numGPULayers, "numGPULayers");
			this.numGPULayers.Maximum = new decimal(new int[] {
            1024,
            0,
            0,
            0});
			this.numGPULayers.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            -2147483648});
			this.numGPULayers.Name = "numGPULayers";
			this.toolTip1.SetToolTip(this.numGPULayers, resources.GetString("numGPULayers.ToolTip"));
			this.numGPULayers.Value = new decimal(new int[] {
            1,
            0,
            0,
            -2147483648});
			// 
			// numNGen
			// 
			resources.ApplyResources(this.numNGen, "numNGen");
			this.numNGen.Maximum = new decimal(new int[] {
            131072,
            0,
            0,
            0});
			this.numNGen.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            -2147483648});
			this.numNGen.Name = "numNGen";
			this.toolTip1.SetToolTip(this.numNGen, resources.GetString("numNGen.ToolTip"));
			this.numNGen.Value = new decimal(new int[] {
            1,
            0,
            0,
            -2147483648});
			// 
			// label10
			// 
			resources.ApplyResources(this.label10, "label10");
			this.label10.Name = "label10";
			// 
			// label4
			// 
			resources.ApplyResources(this.label4, "label4");
			this.label4.Name = "label4";
			// 
			// label3
			// 
			resources.ApplyResources(this.label3, "label3");
			this.label3.Name = "label3";
			// 
			// butBrowse
			// 
			resources.ApplyResources(this.butBrowse, "butBrowse");
			this.butBrowse.Name = "butBrowse";
			this.butBrowse.UseVisualStyleBackColor = true;
			this.butBrowse.Click += new System.EventHandler(this.ButBrowse_Click);
			// 
			// butApply
			// 
			resources.ApplyResources(this.butApply, "butApply");
			this.butApply.Name = "butApply";
			this.butApply.UseVisualStyleBackColor = true;
			this.butApply.Click += new System.EventHandler(this.ButApply_Click);
			// 
			// label1
			// 
			resources.ApplyResources(this.label1, "label1");
			this.label1.Name = "label1";
			// 
			// textSystemPrompt
			// 
			resources.ApplyResources(this.textSystemPrompt, "textSystemPrompt");
			this.textSystemPrompt.Name = "textSystemPrompt";
			this.toolTip1.SetToolTip(this.textSystemPrompt, resources.GetString("textSystemPrompt.ToolTip"));
			// 
			// tabPageModels
			// 
			this.tabPageModels.Controls.Add(this.splitContainer2);
			resources.ApplyResources(this.tabPageModels, "tabPageModels");
			this.tabPageModels.Name = "tabPageModels";
			this.tabPageModels.UseVisualStyleBackColor = true;
			// 
			// tabPageHuggingFace
			// 
			this.tabPageHuggingFace.Controls.Add(this.butDownload);
			this.tabPageHuggingFace.Controls.Add(this.label13);
			this.tabPageHuggingFace.Controls.Add(this.butSearch);
			this.tabPageHuggingFace.Controls.Add(this.textSearchTerm);
			this.tabPageHuggingFace.Controls.Add(this.progressBar1);
			this.tabPageHuggingFace.Controls.Add(this.comboHugType);
			this.tabPageHuggingFace.Controls.Add(this.splitContainer3);
			resources.ApplyResources(this.tabPageHuggingFace, "tabPageHuggingFace");
			this.tabPageHuggingFace.Name = "tabPageHuggingFace";
			this.tabPageHuggingFace.UseVisualStyleBackColor = true;
			// 
			// statusStrip1
			// 
			this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripStatusLabel1,
            this.labelTokens,
            this.labelTPS,
            this.labelPreGen,
            this.labelStatusMsg});
			this.statusStrip1.LayoutStyle = System.Windows.Forms.ToolStripLayoutStyle.HorizontalStackWithOverflow;
			resources.ApplyResources(this.statusStrip1, "statusStrip1");
			this.statusStrip1.Name = "statusStrip1";
			// 
			// toolStripStatusLabel1
			// 
			this.toolStripStatusLabel1.Name = "toolStripStatusLabel1";
			resources.ApplyResources(this.toolStripStatusLabel1, "toolStripStatusLabel1");
			// 
			// labelTokens
			// 
			this.labelTokens.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left;
			this.labelTokens.BorderStyle = System.Windows.Forms.Border3DStyle.Etched;
			this.labelTokens.Name = "labelTokens";
			resources.ApplyResources(this.labelTokens, "labelTokens");
			// 
			// labelTPS
			// 
			this.labelTPS.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left;
			this.labelTPS.BorderStyle = System.Windows.Forms.Border3DStyle.Etched;
			this.labelTPS.Name = "labelTPS";
			resources.ApplyResources(this.labelTPS, "labelTPS");
			// 
			// labelPreGen
			// 
			this.labelPreGen.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left;
			this.labelPreGen.BorderStyle = System.Windows.Forms.Border3DStyle.Etched;
			this.labelPreGen.Name = "labelPreGen";
			resources.ApplyResources(this.labelPreGen, "labelPreGen");
			// 
			// labelStatusMsg
			// 
			resources.ApplyResources(this.labelStatusMsg, "labelStatusMsg");
			this.labelStatusMsg.Name = "labelStatusMsg";
			this.labelStatusMsg.Spring = true;
			// 
			// toolTip1
			// 
			this.toolTip1.AutoPopDelay = 30000;
			this.toolTip1.InitialDelay = 500;
			this.toolTip1.ReshowDelay = 0;
			this.toolTip1.UseAnimation = false;
			this.toolTip1.UseFading = false;
			// 
			// menuStrip1
			// 
			this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.chatToolStripMenuItem,
            this.viewToolStripMenuItem});
			resources.ApplyResources(this.menuStrip1, "menuStrip1");
			this.menuStrip1.Name = "menuStrip1";
			// 
			// chatToolStripMenuItem
			// 
			this.chatToolStripMenuItem.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.chatToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.compactReasoningToolStripMenuItem,
            this.exportChatToolStripMenuItem,
            this.restoreChatToolStripMenuItem});
			this.chatToolStripMenuItem.Name = "chatToolStripMenuItem";
			resources.ApplyResources(this.chatToolStripMenuItem, "chatToolStripMenuItem");
			this.chatToolStripMenuItem.DropDownOpening += new System.EventHandler(this.ChatToolStripMenuItem_DropDownOpening);
			// 
			// compactReasoningToolStripMenuItem
			// 
			this.compactReasoningToolStripMenuItem.Name = "compactReasoningToolStripMenuItem";
			resources.ApplyResources(this.compactReasoningToolStripMenuItem, "compactReasoningToolStripMenuItem");
			this.compactReasoningToolStripMenuItem.Click += new System.EventHandler(this.CompactReasoning_Click);
			// 
			// exportChatToolStripMenuItem
			// 
			this.exportChatToolStripMenuItem.Name = "exportChatToolStripMenuItem";
			resources.ApplyResources(this.exportChatToolStripMenuItem, "exportChatToolStripMenuItem");
			this.exportChatToolStripMenuItem.Click += new System.EventHandler(this.ExportChat_Click);
			// 
			// restoreChatToolStripMenuItem
			// 
			this.restoreChatToolStripMenuItem.Name = "restoreChatToolStripMenuItem";
			resources.ApplyResources(this.restoreChatToolStripMenuItem, "restoreChatToolStripMenuItem");
			this.restoreChatToolStripMenuItem.Click += new System.EventHandler(this.RestoreChat_Click);
			// 
			// viewToolStripMenuItem
			// 
			this.viewToolStripMenuItem.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.viewToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.chatBoxToolStripMenuItem,
            this.inputBoxToolStripMenuItem,
            this.checkAutoScroll,
            this.checkStream,
            this.checkMarkdown});
			this.viewToolStripMenuItem.Name = "viewToolStripMenuItem";
			resources.ApplyResources(this.viewToolStripMenuItem, "viewToolStripMenuItem");
			// 
			// chatBoxToolStripMenuItem
			// 
			this.chatBoxToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.chatWordWrapToolStripMenuItem,
            this.chatFontSizeToolStripMenuItem});
			this.chatBoxToolStripMenuItem.Name = "chatBoxToolStripMenuItem";
			resources.ApplyResources(this.chatBoxToolStripMenuItem, "chatBoxToolStripMenuItem");
			// 
			// chatWordWrapToolStripMenuItem
			// 
			this.chatWordWrapToolStripMenuItem.CheckOnClick = true;
			this.chatWordWrapToolStripMenuItem.Name = "chatWordWrapToolStripMenuItem";
			resources.ApplyResources(this.chatWordWrapToolStripMenuItem, "chatWordWrapToolStripMenuItem");
			this.chatWordWrapToolStripMenuItem.Click += new System.EventHandler(this.ChatWordWrapToolStripMenuItem_Click);
			// 
			// chatFontSizeToolStripMenuItem
			// 
			this.chatFontSizeToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripComboChatFontSize});
			this.chatFontSizeToolStripMenuItem.Name = "chatFontSizeToolStripMenuItem";
			resources.ApplyResources(this.chatFontSizeToolStripMenuItem, "chatFontSizeToolStripMenuItem");
			// 
			// toolStripComboChatFontSize
			// 
			this.toolStripComboChatFontSize.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.toolStripComboChatFontSize.Items.AddRange(new object[] {
            resources.GetString("toolStripComboChatFontSize.Items"),
            resources.GetString("toolStripComboChatFontSize.Items1"),
            resources.GetString("toolStripComboChatFontSize.Items2"),
            resources.GetString("toolStripComboChatFontSize.Items3"),
            resources.GetString("toolStripComboChatFontSize.Items4"),
            resources.GetString("toolStripComboChatFontSize.Items5"),
            resources.GetString("toolStripComboChatFontSize.Items6"),
            resources.GetString("toolStripComboChatFontSize.Items7"),
            resources.GetString("toolStripComboChatFontSize.Items8"),
            resources.GetString("toolStripComboChatFontSize.Items9"),
            resources.GetString("toolStripComboChatFontSize.Items10")});
			resources.ApplyResources(this.toolStripComboChatFontSize, "toolStripComboChatFontSize");
			this.toolStripComboChatFontSize.Name = "toolStripComboChatFontSize";
			// 
			// inputBoxToolStripMenuItem
			// 
			this.inputBoxToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.inputWordWrapToolStripMenuItem,
            this.inputFontSizeToolStripMenuItem});
			this.inputBoxToolStripMenuItem.Name = "inputBoxToolStripMenuItem";
			resources.ApplyResources(this.inputBoxToolStripMenuItem, "inputBoxToolStripMenuItem");
			// 
			// inputWordWrapToolStripMenuItem
			// 
			this.inputWordWrapToolStripMenuItem.CheckOnClick = true;
			this.inputWordWrapToolStripMenuItem.Name = "inputWordWrapToolStripMenuItem";
			resources.ApplyResources(this.inputWordWrapToolStripMenuItem, "inputWordWrapToolStripMenuItem");
			this.inputWordWrapToolStripMenuItem.Click += new System.EventHandler(this.WordWrapToolStripMenuItem_Click);
			// 
			// inputFontSizeToolStripMenuItem
			// 
			this.inputFontSizeToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripComboInputFontSize});
			this.inputFontSizeToolStripMenuItem.Name = "inputFontSizeToolStripMenuItem";
			resources.ApplyResources(this.inputFontSizeToolStripMenuItem, "inputFontSizeToolStripMenuItem");
			// 
			// toolStripComboInputFontSize
			// 
			this.toolStripComboInputFontSize.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.toolStripComboInputFontSize.Items.AddRange(new object[] {
            resources.GetString("toolStripComboInputFontSize.Items"),
            resources.GetString("toolStripComboInputFontSize.Items1"),
            resources.GetString("toolStripComboInputFontSize.Items2"),
            resources.GetString("toolStripComboInputFontSize.Items3"),
            resources.GetString("toolStripComboInputFontSize.Items4"),
            resources.GetString("toolStripComboInputFontSize.Items5"),
            resources.GetString("toolStripComboInputFontSize.Items6"),
            resources.GetString("toolStripComboInputFontSize.Items7"),
            resources.GetString("toolStripComboInputFontSize.Items8"),
            resources.GetString("toolStripComboInputFontSize.Items9"),
            resources.GetString("toolStripComboInputFontSize.Items10"),
            resources.GetString("toolStripComboInputFontSize.Items11")});
			resources.ApplyResources(this.toolStripComboInputFontSize, "toolStripComboInputFontSize");
			this.toolStripComboInputFontSize.Name = "toolStripComboInputFontSize";
			// 
			// checkAutoScroll
			// 
			this.checkAutoScroll.Checked = true;
			this.checkAutoScroll.CheckOnClick = true;
			this.checkAutoScroll.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkAutoScroll.Name = "checkAutoScroll";
			resources.ApplyResources(this.checkAutoScroll, "checkAutoScroll");
			this.checkAutoScroll.CheckedChanged += new System.EventHandler(this.CheckAutoScroll_CheckedChanged);
			// 
			// checkStream
			// 
			this.checkStream.Checked = true;
			this.checkStream.CheckOnClick = true;
			this.checkStream.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkStream.Name = "checkStream";
			resources.ApplyResources(this.checkStream, "checkStream");
			// 
			// checkMarkdown
			// 
			this.checkMarkdown.Checked = true;
			this.checkMarkdown.CheckOnClick = true;
			this.checkMarkdown.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkMarkdown.Name = "checkMarkdown";
			resources.ApplyResources(this.checkMarkdown, "checkMarkdown");
			this.checkMarkdown.CheckedChanged += new System.EventHandler(this.CheckMarkdown_CheckedChanged);
			// 
			// openFileDialog1
			// 
			resources.ApplyResources(this.openFileDialog1, "openFileDialog1");
			// 
			// openDraftModelDialog
			// 
			resources.ApplyResources(this.openDraftModelDialog, "openDraftModelDialog");
			this.openDraftModelDialog.RestoreDirectory = true;
			// 
			// saveFileDialog1
			// 
			resources.ApplyResources(this.saveFileDialog1, "saveFileDialog1");
			// 
			// openChatDialog
			// 
			this.openChatDialog.DefaultExt = "lmchat";
			resources.ApplyResources(this.openChatDialog, "openChatDialog");
			this.openChatDialog.RestoreDirectory = true;
			// 
			// saveChatDialog
			// 
			this.saveChatDialog.DefaultExt = "lmchat";
			this.saveChatDialog.FileName = "Chat";
			resources.ApplyResources(this.saveChatDialog, "saveChatDialog");
			this.saveChatDialog.RestoreDirectory = true;
			// 
			// label37
			// 
			resources.ApplyResources(this.label37, "label37");
			this.label37.Name = "label37";
			// 
			// comboSlotsEditLocalDevices
			// 
			this.comboSlotsEditLocalDevices.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.comboSlotsEditLocalDevices.FormattingEnabled = true;
			this.comboSlotsEditLocalDevices.Items.AddRange(new object[] {
            resources.GetString("comboSlotsEditLocalDevices.Items"),
            resources.GetString("comboSlotsEditLocalDevices.Items1"),
            resources.GetString("comboSlotsEditLocalDevices.Items2")});
			resources.ApplyResources(this.comboSlotsEditLocalDevices, "comboSlotsEditLocalDevices");
			this.comboSlotsEditLocalDevices.Name = "comboSlotsEditLocalDevices";
			this.toolTip1.SetToolTip(this.comboSlotsEditLocalDevices, resources.GetString("comboSlotsEditLocalDevices.ToolTip"));
			this.comboSlotsEditLocalDevices.SelectedIndexChanged += new System.EventHandler(this.ComboSlotsEditLocalDevices_SelectedIndexChanged);
			// 
			// Form1
			// 
			resources.ApplyResources(this, "$this");
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
			this.AutoValidate = System.Windows.Forms.AutoValidate.Disable;
			this.Controls.Add(this.statusStrip1);
			this.Controls.Add(this.menuStrip1);
			this.Controls.Add(this.tabControlMain);
			this.DoubleBuffered = true;
			this.KeyPreview = true;
			this.MainMenuStrip = this.menuStrip1;
			this.Name = "Form1";
			this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
			this.Load += new System.EventHandler(this.Form1_Load);
			this.ResizeBegin += new System.EventHandler(this.Form1_ResizeBegin);
			this.ResizeEnd += new System.EventHandler(this.Form1_ResizeEnd);
			this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.Form1_KeyDown);
			this.splitContainer1.Panel1.ResumeLayout(false);
			this.splitContainer1.Panel2.ResumeLayout(false);
			this.splitContainer1.Panel2.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
			this.splitContainer1.ResumeLayout(false);
			this.splitContainer2.Panel1.ResumeLayout(false);
			this.splitContainer2.Panel1.PerformLayout();
			this.splitContainer2.Panel2.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.splitContainer2)).EndInit();
			this.splitContainer2.ResumeLayout(false);
			this.tabControlModelStuff.ResumeLayout(false);
			this.tabPageModelSettings.ResumeLayout(false);
			this.tabPageModelSettings.PerformLayout();
			this.groupJinjaTmplModel.ResumeLayout(false);
			this.groupJinjaTmplModel.PerformLayout();
			this.groupAdvancedModel.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.numMinPModel)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numTopKModel)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numTopPModel)).EndInit();
			this.groupCommonModel.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.numCtxSizeModel)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numGPULayersModel)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numTempModel)).EndInit();
			this.groupDraftModel.ResumeLayout(false);
			this.groupDraftModel.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.numDraftTokensModel)).EndInit();
			this.tabPageMetadata.ResumeLayout(false);
			this.tabPageSlots.ResumeLayout(false);
			this.groupBoxSlotConfig.ResumeLayout(false);
			this.groupBoxSlotConfig.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.comboTabSlotSources)).EndInit();
			this.pageSlotLocal.ResumeLayout(false);
			this.pageSlotLocal.PerformLayout();
			this.flowSlotsEditLocalDevices.ResumeLayout(false);
			this.flowSlotsEditLocalDevices.PerformLayout();
			this.pageSlotApi.ResumeLayout(false);
			this.pageSlotApi.PerformLayout();
			this.pageSlotMcp.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.comboTabMcpTransport)).EndInit();
			this.pageMcpHttp.ResumeLayout(false);
			this.pageMcpHttp.PerformLayout();
			this.pageMcpStdio.ResumeLayout(false);
			this.pageMcpStdio.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.numMcpTimeout)).EndInit();
			this.splitContainer3.Panel1.ResumeLayout(false);
			this.splitContainer3.Panel2.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.splitContainer3)).EndInit();
			this.splitContainer3.ResumeLayout(false);
			this.contextHugFiles.ResumeLayout(false);
			this.tabControlMain.ResumeLayout(false);
			this.tabPageChat.ResumeLayout(false);
			this.tabPageChat.PerformLayout();
			this.tabPageSettings.ResumeLayout(false);
			this.tabPageSettings.PerformLayout();
			this.groupContext.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.numCtxSize)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numBatchSize)).EndInit();
			this.groupSampler.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.numTemp)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numRepPen)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numTopP)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numMinP)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numTopK)).EndInit();
			this.groupBox8.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.numCmdTimeout)).EndInit();
			this.groupBox7.ResumeLayout(false);
			this.groupBox7.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.numApiServerPort)).EndInit();
			this.groupBox6.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.numGenDelay)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numVadThreshold)).EndInit();
			this.groupBox5.ResumeLayout(false);
			this.groupBox4.ResumeLayout(false);
			this.groupBox4.PerformLayout();
			this.groupBox3.ResumeLayout(false);
			this.groupBox2.ResumeLayout(false);
			this.groupBox2.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.numGoogleResults)).EndInit();
			this.groupBox1.ResumeLayout(false);
			this.groupBox1.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.numWakeWordSimilarity)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numWhisperTemp)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numFreqThreshold)).EndInit();
			this.groupCPUParams.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.numThreadsBatch)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numThreads)).EndInit();
			this.groupPerformance.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.numMtpDraftTokens)).EndInit();
			this.groupCommon.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.numGPULayers)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.numNGen)).EndInit();
			this.tabPageModels.ResumeLayout(false);
			this.tabPageHuggingFace.ResumeLayout(false);
			this.tabPageHuggingFace.PerformLayout();
			this.statusStrip1.ResumeLayout(false);
			this.statusStrip1.PerformLayout();
			this.menuStrip1.ResumeLayout(false);
			this.menuStrip1.PerformLayout();
			this.ResumeLayout(false);
			this.PerformLayout();

		}

		#endregion
		internal System.Windows.Forms.TextBox textInput;
		private System.Windows.Forms.SplitContainer splitContainer1;
		internal System.Windows.Forms.Button butGen;
		private System.Windows.Forms.TabControl tabControlMain;
		private System.Windows.Forms.TabPage tabPageChat;
		private System.Windows.Forms.TabPage tabPageSettings;
		private System.Windows.Forms.NumericUpDown numThreads;
		private System.Windows.Forms.Label label2;
		private System.Windows.Forms.Label label1;
		private System.Windows.Forms.TextBox textSystemPrompt;
		internal System.Windows.Forms.Button butApply;
		private System.Windows.Forms.Button butBrowse;
		private System.Windows.Forms.TextBox textModelsDir;
		internal System.Windows.Forms.Button butReset;
		private System.Windows.Forms.NumericUpDown numRepPen;
		private System.Windows.Forms.Label label6;
		private System.Windows.Forms.NumericUpDown numTemp;
		private System.Windows.Forms.Label label7;
		private System.Windows.Forms.NumericUpDown numTopP;
		private System.Windows.Forms.Label label9;
		private System.Windows.Forms.NumericUpDown numTopK;
		private System.Windows.Forms.Label label8;
		private System.Windows.Forms.Label label3;
		private System.Windows.Forms.TabPage tabPageModels;
		internal System.Windows.Forms.ListView listViewModels;
		private System.Windows.Forms.ColumnHeader columnHeader1;
		private System.Windows.Forms.FolderBrowserDialog folderBrowserDialog1;
		private System.Windows.Forms.Button butLoadMain;
		private System.Windows.Forms.ColumnHeader columnHeader2;
		private System.Windows.Forms.NumericUpDown numNGen;
		private System.Windows.Forms.Label label4;
		private System.Windows.Forms.Label label5;
		private System.Windows.Forms.NumericUpDown numCtxSize;
		private System.Windows.Forms.StatusStrip statusStrip1;
		private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabel1;
		private System.Windows.Forms.Label label10;
		private System.Windows.Forms.NumericUpDown numGPULayers;
		private System.Windows.Forms.Label label11;
		private System.Windows.Forms.NumericUpDown numBatchSize;
		private System.Windows.Forms.Label label12;
		private System.Windows.Forms.ComboBox comboNUMAStrat;
		private System.Windows.Forms.Button butUnloadMain;
		internal System.Windows.Forms.ToolStripStatusLabel labelTokens;
		internal VirtualChatView panelChat;
		private System.Windows.Forms.CheckBox checkLoadAuto;
		private System.Windows.Forms.SplitContainer splitContainer2;
		private System.Windows.Forms.ListView listViewMeta;
		private System.Windows.Forms.ColumnHeader columnHeader3;
		private System.Windows.Forms.ColumnHeader columnHeader4;
		private System.Windows.Forms.GroupBox groupPerformance;
		private System.Windows.Forms.GroupBox groupCommon;
		internal System.Windows.Forms.ToolStripStatusLabel labelTPS;
		private System.Windows.Forms.Button butCodeBlock;
		private System.Windows.Forms.TabPage tabPageHuggingFace;
		private System.Windows.Forms.SplitContainer splitContainer3;
		private System.Windows.Forms.ComboBox comboHugType;
		private System.Windows.Forms.Button butSearch;
		private System.Windows.Forms.TextBox textSearchTerm;
		private System.Windows.Forms.Label label13;
		private System.Windows.Forms.ListView listViewHugSearch;
		private System.Windows.Forms.ListView listViewHugFiles;
		private System.Windows.Forms.ColumnHeader columnHeader5;
		private System.Windows.Forms.ColumnHeader columnHeader6;
		private System.Windows.Forms.ColumnHeader columnHeader7;
		private System.Windows.Forms.ColumnHeader columnHeader8;
		private System.Windows.Forms.ColumnHeader columnHeader10;
		private System.Windows.Forms.Button butDownload;
		private System.Windows.Forms.ColumnHeader columnHeader11;
		private System.Windows.Forms.ColumnHeader columnHeader12;
		private System.Windows.Forms.ColumnHeader columnHeader13;
		private System.Windows.Forms.ProgressBar progressBar1;
		private System.Windows.Forms.NumericUpDown numThreadsBatch;
		private System.Windows.Forms.Label label14;
		private System.Windows.Forms.GroupBox groupCPUParams;
		private System.Windows.Forms.ToolTip toolTip1;
		internal System.Windows.Forms.ToolStripStatusLabel labelPreGen;
		private System.Windows.Forms.CheckBox checkMLock;
		private System.Windows.Forms.CheckBox checkMMap;
		private System.Windows.Forms.GroupBox groupBox1;
		private System.Windows.Forms.ComboBox comboWhisperLanguage;
		private System.Windows.Forms.Label labelWhisperLanguage;
		private System.Windows.Forms.ComboBox comboWhisperModel;
		private System.Windows.Forms.Label label15;
		private System.Windows.Forms.Button butWhispDown;
		private System.Windows.Forms.Label label16;
		private System.Windows.Forms.TextBox textWakeWord;
		internal System.Windows.Forms.CheckBox checkVoiceInput;
		private System.Windows.Forms.ComboBox comboSpeechDevice;
		private System.Windows.Forms.Label labelSpeechDevice;
		private System.Windows.Forms.Label label18;
		private System.Windows.Forms.NumericUpDown numFreqThreshold;
		private System.Windows.Forms.Label label17;
		private System.Windows.Forms.NumericUpDown numVadThreshold;
		private System.Windows.Forms.CheckBox checkSpeak;
		private System.Windows.Forms.CheckBox checkFlashAttn;
		private System.Windows.Forms.GroupBox groupBox2;
		private System.Windows.Forms.Label label20;
		private System.Windows.Forms.Label label19;
		private System.Windows.Forms.TextBox textGoogleSearchID;
		private System.Windows.Forms.TextBox textGoogleApiKey;
		private System.Windows.Forms.CheckBox checkGoogleEnable;
		private System.Windows.Forms.GroupBox groupBox3;
		private System.Windows.Forms.CheckBox checkWebpageFetchEnable;
		private System.Windows.Forms.Label label21;
		private System.Windows.Forms.NumericUpDown numGoogleResults;
		private System.Windows.Forms.GroupBox groupBox4;
		private System.Windows.Forms.CheckBox checkFileListEnable;
		private System.Windows.Forms.CheckBox checkFileWriteEnable;
		private System.Windows.Forms.CheckBox checkFileCreateEnable;
		private System.Windows.Forms.CheckBox checkFileReadEnable;
		private System.Windows.Forms.Label label22;
		private System.Windows.Forms.TextBox textFileBasePath;
		private System.Windows.Forms.Label label23;
		private System.Windows.Forms.NumericUpDown numMinP;
		private System.Windows.Forms.Label label24;
		private System.Windows.Forms.NumericUpDown numWhisperTemp;
		private System.Windows.Forms.Label label25;
		private System.Windows.Forms.NumericUpDown numWakeWordSimilarity;
		private System.Windows.Forms.GroupBox groupBox5;
		private System.Windows.Forms.CheckBox checkDateTimeEnable;
		private System.Windows.Forms.GroupBox groupBox6;
		private System.Windows.Forms.Button butVADDown;
		private System.Windows.Forms.RadioButton radioBasicVAD;
		private System.Windows.Forms.RadioButton radioWhisperVAD;
		private System.Windows.Forms.ComboBox comboVADModel;
		private System.Windows.Forms.Label label26;
		private System.Windows.Forms.TabControl tabControlModelStuff;
		private System.Windows.Forms.TabPage tabPageMetadata;
		private System.Windows.Forms.TabPage tabPageModelSettings;
		private System.Windows.Forms.GroupBox groupAdvancedModel;
		private System.Windows.Forms.NumericUpDown numMinPModel;
		private System.Windows.Forms.NumericUpDown numTopKModel;
		private System.Windows.Forms.NumericUpDown numTopPModel;
		private System.Windows.Forms.Label label27;
		private System.Windows.Forms.CheckBox checkFlashAttnModel;
		private System.Windows.Forms.Label label31;
		private System.Windows.Forms.Label label32;
		private System.Windows.Forms.GroupBox groupCommonModel;
		private System.Windows.Forms.NumericUpDown numCtxSizeModel;
		private System.Windows.Forms.NumericUpDown numGPULayersModel;
		private System.Windows.Forms.NumericUpDown numTempModel;
		private System.Windows.Forms.Label label33;
		private System.Windows.Forms.Label label34;
		private System.Windows.Forms.Label label35;
		private System.Windows.Forms.Button butApplyModelSettings;
		private System.Windows.Forms.CheckBox checkOverrideSettings;
		private System.Windows.Forms.GroupBox groupBox7;
		private System.Windows.Forms.NumericUpDown numApiServerPort;
		private System.Windows.Forms.Label label28;
		private System.Windows.Forms.CheckBox checkApiServerEnable;
		private System.Windows.Forms.Label labelApiServerHost;
		private System.Windows.Forms.TextBox textApiServerHost;
		private System.Windows.Forms.Label labelApiServerToken;
		private System.Windows.Forms.TextBox textApiServerToken;
		private System.Windows.Forms.NumericUpDown numGenDelay;
		private System.Windows.Forms.Label label29;
		private System.Windows.Forms.ToolStripStatusLabel labelStatusMsg;
		internal System.Windows.Forms.CheckBox checkDialectic;
		private System.Windows.Forms.GroupBox groupJinjaTmplModel;
		private System.Windows.Forms.Label label30;
		private System.Windows.Forms.Button butBrowseJinjaTmplModel;
		private System.Windows.Forms.TextBox textJinjaTmplModel;
		private System.Windows.Forms.CheckBox checkOverrideJinjaModel;
		private System.Windows.Forms.OpenFileDialog openFileDialog1;
		private System.Windows.Forms.OpenFileDialog openDraftModelDialog;
		private System.Windows.Forms.GroupBox groupDraftModel;
		private System.Windows.Forms.TextBox textDraftModelPath;
		private System.Windows.Forms.Button butBrowseDraftModel;
		private System.Windows.Forms.Label labelDraftTokensModel;
		private System.Windows.Forms.NumericUpDown numDraftTokensModel;
		private System.Windows.Forms.GroupBox groupBox8;
		private System.Windows.Forms.CheckBox checkCMDEnable;
		private System.Windows.Forms.NumericUpDown numCmdTimeout;
		private System.Windows.Forms.Label label36;
		private System.Windows.Forms.Button butExtract;
		private System.Windows.Forms.SaveFileDialog saveFileDialog1;
		private System.Windows.Forms.TabPage tabPageSlots;
		private System.Windows.Forms.Button butSlotsRemove;
		private System.Windows.Forms.Button butSlotsSave;
		private System.Windows.Forms.Button butSlotsAdd;
		private System.Windows.Forms.ListView listViewSlots;
		private System.Windows.Forms.ColumnHeader columnSlotsName;
		private System.Windows.Forms.ColumnHeader columnSlotsSource;
		private System.Windows.Forms.ColumnHeader columnSlotsModel;
		private System.Windows.Forms.ColumnHeader columnSlotsState;
		private System.Windows.Forms.ColumnHeader columnSlotsUse;
		private System.Windows.Forms.TextBox textSlotsEditApiKey;
		private System.Windows.Forms.Label label49;
		private System.Windows.Forms.Label label48;
		private System.Windows.Forms.Label label47;
		private System.Windows.Forms.Label label46;
		private System.Windows.Forms.Label label44;
		private System.Windows.Forms.Label label43;
		private System.Windows.Forms.Label label42;
		private System.Windows.Forms.CheckBox checkSlotsEditServer;
		private System.Windows.Forms.CheckBox checkSlotsEditTool;
		private System.Windows.Forms.CheckBox checkSlotsEditDialectic;
		private System.Windows.Forms.CheckBox checkSlotsEditChat;
		private System.Windows.Forms.TextBox textSlotsEditApiToolName;
		private System.Windows.Forms.CheckBox checkSlotsEditStore;
		private System.Windows.Forms.ComboBox comboSlotsEditApiModel;
		private System.Windows.Forms.TextBox textSlotsEditSystemPrompt;
		private System.Windows.Forms.ComboBox comboSlotsEditSource;
		private System.Windows.Forms.TextBox textSlotsEditName;
		private System.Windows.Forms.GroupBox groupBoxSlotConfig;
		private System.Windows.Forms.Label label50;
		private System.Windows.Forms.Button butSlotsEditUseSelectedModel;
		private System.Windows.Forms.Button butLoadSlot;
		private System.Windows.Forms.Button butUnloadSlot;
		private System.Windows.Forms.Label label52;
		private System.Windows.Forms.Label label51;
		private System.Windows.Forms.ComboBox comboSlotEditReasonSummary;
		private System.Windows.Forms.Label labelSlotsEditApiMode;
		private System.Windows.Forms.ComboBox comboSlotsEditApiMode;
		private System.Windows.Forms.ComboBox comboSlotEditReasonEffort;
		private System.Windows.Forms.ComboBox comboVType;
		private System.Windows.Forms.Label label39;
		private System.Windows.Forms.ComboBox comboKType;
		private System.Windows.Forms.Label label38;
		private System.Windows.Forms.ComboBox comboSlotsEditLocalModel;
		private System.Windows.Forms.TextBox textSlotsEditMcpHeader;
		private System.Windows.Forms.Label label45;
		private System.Windows.Forms.TextBox textSlotsEditMcpUrl;
		private System.Windows.Forms.Label label41;
		private System.Windows.Forms.ComboBox comboSlotsEditMcpTransport;
		private System.Windows.Forms.Label label40;
		private System.Windows.Forms.TextBox textSlotsEditApiUrl;
		private System.Windows.Forms.Label label53;
		private System.Windows.Forms.Label labelSystemPromptModel;
		private System.Windows.Forms.TextBox textSystemPromptModel;
		private System.Windows.Forms.Label label54;
		private System.Windows.Forms.TextBox textSlotsEditLocalToolName;
		private System.Windows.Forms.CheckBox checkSlotsEditLocalOverride;
		private System.Windows.Forms.NumericUpDown numMtpDraftTokens;
		private System.Windows.Forms.Label label55;
		private System.Windows.Forms.ContextMenuStrip contextHugFiles;
		private System.Windows.Forms.ToolStripMenuItem copyURLToolStripMenuItem;
		private System.Windows.Forms.OpenFileDialog openChatDialog;
		private System.Windows.Forms.SaveFileDialog saveChatDialog;
		private System.Windows.Forms.MenuStrip menuStrip1;
		private System.Windows.Forms.ToolStripMenuItem chatToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem compactReasoningToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem exportChatToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem restoreChatToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem viewToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem checkAutoScroll;
		internal System.Windows.Forms.ToolStripMenuItem checkStream;
		internal System.Windows.Forms.ToolStripMenuItem checkMarkdown;
		private System.Windows.Forms.CheckBox checkSwaFull;
		private System.Windows.Forms.CheckBox checkOffloadKQV;
		private System.Windows.Forms.CheckBox checkOffloadOP;
		private System.Windows.Forms.CheckBox checkOffloadOPModel;
		private System.Windows.Forms.CheckBox checkOffloadKQVModel;
		private ComboTabControl comboTabSlotSources;
		private ComboTabPage pageSlotLocal;
		private ComboTabPage pageSlotApi;
		private ComboTabPage pageSlotMcp;
		private System.Windows.Forms.Label labelApiSystemPrompt;
		private System.Windows.Forms.TextBox textSlotsEditApiSystemPrompt;
		private LMStud.ComboTabControl comboTabMcpTransport;
		private LMStud.ComboTabPage pageMcpHttp;
		private LMStud.ComboTabPage pageMcpStdio;
		private System.Windows.Forms.Label labelMcpCommand;
		private System.Windows.Forms.TextBox textSlotsEditMcpCommand;
		private System.Windows.Forms.Label labelMcpDirectory;
		private System.Windows.Forms.TextBox textSlotsEditMcpDirectory;
		private System.Windows.Forms.Label labelMcpTimeout;
		private System.Windows.Forms.NumericUpDown numMcpTimeout;
		private System.Windows.Forms.Label labelMcpStatus;
		private System.Windows.Forms.Button butRefreshMcpTools;
		private System.Windows.Forms.Label labelMcpTools;
		private System.Windows.Forms.ListBox listMcpTools;
		private System.Windows.Forms.ToolStripMenuItem inputBoxToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem inputWordWrapToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem inputFontSizeToolStripMenuItem;
		private System.Windows.Forms.ToolStripComboBox toolStripComboInputFontSize;
		private System.Windows.Forms.ToolStripMenuItem chatFontSizeToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem chatWordWrapToolStripMenuItem;
		private System.Windows.Forms.ToolStripComboBox toolStripComboChatFontSize;
		private System.Windows.Forms.ToolStripMenuItem chatBoxToolStripMenuItem;
		private System.Windows.Forms.GroupBox groupContext;
		private System.Windows.Forms.GroupBox groupSampler;
		private System.Windows.Forms.FlowLayoutPanel flowSlotsEditLocalDevices;
		private System.Windows.Forms.ComboBox comboSlotsEditLocalDevices;
		private System.Windows.Forms.Label label37;
		private System.Windows.Forms.Label labelSlotsEditLocalDevicesEmpty;
	}
}
