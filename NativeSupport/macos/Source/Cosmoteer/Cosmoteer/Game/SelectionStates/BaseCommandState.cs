using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Windows;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// The base class for selection states that issue ship commands.
/// </summary>
internal abstract class BaseCommandState<TCommand> : BaseSelectionState where TCommand : Command
{
	private Vector2? _screenMouseLocOnPress;

	private bool _autoClearState;

	/// <summary>
	/// Gets whether left-clicking the minimap should be disabled.
	/// </summary>
	public override bool DisableMinimapClicking => true;

	/// <summary>
	/// Initializes a new BaseCommandState.
	/// </summary>
	protected BaseCommandState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public override void OnSelected()
	{
		Sim.PlayerInput.PendingCommands.Clear();
		RefreshCommands();
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		Sim.PlayerInput.PendingCommands.Clear();
		_screenMouseLocOnPress = null;
		_autoClearState = false;
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		Cursor cursor = GetCursor();
		if (cursor != null)
		{
			Game.Cursor = cursor;
		}
		RefreshCommands();
		if (Inputs.General.UIEitherClick.WasPressed)
		{
			_screenMouseLocOnPress = App.Mouse.Location;
		}
		if (_screenMouseLocOnPress.HasValue)
		{
			if ((bool)Inputs.General.UIEitherClick)
			{
				Vector2 worldMouseLoc = Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc;
				foreach (Command cmd in Sim.PlayerInput.PendingCommands.Values)
				{
					HoldClickAdjustCommand((TCommand)cmd, worldMouseLoc, App.Mouse.Location, _screenMouseLocOnPress.Value);
				}
			}
			else if (Inputs.General.UIEitherClick.WasReleased)
			{
				if (Sim.PlayerInput.PendingCommands.Count > 0)
				{
					bool playLocalSound = true;
					MPEnqueueCommandsInput mpEnqueueInput = null;
					foreach (Command c in Sim.PlayerInput.PendingCommands.Values)
					{
						TCommand pendingCommand = (TCommand)c;
						pendingCommand.PlayerTimeGiven = App.Clock.Time;
						FinalizeCommand(ref pendingCommand);
						if (!pendingCommand.IsValid() || !pendingCommand.Ship.Commands.CanExecuteCommandsFromLocalPlayer)
						{
							continue;
						}
						if (UseUpdateMode(pendingCommand.Ship))
						{
							MPInput mpInput = ((c.Ship.Commands.CurDisplayedCommand != null) ? ((MPInput)new MPReplaceCommandInput(c.Ship.Commands.CurDisplayedCommand, pendingCommand, playLocalSound)) : ((MPInput)new MPEnqueueCommandsInput(pendingCommand, append: false, playLocalSound)));
							Game.NetManager.EnqueueInput(mpInput);
							playLocalSound = false;
							continue;
						}
						if (mpEnqueueInput == null)
						{
							mpEnqueueInput = new MPEnqueueCommandsInput(Inputs.Game.AppendSelection, playLocalSound);
						}
						mpEnqueueInput.Commands.Add(pendingCommand);
						playLocalSound = false;
					}
					if (mpEnqueueInput != null)
					{
						if (Inputs.Game.CommandDoubleClick.WasReleased != Settings.EnableArrivalMatching)
						{
							mpEnqueueInput.MatchArrivalTimes();
						}
						if ((bool)Inputs.Game.AppendSelection && Inputs.Game.CommandDoubleClick.WasReleased)
						{
							Game.NetManager.EnqueueInput(mpEnqueueInput.CreateRemovePreviousDoubleClickCommandsInput(autoCancelSalvageJobs: true));
						}
						Game.NetManager.EnqueueInput(mpEnqueueInput);
					}
					Sim.PlayerInput.PendingCommands.Clear();
					if (ShouldKeepStateActive())
					{
						_autoClearState = true;
					}
					else
					{
						Game.Gui.StateSelectionManager.ClearSelected();
					}
				}
				_screenMouseLocOnPress = null;
			}
		}
		if (_autoClearState && !ShouldKeepStateActive())
		{
			Game.Gui.StateSelectionManager.ClearSelected();
		}
	}

