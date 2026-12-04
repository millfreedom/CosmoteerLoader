using System;
using System.Collections.Generic;
using Cosmoteer.Backgrounds;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Gui;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.Gui;

/// <summary>
/// The "Change Background" menu allowing the player to change the game background.
/// </summary>
internal class SetBackgroundMenu : MenuSubCategory
{
	/// <summary>
	/// Sets the background.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetBackground")]
	public class MPSetBackgroundInput : MPInput
	{
		/// <summary>
		/// The ID of the new background.
		/// </summary>
		[Serialize]
		public ID<BackgroundStyleRules> StyleID { get; private set; }

		/// <summary>
		/// The seed used to generate the background.
		/// </summary>
		[Serialize]
		public ulong Seed { get; private set; }

		/// <summary>
		/// Creates a new MPSetBackgroundInput.
		/// </summary>
		public MPSetBackgroundInput(ID<BackgroundStyleRules> styleID, ulong seed)
		{
			StyleID = styleID;
			Seed = seed;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			BackgroundStyleRules rules = game.Rules.Backgrounds.GetStyleByID(StyleID);
			if (rules != null)
			{
				game.Sim.Rendering.SetBackground(rules, Seed);
			}
		}
	}

	private readonly GameRoot _game;

	private readonly Dictionary<ID<BackgroundStyleRules>, MenuToggleItem> _backgroundButtons = new Dictionary<ID<BackgroundStyleRules>, MenuToggleItem>();

	/// <summary>
	/// Creates the SetBackgroundMenu.
	/// </summary>
	public SetBackgroundMenu(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
		TextProvider = Strings.KeyString("CreativeMode/SetBackground/Title");
		ToolTips.TextProvider = Strings.KeyString("CreativeMode/SetBackground/Tip");
		BackgroundStyleRules[] styles = game.Rules.Backgrounds.Styles;
		foreach (BackgroundStyleRules style in styles)
		{
			if (style.InGameBackground)
			{
				MenuToggleItem btn = new MenuToggleItem(ToggleButton.Style.Radio);
				btn.TextProvider = style.NameKey;
				btn.CloseWhenClicked = false;
				btn.Clicked += delegate
				{
					_game.NetManager.EnqueueInput(new MPSetBackgroundInput(style.ID, App.Rand.UInt64()));
				};
				MenuBox.AddChild(btn);
				_backgroundButtons.Add(style.ID, btn);
			}
		}
		BeforeFrameInput += OnUpdatingUIState;
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		foreach (var (id, btn) in _backgroundButtons)
		{
			btn.IsSelected = _game.Sim.Rendering.Background.Key.Style == id;
		}
	}
}
