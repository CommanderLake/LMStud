using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace LMStud{
	internal sealed partial class VirtualChatView{
		private int _anchor;
		private int _caret;
		private ChatMessage _contextMessage;
		private string _hoverText;
		private ContextMenuStrip _messageMenu;
		private Point _mouseDown;
		private float _preferredCaretX = float.NaN;
		private ChatMessageAction _pressedAction;
		private ChatMessage _pressedMessage;
		private ChatMessage _rightClickedMessage;
		private ChatMessage _selected;
		private bool _selectedWord;
		private bool _selecting;
		private bool _selectionMoved;
		private ToolTip _toolTip;
		private int _wheelRemainder;
		private int SelectionStart => Math.Min(_anchor, _caret);
		private int SelectionLength => Math.Abs(_caret - _anchor);
		private void InitializeInput(){
			_toolTip = new ToolTip();
			_messageMenu = new ContextMenuStrip();
			var copy = new ToolStripMenuItem(Resources.GetString("Copy"), null, (sender, args) => CopySelection());
			var selectAll = new ToolStripMenuItem(Resources.GetString("SelectAll"), null, (sender, args) => SelectAll(_contextMessage));
			_messageMenu.Items.AddRange(new ToolStripItem[]{ copy, selectAll, new ToolStripSeparator() });
			var actions = new[]{ ChatMessageAction.Reasoning, ChatMessageAction.Regenerate, ChatMessageAction.Edit, ChatMessageAction.Delete, ChatMessageAction.Apply, ChatMessageAction.Cancel };
			foreach(var action in actions) _messageMenu.Items.Add(new ToolStripMenuItem(ActionText(action), null, (sender, args) => InvokeAction(_contextMessage, action)){ Tag = action });
			_messageMenu.Opening += (sender, args) => {
				var message = _rightClickedMessage ?? (IsInViewport(_selected) ? _selected : MessageAt(0));
				_rightClickedMessage = null;
				_contextMessage = message;
				if(message == null){
					args.Cancel = true;
					return;
				}
				copy.Enabled = message == _selected && SelectionLength > 0;
				selectAll.Enabled = message != EditingMessage;
				foreach(ToolStripItem item in _messageMenu.Items){
					if(!(item.Tag is ChatMessageAction action)) continue;
					item.Visible = !ActionBounds(message, action, 0).IsEmpty;
					item.Enabled = CanInvoke(message, action);
					if(action == ChatMessageAction.Reasoning) ((ToolStripMenuItem)item).Checked = message.ShowReasoning;
				}
			};
			ContextMenuStrip = _messageMenu;
		}
		private void DisposeInput(){
			_messageMenu?.Dispose();
			_toolTip?.Dispose();
		}
		private static string ActionText(ChatMessageAction action){return Resources.GetString(action.ToString());}
		private void InvokeAction(ChatMessage message, ChatMessageAction action){
			if(!CanInvoke(message, action)) return;
			if(action == ChatMessageAction.Reasoning){
				if(_selected == message) SelectMessage(null);
				message.ShowReasoning = !message.ShowReasoning;
			} else{ MessageAction?.Invoke(message, action); }
		}
		private void EditorOnKeyDown(object sender, KeyEventArgs e){
			if(e.KeyCode == Keys.Escape && e.Modifiers == Keys.None) InvokeAction(EditingMessage, ChatMessageAction.Cancel);
			else if(e.KeyCode == Keys.Enter && e.Modifiers == Keys.Control) InvokeAction(EditingMessage, ChatMessageAction.Apply);
			else return;
			e.SuppressKeyPress = true;
		}
		private ChatMessageAction ActionAt(ChatMessage message, Point point){
			if(message == null) return ChatMessageAction.None;
			var top = MessageTop(message) - ScrollOffset;
			if(point.Y < top || point.Y >= top + HeaderHeight) return ChatMessageAction.None;
			foreach(var action in ActionsFor(message))
				if(ActionBounds(message, action, (int)top).Contains(point))
					return action;
			return ActionBounds(message, ChatMessageAction.Reasoning, (int)top).Contains(point) ? ChatMessageAction.Reasoning : ChatMessageAction.None;
		}
		private bool IsInViewport(ChatMessage message){
			if(message == null || message.ViewIndex < 0) return false;
			var top = MessageTop(message) - ScrollOffset;
			return top < PageHeight && top + message.ViewHeight > 0;
		}
		private bool IsOverBody(ChatMessage message, Point point){
			return message != null && message != EditingMessage && point.X >= RowInset && point.X < _viewWidth - RowInset && point.Y >= MessageTop(message) - ScrollOffset + HeaderHeight;
		}
		private Point ToTextPoint(ChatMessage message, Point point){
			var y = ScrollOffset + point.Y - MessageTop(message) - HeaderHeight - BodyPadding;
			return new Point(point.X - RowInset - BodyPadding + message.HorizontalOffset, (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, y)));
		}
		private void SelectMessage(ChatMessage message){
			_selected = message;
			_anchor = _caret = 0;
			_preferredCaretX = float.NaN;
		}
		private void ClampSelection(string text){
			_anchor = UnicodeText.NormalizeCaretPosition(text, Math.Min(_anchor, text.Length));
			_caret = UnicodeText.NormalizeCaretPosition(text, Math.Min(_caret, text.Length));
		}
		protected override void OnMouseDown(MouseEventArgs e){
			base.OnMouseDown(e);
			if(e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;
			Focus();
			PrepareViewport();
			var message = MessageAt(e.Y);
			if(e.Button == MouseButtons.Right){
				_rightClickedMessage = message;
				if(message != _selected){
					SelectMessage(IsOverBody(message, e.Location) ? message : null);
					if(_selected != null) _anchor = _caret = GetLayout(message).Renderer.HitTestText(ToTextPoint(message, e.Location));
				}
				Invalidate();
				return;
			}
			var action = ActionAt(message, e.Location);
			if(action != ChatMessageAction.None){
				if(!CanInvoke(message, action)) return;
				_pressedMessage = message;
				_pressedAction = action;
				Capture = true;
			} else if(IsOverBody(message, e.Location)){
				var extend = _selected == message && (ModifierKeys & Keys.Shift) != 0;
				if(!extend) SelectMessage(message);
				_preferredCaretX = float.NaN;
				_caret = GetLayout(message).Renderer.HitTestText(ToTextPoint(message, e.Location));
				if(!extend) _anchor = _caret;
				_mouseDown = e.Location;
				_selecting = true;
				_selectionMoved = false;
				_selectedWord = false;
				Capture = true;
			} else{ SelectMessage(null); }
			Invalidate();
		}
		protected override void OnMouseMove(MouseEventArgs e){
			base.OnMouseMove(e);
			if(_pressedAction != ChatMessageAction.None){
				Invalidate();
				return;
			}
			if(_selecting && _selected != null){
				if(Math.Abs(e.X - _mouseDown.X) >= SystemInformation.DragSize.Width/2 || Math.Abs(e.Y - _mouseDown.Y) >= SystemInformation.DragSize.Height/2) _selectionMoved = true;
				if(!_selectedWord || _selectionMoved) _caret = GetLayout(_selected).Renderer.HitTestText(ToTextPoint(_selected, e.Location));
				Cursor = Cursors.IBeam;
				Invalidate();
				return;
			}
			var message = MessageAt(e.Y);
			var action = ActionAt(message, e.Location);
			var body = IsOverBody(message, e.Location);
			if(body && _layouts.TryGetValue(message, out var layout)) Cursor = layout.Renderer.HitTestLink(ToTextPoint(message, e.Location)) == null ? Cursors.IBeam : Cursors.Hand;
			else Cursor = CanInvoke(message, action) ? Cursors.Hand : Cursors.Default;
			var tip = action == ChatMessageAction.None ? body ? null : message?.Detail ?? message?.Speaker : ActionText(action);
			if(_hoverText == tip) return;
			_hoverText = tip;
			_toolTip.SetToolTip(this, tip);
		}
		protected override void OnMouseUp(MouseEventArgs e){
			base.OnMouseUp(e);
			if(e.Button != MouseButtons.Left) return;
			var pressed = _pressedMessage;
			var action = _pressedAction;
			_pressedMessage = null;
			_pressedAction = ChatMessageAction.None;
			var selecting = _selecting;
			_selecting = false;
			Capture = false;
			Invalidate();
			if(action != ChatMessageAction.None){
				if(pressed == MessageAt(e.Y) && action == ActionAt(pressed, e.Location)) InvokeAction(pressed, action);
				return;
			}
			if(!selecting || _selected == null || _selectedWord) return;
			var renderer = GetLayout(_selected).Renderer;
			var point = ToTextPoint(_selected, e.Location);
			_caret = renderer.HitTestText(point);
			if(!_selectionMoved && SelectionLength == 0) OpenLink(renderer.HitTestLink(point));
		}
		protected override void OnMouseDoubleClick(MouseEventArgs e){
			base.OnMouseDoubleClick(e);
			if(e.Button != MouseButtons.Left || !_selecting || _selected == null) return;
			var renderer = GetLayout(_selected).Renderer;
			var text = renderer.PlainText;
			if(text.Length == 0) return;
			_anchor = _caret = Math.Min(renderer.HitTestText(ToTextPoint(_selected, e.Location)), text.Length - 1);
			while(_anchor > 0 && GdiMarkdownRenderer.IsWordCharacter(text[_anchor - 1])) _anchor--;
			while(_caret < text.Length && GdiMarkdownRenderer.IsWordCharacter(text[_caret])) _caret++;
			ClampSelection(text);
			_selectedWord = true;
			Invalidate();
		}
		protected override void OnMouseCaptureChanged(EventArgs e){
			base.OnMouseCaptureChanged(e);
			if(Capture) return;
			_pressedMessage = null;
			_pressedAction = ChatMessageAction.None;
			_selecting = false;
			Invalidate();
		}
		protected override void OnMouseLeave(EventArgs e){
			base.OnMouseLeave(e);
			if(!_selecting) Cursor = Cursors.Default;
		}
		protected override void OnMouseWheel(MouseEventArgs e){
			var lines = SystemInformation.MouseWheelScrollLines;
			if(lines != 0){
				_wheelRemainder += e.Delta;
				var detents = _wheelRemainder/120;
				_wheelRemainder %= 120;
				if(detents != 0) ScrollTo(ScrollOffset - detents*(lines < 0 ? PageHeight : (long)lines*TextFont.Height), true);
			}
			if(e is HandledMouseEventArgs handled) handled.Handled = true;
		}
		protected override void OnGotFocus(EventArgs e){
			base.OnGotFocus(e);
			Invalidate();
		}
		protected override void OnLostFocus(EventArgs e){
			base.OnLostFocus(e);
			Invalidate();
		}
		protected override bool IsInputKey(Keys keyData){return IsNavigationKey(keyData & Keys.KeyCode) || base.IsInputKey(keyData);}
		private static bool IsNavigationKey(Keys key){
			switch(key){
				case Keys.Left:
				case Keys.Right:
				case Keys.Up:
				case Keys.Down:
				case Keys.Home:
				case Keys.End:
				case Keys.PageUp:
				case Keys.PageDown: return true;
				default: return false;
			}
		}
		protected override void OnKeyDown(KeyEventArgs e){
			if(e.Control && e.KeyCode == Keys.C){ CopySelection(); } else if(e.Control && e.KeyCode == Keys.A){ SelectAll(_selected ?? MessageAt(0)); } else if
				(e.KeyCode == Keys.Escape && SelectionLength > 0){
				_anchor = _caret;
				Invalidate();
			} else if(IsNavigationKey(e.KeyCode)){
				if(!IsInViewport(_selected) || !MoveSelection(e.KeyCode, e.Shift, e.Control)) ScrollWithKey(e.KeyCode);
			} else{
				base.OnKeyDown(e);
				return;
			}
			e.SuppressKeyPress = true;
		}
		private void ScrollWithKey(Keys key){
			switch(key){
				case Keys.Up:
					ScrollTo(ScrollOffset - TextFont.Height, true);
					break;
				case Keys.Down:
					ScrollTo(ScrollOffset + TextFont.Height, true);
					break;
				case Keys.PageUp:
					ScrollTo(ScrollOffset - PageHeight, true);
					break;
				case Keys.PageDown:
					ScrollTo(ScrollOffset + PageHeight, true);
					break;
				case Keys.Home:
					ScrollTo(0, true);
					break;
				case Keys.End:
					ScrollTo(MaximumOffset, true);
					break;
			}
		}
		private bool MoveSelection(Keys key, bool extend, bool control){
			var renderer = GetLayout(_selected).Renderer;
			var position = _caret;
			if(!extend && SelectionLength > 0 && (key == Keys.Left || key == Keys.Right)) position = key == Keys.Left ? SelectionStart : SelectionStart + SelectionLength;
			else position = renderer.MoveCaret(position, key, control, Math.Max(TextFont.Height, PageHeight - TextFont.Height), ref _preferredCaretX);
			if(!extend && position == _caret && SelectionLength == 0 && !control && (key == Keys.Up || key == Keys.Down || key == Keys.PageUp || key == Keys.PageDown)){
				SelectMessage(null);
				return false;
			}
			if(!extend) _anchor = position;
			_caret = position;
			EnsureCaretVisible(renderer.GetCaretRectangle(_caret), HorizontalRange(renderer));
			Invalidate();
			return true;
		}
		private void EnsureCaretVisible(RectangleF caret, int horizontalRange){
			var left = (int)caret.Left;
			if(left < _selected.HorizontalOffset) _selected.HorizontalOffset = Math.Max(0, left);
			else if(left >= _selected.HorizontalOffset + (long)TextWidth) _selected.HorizontalOffset = Math.Min(horizontalRange, left - TextWidth + 1);
			var top = MessageTop(_selected) + HeaderHeight + BodyPadding + (long)caret.Top;
			var bottom = top + (long)Math.Ceiling(caret.Height);
			if(top < ScrollOffset + BodyPadding) ScrollTo(top - BodyPadding, true);
			else if(bottom > ScrollOffset + PageHeight - BodyPadding) ScrollTo(bottom - PageHeight + BodyPadding, true);
		}
		private void SelectAll(ChatMessage message){
			if(message == null || message.ViewIndex < 0 || message == EditingMessage) return;
			SelectMessage(message);
			_caret = GetLayout(message).Renderer.PlainText.Length;
			Invalidate();
		}
		private void CopySelection(){
			if(_selected == null || SelectionLength == 0) return;
			var text = GetLayout(_selected).Renderer.PlainText;
			if(SelectionLength == 0) return;
			try{ Clipboard.SetText(text.Substring(SelectionStart, SelectionLength)); } catch(ExternalException){}
		}
		private static void OpenLink(string link, bool markdown = true){
			if(!Uri.TryCreate(link, UriKind.Absolute, out var uri)) return;
			if(markdown && uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeMailto) return;
			try{ Process.Start(new ProcessStartInfo(uri.ToString())); } catch{}
		}
	}
}