	/// <summary>
	/// Called in place of Input() while input is disabled.
	/// </summary>
	public override void NoInput()
	{
		Cursor cursor = GetCursor();
		if (cursor != null)
		{
			Game.Cursor = cursor;
		}
		Sim.PlayerInput.PendingCommands.Clear();
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public override void DrawUnderlay()
	{
		float camScale = Sim.Camera.UniformScale;
		float pixelToWorldScale = Sim.PixelToWorldScale;
		Vector2 worldMouseLoc = Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc;
		foreach (Ship ship in Sim.PlayerInput.SelectedCommandExecutableShips)
		{
			if (Sim.PlayerInput.PendingCommands.TryGetValue(ship, out Command cmd) && cmd.IsValid())
			{
				if ((bool)Inputs.Game.AppendSelection && !UseUpdateMode(ship))
				{
					ship.Commands.DrawCommandUnderlays(worldMouseLoc, camScale, pixelToWorldScale, widgetMode: false);
					cmd.DrawUnderlay(ship.Commands.NextDisplayedCommandOrigin, worldMouseLoc, Sim.Camera.UniformScale, pixelToWorldScale, widgetMode: false, isPending: true);
				}
				else
				{
					cmd.DrawUnderlay(ship.WorldCenter, worldMouseLoc, Sim.Camera.UniformScale, pixelToWorldScale, widgetMode: false, isPending: true);
				}
			}
			else
			{
				ship.Commands.DrawCommandUnderlays(worldMouseLoc, camScale, pixelToWorldScale, widgetMode: false);
			}
		}
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		float camScale = Sim.Camera.UniformScale;
		float pixelToWorldScale = Sim.PixelToWorldScale;
		Vector2 worldMouseLoc = Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc;
		foreach (Ship ship in Sim.PlayerInput.SelectedCommandExecutableShips)
		{
			if (Sim.PlayerInput.PendingCommands.TryGetValue(ship, out Command cmd) && cmd.IsValid())
			{
				if ((bool)Inputs.Game.AppendSelection && !UseUpdateMode(ship))
				{
					ship.Commands.DrawCommandOverlays(worldMouseLoc, camScale, pixelToWorldScale, widgetMode: false);
					cmd.DrawOverlay(ship.Commands.NextDisplayedCommandOrigin, worldMouseLoc, Sim.Camera.UniformScale, pixelToWorldScale, widgetMode: false, isPending: true);
				}
				else
				{
					cmd.DrawOverlay(ship.WorldCenter, worldMouseLoc, Sim.Camera.UniformScale, pixelToWorldScale, widgetMode: false, isPending: true);
				}
			}
			else
			{
				ship.Commands.DrawCommandOverlays(worldMouseLoc, camScale, pixelToWorldScale, widgetMode: false);
			}
		}
	}

	/// <summary>
	/// Refreshes the current collection of commands.
	/// </summary>
	private void RefreshCommands()
	{
		using (TempList<Ship> toRemove = TempList<Ship>.Alloc())
		{
			foreach (Ship ship in Sim.PlayerInput.PendingCommands.Keys)
			{
				if (!ship.IsSelected || !_IsCommandable(ship))
				{
					toRemove.Add(ship);
				}
			}
			foreach (Ship ship2 in toRemove)
			{
				Sim.PlayerInput.PendingCommands.Remove(ship2);
			}
			if (_screenMouseLocOnPress.HasValue)
			{
				return;
			}
			foreach (Ship ship3 in Sim.PlayerInput.SelectedCommandExecutableShips)
			{
				if (_IsCommandable(ship3))
				{
					TCommand cmd = ((!Sim.PlayerInput.PendingCommands.TryGetValue(ship3, out Command c)) ? null : ((TCommand)c));
					UpdatePendingCommand(ship3, ref cmd);
					if (cmd != null)
					{
						Sim.PlayerInput.PendingCommands[ship3] = cmd;
					}
					else
					{
						Sim.PlayerInput.PendingCommands.Remove(ship3);
					}
				}
			}
			if (SeparateMoveCommands())
			{
				Vector2 worldMouseLoc = Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc;
				Command.SeparateCommands(Sim.PlayerInput.PendingCommands.Values, worldMouseLoc);
			}
		}
		bool _IsCommandable(Ship ship4)
		{
			return !ship4.Commands.IsFollowingInFormationDisplayed(Sim.PlayerInput.SelectedCommandExecutableShips);
		}
	}

	/// <summary>
	/// Updates the pending command for the specified ship.
	/// </summary>
	/// <param name="command">The pending command to use for the specified ship, or null to not give the ship a pending command.</param>
	protected abstract void UpdatePendingCommand(Ship ship, ref TCommand? command);

	/// <summary>
	/// Called to adjust a command while the user is holding the mouse button.
	/// </summary>
	protected virtual void HoldClickAdjustCommand(TCommand cmd, Vector2 worldMouseLoc, Vector2 screenMouseLoc, Vector2 originScreenMouseLoc)
	{
		cmd.HoldClickAdjust(worldMouseLoc, screenMouseLoc, originScreenMouseLoc);
	}

	/// <summary>
	/// Allows the derived class to perform any final modifications before the specified command is executed.
	/// </summary>
	protected virtual void FinalizeCommand(ref TCommand command)
	{
	}

	/// <summary>
	/// Returns whether this state is updating a command instead of adding a new command.
	/// </summary>
	protected virtual bool UseUpdateMode(Ship ship)
	{
		return false;
	}

	/// <summary>
	/// Returns whether any movement commands should be separated from each other.
	/// </summary>
	protected virtual bool SeparateMoveCommands()
	{
		return true;
	}

	/// <summary>
	/// Returns the cursor to use while in this state, or null to use the default cursor.
	/// </summary>
	protected virtual Cursor? GetCursor()
	{
		return null;
	}

	/// <summary>
	/// Returns whether the state should be kept active when a command is issued.
	/// </summary>
	protected virtual bool ShouldKeepStateActive()
	{
		return Inputs.Game.AppendSelection;
	}
}
