using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Input;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to give a part a target.
/// </summary>
internal class PartTargeterButton : ImageListItem
{
	/// <summary>
	/// The base class for a selection state that issues the target command.
	/// </summary>
	private class TargeterState : BaseSelectionState
	{
		private readonly PartTargeterGuiRules _rules;

		/// <summary>
		/// If true, clicking on the miniview shouldn't focus the main view on its tracked ship.
		/// </summary>
		public override bool DisableMiniviewClickToFocus => true;

		/// <summary>
		/// Creates a new TargeterState.
		/// </summary>
		public TargeterState(GameRoot game, PartTargeterGuiRules rules)
			: base(game)
		{
			_rules = rules;
		}

		/// <summary>
		/// Draws the state immediately before the scene is drawn.
		/// </summary>
		public override void DrawUnderlay()
		{
			foreach (PartTargeterTypes type in GetTargeterTypes())
			{
				bool success = false;
				if (type == PartTargeterTypes.Ships)
				{
					success = DrawShipTargetUnderlays(miniview: false);
				}
				if (success)
				{
					break;
				}
			}
		}

		/// <summary>
		/// Draws the state immediately after the scene is drawn.
		/// </summary>
		public override void DrawOverlay()
		{
			foreach (PartTargeterTypes type in GetTargeterTypes())
			{
				bool success = false;
				switch (type)
				{
				case PartTargeterTypes.Ships:
					success = DrawShipTargetOverlays(miniview: false);
					if (success && _rules.TargetObjectCursor != null)
					{
						Game.Cursor = _rules.TargetObjectCursor;
					}
					break;
				case PartTargeterTypes.Parts:
					success = DrawPartTargetOverlays(miniview: false);
					if (success && _rules.TargetObjectCursor != null)
					{
						Game.Cursor = _rules.TargetObjectCursor;
					}
					break;
				}
				if (success)
				{
					break;
				}
			}
		}

		/// <summary>
		/// Draws the state immediately after the miniview scene is drawn.
		/// </summary>
		public override void DrawMiniviewOverlay()
		{
			foreach (PartTargeterTypes type in GetTargeterTypes())
			{
				bool success = false;
				switch (type)
				{
				case PartTargeterTypes.Ships:
					success = DrawShipTargetUnderlays(miniview: true) | DrawShipTargetOverlays(miniview: true);
					if (success && _rules.TargetObjectCursor != null)
					{
						Game.Cursor = _rules.TargetObjectCursor;
					}
					break;
				case PartTargeterTypes.Parts:
					success = DrawPartTargetOverlays(miniview: true);
					if (success && _rules.TargetObjectCursor != null)
					{
						Game.Cursor = _rules.TargetObjectCursor;
					}
					break;
				}
				if (success)
				{
					break;
				}
			}
		}

		/// <summary>
		/// Handles user input immediately after the scene handles user input.
		/// </summary>
		public override void Input()
		{
			if (_rules.Cursor != null)
			{
				Game.Cursor = _rules.Cursor;
			}
			foreach (PartTargeterTypes type in GetTargeterTypes())
			{
				bool success = false;
				switch (type)
				{
				case PartTargeterTypes.Ships:
					success = InputShipTargets(miniview: false);
					break;
				case PartTargeterTypes.Parts:
					success = InputPartTargets(miniview: false);
					break;
				}
				if (success)
				{
					break;
				}
			}
		}

		/// <summary>
		/// Handles user input for the miniview.
		/// </summary>
		public override void InputMiniview()
		{
			if (_rules.Cursor != null)
			{
				Game.Cursor = _rules.Cursor;
			}
			foreach (PartTargeterTypes type in GetTargeterTypes())
			{
				bool success = false;
				switch (type)
				{
				case PartTargeterTypes.Ships:
					success = InputShipTargets(miniview: true);
					break;
				case PartTargeterTypes.Parts:
					success = InputPartTargets(miniview: true);
					break;
				}
				if (success)
				{
					break;
				}
			}
		}

