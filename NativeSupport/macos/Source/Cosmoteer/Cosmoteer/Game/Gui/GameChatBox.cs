using System;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Multiplayer;
using Halfling;
using Halfling.Graphics;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Toggles;
using Halfling.Input;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// A movable and resizable window box that allows players to chat with each-other in-game by typing messages.
/// </summary>
internal class GameChatBox : BaseGameChatBox
{
	private bool _wasJustOpened;

	/// <summary>
	/// Creates a new ChatWindows that uses the specified channel to chat.
	/// </summary>
	public GameChatBox(IChatProvider chatProvider, ListDataSource<ChatRecord> messages, Func<int>? getTeam)
		: base(chatProvider, messages, getTeam)
	{
		_textField.BlockOtherInputWhileFocused = true;
		_textField.StateDisabledTextRenderer.Color = Color.TransparentWhite;
		_textField.BeforeInputWhileFocused(delegate
		{
			if (!_wasJustOpened)
			{
				IInputFilter inputFilter = App.Input.InputFilter;
				App.Input.InputFilter = null;
				bool wasPressed = Inputs.Multiplayer.SendChat.WasPressed;
				App.Input.InputFilter = inputFilter;
				if (wasPressed)
				{
					SelfInputActive = false;
				}
			}
			else
			{
				_wasJustOpened = false;
			}
		});
		_textField.ComponentToggles[_textField.NineSlice] = new SelfInputActiveStateToggle(this, onWhenActive: true);
		_sendBtn.ComponentToggles[_sendBtn.StateDisabledNineSlice] = new AndToggle(new SelfInputActiveStateToggle(this, onWhenActive: true), _sendBtn.ComponentToggles[_sendBtn.StateDisabledNineSlice]);
		_sendBtn.ComponentToggles[_sendBtn.StateDisabledTextRenderer] = new AndToggle(new SelfInputActiveStateToggle(this, onWhenActive: true), _sendBtn.ComponentToggles[_sendBtn.StateDisabledTextRenderer]);
		if (_teamToggle != null)
		{
			_teamToggle.ComponentToggles[_teamToggle.StateDisabledNineSlice] = new AndToggle(new SelfInputActiveStateToggle(this, onWhenActive: true), _teamToggle.ComponentToggles[_teamToggle.StateDisabledNineSlice]);
			_teamToggle.ComponentToggles[_teamToggle.StateDisabledTextRenderer] = new AndToggle(new SelfInputActiveStateToggle(this, onWhenActive: true), _teamToggle.ComponentToggles[_teamToggle.StateDisabledTextRenderer]);
			_teamToggle.ComponentToggles[_teamToggle.SelectedDisabledNineSlice] = new AndToggle(new SelfInputActiveStateToggle(this, onWhenActive: true), _teamToggle.ComponentToggles[_teamToggle.SelectedDisabledNineSlice]);
			_teamToggle.ComponentToggles[_teamToggle.DeselectedDisabledNineSlice] = new AndToggle(new SelfInputActiveStateToggle(this, onWhenActive: true), _teamToggle.ComponentToggles[_teamToggle.DeselectedDisabledNineSlice]);
		}
		_textField.InputActivated += delegate
		{
			while (App.Keyboard.TypedCharacterCount > 0)
			{
				App.Keyboard.DequeueTypedChar();
			}
			_textField.FocusController.RequestFocus();
			_wasJustOpened = true;
		};
	}
}
