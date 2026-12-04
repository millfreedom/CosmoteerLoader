using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Ships.Parts.Commands;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Manages the commands that have been given to a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CommandManager : PermanentShipComponent, CommandProvider.ICommandManagerMembers, CommandConsumer.ICommandManagerMembers, IEnumerable<Command>, IEnumerable
{
	/// <summary>
	/// Exposes properties and methods for commands that should only be called by CommandManager.
	/// </summary>
	public interface ICommandMembers
	{
		/// <summary>
		/// Gets or sets whether this command is "confirmed" and thus will have an effect on the simulation.
		/// </summary>
		bool IsConfirmed { get; set; }

		/// <summary>
		/// Gets or sets whether this command should be displayed to the player and be adjustable.
		/// </summary>
		bool IsDisplayed { get; set; }

		/// <summary>
		/// Called by the CommandManager when this command is added to the ship's command queue.
		/// The command may not yet be confirmed, so this method should not affect the game simulation.
		/// </summary>
		void Enqueued();

		/// <summary>
		/// Called by the CommandManger when this command is removed from the ship's command queue.
		/// The command may have already been de-confirmed, so this method should not affect the game simulation.
		/// </summary>
		void Dequeued();

		/// <summary>
		/// Called by the CommandManager when this command becomes enqueued and confirmed.
		/// </summary>
		void EnqueuedConfirmed();

		/// <summary>
		/// Called by the CommandManager when this command is no longer enqueued and confirmed.
		/// </summary>
		void DequeuedConfirmed();
	}

	private readonly NullCommand _nullCommand;

	private readonly List<Command> _commands = new List<Command>();

	private readonly Dictionary<CommandID, Command> _commandsByID = new Dictionary<CommandID, Command>();

	private readonly CustomFixedUpdateProxy _setThrusterActivationsProxy;

	private int _commandProviders;

	private int _significantCommandProviders;

	private Vector2? _prevShipLocalCenter;

	[Serialize(Alias = "NextGlobalCommandID", Optional = true, DefaultValue = 0)]
	private int _nextGlobalCommandID = int.MinValue;

	[Serialize(Alias = "NextLocalCommandID", Optional = true, DefaultValue = 0)]
	private int _nextLocalCommandID = int.MinValue;

	[Serialize(Optional = true)]
	private Time _timeToNextThrusterUpdate;

	[Serialize(Optional = true)]
	private Time _timeSinceLastThrusterUpdate;

	/// <summary>
	/// Gets the rules for this CommandManager.
	/// </summary>
	public CommandRules Rules => GameApp.Rules.Commands;

	/// <summary>
	/// Gets the number of commands (both confirmed and displayed) in the queue.
	/// </summary>
	public int Count => _commands.Count;

	/// <summary>
	/// Gets the number of "confirmed" commands that can effect the simulation.
	/// </summary>
	public int ConfirmedCount => Enumerable.Count(_commands, (Command c) => c.IsConfirmed);

	/// <summary>
	/// Gets the number of "displayed" commands that are shown to the player.
	/// </summary>
	public int DisplayedCount => Enumerable.Count(_commands, (Command c) => c.IsDisplayed);

	/// <summary>
	/// Gets the command at the specified index in the command queue of both confirmed and displayed commands.
	/// </summary>
	public Command this[int index] => _commands[index];

	/// <summary>
	/// Gets the command matching the specified ID, or null if there is no such command in the queue.
	/// </summary>
	public Command? this[CommandID id]
	{
		get
		{
			_commandsByID.TryGetValue(id, out Command ret);
			return ret;
		}
	}

	/// <summary>
	/// Gets the ship's current "confirmed" command that effects the simulation.
	/// </summary>
	public Command? CurConfirmedCommand
	{
		get
		{
			for (int i = 0; i < _commands.Count; i++)
			{
				Command c = _commands[i];
				if (c.IsConfirmed)
				{
					return c;
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the ship's current "displayed" command that is shown to and adjustable by the player.
	/// </summary>
	public Command? CurDisplayedCommand
	{
		get
		{
			for (int i = 0; i < _commands.Count; i++)
			{
				Command c = _commands[i];
				if (c.IsDisplayed)
				{
					return c;
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the ship's last "confirmed" command that effects the simulation.
	/// </summary>
	public Command? LastConfirmedCommand
	{
		get
		{
			for (int i = _commands.Count - 1; i >= 0; i--)
			{
				Command c = _commands[i];
				if (c.IsConfirmed)
				{
					return c;
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the ship's last "displayed" command that is shown to and adjustable by the player.
	/// </summary>
	public Command? LastDisplayedCommand
	{
		get
		{
			for (int i = _commands.Count - 1; i >= 0; i--)
			{
				Command c = _commands[i];
				if (c.IsDisplayed)
				{
					return c;
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets all of the queued "confirmed" commands in order.
	/// </summary>
	public IEnumerable<Command> ConfirmedCommands => _commands.Where((Command c) => c.IsConfirmed);

	/// <summary>
	/// Gets all of the queued "displayed" commands in order.
	/// </summary>
	public IEnumerable<Command> DisplayedCommands => _commands.Where((Command c) => c.IsDisplayed);

	/// <summary>
	/// Gets all of the "displayed" commands in order and/or any pending commands that the player hasn't committed yet.
	/// </summary>
	public IEnumerable<Command> DisplayedCommandsWithPending
	{
		get
		{
			if (Sim != null && Sim.PlayerInput.PendingCommands.TryGetValue(Ship, out Command pending))
			{
				if ((bool)Inputs.Game.AppendSelection)
				{
					foreach (Command c in _commands)
					{
						if (c.IsDisplayed)
						{
							yield return c;
						}
					}
				}
				yield return pending;
				yield break;
			}
			foreach (Command c2 in _commands)
			{
				if (c2.IsDisplayed)
				{
					yield return c2;
				}
			}
		}
	}

	/// <summary>
	/// Gets the display origin for the next command to be queued.
	/// </summary>
	public Vector2 NextDisplayedCommandOrigin
	{
		get
		{
			Vector2 origin = Ship.WorldCenter;
			foreach (Command c in _commands)
			{
				if (c.IsDisplayed && c.IsValid())
				{
					origin = c.GetNextCommandOrigin(origin);
				}
			}
			return origin;
		}
	}

	/// <summary>
	/// Gets the total number of command points provided by all operational CommandProvider components.
	/// </summary>
	public int CommandPointsProvided { get; private set; }

	/// <summary>
	/// Gets the total number of command points used by all operational CommandConsumer components.
	/// </summary>
	public int CommandPointsUsed { get; private set; }

	/// <summary>
	/// Gets the number of unused command points remaining.
	/// </summary>
	public int CommandPointsRemaining => CommandPointsProvided - CommandPointsUsed;

	/// <summary>
	/// Gets whether the ship can receive and execute commands.
	/// </summary>
	public bool CanExecuteCommands
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				if (value)
				{
					_timeToNextThrusterUpdate = Time.Zero;
					CommandExecutionGained?.Invoke(this, EventArgs.Empty);
				}
				else
				{
					CommandExecutionLost?.Invoke(this, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets whether the ship has the parts required to be commanded, even if those parts are not currently powered or crewed.
	/// </summary>
	public bool HasCommandParts => _commandProviders > 0;

	/// <summary>
	/// Whether the ship has the parts required to be commanded, as long as those parts are significant, even if the parts are not currently powered or crewed.
	/// </summary>
	public bool HasSignificantCommandParts => _significantCommandProviders > 0;

	/// <summary>
	/// Gets whether this ship is commandable by the local player.
	/// This will return true even if the ship can't currently execute commands.
	/// </summary>
	public bool IsCommandableByLocalPlayer
	{
		get
		{
			if (Game != null)
			{
				return IsCommandableBy(Game.LocalPlayerIndex);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this ship can currently execute commands from the local player.
	/// </summary>
	public bool CanExecuteCommandsFromLocalPlayer
	{
		get
		{
			if (Game != null)
			{
				return CanExecuteCommandsFrom(Game.LocalPlayerIndex);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this ship can currently execute crew-related commands from the local player.
	/// </summary>
	public bool CanExecuteCrewCommandsFromLocalPlayer
	{
		get
		{
			if (Game != null)
			{
				return CanExecuteCrewCommandsFrom(Game.LocalPlayerIndex);
			}
			return false;
		}
	}

	/// <summary>
	/// Invoked when this ship gains the ability to execute commands.
	/// </summary>
	public event EventHandler<EventArgs>? CommandExecutionGained;

	/// <summary>
	/// Invoked when this ship loses the ability to execute commands.
	/// </summary>
	public event EventHandler<EventArgs>? CommandExecutionLost;

	/// <summary>
	/// Creates a new CommandManager component for the specified ship.
	/// </summary>
	public CommandManager(Ship ship)
		: base(ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		FixedUpdateBucket = -11;
		_setThrusterActivationsProxy = new CustomFixedUpdateProxy(-10, SetThrusterActivations, ship);
		ship.Components.Add(_setThrusterActivationsProxy);
		RefreshFixedUpdatingEnabled();
		_nullCommand = new NullCommand(ship);
		ship.Parented += OnShipParented;
		ship.Unparenting += OnShipUnparenting;
		ship.Unparenting += OnUnparenting;
		ship.StructureContiguity.ShipSplit += OnShipSplit;
		ship.Metadata.PlayerIndexChanged += OnPlayerIndexChanged;
		ship.Components.Add(this);
	}

	/// <summary>
	/// Generates the integrity hash for all the confirmed commands.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		FixedUpdatingEnabled.GetIntegrityHash(iHash);
		ConfirmedCount.GetIntegrityHash(iHash);
		foreach (Command c in ConfirmedCommands)
		{
			c.GetIntegrityHash(iHash);
		}
		_nextGlobalCommandID.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns the confirmed command matching the specified ID, or null if there is no such confirmed command.
	/// </summary>
	public Command? GetConfirmedCommand(CommandID id)
	{
		Command cmd = this[id];
		if (cmd == null || !cmd.IsConfirmed)
		{
			return null;
		}
		return cmd;
	}

	/// <summary>
	/// Returns the displayed command matching the specified ID, or null if there is no such displayed command.
	/// </summary>
	public Command? GetDisplayedCommand(CommandID id)
	{
		Command cmd = this[id];
		if (cmd == null || !cmd.IsDisplayed)
		{
			return null;
		}
		return cmd;
	}

	/// <summary>
	/// Puts the specified command into the command queue.
	/// </summary>
	/// <param name="append">If true, the command will be appended to the current queue of commands instead of replacing the current command queue.</param>
	/// <param name="confirmed">If true, the command should already be confirmed to effect the simulation. This also effects what existing commands are modified or removed if 'append' is true.</param>
	public void EnqueueCommand(Command command, bool append, bool confirmed)
	{
		if (confirmed)
		{
			if (!append)
			{
				ClearConfirmed();
			}
			int insertIndex = _commands.FindLastIndex((Command c) => c.IsConfirmed) + 1;
			InsertCommand(insertIndex, command, confirmed: true);
		}
		else
		{
			if (!append)
			{
				SetAllDisplayed(displayed: false);
			}
			InsertCommand(_commands.Count, command, confirmed: false);
		}
	}

	/// <summary>
	/// Inserts the specified command into the command queue at the specified index.
	/// </summary>
	/// <param name="confirmed">Whether the command should already be confirmed to effect the simulation.</param>
	public void InsertCommand(int index, Command command, bool confirmed)
	{
		if (command == null)
		{
			throw new ArgumentNullException("command");
		}
		if (command.Ship != Ship)
		{
			throw new InvalidOperationException("Cannot enqueue a command created for a different ship.");
		}
		if (command.UniqueID.PlayerID.HasValue)
		{
			_nextLocalCommandID = Mathx.Max(_nextLocalCommandID, command.UniqueID.SequenceNum + 1);
		}
		_commands.Insert(index, command);
		_commandsByID.Add(command.UniqueID, command);
		((ICommandMembers)command).IsDisplayed = true;
		((ICommandMembers)command).Enqueued();
		((ICommandMembers)command).IsConfirmed = confirmed;
		if (confirmed)
		{
			((ICommandMembers)command).EnqueuedConfirmed();
			RefreshFixedUpdatingEnabled();
			_timeToNextThrusterUpdate = Time.Zero;
		}
	}

	/// <summary>
	/// Inserts the specified command into the command queue before the specified command.
	/// </summary>
	public void InsertCommandBefore(Command command, Command beforeCommand, bool confirmed)
	{
		if (beforeCommand == null)
		{
			throw new ArgumentNullException("beforeCommand");
		}
		int index = _commands.IndexOf(beforeCommand);
		if (index < 0)
		{
			throw new InvalidOperationException("The specified 'beforeCommand' is not in the command queue.");
		}
		InsertCommand(index, command, confirmed);
	}

	/// <summary>
	/// Inserts the specified command into the command queue after the specified command.
	/// </summary>
	public void InsertCommandAfter(Command command, Command afterCommand, bool confirmed)
	{
		if (afterCommand == null)
		{
			throw new ArgumentNullException("afterCommand");
		}
		int index = _commands.IndexOf(afterCommand);
		if (index < 0)
		{
			throw new InvalidOperationException("The specified 'afterCommand' is not in the command queue.");
		}
		InsertCommand(index + 1, command, confirmed);
	}

	/// <summary>
	/// Removes the specified command from the command queue.
	/// </summary>
	public void RemoveCommand(Command command)
	{
		if (command == null)
		{
			throw new ArgumentNullException("command");
		}
		_commands.Remove(command);
		_commandsByID.Remove(command.UniqueID);
		if (command.IsConfirmed)
		{
			((ICommandMembers)command).DequeuedConfirmed();
			RefreshFixedUpdatingEnabled();
		}
		((ICommandMembers)command).Dequeued();
	}

	/// <summary>
	/// Removes all items that match the specified predicate.
	/// </summary>
	/// <returns>The number of items removed.</returns>
	public int RemoveAll(Predicate<Command> match)
	{
		if (match == null)
		{
			throw new ArgumentNullException("match");
		}
		int i = 0;
		int removed = 0;
		while (i < _commands.Count)
		{
			if (match(_commands[i]))
			{
				RemoveCommand(_commands[i]);
				removed++;
			}
			else
			{
				i++;
			}
		}
		return removed;
	}

	/// <summary>
	/// Removes the command with the specified ID from the command queue.
	/// </summary>
	public void RemoveCommand(CommandID id)
	{
		RemoveCommand(_commandsByID[id]);
	}

	/// <summary>
	/// Removes all queued commands, both confirmed and displayed.
	/// </summary>
	public void Clear()
	{
		for (int i = _commands.Count - 1; i >= 0; i--)
		{
			RemoveCommand(_commands[i]);
		}
	}

	/// <summary>
	/// Removes all confirmed commands, including those that are also displayed.
	/// </summary>
	public void ClearConfirmed()
	{
		for (int i = _commands.Count - 1; i >= 0; i--)
		{
			Command c = _commands[i];
			if (c.IsConfirmed)
			{
				RemoveCommand(c);
			}
		}
	}

	/// <summary>
	/// Removes all displayed commands, including those that are also confirmed.
	/// </summary>
	public void ClearDisplayed()
	{
		for (int i = _commands.Count - 1; i >= 0; i--)
		{
			Command c = _commands[i];
			if (c.IsDisplayed)
			{
				RemoveCommand(c);
			}
		}
	}

	/// <summary>
	/// Sets whether the specified command is "confirmed" to effect the simulation.
	/// </summary>
	public void SetConfirmed(Command command, bool confirmed)
	{
		if (command == null)
		{
			throw new ArgumentNullException("command");
		}
		if (command.IsConfirmed != confirmed)
		{
			((ICommandMembers)command).IsConfirmed = confirmed;
			if (confirmed)
			{
				((ICommandMembers)command).EnqueuedConfirmed();
				_timeToNextThrusterUpdate = Time.Zero;
			}
			else
			{
				((ICommandMembers)command).DequeuedConfirmed();
			}
		}
	}

	/// <summary>
	/// Sets whether the specified command is "displayed" to and adjustable by the player.
	/// </summary>
	public void SetDisplayed(Command command, bool displayed)
	{
		if (command == null)
		{
			throw new ArgumentNullException("command");
		}
		((ICommandMembers)command).IsDisplayed = displayed;
	}

	/// <summary>
	/// Sets all commands in the queue as either "confirmed" or not confirmed to effect the simulation.
	/// </summary>
	public void SetAllConfirmed(bool confirmed)
	{
		for (int i = _commands.Count - 1; i >= 0; i--)
		{
			SetConfirmed(_commands[i], confirmed);
		}
	}

	/// <summary>
	/// Sets all commands in the queue as "displayed" or not displayed to the player.
	/// </summary>
	public void SetAllDisplayed(bool displayed)
	{
		for (int i = _commands.Count - 1; i >= 0; i--)
		{
			SetDisplayed(_commands[i], displayed);
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the queued commands, both confirmed and displayed.
	/// </summary>
	public IEnumerator<Command> GetEnumerator()
	{
		return _commands.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the queued commands, both confirmed and displayed.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns whether the ship is commandable by the specified player.
	/// This will return true even if the ship currently cannot execute commands.
	/// </summary>
	public bool IsCommandableBy(int playerIndex)
	{
		if (playerIndex != -4)
		{
			return playerIndex == Ship.Metadata.PlayerIndex;
		}
		return true;
	}

	/// <summary>
	/// Returns whether this ship can currently execute commands from the specified player.
	/// </summary>
	public bool CanExecuteCommandsFrom(int playerIndex)
	{
		if (CanExecuteCommands)
		{
			return IsCommandableBy(playerIndex);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship can currently execute crew-related commands from the specified player.
	/// </summary>
	public bool CanExecuteCrewCommandsFrom(int playerIndex)
	{
		if (Ship.Crew.Assigned.Count > 0)
		{
			return IsCommandableBy(playerIndex);
		}
		return false;
	}

	/// <summary>
	/// Draws the queued displayed commands' underlays, if any.
	/// </summary>
	public void DrawCommandUnderlays(Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool widgetMode)
	{
		Vector2 origin = Ship.WorldCenter;
		foreach (Command c in _commands)
		{
			if (c.IsDisplayed && c.IsValid())
			{
				c.DrawUnderlay(origin, worldMouseLoc, cameraScale, pixelToWorldScale, widgetMode, isPending: false);
				origin = c.GetNextCommandOrigin(origin);
			}
		}
	}

	/// <summary>
	/// Draws the queued displayed commands' overlays, if any.
	/// </summary>
	public void DrawCommandOverlays(Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool widgetMode)
	{
		Vector2 origin = Ship.WorldCenter;
		foreach (Command c in _commands)
		{
			if (c.IsDisplayed && c.IsValid())
			{
				c.DrawOverlay(origin, worldMouseLoc, cameraScale, pixelToWorldScale, widgetMode, isPending: false);
				origin = c.GetNextCommandOrigin(origin);
			}
		}
	}

	/// <summary>
	/// Allows all queued displayed commands to handle player input.
	/// </summary>
	/// <returns>Whether any commands reacted to player input.</returns>
	public bool InputCommands(Vector2 worldMouseLoc, Vector2 screenMouseLoc, Vector2? originScreenMouseLoc, float cameraScale, float pixelToWorldScale, bool widgetMode, bool appendMode, bool reacted)
	{
		using TempList<Vector2> origins = TempList<Vector2>.Alloc();
		origins.Add(Ship.WorldCenter);
		for (int i = 1; i < _commands.Count; i++)
		{
			Vector2 prevOrigin = origins[i - 1];
			origins.Add(_commands[i - 1].GetNextCommandOrigin(prevOrigin));
		}
		for (int i2 = _commands.Count - 1; i2 >= 0; i2--)
		{
			Command command = _commands[i2];
			if (command.IsDisplayed && command.IsValid())
			{
				Command newCommand = command;
				reacted = command.Input(origins[i2], worldMouseLoc, screenMouseLoc, originScreenMouseLoc, cameraScale, pixelToWorldScale, widgetMode, appendMode, ref newCommand, reacted) | reacted;
				if (newCommand != command)
				{
					if (newCommand == null)
					{
						Game.NetManager.EnqueueInput(new MPRemoveCommandInput(command, autoCancelSalvageJobs: false));
					}
					else
					{
						Game.NetManager.EnqueueInput(new MPReplaceCommandInput(command, newCommand, playLocalSound: true));
					}
				}
			}
		}
		return reacted;
	}

	/// <summary>
	/// Creates a command for this ship given the specified context.
	/// The command is *not* immediately assigned to this ship.
	/// </summary>
	/// <param name="skipIfInFormationWith">Skips creating the command if this ship is in formation with any of the specified ships.</param>
	public Command? CreateCommand(CommandContext? context, bool appendMode, bool isTentative, IEnumerable<Ship>? skipIfInFormationWith)
	{
		if (context == null)
		{
			return null;
		}
		if (appendMode && DisplayedCommands.Any((Command c) => c.AlreadySatisfiesContext(context)))
		{
			return null;
		}
		if (!appendMode && CurDisplayedCommand != null && CurDisplayedCommand.AlreadySatisfiesContext(context))
		{
			return null;
		}
		if (skipIfInFormationWith != null && IsFollowingInFormationDisplayed(skipIfInFormationWith))
		{
			return null;
		}
		CollisionAvoidanceFlags collisionAvoidance = Command.GetDesiredCollisionAvoidanceFlags();
		if (!(context is CommandContext.PointContext pointContext))
		{
			if (!(context is CommandContext.DoodadContext doodadContext))
			{
				if (!(context is CommandContext.StasisLandmarkContext slContext))
				{
					if (context is CommandContext.ShipContext shipContext)
					{
						if (shipContext.Ship == Ship)
						{
							return null;
						}
						Command specialCommand = shipContext.Ship.SpecialCommandContext?.CreateCommand(Ship, isTentative);
						if (specialCommand != null)
						{
							return specialCommand;
						}
						if (shipContext.Ship.DefaultToAttack && shipContext.Ship.CanBeAttackedBy(Ship))
						{
							return new AttackCommand(Ship, AllocLocalCommandID(), shipContext.Ship, collisionAvoidance, isTentative, isConfirmed: false);
						}
						if (shipContext.Ship.Commands.DisplayedCommands.Any((Command c) => c is FollowCommand followCommand && followCommand.IsFollowingDisplayed(Ship)))
						{
							return null;
						}
						return new FollowCommand(Ship, AllocLocalCommandID(), shipContext.Ship, collisionAvoidance, isTentative);
					}
					return null;
				}
				return new MoveCommand(Ship, AllocLocalCommandID(), slContext.Landmark.WorldLocation, null, collisionAvoidance, isTentative)
				{
					TargetObjectID = slContext.Landmark.StasisSpawner.ReservedObjectID
				};
			}
			return new MoveCommand(Ship, AllocLocalCommandID(), doodadContext.Doodad.WorldLocation, null, collisionAvoidance, isTentative)
			{
				TargetObjectID = doodadContext.Doodad.UniqueID
			};
		}
		return new MoveCommand(Ship, AllocLocalCommandID(), pointContext.Location, null, collisionAvoidance, isTentative);
	}

	/// <summary>
	/// Returns whether this ship is attacking the specified ship according to its currently displayed commands.
	/// </summary>
	public bool IsAttackingDisplayed(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (CurDisplayedCommand is IAttackCommand ac)
		{
			return ac.Target == ship;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship is attacking the specified ship according to its currently confirmed commands.
	/// </summary>
	public bool IsAttackingConfirmed(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (CurConfirmedCommand is IAttackCommand ac)
		{
			return ac.Target == ship;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship is following the specified ship according to its currently displayed commands.
	/// </summary>
	public bool IsFollowingDisplayed(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (CurDisplayedCommand is FollowCommand fc)
		{
			return fc.IsFollowingDisplayed(ship);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship is following in formation the specified ship according to its currently displayed commands.
	/// </summary>
	public bool IsFollowingInFormationDisplayed(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (CurDisplayedCommand is FollowCommand { IsFormation: not false } fc)
		{
			return fc.IsFollowingDisplayed(ship);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this ship is following in formation at least one of the specified ships according to its currently displayed commands.
	/// </summary>
	public bool IsFollowingInFormationDisplayed(IEnumerable<Ship> ships)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		Command curDisplayedCommand = CurDisplayedCommand;
		FollowCommand fc = curDisplayedCommand as FollowCommand;
		if (fc != null && fc.IsFormation)
		{
			return ships.Any((Ship s) => fc.IsFollowingDisplayed(s));
		}
		return false;
	}

	/// <summary>
	/// Reads the current state of this ship component from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		reader.ReflectiveRead(this);
		Command[] array = reader.ReadFromPath<Command[]>("CommandQueue");
		foreach (Command cmd in array)
		{
			EnqueueCommand(cmd, append: true, confirmed: true);
		}
	}

	/// <summary>
	/// Writes the current state of this ship component to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.ReflectiveWrite(this);
		List<Command> confirmedCommands = new List<Command>(ConfirmedCommands);
		writer.WriteToPath("CommandQueue", confirmedCommands);
	}

	/// <summary>
	/// Should be called when a multiplayer game is resynced to copy any local data from the old CommandManager as needed.
	/// </summary>
	public void OnResyncedFrom(CommandManager from)
	{
		_nextLocalCommandID = from._nextLocalCommandID;
	}

	/// <summary>
	/// Allocates and returns a new CommandID that can be used for simulation-generated commands.
	/// Will be unique within all commands for this ship.
	/// </summary>
	public CommandID AllocGlobalCommandID(bool assertOnSceneThread = true)
	{
		return new CommandID(null, _nextGlobalCommandID++);
	}

	/// <summary>
	/// Allocates and returns a new CommandID that can be used for commands generated by the local player.
	/// Will be unique within all commands for this ship.
	/// </summary>
	public CommandID AllocLocalCommandID()
	{
		return new CommandID(Game?.NetManager.LocalPlayerID ?? default(MessengerID), _nextLocalCommandID++);
	}

	/// <summary>
	/// Should be called ONLY BY a CommandProvider when it has been added to a ship.
	/// CommandProviders should be added even when not operational.
	/// </summary>
	void CommandProvider.ICommandManagerMembers.OnCommandProviderAdded()
	{
		_commandProviders++;
	}

	/// <summary>
	/// Should be called ONLY BY a CommandProvider when it has been removed from a ship.
	/// CommandProviders should be removed even when not operational.
	/// </summary>
	void CommandProvider.ICommandManagerMembers.OnCommandProviderRemoved()
	{
		_commandProviders--;
	}

	/// <summary>
	/// Should be called ONLY BY a CommandProvider when it becomes operational.
	/// </summary>
	void CommandProvider.ICommandManagerMembers.OnCommandProviderOperational(int commandPoints)
	{
		CommandPointsProvided += commandPoints;
		RefreshCanExecuteCommands();
	}

	/// <summary>
	/// Should be called ONLY BY a CommandProvider when it becomes non-operational.
	/// </summary>
	void CommandProvider.ICommandManagerMembers.OnCommandProviderNonOperational(int commandPoints)
	{
		CommandPointsProvided -= commandPoints;
		RefreshCanExecuteCommands();
	}

	/// <summary>
	/// Should be called ONLY BY a CommandProvider when it has been added to a ship.
	/// CommandProviders should be added even when not operational.
	/// </summary>
	void CommandProvider.ICommandManagerMembers.OnCommandProviderSignificance()
	{
		_significantCommandProviders++;
	}

	/// <summary>
	/// Should be called ONLY BY a CommandProvider when it has been removed from a ship.
	/// CommandProviders should be removed even when not operational.
	/// </summary>
	void CommandProvider.ICommandManagerMembers.OnCommandProviderInsignificance()
	{
		_significantCommandProviders--;
	}

	/// <summary>
	/// Should be called ONLY BY a CommandConsumer when it becomes operational.
	/// </summary>
	void CommandConsumer.ICommandManagerMembers.OnCommandConsumerOperational(int commandPoints)
	{
		CommandPointsUsed += commandPoints;
		RefreshCanExecuteCommands();
	}

	/// <summary>
	/// Should be called ONLY BY a CommandConsumer when it becomes non-operational.
	/// </summary>
	void CommandConsumer.ICommandManagerMembers.OnCommandConsumerNonOperational(int commandPoints)
	{
		CommandPointsUsed -= commandPoints;
		RefreshCanExecuteCommands();
	}

	/// <summary>
	/// Called when the ship is added to the game simulation.
	/// </summary>
	private void OnShipParented(object? sender, NodeEventArgs e)
	{
		Ship.Parts.PartsChanging += OnShipPartsChanging;
	}

	/// <summary>
	/// Called when the ship is removed from the game simulation.
	/// </summary>
	private void OnShipUnparenting(object? sender, NodeEventArgs e)
	{
		Ship.Parts.PartsChanging -= OnShipPartsChanging;
	}

	/// <summary>
	/// Called when the ship's parts are about to be changed.
	/// </summary>
	private void OnShipPartsChanging(object? sender, EventArgs e)
	{
		Vector2 valueOrDefault = _prevShipLocalCenter.GetValueOrDefault();
		if (!_prevShipLocalCenter.HasValue)
		{
			valueOrDefault = Ship.LocalCenter;
			_prevShipLocalCenter = valueOrDefault;
		}
		RefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// Called when the attached ship is being removed from the game.
	/// </summary>
	private void OnUnparenting(object? sender, NodeEventArgs e)
	{
		Clear();
	}

	/// <summary>
	/// Called when the ship splits into a new ship.
	/// </summary>
	private void OnShipSplit(Ship oldShip, Ship newShip)
	{
		newShip.Commands._nextGlobalCommandID = _nextGlobalCommandID;
		newShip.Commands._nextLocalCommandID = _nextLocalCommandID;
	}

	/// <summary>
	/// Called when the ship's player index has changed.
	/// </summary>
	private void OnPlayerIndexChanged(object? sender, ValueChangedEventArgs<int> e)
	{
		RefreshFixedUpdatingEnabled();
		RefreshCanExecuteCommands();
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		HandleShipCenterChanges();
		for (int i = 0; i < _commands.Count; i++)
		{
			Command command = _commands[i];
			bool isValid = command.IsValid();
			if (!isValid || (command.IsConfirmed && command == CurConfirmedCommand && ConfirmedCount > 1 && command.IsSatisfied()))
			{
				Command replacement;
				if (command.IsConfirmed)
				{
					replacement = (isValid ? command.RevertToCommand : command.GetInvalidReplacementCommand());
				}
				else
				{
					replacement = null;
				}
				RemoveCommand(command);
				if (replacement != null)
				{
					InsertCommand(i, replacement, confirmed: true);
				}
				i--;
			}
			else if (command.IsConfirmed)
			{
				Command replacement2 = command;
				command.Update(ref replacement2);
				if (replacement2 != command)
				{
					RemoveCommand(command);
					InsertCommand(i, replacement2, confirmed: true);
				}
			}
		}
	}

	/// <summary>
	/// Called at a fixed rate to set the thruster activations.
	/// </summary>
	private void SetThrusterActivations(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (!CanExecuteCommands)
		{
			return;
		}
		_timeToNextThrusterUpdate -= fixedUpdater.Interval;
		_timeSinceLastThrusterUpdate += fixedUpdater.Interval;
		if (_timeToNextThrusterUpdate <= Time.Zero)
		{
			Command cmd = CurConfirmedCommand;
			if (cmd != null && cmd.IsValid())
			{
				cmd.SetThrusterActivations(_timeSinceLastThrusterUpdate);
			}
			else
			{
				_nullCommand.SetThrusterActivations(_timeSinceLastThrusterUpdate);
			}
			float sqrSpeed = Ship.Physics.PhysicsWrapper.LinearVelocity.LengthSquared;
			if (sqrSpeed >= Ship.Rules.ThrusterUpdateIntervalOverrideSpeedRange.Min.Squared() && sqrSpeed <= Ship.Rules.ThrusterUpdateIntervalOverrideSpeedRange.Max.Squared())
			{
				_timeToNextThrusterUpdate += fixedUpdater.Interval;
			}
			else
			{
				_timeToNextThrusterUpdate += Rand.Time(Ship.Rules.ThrusterUpdateInterval);
			}
			_timeSinceLastThrusterUpdate = Time.Zero;
		}
	}

	/// <summary>
	/// If necessary, handles any changes to command locations due to the ship's center changing.
	/// </summary>
	private void HandleShipCenterChanges()
	{
		if (!_prevShipLocalCenter.HasValue)
		{
			return;
		}
		Vector2 centerDiff = Ship.DetTransformVectorToWorld(Ship.LocalCenter - _prevShipLocalCenter.Value);
		foreach (Command c in _commands)
		{
			if (c.IsConfirmed)
			{
				c.OnShipPartsChanged(centerDiff);
			}
		}
		_prevShipLocalCenter = null;
		RefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// Refreshes whether fixed updating is enabled or disabled.
	/// </summary>
	private void RefreshFixedUpdatingEnabled()
	{
		bool enable = (FixedUpdatingEnabled = _prevShipLocalCenter.HasValue || CurConfirmedCommand != null || !Ship.IsJunk);
		_setThrusterActivationsProxy.FixedUpdatingEnabled = enable;
	}

	/// <summary>
	/// Refreshes whether this ship can currently execute commands.
	/// </summary>
	private void RefreshCanExecuteCommands()
	{
		if (IsActive)
		{
			CanExecuteCommands = CommandPointsProvided > 0 && CommandPointsProvided >= CommandPointsUsed && !Ship.IsJunk;
		}
	}
}
