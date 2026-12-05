using System;
using System.Collections.Generic;
namespace LMStud{
	internal enum MessageRole{
		User,
		Assistant,
		Tool
	}
	internal sealed class ChatMessage{
		internal readonly MessageRole Role;
		private bool _markdown;
		private bool _nativeBacked = true;
		private bool _showReasoning;
		private string _speaker;
		internal string ApiContent;
		internal string ApiReplayKey;
		internal string ApiToolCallId;
		internal List<APIClient.ToolCall> ApiToolCalls;
		internal string Detail;
		internal int HorizontalOffset;
		internal int MeasuredLayout = -1;
		internal int TTSPosition;
		internal long ViewHeight;
		internal int ViewIndex = -1;
		internal ChatMessage(MessageRole role, string think, string message, bool markdown){
			Role = role;
			_speaker = role.ToString();
			Think = think ?? "";
			Message = message ?? "";
			_markdown = markdown;
		}
		internal JsonNode ApiOutputItems{get; set;} = JsonNode.Missing;
		internal string ApiMessageContent => ApiContent ?? Message;
		internal string Think{get; private set;}
		internal bool ReasoningCompacted{get; set;}
		internal string Message{get; private set;}
		internal string DisplayText => ShowReasoning ? Think : Message;
		internal bool HasReasoning => Think.Length > 0;
		internal string Speaker{
			get => _speaker;
			set{
				if(_speaker == value) return;
				_speaker = value;
				Changed?.Invoke(this, false);
			}
		}
		internal bool NativeBacked{
			get => _nativeBacked;
			set{
				if(_nativeBacked == value) return;
				_nativeBacked = value;
				Changed?.Invoke(this, false);
			}
		}
		internal bool Markdown{
			get => _markdown;
			set{
				if(_markdown == value) return;
				_markdown = value;
				Changed?.Invoke(this, true);
			}
		}
		internal bool ShowReasoning{
			get => _showReasoning;
			set{
				value = value && HasReasoning;
				if(_showReasoning == value) return;
				_showReasoning = value;
				Changed?.Invoke(this, true);
			}
		}
		internal event Action<ChatMessage, bool> Changed;
		internal void UpdateText(string think, string message){SetText(think, message, true);}
		internal void SetText(string think, string message, bool streaming = false){
			var oldText = DisplayText;
			var hadReasoning = HasReasoning;
			var showedReasoning = _showReasoning;
			Think = think ?? "";
			Message = message ?? "";
			if(!HasReasoning) _showReasoning = false;
			else if(streaming && Role != MessageRole.User) _showReasoning = Message.Length == 0;
			var textChanged = DisplayText != oldText;
			if(textChanged || hadReasoning != HasReasoning || showedReasoning != _showReasoning) Changed?.Invoke(this, textChanged);
		}
	}
}