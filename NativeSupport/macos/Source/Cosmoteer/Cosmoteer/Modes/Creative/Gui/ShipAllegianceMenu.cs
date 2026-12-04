using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.Gui;

/// <summary>
/// The "Allegiance" sub-menu of the ship context menu.
/// </summary>
internal class ShipAllegianceMenu : MenuSubCategory
{
	/// <summary>
	/// Sets the allegiance of specified ships.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetAllegiance")]
	public class MPSetAllegianceInput : MPInput
	{
		/// <summary>
		/// Gets a modifiable collection of the ships whose allegiance should be set.
		/// </summary>
		[Serialize(ReadContentOnly = true)]
		public List<Ship?> Ships { get; } = new List<Ship>();

		/// <summary>
		/// Gets the allegiance to which the ships should be set.
		/// </summary>
		[Serialize]
		public int Allegiance { get; private set; }

		/// <summary>
		/// Creates a new MPSetAllegianceInput.
		/// </summary>
		public MPSetAllegianceInput()
		{
		}

		/// <summary>
		/// Creates a new MPSetAllegianceInput.
		/// </summary>
		public MPSetAllegianceInput(IEnumerable<Ship> ships, int allegiance)
		{
			Ships.AddRange(ships);
			Allegiance = allegiance;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			foreach (Ship ship in Ships)
			{
				if (ship != null)
				{
					ship.Metadata.PlayerIndex = Allegiance;
				}
			}
		}
	}

	private readonly Dictionary<int, MenuToggleItem> _playerButtons = new Dictionary<int, MenuToggleItem>();

	/// <summary>
	/// Gets the GameRoot that owns this ShipAllegianceMenu.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Creates the ShipAllegianceMenu.
	/// </summary>
	public ShipAllegianceMenu(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		TextProvider = Strings.KeyString("CreativeMode/Allegiance/Title");
		for (int i = 0; i < 8; i++)
		{
			AddAllegianceButton(i, Strings.KeyStringFmt("CreativeMode/Allegiance/PlayerIndexFmt", i + 1), Strings.KeyStringFmt("CreativeMode/Allegiance/PlayerIndexTipFmt", i + 1));
		}
		AddSeparator();
		AddAllegianceButton(-1, Strings.KeyString("CreativeMode/Allegiance/Neutral"), Strings.KeyString("CreativeMode/Allegiance/NeutralTip"));
		AddAllegianceButton(-2, Strings.KeyString("CreativeMode/Allegiance/Barbarian"), Strings.KeyString("CreativeMode/Allegiance/BarbarianTip"));
		AddAllegianceButton(-3, Strings.KeyString("CreativeMode/Allegiance/Junk"), Strings.KeyString("CreativeMode/Allegiance/JunkTip"));
		this.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Adds a button that sets the allegiance of the selected ships to the specified index.
	/// </summary>
	private void AddAllegianceButton(int playerIndex, ITextProvider name, ITextProvider tip)
	{
		MenuToggleItem item = AddToggleItem(ToggleButton.Style.Radio, name);
		item.ToolTips.TextProvider = tip;
		item.SelectionController.EnableSelect = false;
		item.SelectionController.EnableDeselect = false;
		item.Clicked += delegate
		{
			Game.NetManager.EnqueueInput(new MPSetAllegianceInput(Sim.PlayerInput.SelectedShips, playerIndex));
		};
		_playerButtons.Add(playerIndex, item);
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		foreach (KeyValuePair<int, MenuToggleItem> playerButton in _playerButtons)
		{
			var (playerIndex, btn) = playerButton;
			btn.IsSelected = Sim.PlayerInput.SelectedShips.Any((Ship ship) => ship.Metadata.PlayerIndex == playerIndex);
		}
	}
}
