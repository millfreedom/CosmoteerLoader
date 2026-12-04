using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Repairs;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// The selection state active when the player has the repair tool selected.
/// </summary>
internal class RepairPartState : BaseBuildState
{
	private readonly HashSet<object> _repairedObjects = new HashSet<object>();

	private bool? _isRepairing;

	private bool _showingInsufficient;

	/// <summary>
	/// Creates the RepairPartState.
	/// </summary>
	public RepairPartState(GameRoot game, IBuildModeProvider buildModeProvider)
		: base(game, buildModeProvider)
	{
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	protected override void DrawOverlayImpl()
	{
		GetRepairableObjectUnderCursor(out DestroyedPart destroyedPart, out DestroyedDoor destroyedDoor, out Part damagedPart);
		Ship ship = destroyedPart?.Ship ?? destroyedDoor?.Ship ?? damagedPart?.Ship;
		if (ship == null)
		{
			Part physicalPartUnderCursor = Sim.PlayerInput.GetSingleSelectedShip()?.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
			if (physicalPartUnderCursor != null && physicalPartUnderCursor.Damage > 0)
			{
				Sim.Overlays.DrawStatusBarsFor(physicalPartUnderCursor, drawControlGroups: false, drawProgressBars: false);
			}
			return;
		}
		bool allowRepairDebt = Sim.Mode.GetConstructionMode(ship) != ConstructionMode.InstantFree && Game.Mode.AllowDebt;
		if (destroyedPart != null)
		{
			if (!ship.IsConstructionLegal)
			{
				return;
			}
			if (Settings.PartToolTips)
			{
				Game.Gui.SetGameObjectForToolTip(destroyedPart);
			}
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				Rules.RepairPartNineSlice.Draw(destroyedPart.Rect, Direction.Zero, Color.White);
			}
			using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
			bool hireCrew = Sim.Mode.RepairHiresCrew(ship) && Sim.Mode.AllowAddCrew(ship, automatic: true);
			sui.TryRebuildPart(destroyedPart, Settings.RepairAutoDoors, hireCrew, out var reasons);
			if (BaseSelectionState.TryGetInvalidReasonText(reasons, out string invalidReasonText))
			{
				BaseSelectionState.DrawTextUnderCursor(invalidReasonText);
				return;
			}
			using ShipCost cost = sui.GetTotalPhysicalCost(MPValueType.Displayed, null, null, returnFinalCost: true, isBuild: false);
			DrawCostTextUnderCursor(cost, ship, !allowRepairDebt);
			return;
		}
		if (destroyedDoor != null)
		{
			if (!ship.IsConstructionLegal)
			{
				return;
			}
			if (Settings.PartToolTips)
			{
				Game.Gui.SetGameObjectForToolTip(destroyedDoor);
			}
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				Rect r = Rect.CenteredOn(destroyedDoor.Location.Center, destroyedDoor.Rules.GetDoorSize(destroyedDoor.Location.Orientation));
				Rules.RepairPartNineSlice.Draw(r, Direction.Zero, Color.White);
			}
			using ShipUpdateInfo sui2 = ShipUpdateInfo.Alloc(ship);
			sui2.TryRebuildDoor(destroyedDoor, out var reasons2);
			if (BaseSelectionState.TryGetInvalidReasonText(reasons2, out string invalidReasonText2))
			{
				BaseSelectionState.DrawTextUnderCursor(invalidReasonText2);
				return;
			}
			using ShipCost cost2 = sui2.GetTotalPhysicalCost(MPValueType.Displayed, null, null, returnFinalCost: true, isBuild: false);
			DrawCostTextUnderCursor(cost2, ship, !allowRepairDebt);
			return;
		}
		if (damagedPart == null)
		{
			return;
		}
		if (ship.IsConstructionLegal)
		{
			if (Settings.PartToolTips)
			{
				Game.Gui.SetGameObjectForToolTip(damagedPart);
			}
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				Rules.RepairPartNineSlice.Draw(damagedPart.Rect, Direction.Zero, Color.White);
			}
		}
		Sim.Overlays.DrawStatusBarsFor(damagedPart, drawControlGroups: false, drawProgressBars: false);
		if (!ship.IsConstructionLegal)
		{
			return;
		}
		using ShipUpdateInfo sui3 = ShipUpdateInfo.Alloc(ship);
		sui3.RepairPart(damagedPart);
		using ShipCost cost3 = sui3.GetTotalPhysicalCost(MPValueType.Displayed, null, null, returnFinalCost: true, isBuild: false);
		DrawCostTextUnderCursor(cost3, ship, !allowRepairDebt);
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	protected override void InputImpl()
	{
		Game.Cursor = Rules.RepairCursor;
		if ((bool)Inputs.Game.UseTool)
		{
			GetRepairableObjectUnderCursor(out DestroyedPart destroyedPart, out DestroyedDoor destroyedDoor, out Part damagedPart);
			Ship ship = destroyedPart?.Ship ?? destroyedDoor?.Ship ?? damagedPart?.Ship;
			if (ship == null || !ship.IsConstructionLegal)
			{
				return;
			}
			InvalidReasons reasons;
			if (destroyedPart != null)
			{
				if (!_repairedObjects.Add(destroyedPart) || _isRepairing == false)
				{
					return;
				}
				_isRepairing = true;
				using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
				bool hireCrew = Sim.Mode.RepairHiresCrew(ship) && Sim.Mode.AllowAddCrew(ship, automatic: true);
				if (sui.TryRebuildPart(destroyedPart, Settings.RepairAutoDoors, hireCrew, out reasons))
				{
					ApplyRepairs(sui, destroyedPart.WorldCenter, defaultAllowPartial: false);
					return;
				}
				if (Inputs.Game.UseTool.WasPressed)
				{
					PlayErrorSound();
					Game.Gui.FlashProhibitingPart(destroyedPart, flashProhibitedZone: false, blueprintMode: false);
				}
				_repairedObjects.Remove(destroyedPart);
				return;
			}
			if (destroyedDoor != null)
			{
				if (!_repairedObjects.Add(destroyedDoor) || _isRepairing == false)
				{
					return;
				}
				_isRepairing = true;
				using ShipUpdateInfo sui2 = ShipUpdateInfo.Alloc(ship);
				if (sui2.TryRebuildDoor(destroyedDoor, out reasons))
				{
					ApplyRepairs(sui2, destroyedDoor.WorldCenter, defaultAllowPartial: false);
					return;
				}
				if (Inputs.Game.UseTool.WasPressed)
				{
					PlayErrorSound();
					FlashProhibitingDoor(destroyedDoor);
				}
				_repairedObjects.Remove(destroyedDoor);
				return;
			}
			if (damagedPart == null || !_repairedObjects.Add(damagedPart))
			{
				return;
			}
			ConstructionManager? optionalConstructionManager = ship.OptionalConstructionManager;
			if ((optionalConstructionManager == null || !optionalConstructionManager.IsRepairQueued(damagedPart)) && _isRepairing != false)
			{
				_isRepairing = true;
				using ShipUpdateInfo sui3 = ShipUpdateInfo.Alloc(ship);
				sui3.RepairPart(damagedPart);
				ApplyRepairs(sui3, damagedPart.WorldCenter, defaultAllowPartial: true);
				ConstructionManager cm = ship.OptionalConstructionManager;
				if (cm != null)
				{
					_repairedObjects.AddRange(cm.QueuedPartRepairs);
				}
				return;
			}
			if (_isRepairing != true)
			{
				_isRepairing = false;
				Game.NetManager.EnqueueInput(new MPCancelRepairInput(damagedPart));
				App.Audio.Play(Rules.BlueprintDeleteSound, AudioGroups.Interface);
				_repairedObjects.AddRange(ship.Parts.RepairableParts.DamagedRepairableParts);
				_repairedObjects.AddRange(ship.Parts.RepairableParts.SoftRepairableParts);
			}
		}
		else
		{
			_repairedObjects.Clear();
			_isRepairing = null;
		}
	}

	/// <summary>
	/// Applies the specified ShipUpdateInfo as repairs to the ship.
	/// </summary>
	private async void ApplyRepairs(ShipUpdateInfo sui, Vector2 worldCenter, bool defaultAllowPartial)
	{
		using (sui.Retain())
		{
			using ShipCost cost = sui.GetTotalPhysicalCost(MPValueType.Displayed, null, null, returnFinalCost: true, isBuild: false);
			using TempList<ID<ResourceRules>> insufficientResources = TempList<ID<ResourceRules>>.Alloc();
			bool allowPartialConstruction = (defaultAllowPartial || (bool)Inputs.Design.ConfirmPartialBuild) && Sim.Mode.AllowInsufficientResources(sui.Ship);
			bool canPlayerAfford = cost.CanLocalPlayerAfford(sui.Ship, out var insufficientCredits, insufficientResources, MPValueType.Displayed);
			if (!allowPartialConstruction && !(await Game.Gui.ValidateRepairDebt(cost, sui.Ship)))
			{
				PlayErrorSound();
				if (!_showingInsufficient)
				{
					_showingInsufficient = true;
					string text = ShipCost.GetInsufficientText(insufficientCredits, insufficientResources);
					Game.Gui.CreateFloatingText(text, Sim.WorldMouseLoc, WidgetRules.Instance.BadTextColor, 1f, null, 1f, xmlFormatting: false, () =>
					{
						_showingInsufficient = false;
					});
					if (insufficientCredits)
					{
						Game.Gui.PlayerMoneyLabel.Flash(Game.Rules.GameGui.Build.ErrorFlashCount, Game.Rules.GameGui.Build.ErrorFlashInterval);
					}
					else
					{
						Game.Gui.PlayerResourcesDisplay.FlashResources(insufficientResources, Game.Rules.GameGui.Build.ErrorFlashCount, Game.Rules.GameGui.Build.ErrorFlashInterval);
					}
				}
				return;
			}
			UpdateShipFlags flags = UpdateShipFlags.DestroyBlocking;
			flags = (UpdateShipFlags)((int)flags | ((!sui.IsRepairOnly()) ? 1 : 2));
			if (allowPartialConstruction)
			{
				flags |= UpdateShipFlags.AllowPartialConstruction;
			}
			Game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, flags));
			if (canPlayerAfford)
			{
				CreateFloatingCostText(cost, worldCenter);
			}
			if (Sim.Mode.GetConstructionMode(sui.Ship) == ConstructionMode.CrewResources)
			{
				App.Audio.Play(Rules.BlueprintAddSound, AudioGroups.Interface);
			}
			else
			{
				App.Audio.Play(Rules.RepairSound, AudioGroups.Effects);
			}
		}
	}

	/// <summary>
	/// Outputs a part or door to rebuild or repair.
	/// </summary>
	private void GetRepairableObjectUnderCursor(out DestroyedPart? destroyedPart, out DestroyedDoor? destroyedDoor, out Part? damagedPart)
	{
		destroyedPart = null;
		destroyedDoor = null;
		damagedPart = null;
		foreach (Ship ship in Sim.PlayerInput.SelectedShips)
		{
			Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
			if (Settings.RepairAutoDoors)
			{
				destroyedPart = ship.DestroyedParts.GetPartUnderShipPoint(shipMouseLoc);
				if (destroyedPart != null)
				{
					break;
				}
				destroyedDoor = ship.DestroyedDoors.GetDoorUnderShipPoint(shipMouseLoc);
				if (destroyedDoor != null)
				{
					break;
				}
			}
			else
			{
				destroyedDoor = ship.DestroyedDoors.GetDoorUnderShipPoint(shipMouseLoc);
				if (destroyedDoor != null)
				{
					break;
				}
				destroyedPart = ship.DestroyedParts.GetPartUnderShipPoint(shipMouseLoc);
				if (destroyedPart != null)
				{
					break;
				}
			}
			Part existingPart = ship.Parts.GetPartUnderShipPoint(shipMouseLoc);
			if (existingPart != null && existingPart.NeedsRepair && (existingPart.Flags & PartFlags.SpawnedFromDestroyed) == 0 && ship.OptionalConstructionManager?.GetQueuedConstruction(existingPart) == null)
			{
				ConstructionManager? optionalConstructionManager = ship.OptionalConstructionManager;
				if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(existingPart, includeUnderlying: true))
				{
					damagedPart = existingPart;
					break;
				}
			}
		}
	}
}
