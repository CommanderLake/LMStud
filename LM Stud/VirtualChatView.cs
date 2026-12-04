using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
namespace LMStud{
	[DesignerCategory("Code")]
	internal sealed partial class VirtualChatView : Control{
		private const int RowInset = 2;
		private const int BodyPadding = 5;
		private const int RowGap = 1;
		private const int RefreshInterval = 100;
		private const int ScrollBarLimit = 1000000000;
		private const int LayoutCacheSize = 48;
		private static readonly bool LimitLiveResizeRefreshRate = false;
		private static readonly ComponentResourceManager Resources = new ComponentResourceManager(typeof(VirtualChatView));
		private static readonly ChatMessageAction[] MessageActions ={ ChatMessageAction.Regenerate, ChatMessageAction.Edit, ChatMessageAction.Delete };
		private static readonly ChatMessageAction[] EditActions ={ ChatMessageAction.Apply, ChatMessageAction.Cancel, ChatMessageAction.Delete };
		private readonly Dictionary<ChatMessageAction, Image> _actionIcons = new Dictionary<ChatMessageAction, Image>();
		private readonly Font _defaultTextFont = (Font)Resources.GetObject("ChatFont");
		private readonly RichTextBox _editor;
		private readonly Font _editorFont = (Font)Resources.GetObject("EditorFont");
		private readonly ChatHeightIndex _heights = new ChatHeightIndex();
		private readonly List<HScrollBar> _horizontalBars = new List<HScrollBar>();
		private readonly Dictionary<string, HashSet<ChatMessage>> _imageRows = new Dictionary<string, HashSet<ChatMessage>>(StringComparer.OrdinalIgnoreCase);
		private readonly Dictionary<ChatMessage, RowLayout> _layouts = new Dictionary<ChatMessage, RowLayout>();
		private readonly List<ChatMessage> _messages = new List<ChatMessage>();
		private readonly LinkedList<ChatMessage> _recentLayouts = new LinkedList<ChatMessage>();
		private readonly Timer _refreshTimer;
		private readonly Font _roleFont = (Font)Resources.GetObject("RoleFont");
		private readonly string _thinkText = Resources.GetString("Reasoning");
		private readonly VScrollBar _verticalBar;
		private long _barMaximum;
		private int _barRange;
		private int _editorContentHeight;
		private bool _followTail = true;
		private bool _generating;
		private MarkdownImageLoader _images;
		private int _layoutVersion;
		private int _layoutWidth;
		private GdiMarkdownRenderer _measurementRenderer;
		private int _measureNext;
		private bool _preparingViewport;
		private BufferedGraphicsContext _resizeBuffer;
		private BufferedGraphics _resizeFrame;
		private Rectangle _resizeFrameBounds;
		private bool _resizingViewport;
		private Font _textFont;
		private bool _thumbTracking;
		private int _viewWidth;
		private bool _wordWrap = true;
		public VirtualChatView(){
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Selectable, true);
			TabStop = true;
			AccessibleName = Resources.GetString("Transcript");
			AccessibleRole = AccessibleRole.Pane;
			_verticalBar = new VScrollBar{ Name = "chatScrollBar", TabStop = false, Enabled = false };
			_verticalBar.Scroll += VerticalBarOnScroll;
			_verticalBar.MouseCaptureChanged += (sender, e) => {
				if(!_thumbTracking || _verticalBar.Capture) return;
				_thumbTracking = false;
				QueueRefresh();
			};
			Controls.Add(_verticalBar);
			_editor = new RichTextBox{
				Name = "chatMessageEditor",
				AccessibleName = ActionText(ChatMessageAction.Edit),
				Visible = false,
				BorderStyle = BorderStyle.None,
				Font = _editorFont ?? _defaultTextFont,
				ScrollBars = RichTextBoxScrollBars.Vertical,
				MaxLength = int.MaxValue
			};
			_editor.ContentsResized += (sender, e) => {
				if(EditingMessage == null) return;
				_editorContentHeight = e.NewRectangle.Height;
				QueueRefresh();
			};
			_editor.KeyDown += EditorOnKeyDown;
			_editor.LinkClicked += (sender, e) => OpenLink(e.LinkText, false);
			Controls.Add(_editor);
			_refreshTimer = new Timer{ Interval = RefreshInterval };
			_refreshTimer.Tick += RefreshLayout;
			_images = new MarkdownImageLoader(ImageLoaded);
			foreach(var action in MessageActions) _actionIcons.Add(action, (Image)Resources.GetObject(action + "Icon"));
			_actionIcons.Add(ChatMessageAction.Apply, (Image)Resources.GetObject("ApplyIcon"));
			_actionIcons.Add(ChatMessageAction.Cancel, (Image)Resources.GetObject("CancelIcon"));
			InitializeInput();
			ResizeViewport();
		}
		protected override CreateParams CreateParams{
			get{
				const int clientEdge = 0x0200;
				var parameters = base.CreateParams;
				parameters.ExStyle |= clientEdge;
				return parameters;
			}
		}
		internal IReadOnlyList<ChatMessage> Messages => _messages;
		internal ChatMessage EditingMessage{get; private set;}
		internal string EditorText => _editor.Text;
		internal long ScrollOffset{get; private set;}
		internal bool AutoScrollEnable{get; set;} = true;
		internal bool Generating{
			get => _generating;
			set{
				_generating = value;
				Invalidate();
			}
		}
		internal bool WordWrap{
			get => _wordWrap;
			set{
				if(_wordWrap == value) return;
				_wordWrap = value;
				_editor.WordWrap = value;
				_editor.ScrollBars = value ? RichTextBoxScrollBars.Vertical : RichTextBoxScrollBars.Both;
				Reflow();
			}
		}
		private Font TextFont => _textFont ?? _defaultTextFont ?? Font;
		private int ButtonSize => Math.Max(18, 24*DeviceDpi/96);
		private int HeaderHeight => Math.Max(ButtonSize, _roleFont.Height + 4) + 2;
		private int MinimumBodyHeight => Math.Max(18, TextFont.Height + BodyPadding*2);
		private int HorizontalBarHeight => SystemInformation.HorizontalScrollBarHeight;
		private int TextWidth => Math.Max(10, _layoutWidth - (RowInset + BodyPadding)*2);
		private int PageHeight => ClientSize.Height;
		private long MaximumOffset => Math.Max(0, _heights.Total - PageHeight);
		private bool FollowsTail => AutoScrollEnable && _followTail && EditingMessage == null && !_thumbTracking;
		private bool ResizeFrameNeedsRefresh => _resizeFrame == null || _resizeFrameBounds.Width != _viewWidth || _resizeFrameBounds.Height != PageHeight;
		internal event Action<ChatMessage, ChatMessageAction> MessageAction;
		internal void SetTextFontSize(int size){
			var previous = _textFont;
			_textFont = size == 0 ? null : new Font(_defaultTextFont.FontFamily, size, _defaultTextFont.Style);
			_editor.Font = _textFont ?? _editorFont ?? _defaultTextFont;
			previous?.Dispose();
			Reflow();
		}
		internal void Add(ChatMessage message){
			message.ViewIndex = _messages.Count;
			message.ViewHeight = EstimateHeight(message.DisplayText);
			_messages.Add(message);
			if(_messages.Count == 1) SetMessagePainting(true);
			_heights.Add(message.ViewHeight);
			message.Changed += MessageChanged;
			QueueRefresh();
		}
		internal void Clear(){
			_imageRows.Clear();
			RemoveRange(0, _messages.Count);
			_images.Dispose();
			_images = new MarkdownImageLoader(ImageLoaded);
			_followTail = true;
			ScrollOffset = 0;
			QueueRefresh();
		}
		internal void RemoveRange(int index, int count){
			if(count == 0) return;
			var anchor = MessageAt(0);
			var inset = anchor == null ? 0 : ScrollOffset - MessageTop(anchor);
			for(var i = index; i < index + count; i++){
				var message = _messages[i];
				if(message == EditingMessage) EndEdit(message);
				message.Changed -= MessageChanged;
				message.ViewIndex = -1;
				DropLayout(message);
			}
			if(_selected?.ViewIndex == -1) SelectMessage(null);
			if(_contextMessage?.ViewIndex == -1) _contextMessage = null;
			if(_rightClickedMessage?.ViewIndex == -1) _rightClickedMessage = null;
			_messages.RemoveRange(index, count);
			_heights.Trim(index);
			for(var i = index; i < _messages.Count; i++){
				_messages[i].ViewIndex = i;
				_heights.Add(_messages[i].ViewHeight);
			}
			var unusedSources = new List<string>();
			foreach(var entry in _imageRows){
				entry.Value.RemoveWhere(message => message.ViewIndex < 0);
				if(entry.Value.Count == 0) unusedSources.Add(entry.Key);
			}
			foreach(var source in unusedSources) _imageRows.Remove(source);
			_measureNext = Math.Min(index, _measureNext);
			ScrollOffset = anchor != null && anchor.ViewIndex >= 0 ? MessageTop(anchor) + inset : _heights.OffsetOf(index);
			if(_messages.Count != 0){ QueueRefresh(); } else{
				_refreshTimer.Stop();
				DisposeResizeBuffer();
				SetMessagePainting(false);
				UpdateVerticalBar();
				PositionOverlays();
				Invalidate();
			}
		}
		private void SetMessagePainting(bool hasMessages){
			SetStyle(ControlStyles.ResizeRedraw, hasMessages && !_resizingViewport);
			SetStyle(ControlStyles.OptimizedDoubleBuffer, hasMessages && _resizeFrame == null);
		}
		private long EstimateHeight(string text){
			var columns = _wordWrap ? Math.Max(1, TextWidth/Math.Max(1, TextFont.Height/2)) : int.MaxValue;
			var start = 0;
			var lines = 0L;
			for(var i = 0; i < text.Length; i++){
				if(text[i] != '\n' && text[i] != '\r') continue;
				lines += Math.Max(1, ((long)i - start + columns - 1)/columns);
				if(text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
				start = i + 1;
			}
			lines += Math.Max(1, ((long)text.Length - start + columns - 1)/columns);
			return HeaderHeight + Math.Max(MinimumBodyHeight, lines*TextFont.Height + BodyPadding*2) + RowGap;
		}
		internal void ScrollToEnd(){
			_followTail = true;
			if(AutoScrollEnable) ScrollTo(MaximumOffset);
		}
		private void ScrollTo(long offset, bool user = false){
			ScrollOffset = Math.Max(0, Math.Min(offset, MaximumOffset));
			if(user) _followTail = ScrollOffset == MaximumOffset;
			Invalidate();
		}
		private void VerticalBarOnScroll(object sender, ScrollEventArgs e){
			_thumbTracking = e.Type == ScrollEventType.ThumbTrack;
			if(e.Type == ScrollEventType.EndScroll){
				QueueRefresh();
				return;
			}
			long offset;
			switch(e.Type){
				case ScrollEventType.SmallDecrement:
					offset = ScrollOffset - TextFont.Height;
					break;
				case ScrollEventType.SmallIncrement:
					offset = ScrollOffset + TextFont.Height;
					break;
				case ScrollEventType.LargeDecrement:
					offset = ScrollOffset - PageHeight;
					break;
				case ScrollEventType.LargeIncrement:
					offset = ScrollOffset + PageHeight;
					break;
				case ScrollEventType.First:
					offset = 0;
					break;
				case ScrollEventType.Last:
					offset = MaximumOffset;
					break;
				default:
					offset = _barRange == 0 ? 0 : (long)Math.Round(e.NewValue*(double)_barMaximum/_barRange);
					break;
			}
			ScrollTo(offset, true);
		}
		private void UpdateVerticalBar(){
			_barMaximum = MaximumOffset;
			_barRange = (int)Math.Min(_barMaximum, ScrollBarLimit);
			var scale = _barMaximum == 0 ? 1 : _barRange/(double)_barMaximum;
			var page = _barRange == 0 ? 1 : Math.Max(1, (int)Math.Round(PageHeight*scale));
			_verticalBar.Maximum = _barRange + page - 1;
			_verticalBar.LargeChange = page;
			_verticalBar.SmallChange = Math.Max(1, (int)Math.Round(TextFont.Height*scale));
			_verticalBar.Value = Math.Min(_barRange, (int)Math.Round(ScrollOffset*scale));
			_verticalBar.Enabled = _barRange > 0;
		}
		protected override void OnHandleCreated(EventArgs e){
			base.OnHandleCreated(e);
			ResizeViewport();
			Reflow();
		}
		protected override void OnVisibleChanged(EventArgs e){
			base.OnVisibleChanged(e);
			QueueRefresh();
		}
		protected override void OnSizeChanged(EventArgs e){
			base.OnSizeChanged(e);
			ResizeViewport();
		}
		protected override void OnDpiChangedAfterParent(EventArgs e){
			base.OnDpiChangedAfterParent(e);
			ResizeViewport();
			Reflow();
		}
		protected override void OnSystemColorsChanged(EventArgs e){
			base.OnSystemColorsChanged(e);
			Reflow();
		}
		internal void BeginViewportResize(){
			if(_resizingViewport) return;
			_resizingViewport = true;
			_refreshTimer.Stop();
			if(_messages.Count != 0 && Visible && IsHandleCreated && _viewWidth > 0 && PageHeight > 0) CaptureResizeFrame();
			SetMessagePainting(_messages.Count != 0);
		}
		internal void EndViewportResize(){
			_refreshTimer.Stop();
			_refreshTimer.Interval = RefreshInterval;
			_resizingViewport = false;
			DisposeResizeBuffer();
			SetMessagePainting(_messages.Count != 0);
			ResizeViewport();
			if(_messages.Count != 0) Invalidate();
		}
		private void DisposeResizeBuffer(){
			_resizeFrame?.Dispose();
			_resizeFrame = null;
			_resizeBuffer?.Dispose();
			_resizeBuffer = null;
		}
		private void CaptureResizeFrame(){
			_resizeFrame?.Dispose();
			_resizeFrame = null;
			_resizeFrameBounds = new Rectangle(0, 0, _viewWidth, PageHeight);
			if(_resizeBuffer == null) _resizeBuffer = new BufferedGraphicsContext();
			using(var target = CreateGraphics()){
				try{
					var capacity = _resizeBuffer.MaximumBuffer;
					if(_viewWidth > capacity.Width || PageHeight > capacity.Height){
						const int step = 256;
						capacity = new Size(Math.Max(capacity.Width, (_viewWidth + step - 1)/step*step), Math.Max(capacity.Height, (PageHeight + step - 1)/step*step));
						_resizeBuffer.MaximumBuffer = capacity;
						using(_resizeBuffer.Allocate(target, new Rectangle(Point.Empty, capacity))){}
					}
					_resizeFrame = _resizeBuffer.Allocate(target, _resizeFrameBounds);
				} catch(OutOfMemoryException){
					DisposeResizeBuffer();
					return;
				} catch(Win32Exception){
					DisposeResizeBuffer();
					return;
				}
				_resizeFrame.Graphics.Clear(BackColor);
				DrawTranscript(_resizeFrame.Graphics, _resizeFrameBounds);
			}
		}
		private void ResizeViewport(){
			if(_verticalBar == null) return;
			var barWidth = SystemInformation.VerticalScrollBarWidth;
			_viewWidth = Math.Max(0, ClientSize.Width - barWidth);
			_verticalBar.SetBounds(_viewWidth, 0, barWidth, PageHeight);
			if(_resizingViewport && _messages.Count != 0){
				if(Visible && IsHandleCreated && _viewWidth > 0 && PageHeight > 0 && ResizeFrameNeedsRefresh){
					if(LimitLiveResizeRefreshRate) _refreshTimer.Start();
					else RefreshResizeFrame();
				}
				return;
			}
			ApplyViewportWidth();
			QueueRefresh();
		}
		private void ApplyViewportWidth(){
			if(_layoutWidth != _viewWidth){
				_layoutWidth = _viewWidth;
				Reflow();
			}
		}
		private void Reflow(){
			_layoutVersion++;
			_measureNext = 0;
			QueueRefresh();
		}
		private void MessageChanged(ChatMessage message, bool remeasure){
			if(remeasure) InvalidateMeasurement(message);
			QueueRefresh();
		}
		private void InvalidateMeasurement(ChatMessage message){
			message.MeasuredLayout = -1;
			_measureNext = Math.Min(_measureNext, message.ViewIndex);
			if(_layouts.TryGetValue(message, out var layout)) layout.Version = -1;
		}
		private void QueueRefresh(){
			if(!_resizingViewport && _messages.Count != 0 && _refreshTimer != null && IsHandleCreated && Visible && !IsDisposed && !Disposing) _refreshTimer.Start();
		}
		private void RefreshLayout(object sender, EventArgs e){
			_refreshTimer.Stop();
			if(_messages.Count == 0 || !IsHandleCreated || !Visible || PageHeight <= 0 || _viewWidth <= 0) return;
			if(_resizingViewport){
				if(ResizeFrameNeedsRefresh) RefreshResizeFrame();
				return;
			}
			PrepareViewport();
			var budget = Stopwatch.StartNew();
			while(!_thumbTracking && _measureNext < _messages.Count && budget.ElapsedMilliseconds < 8){
				var message = _messages[_measureNext++];
				if(message.MeasuredLayout == _layoutVersion || message == EditingMessage) continue;
				if(_measurementRenderer == null) _measurementRenderer = new GdiMarkdownRenderer();
				MeasureMessage(message, _measurementRenderer, false);
			}
			Invalidate();
			if(!_thumbTracking && _measureNext < _messages.Count) _refreshTimer.Start();
		}
		private void RefreshResizeFrame(){
			var frameTime = LimitLiveResizeRefreshRate ? Stopwatch.StartNew() : null;
			ApplyViewportWidth();
			PrepareViewport(true);
			CaptureResizeFrame();
			SetMessagePainting(true);
			if(frameTime != null) _refreshTimer.Interval = (int)Math.Max(RefreshInterval, Math.Min(200, frameTime.ElapsedMilliseconds*2));
			Invalidate();
		}
		private long MessageTop(ChatMessage message){return _heights.OffsetOf(message.ViewIndex);}
		private ChatMessage MessageAt(int y){
			var index = _heights.Find(ScrollOffset + y);
			return index >= 0 && index < _messages.Count ? _messages[index] : null;
		}
		private void PrepareViewport(bool resizeFrame = false){
			if((_resizingViewport && !resizeFrame) || _messages.Count == 0 || _preparingViewport || _viewWidth <= 0 || PageHeight <= 0) return;
			_preparingViewport = true;
			try{
				if(EditingMessage != null) SetMeasuredHeight(EditingMessage, EditorRowHeight());
				if(FollowsTail || ScrollOffset > MaximumOffset){ MeasureTail(); } else{
					var first = _heights.Find(ScrollOffset);
					var top = _heights.OffsetOf(first);
					for(var i = first; i < _messages.Count && top < ScrollOffset + PageHeight; i++){
						var message = _messages[i];
						if(message != EditingMessage) GetLayout(message);
						top += message.ViewHeight;
					}
					if(ScrollOffset > MaximumOffset) MeasureTail();
				}
				UpdateVerticalBar();
				PositionOverlays();
				TrimLayouts();
			} finally{ _preparingViewport = false; }
		}
		private void MeasureTail(){
			var remaining = (long)PageHeight;
			for(var i = _messages.Count - 1; i >= 0 && remaining > 0; i--){
				var message = _messages[i];
				if(message != EditingMessage) GetLayout(message);
				remaining -= message.ViewHeight;
			}
			ScrollOffset = MaximumOffset;
		}
		private RowLayout GetLayout(ChatMessage message){
			if(!_layouts.TryGetValue(message, out var layout)){
				layout = new RowLayout(_recentLayouts.AddFirst(message));
				_layouts.Add(message, layout);
			} else if(_recentLayouts.First != layout.Node){
				_recentLayouts.Remove(layout.Node);
				_recentLayouts.AddFirst(layout.Node);
			}
			if(layout.Version != _layoutVersion){
				MeasureMessage(message, layout.Renderer, true);
				layout.Version = _layoutVersion;
				message.HorizontalOffset = Math.Min(message.HorizontalOffset, HorizontalRange(layout.Renderer));
				if(_selected == message) ClampSelection(layout.Renderer.PlainText);
			}
			return layout;
		}
		private void TrimLayouts(){
			var limit = Math.Max(LayoutCacheSize, PageHeight/(HeaderHeight + MinimumBodyHeight) + 3);
			while(_layouts.Count > limit) DropLayout(_recentLayouts.Last.Value);
		}
		private void DropLayout(ChatMessage message){
			if(!_layouts.TryGetValue(message, out var layout)) return;
			_recentLayouts.Remove(layout.Node);
			_layouts.Remove(message);
			layout.Renderer.Dispose();
		}
		private int HorizontalRange(GdiMarkdownRenderer renderer){return Math.Max(0, renderer.TotalWidth - TextWidth);}
		private void MeasureMessage(ChatMessage message, GdiMarkdownRenderer renderer, bool loadImages){
			renderer.Layout(message.DisplayText, TextFont, TextWidth, SystemColors.WindowText, SystemColors.Window, source => ResolveImage(message, source, loadImages), message.Markdown, _wordWrap);
			var height = HeaderHeight + Math.Max(MinimumBodyHeight, (long)renderer.TotalHeight + BodyPadding*2) + RowGap;
			if(HorizontalRange(renderer) > 0) height += HorizontalBarHeight;
			SetMeasuredHeight(message, height);
			message.MeasuredLayout = _layoutVersion;
		}
		private void SetMeasuredHeight(ChatMessage message, long height){
			var previous = message.ViewHeight;
			if(height == previous) return;
			var top = MessageTop(message);
			message.ViewHeight = height;
			_heights.Change(message.ViewIndex, height - previous);
			if(top + previous <= ScrollOffset) ScrollOffset += height - previous;
			else if(top <= ScrollOffset) ScrollOffset = Math.Min(ScrollOffset, top + height - 1);
		}
		private Image ResolveImage(ChatMessage message, string source, bool load){
			var image = _images.Get(source, load);
			if(image != null || string.IsNullOrWhiteSpace(source)) return image;
			if(!_imageRows.TryGetValue(source, out var rows)){
				rows = new HashSet<ChatMessage>();
				_imageRows.Add(source, rows);
			}
			rows.Add(message);
			return null;
		}
		private void ImageLoaded(MarkdownImageLoader loader, string source){
			try{
				if(IsHandleCreated && !IsDisposed)
					BeginInvoke(new MethodInvoker(() => {
						if(IsDisposed || loader != _images || !_imageRows.TryGetValue(source, out var rows)) return;
						_imageRows.Remove(source);
						foreach(var message in rows)
							if(message.ViewIndex >= 0)
								InvalidateMeasurement(message);
						QueueRefresh();
					}));
			} catch(InvalidOperationException){}
		}
		private long EditorRowHeight(){
			var content = (long)_editorContentHeight + BodyPadding + (_wordWrap ? 0 : HorizontalBarHeight);
			var limit = Math.Max(MinimumBodyHeight, PageHeight - HeaderHeight - RowGap);
			return HeaderHeight + Math.Min(limit, Math.Max(MinimumBodyHeight, content)) + RowGap;
		}
		internal void BeginEdit(ChatMessage message){
			if(message.ViewIndex < 0 || EditingMessage == message) return;
			if(EditingMessage != null) EndEdit(EditingMessage);
			EditingMessage = message;
			_editorContentHeight = (int)Math.Min(PageHeight, message.ViewHeight - HeaderHeight);
			_editor.Text = message.DisplayText;
			SelectMessage(null);
			var top = MessageTop(message);
			if(top < ScrollOffset || top + HeaderHeight + MinimumBodyHeight > ScrollOffset + PageHeight) ScrollTo(top);
			PrepareViewport();
			_editor.Focus();
			Invalidate();
		}
		internal void EndEdit(ChatMessage message){
			if(message == null || EditingMessage != message) return;
			EditingMessage = null;
			if(_editor.Focused) Focus();
			_editor.Visible = false;
			_editor.Clear();
			InvalidateMeasurement(message);
			QueueRefresh();
		}
		private void PositionOverlays(){
			var usedBars = 0;
			var editorVisible = false;
			var first = _heights.Find(ScrollOffset);
			var top = _heights.OffsetOf(first) - ScrollOffset;
			for(var i = first; i < _messages.Count && top < PageHeight; i++){
				var message = _messages[i];
				var bottom = top + message.ViewHeight - RowGap;
				if(message == EditingMessage){
					editorVisible = bottom > 0 && top + HeaderHeight < PageHeight;
					if(editorVisible) _editor.SetBounds(RowInset + 1, (int)(top + HeaderHeight + 1), Math.Max(0, _viewWidth - (RowInset + 1)*2), (int)(message.ViewHeight - HeaderHeight - RowGap - 2));
				} else if(_layouts.TryGetValue(message, out var layout) && HorizontalRange(layout.Renderer) > 0 && bottom - HorizontalBarHeight - 1 < PageHeight){
					PositionHorizontalBar(usedBars++, message, layout.Renderer, (int)bottom - HorizontalBarHeight - 1);
				}
				top += message.ViewHeight;
			}
			_editor.Visible = editorVisible;
			for(var i = usedBars; i < _horizontalBars.Count; i++){
				_horizontalBars[i].Visible = false;
				_horizontalBars[i].Tag = null;
			}
		}
		private void PositionHorizontalBar(int index, ChatMessage message, GdiMarkdownRenderer renderer, int top){
			if(index == _horizontalBars.Count){
				var newBar = new HScrollBar{ TabStop = false };
				newBar.ValueChanged += (sender, args) => {
					if(!(newBar.Tag is ChatMessage row)) return;
					row.HorizontalOffset = newBar.Value;
					Invalidate();
				};
				_horizontalBars.Add(newBar);
				Controls.Add(newBar);
			}
			var bar = _horizontalBars[index];
			bar.Tag = null;
			bar.SetBounds(RowInset + 1, top, Math.Max(0, _viewWidth - (RowInset + 1)*2), HorizontalBarHeight);
			bar.Maximum = renderer.TotalWidth - 1;
			bar.LargeChange = TextWidth;
			bar.SmallChange = TextFont.Height;
			bar.Value = message.HorizontalOffset;
			bar.Tag = message;
			bar.Visible = true;
		}
		protected override void OnPaintBackground(PaintEventArgs e){
			if(_resizeFrame == null) base.OnPaintBackground(e);
		}
		protected override void OnPaint(PaintEventArgs e){
			base.OnPaint(e);
			if(_resizeFrame != null){
				DrawResizeFrame(e);
				return;
			}
			if(_messages.Count == 0) return;
			PrepareViewport();
			var clip = Rectangle.Intersect(e.ClipRectangle, new Rectangle(0, 0, _viewWidth, PageHeight));
			if(clip.IsEmpty) return;
			DrawTranscript(e.Graphics, clip);
		}
		private void DrawResizeFrame(PaintEventArgs e){
			var clip = e.ClipRectangle;
			if(clip.IntersectsWith(_resizeFrameBounds)) _resizeFrame.Render(e.Graphics);
			if(clip.Right <= _resizeFrameBounds.Right && clip.Bottom <= _resizeFrameBounds.Bottom) return;
			using(var background = new SolidBrush(BackColor)){
				if(clip.Right > _resizeFrameBounds.Right) e.Graphics.FillRectangle(background, Rectangle.FromLTRB(Math.Max(clip.Left, _resizeFrameBounds.Right), clip.Top, clip.Right, clip.Bottom));
				if(clip.Bottom > _resizeFrameBounds.Bottom && clip.Left < _resizeFrameBounds.Right)
					e.Graphics.FillRectangle(background, Rectangle.FromLTRB(clip.Left, Math.Max(clip.Top, _resizeFrameBounds.Bottom), Math.Min(clip.Right, _resizeFrameBounds.Right), clip.Bottom));
			}
		}
		private void DrawTranscript(Graphics graphics, Rectangle clip){
			var first = _heights.Find(ScrollOffset + clip.Top);
			var top = _heights.OffsetOf(first) - ScrollOffset;
			using(var headerShade = new SolidBrush(Color.FromArgb(18, ForeColor))){
				for(var i = first; i < _messages.Count && top < clip.Bottom; i++){
					var message = _messages[i];
					if(top + HeaderHeight > clip.Top) DrawHeader(graphics, message, (int)top, headerShade);
					DrawBody(graphics, message, top, clip);
					top += message.ViewHeight;
				}
			}
		}
		private ChatMessageAction[] ActionsFor(ChatMessage message){return message == EditingMessage ? EditActions : MessageActions;}
		private Rectangle ActionBounds(ChatMessage message, ChatMessageAction action, int top){
			var size = ButtonSize;
			var right = _viewWidth - RowInset;
			if(action == ChatMessageAction.Delete) return new Rectangle(right - size, top, size, size);
			if(message.NativeBacked && (message == EditingMessage ? action == ChatMessageAction.Cancel : action == ChatMessageAction.Edit)) return new Rectangle(right - size*2, top, size, size);
			if(message.NativeBacked && (message == EditingMessage ? action == ChatMessageAction.Apply : action == ChatMessageAction.Regenerate)) return new Rectangle(right - size*3, top, size, size);
			if(action != ChatMessageAction.Reasoning || !message.HasReasoning) return Rectangle.Empty;
			var thinkWidth = TextRenderer.MeasureText(_thinkText, _defaultTextFont).Width + size;
			return new Rectangle(right - (message.NativeBacked ? size*3 : size) - thinkWidth, top, thinkWidth, size);
		}
		private bool CanInvoke(ChatMessage message, ChatMessageAction action){
			if(message == null || message.ViewIndex < 0 || _generating) return false;
			switch(action){
				case ChatMessageAction.Reasoning: return message.HasReasoning && message != EditingMessage;
				case ChatMessageAction.Delete: return message != EditingMessage;
				case ChatMessageAction.Regenerate:
				case ChatMessageAction.Edit: return message.NativeBacked && message != EditingMessage;
				case ChatMessageAction.Apply:
				case ChatMessageAction.Cancel: return message == EditingMessage;
				default: return false;
			}
		}
		private void DrawHeader(Graphics graphics, ChatMessage message, int top, Brush shade){
			graphics.FillRectangle(shade, RowInset, top, _viewWidth - RowInset*2, HeaderHeight);
			var bounds = ActionBounds(message, ChatMessageAction.Reasoning, top);
			var end = bounds.IsEmpty ? _viewWidth - RowInset - ButtonSize*(message.NativeBacked ? 3 : 1) : bounds.Left;
			var label = new Rectangle(RowInset + 2, top, Math.Max(0, end - RowInset - 4), HeaderHeight);
			if(label.Width > 0)
				TextRenderer.DrawText(graphics,
									message.Speaker,
									_roleFont,
									label,
									ForeColor,
									TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping);
			if(!bounds.IsEmpty){
				var enabled = CanInvoke(message, ChatMessageAction.Reasoning);
				var state = message.ShowReasoning ? enabled ? CheckBoxState.CheckedNormal : CheckBoxState.CheckedDisabled : enabled ? CheckBoxState.UncheckedNormal : CheckBoxState.UncheckedDisabled;
				var glyph = CheckBoxRenderer.GetGlyphSize(graphics, state);
				CheckBoxRenderer.DrawCheckBox(graphics, new Point(bounds.X + 3, bounds.Y + (bounds.Height - glyph.Height)/2), state);
				bounds.X += glyph.Width + 5;
				bounds.Width -= glyph.Width + 5;
				TextRenderer.DrawText(graphics,
									_thinkText,
									_defaultTextFont,
									bounds,
									enabled ? ForeColor : SystemColors.GrayText,
									TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
			}
			foreach(var action in ActionsFor(message)){
				bounds = ActionBounds(message, action, top);
				if(bounds.IsEmpty) continue;
				var enabled = CanInvoke(message, action);
				var state = enabled ? PushButtonState.Normal : PushButtonState.Disabled;
				if(enabled && _pressedMessage == message && _pressedAction == action && bounds.Contains(PointToClient(MousePosition))) state = PushButtonState.Pressed;
				ButtonRenderer.DrawButton(graphics, bounds, state);
				var icon = _actionIcons[action];
				if(icon == null) continue;
				var x = bounds.X + (bounds.Width - icon.Width)/2;
				var y = bounds.Y + (bounds.Height - icon.Height)/2;
				if(enabled) graphics.DrawImageUnscaled(icon, x, y);
				else ControlPaint.DrawImageDisabled(graphics, icon, x, y, BackColor);
			}
		}
		private void DrawBody(Graphics graphics, ChatMessage message, long top, Rectangle clip){
			var bodyTop = top + HeaderHeight;
			var bodyBottom = top + message.ViewHeight - RowGap;
			var visibleTop = (int)Math.Max(bodyTop, clip.Top);
			var visibleBottom = (int)Math.Min(bodyBottom, clip.Bottom);
			var width = _viewWidth - RowInset*2;
			if(visibleBottom <= visibleTop || width < 2) return;
			graphics.FillRectangle(SystemBrushes.Window, RowInset, visibleTop, width, visibleBottom - visibleTop);
			var right = _viewWidth - RowInset - 1;
			graphics.DrawLine(SystemPens.ControlDark, RowInset, visibleTop, RowInset, visibleBottom - 1);
			graphics.DrawLine(SystemPens.ControlDark, right, visibleTop, right, visibleBottom - 1);
			if(bodyTop >= clip.Top) graphics.DrawLine(SystemPens.ControlDark, RowInset, (int)bodyTop, right, (int)bodyTop);
			if(bodyBottom <= clip.Bottom) graphics.DrawLine(SystemPens.ControlDark, RowInset, (int)bodyBottom - 1, right, (int)bodyBottom - 1);
			if(message == EditingMessage || !_layouts.TryGetValue(message, out var layout)) return;
			var textBottom = bodyBottom - (HorizontalRange(layout.Renderer) > 0 ? HorizontalBarHeight : 0) - 1;
			var textTop = (int)Math.Max(visibleTop, bodyTop + 1);
			var textEnd = (int)Math.Min(visibleBottom, textBottom);
			if(textTop >= textEnd) return;
			var saved = graphics.Save();
			graphics.SetClip(new Rectangle(RowInset + 1, textTop, width - 2, textEnd - textTop), CombineMode.Intersect);
			var offsetX = RowInset + BodyPadding - message.HorizontalOffset;
			var offsetY = bodyTop + BodyPadding;
			var selected = _selected == message;
			layout.Renderer.Draw(graphics, selected ? SelectionStart : 0, selected ? SelectionLength : 0, SystemColors.Highlight, SystemColors.HighlightText, offsetX, offsetY);
			if(selected && Focused && SelectionLength == 0){
				var caret = layout.Renderer.GetCaretRectangle(_caret);
				graphics.DrawLine(SystemPens.WindowText, caret.Left + offsetX, caret.Top + offsetY, caret.Left + offsetX, caret.Bottom + offsetY);
			}
			graphics.Restore(saved);
		}
		internal string GetVisiblePlainText(ChatMessage message){
			if(!Visible || message == null || message == EditingMessage || message.ViewIndex < 0 || !_layouts.TryGetValue(message, out var layout) || layout.Version != _layoutVersion) return null;
			var top = MessageTop(message) - ScrollOffset;
			return top + HeaderHeight < PageHeight && top + message.ViewHeight > 0 ? layout.Renderer.PlainText : null;
		}
		protected override void Dispose(bool disposing){
			if(disposing){
				_refreshTimer?.Dispose();
				DisposeResizeBuffer();
				DisposeInput();
				foreach(var message in _messages) message.Changed -= MessageChanged;
				foreach(var layout in _layouts.Values) layout.Renderer.Dispose();
				_layouts.Clear();
				_measurementRenderer?.Dispose();
				_images?.Dispose();
			}
			base.Dispose(disposing);
			if(disposing){
				_textFont?.Dispose();
				_textFont = null;
			}
		}
		private sealed class RowLayout{
			internal readonly LinkedListNode<ChatMessage> Node;
			internal readonly GdiMarkdownRenderer Renderer = new GdiMarkdownRenderer();
			internal int Version = -1;
			internal RowLayout(LinkedListNode<ChatMessage> node){Node = node;}
		}
	}
	internal enum ChatMessageAction{
		None,
		Reasoning,
		Regenerate,
		Edit,
		Delete,
		Apply,
		Cancel
	}
	internal sealed class ChatHeightIndex{
		private readonly List<long> _sums = new List<long>{ 0 };
		internal long Total => OffsetOf(_sums.Count - 1);
		internal void Add(long height){
			var index = _sums.Count;
			_sums.Add(height + OffsetOf(index - 1) - OffsetOf(index - (index & -index)));
		}
		internal void Change(int row, long delta){
			for(var i = row + 1; i < _sums.Count; i += i & -i) _sums[i] += delta;
		}
		internal void Trim(int count){_sums.RemoveRange(count + 1, _sums.Count - count - 1);}
		internal long OffsetOf(int row){
			var sum = 0L;
			for(var i = row; i > 0; i -= i & -i) sum += _sums[i];
			return sum;
		}
		internal int Find(long offset){
			if(offset < 0) return -1;
			var index = 0;
			var bit = 1;
			while(bit <= (_sums.Count - 1)/2) bit <<= 1;
			for(; bit > 0; bit >>= 1){
				var next = index + bit;
				if(next >= _sums.Count || _sums[next] > offset) continue;
				index = next;
				offset -= _sums[index];
			}
			return index;
		}
	}
}