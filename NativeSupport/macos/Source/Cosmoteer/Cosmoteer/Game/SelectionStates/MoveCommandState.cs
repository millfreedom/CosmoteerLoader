using System.Linq;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Timing;
using Halfling.Windows;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// Allows the user to issue a movement command to the selected ships.
/// </summary>
internal class MoveCommandState : BaseCommandState<Command>
{
	/// <summary>
	/// Creates a new MoveCommandState.
	/// </summary>
	public MoveCommandState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public override void DrawUnderlay()
	{
		base.DrawUnderlay();
		if ((bool)Inputs.Game.InvertCollisionAvoidance == Settings.EnableCollisionAvoidance)
		{
			return;
		}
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
			float radius = target2.GetWorldBoundingRadius(1.5f);
			Sim.Rules.SimGui.TentativeFollowCommandCircle.Draw(target2.WorldCenter, radius, Sim.Camera.UniformScale, Settings.GetCurrentPlayerColor());
		}
	}

	/// <summary>
	/// Updates the pending command for the specified ship.
	/// </summary>
	/// <param name="command">The pending command to use for the specified ship, or null to not give the ship a pending command.</param>
	protected override void UpdatePendingCommand(Ship ship, ref Command? command)
	{
		CollisionAvoidanceFlags collisionAvoidance = Command.GetDesiredCollisionAvoidanceFlags();
		Ship targetShip = (((collisionAvoidance & CollisionAvoidanceFlags.Ships) != 0) ? GetTargetShip(ship) : null);
		if (targetShip != null)
		{
			if (!(command is FollowCommand fc) || fc.Target != targetShip)
			{
				command = new FollowCommand(ship, ship.Commands.AllocLocalCommandID(), targetShip, collisionAvoidance, isTentative: true);
			}
			return;
		}
		MoveCommand mc = command as MoveCommand;
		if (mc == null)
		{
			mc = (MoveCommand)(command = new MoveCommand(ship, ship.Commands.AllocLocalCommandID(), null, null, CollisionAvoidanceFlags.None, isTentative: true));
		}
		CommandContext uICommandContext = Game.Gui.UICommandContext;
		if (!(uICommandContext is CommandContext.DoodadContext doodadContext))
		{
			if (uICommandContext is CommandContext.StasisLandmarkContext slContext)
			{
				Vector2 loc = slContext.Landmark.WorldLocation;
				mc.Location = loc;
				mc.OriginalLocation = loc;
			}
			else
			{
				Vector2 loc2 = Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc;
				mc.Location = loc2;
				mc.OriginalLocation = loc2;
			}
		}
		else
		{
			Vector2 loc3 = doodadContext.Doodad.WorldLocation;
			mc.Location = loc3;
			mc.OriginalLocation = loc3;
		}
		mc.CollisionAvoidanceFlags = collisionAvoidance;
		MoveCommand moveCommand = mc;
		Time? adjustingSince = moveCommand.AdjustingSince;
		Time valueOrDefault = adjustingSince.GetValueOrDefault();
		if (!adjustingSince.HasValue)
		{
			valueOrDefault = App.Clock.Time;
			Time? adjustingSince2 = valueOrDefault;
			moveCommand.AdjustingSince = adjustingSince2;
		}
	}

	/// <summary>
	/// Returns the cursor to use while in this state, or null to use the default cursor.
	/// </summary>
	protected override Cursor GetCursor()
	{
		return Game.Gui.Rules.MoveCursor;
	}

	/// <summary>
	/// Returns the ship to target.
	/// </summary>
	private Ship? GetTargetShip(Ship sourceShip)
	{
		CommandContext context = Game.Gui.UICommandContext ?? Sim.PlayerInput.GetCommandContext(allowShip: true, allowPart: false, allowNugget: false);
		Ship targetShip = (context as CommandContext.ShipContext)?.Ship;
		if (targetShip == null || targetShip == sourceShip)
		{
			return null;
		}
		if (targetShip.Commands.DisplayedCommands.Any((Command c) => c is FollowCommand followCommand && followCommand.IsFollowingDisplayed(sourceShip)))
		{
			return null;
		}
		return targetShip;
	}

	/// <summary>
	/// Returns whether the state should be kept active when a command is issued.
	/// </summary>
	protected override bool ShouldKeepStateActive()
	{
		if (!base.ShouldKeepStateActive())
		{
			return Inputs.Game.Move;
		}
		return true;
	}
}