		/// <summary>
		/// Handles drawing underlays beneath potential ship targets.
		/// </summary>
		private bool DrawShipTargetUnderlays(bool miniview)
		{
			Ship ship = (miniview ? Game.Gui.Miniview.TrackedShip : (Sim.PlayerInput.GetShipUnderCursor() ?? Game.Gui.GetMouseOverIndicatorShip()));
			if (ship != null && CanTarget(ship))
			{
				Color color = ((_rules.OverrideTentativeTargetCircle != null) ? Color.White : Settings.GetCurrentEnemyColor());
				CircleRenderer cr = _rules.OverrideTentativeTargetCircle ?? GameApp.Rules.Commands.WeaponTarget.TentativeTargetCircle;
				float radius = ship.GetWorldBoundingRadius(0.5f);
				float thicknessScale = (miniview ? Game.Gui.Miniview.CameraScale.Value : Sim.Camera.UniformScale);
				cr.Draw(ship.WorldCenter, radius, thicknessScale, color);
				return true;
			}
			return false;
		}

		/// <summary>
		/// Handles drawing underlays beneath potential ship targets.
		/// </summary>
		private bool DrawShipTargetOverlays(bool miniview)
		{
			Ship ship = (miniview ? Game.Gui.Miniview.TrackedShip : (Sim.PlayerInput.GetShipUnderCursor() ?? Game.Gui.GetMouseOverIndicatorShip()));
			if (ship != null && CanTarget(ship))
			{
				DrawTargetLines(ship.WorldCenter, miniview);
				return true;
			}
			return false;
		}

		/// <summary>
		/// Handles drawing overlays on top of potential part targets.
		/// </summary>
		private bool DrawPartTargetOverlays(bool miniview)
		{
			Part part = (miniview ? Game.Gui.Miniview.GetPartUnderCursor() : Sim.PlayerInput.GetPartUnderCursor());
			if (part != null && ValidatePart(part) && CanTarget(part))
			{
				DrawTargetLines(part.WorldCenter, miniview);
				Rect r = Rect.CenteredOn(part.WorldCenter, part.WorldSize);
				if (_rules.OverrideTentativeTargetNineSlice != null)
				{
					_rules.OverrideTentativeTargetNineSlice.Draw(r, part.Ship.Rotation, Color.White, part.Ship.UniformScale);
				}
				else
				{
					GameApp.Rules.Commands.WeaponTarget.TentativeTargetNineSlice.Draw(r, part.Ship.Rotation, Settings.GetCurrentEnemyColor(), part.Ship.UniformScale);
				}
				Sim.Overlays.DrawStatusBarsFor(part);
				if (Settings.PartToolTips)
				{
					Game.Gui.SetGameObjectForToolTip(part);
				}
				return true;
			}
			return false;
		}

		/// <summary>
		/// Draws targeting lines from all the relevant weapons to the specified location.
		/// </summary>
		private void DrawTargetLines(Vector2 worldTargetLoc, bool miniview)
		{
			if (_rules.TentativeTargetLine == null)
			{
				return;
			}
			float camScale = (miniview ? Game.Gui.Miniview.CameraScale.Value : Sim.Camera.WorldUniformScale);
			using TempList<PartUITargeter> uiTargeters = TempList<PartUITargeter>.Alloc();
			GetTargeters(uiTargeters);
			foreach (PartUITargeter targeter in uiTargeters)
			{
				foreach (ID<PartComponentRules> weaponID in targeter.Rules.Weapons)
				{
					Weapon weapon = targeter.Part.GetComponent<Weapon>(weaponID);
					_rules.TentativeTargetLine.Draw(weapon.WorldLocation, worldTargetLoc, Settings.GetCurrentEnemyColor(), Mathx.Pow(camScale, 0.5f));
				}
			}
		}

		/// <summary>
		/// Handles user input for targeting ships.
		/// </summary>
		private bool InputShipTargets(bool miniview)
		{
			if (Inputs.General.UIEitherClick.WasReleased)
			{
				Ship ship = (miniview ? Game.Gui.Miniview.TrackedShip : (Sim.PlayerInput.GetShipUnderCursor() ?? Game.Gui.GetMouseOverIndicatorShip()));
				if (ship != null)
				{
					bool append = _rules.AllowAppend && (bool)Inputs.Game.AppendSelection;
					if (DoTarget(ship, append))
					{
						Game.Gui.StateSelectionManager.ClearSelected();
						return true;
					}
				}
			}
			return false;
		}

