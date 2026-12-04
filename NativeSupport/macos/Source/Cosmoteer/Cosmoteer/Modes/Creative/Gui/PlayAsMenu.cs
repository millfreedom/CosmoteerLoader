using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Input;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.Gui;

/// <summary>
/// The "Play As" menu containing options for which player index the local player is assigned.
/// </summary>
internal class PlayAsMenu : MenuSubCategory
{
	/// <summary>
	/// Sets the player index of the player that sends the input.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetPlayerIndex")]
	public class MPSetPlayerIndexInput : MPInput
	{
		/// <summary>
		/// The new index for the player.
		/// </summary>
		[Serialize]
		public int NewPlayerIndex { get; private set; }

		/// <summary>
		/// Creates a new MPSetPlayerIndexInput.
		/// </summary>
		public MPSetPlayerIndexInput(int newPlayerIndex)
		{
			NewPlayerIndex = newPlayerIndex;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			game.SetHumanPlayerIndex(playerID, NewPlayerIndex);
			game.GetPlayerState(NewPlayerIndex, deterministic: true);
		}
	}

	private readonly GameRoot _game;

	private readonly MenuToggleItem[] _indexButtons;

	/// <summary>
	/// Creates the PlayAsMenu.
	/// </summary>
	public PlayAsMenu(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
		TextProvider = Strings.KeyString("CreativeMode/PlayAs/Title");
		ToolTips.TextProvider = Strings.KeyString("CreativeMode/PlayAs/Tip");
		_indexButtons = new MenuToggleItem[9];
		for (int i = 0; i < 9; i++)
		{
			_indexButtons[i] = CreateIndexButton((i > 0) ? (i - 1) : (-4));
			MenuBox.AddChild(_indexButtons[i]);
		}
		BeforeFrameInput += OnUpdatingUIState;
		AfterFrameInput += OnHandlingHotkeys;
	}

	/// <summary>
	/// Creates a new index button that, when clicked, sets the local player index to the specified value.
	/// </summary>
	private MenuToggleItem CreateIndexButton(int playerIndex)
	{
		MenuToggleItem btn = new MenuToggleItem(ToggleButton.Style.Radio);
		btn.CloseWhenClicked = false;
		ITextProvider textProvider2;
		if (playerIndex < 0)
		{
			ITextProvider textProvider = Strings.KeyString("CreativeMode/PlayAs/AllPlayers");
			textProvider2 = textProvider;
		}
		else
		{
			ITextProvider textProvider = Strings.KeyStringFmt("CreativeMode/PlayAs/PlayerIndexFmt", playerIndex + 1);
			textProvider2 = textProvider;
		}
		btn.TextProvider = textProvider2;
		btn.ToolTips.TextProvider = ((playerIndex >= 0) ? Strings.KeyStringFmt("CreativeMode/PlayAs/PlayerIndexTipFmt", playerIndex + 1) : Strings.KeyStringFmt("CreativeMode/PlayAs/AllPlayersTipFmt", playerIndex + 1));
		btn.Clicked += delegate
		{
			_game.NetManager.EnqueueInput(new MPSetPlayerIndexInput(playerIndex));
		};
		return btn;
	}

	/// <summary>
	/// Called when hotkeys should be handled.
	/// </summary>
	private void OnHandlingHotkeys(object? sender, EventArgs e)
	{
		for (int i = 0; i < _indexButtons.Length; i++)
		{
			MenuToggleItem btn = _indexButtons[i];
			IInputButton input = ((i == 0) ? Inputs.CreativeMode.PlayAsAllPlayers : Inputs.CreativeMode.PlayAs[i - 1]);
			if (btn.IsInputActive && input.WasPressed)
			{
				_game.NetManager.EnqueueInput(new MPSetPlayerIndexInput(i - 1));
			}
		}
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		_indexButtons[0].IsSelected = _game.LocalPlayerIndex == -4;
		for (int i = 1; i < 9; i++)
		{
			_indexButtons[i].IsSelected = _game.LocalPlayerIndex == i - 1;
		}
	}
}
