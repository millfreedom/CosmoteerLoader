using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Pooling;
using Halfling.Windows;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// Allows the user to attack another ship.
/// </summary>
internal class AttackCommandState : BaseCommandState<AttackCommand>
{
	private bool _adjustingCurrentCommand;

	/// <summary>
	/// Creates a new AttackCommandState.
	/// </summary>
	public AttackCommandState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public override void DrawUnderlay()
	{
		base.DrawUnderlay();
		using TempHashSet<Ship> targetShips = TempHashSet<Ship>.Alloc();
		foreach (Ship ship in Sim.PlayerInput.SelectedShips)
		{
			Ship target = GetTargetShip(ship);
			if (target != null)
			{
				targetShips.Add(target);
			}
		}
		foreach (Ship target2 in targetShips)
		{
			if (target2.IsWithinSightOfLocalPlayer)
			{
				float radius = target2.GetWorldBoundingRadius(1.5f);
				Sim.Rules.SimGui.TentativeAttackCommandCircle.Draw(target2.WorldCenter, radius, Sim.Camera.UniformScale, Settings.GetCurrentEnemyColor());
			}
		}
	}

	/// <summary>
	/// Updates the pending command for the specified ship.
	/// </summary>
	/// <param name="command">The pending command to use for the specified ship, or null to not give the ship a pending command.</param>
	protected override void UpdatePendingCommand(Ship ship, ref AttackCommand? command)
	{
		CollisionAvoidanceFlags collisionAvoidance = Command.GetDesiredCollisionAvoidanceFlags();
		Ship targetShip = GetTargetShip(ship);
		if (targetShip != null)
		{
			if (command == null || command.Target != targetShip || _adjustingCurrentCommand)
			{
				command = new AttackCommand(ship, ship.Commands.AllocLocalCommandID(), targetShip, CollisionAvoidanceFlags.None, isTentative: true, isConfirmed: false);
				_adjustingCurrentCommand = false;
			}
			command.CollisionAvoidanceFlags = collisionAvoidance;
		}
		else if (ship.Commands.CurDisplayedCommand is AttackCommand ac && ac.IsValid())
		{
			if (command == null || !_adjustingCurrentCommand)
			{
				command = (AttackCommand)ac.Clone(ship.Commands.AllocLocalCommandID());
				_adjustingCurrentCommand = true;
			}
			Vector2 worldMouseLoc = Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc;
			command.HoldClickAdjust(worldMouseLoc, App.Mouse.Location, Sim.Viewport.TransformScreenPointFromWorld(command.Target.WorldCenter));
			command.CollisionAvoidanceFlags = collisionAvoidance;
		}
		else
		{
			command = null;
		}
	}

	/// <summary>
	/// Returns whether this state is updating a command instead of adding a new command.
	/// </summary>
	protected override bool UseUpdateMode(Ship ship)
	{
		if (ship.Commands.CurDisplayedCommand is AttackCommand ac)
		{
			return ac.IsValid();
		}
		return false;
	}

	/// <summary>
	/// Called to adjust a command while the user is holding the mouse button.
	/// </summary>
	protected override void HoldClickAdjustCommand(AttackCommand cmd, Vector2 worldMouseLoc, Vector2 screenMouseLoc, Vector2 originScreenMouseLoc)
	{
		if (_adjustingCurrentCommand)
		{
			if (screenMouseLoc.DistanceSquaredTo(in originScreenMouseLoc) >= (cmd.Rules.RightClickAdjustPixelThreshold * GuiRoot.GlobalUIScale).Squared())
			{
				cmd.PointAtVisualLoc(Sim.WorldMouseLoc);
			}
		}
		else
		{
			base.HoldClickAdjustCommand(cmd, worldMouseLoc, screenMouseLoc, originScreenMouseLoc);
		}
	}

	/// <summary>
	/// Returns the ship to target.
	/// </summary>
	private Ship? GetTargetShip(Ship sourceShip)
	{
		CommandContext context = Game.Gui.UICommandContext ?? Sim.PlayerInput.GetCommandContext(allowShip: true, allowPart: false, allowNugget: false);
		Ship targetShip = (context as CommandContext.ShipContext)?.Ship;
		if (targetShip == null || targetShip == sourceShip || !targetShip.CanBeAttackedBy(sourceShip))
		{
			return null;
		}
		return targetShip;
	}

	/// <summary>
	/// Returns the cursor to use while in this state, or null to use the default cursor.
	/// </summary>
	protected override Cursor GetCursor()
	{
		return Game.Gui.Rules.AttackCursor;
	}

	/// <summary>
	/// Returns whether the state should be kept active when a command is issued.
	/// </summary>
	protected override bool ShouldKeepStateActive()
	{
		if (!base.ShouldKeepStateActive())
		{
			return Inputs.Game.Attack;
		}
		return true;
	}
}
