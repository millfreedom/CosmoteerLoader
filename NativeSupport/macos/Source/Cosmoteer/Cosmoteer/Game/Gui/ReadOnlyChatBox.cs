using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Multiplayer;
using Halfling.Gui.Components.DataBinding;

namespace Cosmoteer.Game.Gui;

internal class ReadOnlyChatBox : BaseGameChatBox
{
	public ReadOnlyChatBox(IChatProvider chatProvider, ListDataSource<ChatRecord> messages)
		: base(chatProvider, messages, null)
	{
		_textField.SelfActive = false;
		_sendBtn.SelfActive = false;
		if (_teamToggle != null)
		{
			_teamToggle.SelfActive = false;
		}
	}

	protected override void OnChatPressed()
	{
		if (SelfInputActive)
		{
			SelfInputActive = false;
		}
		else if (Messages.Count > 0)
		{
			SelfInputActive = true;
		}
	}
}
