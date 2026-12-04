using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Graphics;
using Halfling.Gui.Dialogs;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// The selection state active when the player has entered FTL jump mode in the galaxy map.
/// </summary>
internal class MapFtlJumpState : BaseSelectionState
{
	/// <summary>
	/// Gets the map rules.
	/// </summary>
	public MapRules Rules => Game.Map.Rules;

	/// <summary>
	/// Gets the time at which this state was activated.
	/// </summary>
	public Time TimeActivated { get; private set; }

	/// <summary>
	/// Creates the MapFtlJumpState.
	/// </summary>
	public MapFtlJumpState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public override void OnSelected()
	{
		TimeActivated = App.Clock.Time;
	}

	/// <summary>
	/// Draws the state immediately before the galaxy map is drawn (but on top of node connections).
	/// </summary>
	public override void DrawMapUnderlay(float scale)
	{
		if (!Game.Gui.Reacted)
		{
			MapNode dest = Map.Nodes.GetNodeUnderCursor();
			if (dest != null && Map.Nodes.CanJumpTo(dest))
			{
				Map.Nodes.DrawCoursePath(dest);
			}
			else
			{
				Map.Nodes.DrawCourseLine(Game.CurrentMapNode.Location, Map.WorldMouseLoc, new Color(1f, 1f, 1f, 0.5f));
			}
		}
	}

	/// <summary>
	/// Draws the state immediately after the galaxy map is drawn.
	/// </summary>
	public override void DrawMapOverlay(float scale)
	{
		if (Game.Gui.Reacted)
		{
			return;
		}
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		GetShipsToJump(ships);
		if (ships.Count == 0)
		{
			return;
		}
		using TempDictionary<Ship, int> fuelCostPerShip = TempDictionary<Ship, int>.Alloc();
		MapNode dest = Map.Nodes.GetNodeUnderCursor();
		int totalCost;
		bool canAfford;
		float distance;
		if (dest != null && Map.Nodes.CanJumpTo(dest))
		{
			totalCost = Map.GetTotalFtlJumpFuelCost(ships, dest, out canAfford, out distance, fuelCostPerShip);
			Game.Cursor = Game.Gui.Rules.FtlJumpCursor;
		}
		else
		{
			distance = Game.CurrentMapNode.Location.DistanceTo(Map.WorldMouseLoc);
			totalCost = Map.GetTotalFtlJumpFuelCost(ships, distance, out canAfford, fuelCostPerShip);
			Game.Cursor = WidgetRules.Instance.InvalidCursor;
		}
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			if (ships.Count == 1)
			{
				int available = ships[0].Ftl.GetTotalFuel();
				sb.AppendLine(Strings.FormatText("GalaxyMap/JumpDistanceFmt", distance));
				sb.Append(totalCost.ToXmlFuelCostAndAvailableString(available));
			}
			else
			{
				foreach (Ship ship in ships)
				{
					int cost = fuelCostPerShip.GetCount(ship);
					int available2 = ship.Ftl.GetTotalFuel();
					StringBuilder stringBuilder = sb;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 2, stringBuilder);
					handler.AppendFormatted(ship.Metadata.XmlShipName);
					handler.AppendLiteral(": ");
					handler.AppendFormatted(cost.ToXmlFuelCostAndAvailableString(available2));
					stringBuilder.AppendLine(ref handler);
				}
				sb.Append(Strings.FormatText("GalaxyMap/TotalFuelCostFmt", totalCost.ToXmlFuelCostString(canAfford)));
			}
			BaseSelectionState.DrawTextUnderCursor(sb.ToString());
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		if (Inputs.General.UIClick.WasPressed)
		{
			MapNode dest = Map.Nodes.GetNodeUnderCursor();
			if (dest != null && Map.Nodes.CanJumpTo(dest))
			{
				PlotCourse(dest);
			}
			else
			{
				Game.Gui.PlayErrorSound();
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to plot an FTL course.
	/// </summary>
	private async void PlotCourse(MapNode dest)
	{
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		GetShipsToJump(ships);
		using TempDictionary<Ship, int> fuelCostPerShip = TempDictionary<Ship, int>.Alloc();
		Map.GetTotalFtlJumpFuelCost(ships, dest, out var canAfford, out var _, fuelCostPerShip);
		if (!canAfford)
		{
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				sb.AppendLine(Strings.GetText("GalaxyMap/InsufficientFuel"));
				sb.AppendLine();
				foreach (Ship ship in ships)
				{
					int cost = fuelCostPerShip[ship];
					int available = ship.Ftl.GetTotalFuel();
					StringBuilder stringBuilder = sb;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 2, stringBuilder);
					handler.AppendFormatted(ship.Metadata.XmlShipName);
					handler.AppendLiteral(": ");
					handler.AppendFormatted(cost.ToXmlFuelCostAndAvailableString(available));
					stringBuilder.AppendLine(ref handler);
				}
				if (await TwoButtonDialog.Show(sb.ToString()) == TwoButtonDialog.DialogResponse.Option2)
				{
					return;
				}
			}
		}
		Game.NetManager.EnqueueInput(new MPSetDestinationMapNodeInput(dest, playLocalSound: true));
		Game.Gui.StateSelectionManager.ClearSelected();
	}

	/// <summary>
	/// Fills the specified list with the ships that will be jumping.
	/// </summary>
	private void GetShipsToJump(List<Ship> ships)
	{
		ships.AddRange(Sim.Ships.HumanPlayerSignificantShips.Where((Ship s) => s.Ftl.HasFtlDrives));
	}
}
