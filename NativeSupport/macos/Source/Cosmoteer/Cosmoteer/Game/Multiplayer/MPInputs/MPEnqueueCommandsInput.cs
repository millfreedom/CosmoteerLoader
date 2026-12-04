using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Gui;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Halfling;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Enqueues multiple commands for existing ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "EnqueueCommands")]
internal class MPEnqueueCommandsInput : MPInput
{
	/// <summary>
	/// Gets a modifiable list of commands that will be enqueued.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<Command> Commands { get; } = new List<Command>();

	/// <summary>
	/// Gets or sets whether all existing commands will be removed before enqueuing the new commands.
	/// </summary>
	[Serialize]
	public bool Append { get; private set; }

	/// <summary>
	/// Gets whether any salvage jobs set to auto-cancel should indeed be canceled.
	/// </summary>
	[Serialize]
	public bool AutoCancelSalvageJobs { get; set; }

	/// <summary>
	/// Gets or sets whether a sound effect will be played on the local computer when this input is enqueued. The sound will be the first command's issue sound.
	/// </summary>
	public bool PlayLocalSound { get; }

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => Commands.Count == 0;

	/// <summary>
	/// Needed to allow initialization of properties before deserialization.
	/// </summary>
	private MPEnqueueCommandsInput()
	{
	}

	/// <summary>
	/// Creates a new MPEnqueueCommandsInput that enqueues a list of commands on their respective ships.
	/// </summary>
	/// <param name="append">If true, all existing commands will be removed before enqueuing the new commands.</param>
	/// <param name="playLocalSound">If true, a sound effect will be played on the local computer when this input is enqueued. The sound will be the first command's issue sound.</param>
	public MPEnqueueCommandsInput(bool append, bool playLocalSound)
	{
		Append = append;
		AutoCancelSalvageJobs = !append;
		PlayLocalSound = playLocalSound;
	}

	/// <summary>
	/// Creates a new MPEnqueueCommandsInput that enqueues a list of commands on their respective ships.
	/// </summary>
	/// <param name="command">The single command to enqueue.</param>
	/// <param name="append">If true, all existing commands will be removed before enqueuing the new commands.</param>
	/// <param name="playLocalSound">If true, a sound effect will be played on the local computer when this input is enqueued. The sound will be the first command's issue sound.</param>
	public MPEnqueueCommandsInput(Command command, bool append, bool playLocalSound)
		: this(append, playLocalSound)
	{
		Commands.Add(command);
	}

	/// <summary>
	/// Creates a new MPEnqueueCommandsInput that enqueues a list of commands on their respective ships.
	/// </summary>
	/// <param name="commands">The commands to enqueue.</param>
	/// <param name="append">If true, all existing commands will be removed before enqueuing the new commands.</param>
	/// <param name="playLocalSound">If true, a sound effect will be played on the local computer when this input is enqueued. The sound will be the first command's issue sound.</param>
	public MPEnqueueCommandsInput(IEnumerable<Command> commands, bool append, bool playLocalSound)
		: this(append, playLocalSound)
	{
		Commands.AddRange(commands);
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		for (int i = 0; i < Commands.Count; i++)
		{
			Command c = Commands[i];
			if (c.HasShip && c.Ship.ExistsInSim(game.Sim))
			{
				c.PlayerTimeGiven = App.Clock.Time;
				c.Ship.Commands.EnqueueCommand(c, Append, confirmed: false);
				if (AutoCancelSalvageJobs)
				{
					c.Ship.Resources.AutoCancelJobs(confirmed: false);
				}
			}
		}
		if (PlayLocalSound)
		{
			App.Audio.Play(Commands[0].Rules.IssueSound, AudioGroups.Interface);
		}
		if (!Settings.AutoRecallCrew || Append)
		{
			return;
		}
		using TempHashSet<Ship> recallCrewShips = TempHashSet<Ship>.Alloc();
		foreach (Command c2 in Commands)
		{
			if (c2 is ICrewWaitableCommand cwc && cwc.DistToFinalDest > GameApp.Rules.Crew.LoseHomeShipWarningDistance && ShipsCard.CanSummonCrew(c2.Ship))
			{
				cwc.WaitForCrew = true;
				recallCrewShips.Add(c2.Ship);
			}
		}
		foreach (Ship ship in recallCrewShips)
		{
			if (ShipsCard.CanSummonCrew(ship))
			{
				ShipsCard.SummonCrew(ship, playSound: true);
			}
		}
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		for (int i = 0; i < Commands.Count; i++)
		{
			Command c = Commands[i];
			if (force || (c.HasShip && c.Ship.Commands.CanExecuteCommandsFrom(playerIndex) && c.Ship.ExistsInSim(game.Sim)))
			{
				if (!Append)
				{
					c.Ship.Commands.ClearConfirmed();
				}
				if (AutoCancelSalvageJobs)
				{
					c.Ship.Resources.AutoCancelJobs(confirmed: true);
				}
				Command localMatching = c.Ship.Commands[c.UniqueID];
				if (localMatching != null)
				{
					if (force || (localMatching.IsValid() && c.IsValid()))
					{
						c.Ship.Commands.SetConfirmed(localMatching, confirmed: true);
					}
					else
					{
						c.Ship.Commands.RemoveCommand(localMatching);
					}
				}
				else if (force || c.IsValid())
				{
					c.Ship.Commands.EnqueueCommand(c, append: true, confirmed: true);
				}
			}
			else
			{
				Command localMatching2 = (c.HasShip ? c.Ship.Commands[c.UniqueID] : null);
				if (localMatching2 != null)
				{
					c.Ship.Commands.RemoveCommand(localMatching2);
				}
			}
		}
	}

	/// <summary>
	/// Causes all of the commands-to-be-enqueued to match arrival times of all the other commands.
	/// </summary>
	public void MatchArrivalTimes()
	{
		foreach (Command c1 in Commands)
		{
			foreach (Command c2 in Commands)
			{
				if (c1 != c2 && _GetQueueIndex(c1) == _GetQueueIndex(c2))
				{
					c1.MatchArrivalTimesOf[c2.Ship.UniqueID] = c2.UniqueID;
				}
			}
			c1.MatchArrivalTimesOfFormationFollowers = true;
		}
		int _GetQueueIndex(Command cmd)
		{
			if (!Append)
			{
				return 0;
			}
			int index = 0;
			foreach (Command c3 in Commands)
			{
				if (c3.Ship == cmd.Ship)
				{
					if (c3 == cmd)
					{
						return index;
					}
					index++;
				}
			}
			throw new Exception("Internal error: Command was not in queue.");
		}
	}

	/// <summary>
	/// Creates an MPInput that removes the previous commands issued by the local player within the double-click time window.
	/// </summary>
	public MPInput CreateRemovePreviousDoubleClickCommandsInput(bool autoCancelSalvageJobs)
	{
		MPMultiInput ret = new MPMultiInput();
		foreach (Command c in Commands)
		{
			Command prev = c.Ship.Commands.DisplayedCommands.LastOrDefault();
			if (prev != null)
			{
				MessengerID? playerID = prev.UniqueID.PlayerID;
				MessengerID? playerID2 = c.UniqueID.PlayerID;
				if (playerID.HasValue == playerID2.HasValue && (!playerID.HasValue || playerID.GetValueOrDefault() == playerID2.GetValueOrDefault()) && prev.PlayerTimeGiven >= App.Clock.Time - Inputs.Game.CommandDoubleClick.MaxPressInterval)
				{
					ret.SubInputs.Add(new MPRemoveCommandInput(prev, autoCancelSalvageJobs));
				}
			}
		}
		return ret;
	}
}
