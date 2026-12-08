namespace LMStud{
	partial class VirtualChatView{
		private System.ComponentModel.IContainer components = null;

		#region Component Designer generated code

		private void InitializeComponent(){
			this.components = new System.ComponentModel.Container();
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(VirtualChatView));
			this.chatScrollBar = new System.Windows.Forms.VScrollBar();
			this.chatMessageEditor = new System.Windows.Forms.RichTextBox();
			this.refreshTimer = new System.Windows.Forms.Timer(this.components);
			this.messageToolTip = new System.Windows.Forms.ToolTip(this.components);
			this.messageMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
			this.messageMenuSeparator = new System.Windows.Forms.ToolStripSeparator();
			this.copyMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.selectAllMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.reasoningMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.regenerateMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.editMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.deleteMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.applyMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.cancelMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.messageMenu.SuspendLayout();
			this.SuspendLayout();
			//
			// chatScrollBar
			//
			resources.ApplyResources(this.chatScrollBar, "chatScrollBar");
			this.chatScrollBar.Enabled = false;
			this.chatScrollBar.Name = "chatScrollBar";
			this.chatScrollBar.TabStop = false;
			this.chatScrollBar.Scroll += new System.Windows.Forms.ScrollEventHandler(this.VerticalBarOnScroll);
			this.chatScrollBar.MouseCaptureChanged += new System.EventHandler(this.VerticalBarOnMouseCaptureChanged);
			//
			// chatMessageEditor
			//
			resources.ApplyResources(this.chatMessageEditor, "chatMessageEditor");
			this.chatMessageEditor.BorderStyle = System.Windows.Forms.BorderStyle.None;
			this.chatMessageEditor.MaxLength = 2147483647;
			this.chatMessageEditor.Name = "chatMessageEditor";
			this.chatMessageEditor.ScrollBars = System.Windows.Forms.RichTextBoxScrollBars.Vertical;
			this.chatMessageEditor.Visible = false;
			this.chatMessageEditor.ContentsResized += new System.Windows.Forms.ContentsResizedEventHandler(this.EditorOnContentsResized);
			this.chatMessageEditor.KeyDown += new System.Windows.Forms.KeyEventHandler(this.EditorOnKeyDown);
			this.chatMessageEditor.LinkClicked += new System.Windows.Forms.LinkClickedEventHandler(this.EditorOnLinkClicked);
			//
			// refreshTimer
			//
			this.refreshTimer.Interval = 100;
			this.refreshTimer.Tick += new System.EventHandler(this.RefreshLayout);
			//
			// messageMenu
			//
			this.messageMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[]{
				this.copyMenuItem,
				this.selectAllMenuItem,
				this.messageMenuSeparator,
				this.reasoningMenuItem,
				this.regenerateMenuItem,
				this.editMenuItem,
				this.deleteMenuItem,
				this.applyMenuItem,
				this.cancelMenuItem
			});
			this.messageMenu.Name = "messageMenu";
			this.messageMenu.Opening += new System.ComponentModel.CancelEventHandler(this.MessageMenuOpening);
			//
			// messageMenuSeparator
			//
			this.messageMenuSeparator.Name = "messageMenuSeparator";
			//
			// copyMenuItem
			//
			resources.ApplyResources(this.copyMenuItem, "copyMenuItem");
			this.copyMenuItem.Name = "copyMenuItem";
			this.copyMenuItem.Click += new System.EventHandler(this.CopyMenuItemClick);
			//
			// selectAllMenuItem
			//
			resources.ApplyResources(this.selectAllMenuItem, "selectAllMenuItem");
			this.selectAllMenuItem.Name = "selectAllMenuItem";
			this.selectAllMenuItem.Click += new System.EventHandler(this.SelectAllMenuItemClick);
			//
			// reasoningMenuItem
			//
			resources.ApplyResources(this.reasoningMenuItem, "reasoningMenuItem");
			this.reasoningMenuItem.Name = "reasoningMenuItem";
			this.reasoningMenuItem.Tag = "Reasoning";
			this.reasoningMenuItem.Click += new System.EventHandler(this.MessageActionMenuItemClick);
			//
			// regenerateMenuItem
			//
			resources.ApplyResources(this.regenerateMenuItem, "regenerateMenuItem");
			this.regenerateMenuItem.Name = "regenerateMenuItem";
			this.regenerateMenuItem.Tag = "Regenerate";
			this.regenerateMenuItem.Click += new System.EventHandler(this.MessageActionMenuItemClick);
			//
			// editMenuItem
			//
			resources.ApplyResources(this.editMenuItem, "editMenuItem");
			this.editMenuItem.Name = "editMenuItem";
			this.editMenuItem.Tag = "Edit";
			this.editMenuItem.Click += new System.EventHandler(this.MessageActionMenuItemClick);
			//
			// deleteMenuItem
			//
			resources.ApplyResources(this.deleteMenuItem, "deleteMenuItem");
			this.deleteMenuItem.Name = "deleteMenuItem";
			this.deleteMenuItem.Tag = "Delete";
			this.deleteMenuItem.Click += new System.EventHandler(this.MessageActionMenuItemClick);
			//
			// applyMenuItem
			//
			resources.ApplyResources(this.applyMenuItem, "applyMenuItem");
			this.applyMenuItem.Name = "applyMenuItem";
			this.applyMenuItem.Tag = "Apply";
			this.applyMenuItem.Click += new System.EventHandler(this.MessageActionMenuItemClick);
			//
			// cancelMenuItem
			//
			resources.ApplyResources(this.cancelMenuItem, "cancelMenuItem");
			this.cancelMenuItem.Name = "cancelMenuItem";
			this.cancelMenuItem.Tag = "Cancel";
			this.cancelMenuItem.Click += new System.EventHandler(this.MessageActionMenuItemClick);
			//
			// VirtualChatView
			//
			resources.ApplyResources(this, "$this");
			this.AccessibleRole = System.Windows.Forms.AccessibleRole.Pane;
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
			this.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
			this.ContextMenuStrip = this.messageMenu;
			this.Controls.Add(this.chatScrollBar);
			this.Controls.Add(this.chatMessageEditor);
			this.Name = "VirtualChatView";
			this.messageMenu.ResumeLayout(false);
			this.ResumeLayout(false);
		}

		#endregion

		private System.Windows.Forms.VScrollBar chatScrollBar;
		private System.Windows.Forms.RichTextBox chatMessageEditor;
		private System.Windows.Forms.Timer refreshTimer;
		private System.Windows.Forms.ToolTip messageToolTip;
		private System.Windows.Forms.ContextMenuStrip messageMenu;
		private System.Windows.Forms.ToolStripSeparator messageMenuSeparator;
		private System.Windows.Forms.ToolStripMenuItem copyMenuItem;
		private System.Windows.Forms.ToolStripMenuItem selectAllMenuItem;
		private System.Windows.Forms.ToolStripMenuItem reasoningMenuItem;
		private System.Windows.Forms.ToolStripMenuItem regenerateMenuItem;
		private System.Windows.Forms.ToolStripMenuItem editMenuItem;
		private System.Windows.Forms.ToolStripMenuItem deleteMenuItem;
		private System.Windows.Forms.ToolStripMenuItem applyMenuItem;
		private System.Windows.Forms.ToolStripMenuItem cancelMenuItem;
	}
}
