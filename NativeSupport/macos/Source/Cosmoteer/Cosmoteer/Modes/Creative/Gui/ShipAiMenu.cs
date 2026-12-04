using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Simulation;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.Gui;

/// <summary>
/// The "AI" sub-menu of the ship context menu.
/// </summary>
internal class ShipAiMenu : MenuSubCategory
{
	/// <summary>
	/// Sets the AI of specified ships.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetAI")]
	public class MPSetAIInput : MPInput
	{
		/// <summary>
		/// Gets a modifiable collection of the ships whose AIs should be set.
		/// </summary>
		[Serialize(ReadContentOnly = true)]
		public List<Ship?> Ships { get; } = new List<Ship>();

		/// <summary>
		/// Gets the type of AI that should be set, or null to remove any AIs.
		/// </summary>
		[Serialize]
		public ID<ShipAIRules>? AIType { get; private set; }

		/// <summary>
		/// Creates a new MPSetAIInput.
		/// </summary>
		public MPSetAIInput()
		{
		}

		/// <summary>
		/// Creates a new MPSetAIInput.
		/// </summary>
		public MPSetAIInput(IEnumerable<Ship> ships, ID<ShipAIRules>? aiType)
		{
			Ships.AddRange(ships);
			AIType = aiType;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			ShipAIRules aiRules = (AIType.HasValue ? GameApp.Rules.ShipAIs[AIType.Value] : null);
			foreach (Ship ship in Ships)
			{
				if (ship != null)
				{
					ship.AI = ((aiRules != null) ? new ShipAI(aiRules) : null);
				}
			}
		}
	}

	private readonly MenuToggleItem _noneButton;

	private readonly List<MenuToggleItem> _aiButtons = new List<MenuToggleItem>();

	/// <summary>
	/// Gets the GameRoot that owns this ShipAiMenu.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for all of the ship AIs.
	/// </summary>
	public Dictionary<ID<ShipAIRules>, ShipAIRules> Rules => GameApp.Rules.ShipAIs;

	/// <summary>
	/// Creates the ShipAiMenu.
	/// </summary>
	public ShipAiMenu(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		TextProvider = Strings.KeyString("CreativeMode/Ai/Title");
		_noneButton = AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString("CreativeMode/Ai/None"));
		_noneButton.Clicked += delegate
		{
			Game.NetManager.EnqueueInput(new MPSetAIInput(Sim.PlayerInput.SelectedShips, null));
		};
		AddSeparator();
		foreach (ShipAIRules ai in Rules.Values.Where((ShipAIRules shipAIRules) => shipAIRules.IsAvailableInCreativeMode))
		{
			ITextProvider name = ai.NameKey ?? Strings.KeyString("Misc/Unknown");
			MenuToggleItem item = AddToggleItem(ToggleButton.Style.Radio, name);
			item.SelectionController.EnableSelect = false;
			item.SelectionController.EnableDeselect = false;
			item.UserData = ai;
			item.ToolTips.TextProvider = Strings.KeyStringFmt("CreativeMode/Ai/TipFmt", name);
			item.Clicked += delegate
			{
				Game.NetManager.EnqueueInput(new MPSetAIInput(Sim.PlayerInput.SelectedShips, ai.ID));
			};
			_aiButtons.Add(item);
		}
		this.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		_noneButton.IsSelected = Sim.PlayerInput.SelectedShips.Any((Ship ship) => ship.AI == null);
		foreach (MenuToggleItem item in _aiButtons)
		{
			item.IsSelected = Sim.PlayerInput.SelectedShips.Any((Ship ship) => ship.AI?.Rules == item.UserData);
		}
	}
}