		/// <summary>
		/// Handles user input for targeting parts.
		/// </summary>
		private bool InputPartTargets(bool miniview)
		{
			if (Inputs.General.UIEitherClick.WasReleased)
			{
				Part part = (miniview ? Game.Gui.Miniview.GetPartUnderCursor() : Sim.PlayerInput.GetPartUnderCursor());
				if (part != null && ValidatePart(part))
				{
					bool append = _rules.AllowAppend && (bool)Inputs.Game.AppendSelection;
					if (DoTarget(part, append))
					{
						Game.Gui.StateSelectionManager.ClearSelected();
						return true;
					}
				}
			}
			return false;
		}

		/// <summary>
		/// Targets the targeters on the specified object.
		/// </summary>
		/// <returns>Whether any targets were actually assigned.</returns>
		private bool DoTarget(ITarget target, bool append)
		{
			return DoTarget((PartUITargeter _) => target, append);
		}

		/// <summary>
		/// Targets the targeters on the specified object.
		/// </summary>
		/// <returns>Whether any targets were actually assigned.</returns>
		private bool DoTarget(Func<PartUITargeter, ITarget> getTarget, bool append)
		{
			using TempList<PartUITargeter> uiTargeters = TempList<PartUITargeter>.Alloc();
			GetTargeters(uiTargeters);
			if (uiTargeters.Count > 0)
			{
				MPEnqueueTargetsInput mpInput = new MPEnqueueTargetsInput(append, playLocalSound: true);
				foreach (PartUITargeter uiTargeter in uiTargeters)
				{
					if ((uiTargeter.Rules.RequiresCommand && !uiTargeter.Ship.Commands.CanExecuteCommandsFromLocalPlayer) || !uiTargeter.IsOperational)
					{
						continue;
					}
					ITarget target = getTarget(uiTargeter);
					if (!target.ExistsInSim(Sim) || uiTargeter.Part == target || (!_rules.AllowSameShipTarget && uiTargeter.Ship == target.Ship))
					{
						continue;
					}
					foreach (ID<PartComponentRules> weaponID in uiTargeter.Rules.Weapons)
					{
						Weapon weapon = uiTargeter.Part.GetComponent<Weapon>(weaponID);
						WeaponTarget wt = new WeaponTarget(weapon, target, weapon.Ship.Weapons.AllocLocalTargetID());
						mpInput.Targets.Add((weapon, wt));
					}
				}
				Game.NetManager.EnqueueInput(mpInput);
				return !mpInput.IsEmpty;
			}
			return false;
		}

		/// <summary>
		/// Returns whether the specified target can be targeted by any of the selected targeters.
		/// </summary>
		private bool CanTarget(ITarget target)
		{
			if (!target.ExistsInSim(Sim))
			{
				return false;
			}
			using TempList<PartUITargeter> uiTargeters = TempList<PartUITargeter>.Alloc();
			GetTargeters(uiTargeters);
			if (uiTargeters.Count > 0)
			{
				foreach (PartUITargeter uiTargeter in uiTargeters)
				{
					if ((!uiTargeter.Rules.RequiresCommand || uiTargeter.Ship.Commands.CanExecuteCommandsFromLocalPlayer) && uiTargeter.IsOperational && uiTargeter.Part != target && (_rules.AllowSameShipTarget || uiTargeter.Ship != target.Ship))
					{
						return true;
					}
				}
				return false;
			}
			return false;
		}

		/// <summary>
		/// Fills the specified list with the relevant targeters.
		/// </summary>
		private void GetTargeters(List<PartUITargeter> uiTargeters)
		{
			if (Sim.PlayerInput.SelectedParts.Count > 0)
			{
				foreach (Part part in Sim.PlayerInput.SelectedParts)
				{
					PartUITargeter uiTargeter = PartUITargeter.GetOnPart(part, _rules.TargeterID);
					if (uiTargeter != null)
					{
						uiTargeters.Add(uiTargeter);
					}
				}
				return;
			}
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				PartUITargeter.GetAllOnShip(ship, _rules.TargeterID, uiTargeters);
			}
		}

