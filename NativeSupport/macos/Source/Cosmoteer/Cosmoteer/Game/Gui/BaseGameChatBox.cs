using System;
using Cosmoteer.Gui;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Multiplayer;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Toggles;

namespace Cosmoteer.Game.Gui;

internal abstract class BaseGameChatBox : ChatBox
{
	private const int TIMEOUT = 30;

	protected BaseGameChatBox(IChatProvider chatProvider, ListDataSource<ChatRecord> messages, Func<int>? getTeam)
		: base(chatProvider, playSounds: true, registerEventSubscribers: true, messages, getTeam)
	{
		Size = new Vector2(450f, 250f);
		SelfInputActive = false;
		InputBlockMode = InputBlockMode.Never;
		_messagesBox.VerticalScrollBar.Width = 0f;
		_messagesBox.Children.ChildAdded += (object? sender, ChildEventArgs<Label> args) =>
		{
			args.Child.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		};
		foreach (Label lbl in _messagesBox.Children)
		{
			lbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		}
		_messagesBox.ComponentToggles[_messagesBox.NineSlice] = new SelfInputActiveStateToggle(this, onWhenActive: true);
		_messagesBox.ComponentToggles[_blurRenderer] = new SelfInputActiveStateToggle(this, onWhenActive: true);
		SelfInputActivated += delegate
		{
			ShowAllMessages();
			_messagesBox.VerticalScrollBar.Width = ScrollBox.Default.VerticalScrollBar.Width;
			InputBlockMode = InputBlockMode.Always;
			Root.AddOneTimePreInputOrDrawCallback(delegate
			{
				_messagesBox.VerticalScrollBar.Value = _messagesBox.VerticalScrollBar.MaxValue;
			}, int.MaxValue);
		};
		SelfInputDeactivated += delegate
		{
			HideOldMessages();
			_messagesBox.VerticalScrollBar.Width = 0f;
			InputBlockMode = InputBlockMode.Never;
			Root.AddOneTimePreInputOrDrawCallback(delegate
			{
				_messagesBox.VerticalScrollBar.Value = _messagesBox.VerticalScrollBar.MaxValue;
			}, int.MaxValue);
		};
		this.BeforeInputWhileActive(delegate
		{
			if (Inputs.Game.Chat.WasPressed)
			{
				OnChatPressed();
			}
			if (!SelfInputActive)
			{
				HideOldMessages();
			}
		});
	}

	protected virtual void OnChatPressed()
	{
		SelfInputActive = !SelfInputActive;
	}

	/// <summary>
	/// Hides all messages older than the <see cref="F:Cosmoteer.Game.Gui.BaseGameChatBox.TIMEOUT" /> period.
	/// </summary>
	private void HideOldMessages()
	{
		int i = _messagesBox.Children.Count - 1;
		while (i >= 0 && _messagesBox.Children[i].SelfActive)
		{
			if (Messages[i].Time < App.Clock.Time - 30f)
			{
				_messagesBox.Children[i].SelfActive = false;
			}
			i--;
		}
	}

	/// <summary>
	/// Shows all messages, even those older than the <see cref="F:Cosmoteer.Game.Gui.BaseGameChatBox.TIMEOUT" /> period.
	/// </summary>
	private void ShowAllMessages()
	{
		for (int i = 0; i < Messages.Count; i++)
		{
			_messagesBox.Children[i].SelfActive = true;
		}
	}
}