		/// <summary>
		/// Returns the current type of object to target.
		/// </summary>
		private IEnumerable<PartTargeterTypes> GetTargeterTypes()
		{
			bool allowShips = (_rules.TargetTypes & PartTargeterTypes.Ships) != 0;
			bool allowParts = (_rules.TargetTypes & PartTargeterTypes.Parts) != 0;
			if (allowShips && (!allowParts || !Inputs.Game.SelectParts))
			{
				yield return PartTargeterTypes.Ships;
			}
			else if (allowParts && (!allowShips || (bool)Inputs.Game.SelectParts))
			{
				yield return PartTargeterTypes.Parts;
			}
		}

		/// <summary>
		/// Returns whether the specified part can be targeted using this targeter.
		/// </summary>
		private bool ValidatePart(Part part)
		{
			if (_rules.TargetPartCategories != null)
			{
				return _rules.TargetPartCategories.Any((ID<PartCategory> pc) => part.Rules.TypeCategories.Contains(pc));
			}
			return true;
		}
	}

	/// <summary>
	/// Gets the GameRoot that owns this PartTargeterButton.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for this PartTargeterButton.
	/// </summary>
	public PartTargeterGuiRules Rules { get; }

	/// <summary>
	/// Gets the selections state to use when this button is selected.
	/// </summary>
	public ISelectionState SelectionState { get; }

	/// <summary>
	/// Creates a new PartTargeterButton.
	/// </summary>
	public PartTargeterButton(BaseCommandCard commandCard, PartTargeterGuiRules rules)
		: base(rules.ButtonSprite, ShipGui.SHIP_COMMAND_SELECTABLE)
	{
		if (commandCard == null)
		{
			throw new ArgumentNullException("commandCard");
		}
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Game = commandCard.Game;
		Rules = rules;
		TextProvider = rules.ButtonTextKey;
		StateNormalTextRenderer.XmlFormatting = true;
		StateHighlightedTextRenderer.XmlFormatting = true;
		StatePressedTextRenderer.XmlFormatting = true;
		StateDisabledTextRenderer.XmlFormatting = true;
		SelectedTextRenderer.XmlFormatting = true;
		ToolTips.TextProvider = rules.ButtonToolTipKey;
		UserData = rules.SortOrder;
		SelectionController.DeselectWhenDeactivated = true;
		SelectionController.EnableDeselect = true;
		ClickController.HotkeyMode = ClickMode.OnPress;
		SelectionState = new TargeterState(Game, rules);
		commandCard.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Called every frame to update the state of this PartTriggerButton.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		bool hasTargeter = false;
		bool hasOperational = false;
		using TempList<PartUITargeter> uiTargeters = TempList<PartUITargeter>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartUITargeter uiTargeter = PartUITargeter.GetOnPart(part, Rules.TargeterID);
				if (uiTargeter != null)
				{
					uiTargeters.Add(uiTargeter);
				}
			}
		}
		else
		{
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				PartUITargeter.GetAllOnShip(ship, Rules.TargeterID, uiTargeters);
			}
		}
		foreach (PartUITargeter uiTargeter2 in uiTargeters)
		{
			if (uiTargeter2.Ship.Commands.IsCommandableByLocalPlayer)
			{
				hasTargeter = true;
				if (uiTargeter2.IsOperational && (!uiTargeter2.Rules.RequiresCommand || uiTargeter2.Ship.Commands.CanExecuteCommandsFromLocalPlayer))
				{
					hasOperational = true;
					break;
				}
			}
		}
		if ((hasTargeter & hasOperational) && Inputs.GetPartTargeterHotkey(Rules).WasPressed)
		{
			ClickController.InvokeClicked();
		}
		SelfActive = hasTargeter;
		SelfInputActive = hasOperational;
	}
}
