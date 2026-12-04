using System;
using System.Collections.Generic;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Halfling;
using Halfling.Collections;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Replaces an existing command on a ship with a new command.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ReplaceCommand")]
internal class MPReplaceCommandInput : MPInput
{
	/// <summary>
	/// Gets the ID of the command being replaced.
	/// </summary>
	[Serialize]
	public CommandID ReplaceCommandID { get; private set; }

	/// <summary>
	/// Gets the command with which it will be replaced.
	/// </summary>
	[Serialize]
	public Command ReplaceWithCommand { get; private set; }

	/// <summary>
	/// Gets or sets whether a sound effect will be played on the local computer when this input is enqueued. The sound will be the first command's issue sound.
	/// </summary>
	public bool PlayLocalSound { get; }

	/// <summary>
	/// Creates a new MPReplaceCommandInput.
	/// </summary>
	/// <param name="playLocalSound">If true, a sound effect will be played on the local computer when this input is enqueued. The sound will be the first command's issue sound.</param>
	public MPReplaceCommandInput(CommandID replaceCommandID, Command replaceWithCommand, bool playLocalSound)
	{
		if (replaceWithCommand == null)
		{
			throw new ArgumentNullException("replaceWithCommand");
		}
		ReplaceCommandID = replaceCommandID;
		ReplaceWithCommand = replaceWithCommand;
		PlayLocalSound = playLocalSound;
	}

	/// <summary>
	/// Creates a new MPReplaceCommandInput.
	/// </summary>
	/// <param name="playLocalSound">If true, a sound effect will be played on the local computer when this input is enqueued. The sound will be the first command's issue sound.</param>
	public MPReplaceCommandInput(Command replaceCommand, Command replaceWithCommand, bool playLocalSound)
	{
		if (replaceCommand == null)
		{
			throw new ArgumentNullException("replaceCommand");
		}
		if (replaceWithCommand == null)
		{
			throw new ArgumentNullException("replaceWithCommand");
		}
		ReplaceCommandID = replaceCommand.UniqueID;
		ReplaceWithCommand = replaceWithCommand;
		PlayLocalSound = playLocalSound;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		if (!ReplaceWithCommand.HasShip)
		{
			return;
		}
		Ship ship = ReplaceWithCommand.Ship;
		if (!ship.ExistsInSim(game.Sim))
		{
			return;
		}
		Command existing = ship.Commands[ReplaceCommandID];
		if (existing == null)
		{
			return;
		}
		ReplaceWithCommand.PlayerTimeGiven = App.Clock.Time;
		if (existing is ICrewWaitableCommand existingCWC && ReplaceWithCommand is ICrewWaitableCommand newCWC)
		{
			newCWC.WaitForCrew = existingCWC.WaitForCrew;
		}
		ship.Commands.SetDisplayed(existing, displayed: false);
		ship.Commands.InsertCommandAfter(ReplaceWithCommand, existing, confirmed: false);
		if (PlayLocalSound)
		{
			if (ReplaceWithCommand.Rules.ReplaceSound == null)
			{
				App.Audio.Play(ReplaceWithCommand.Rules.IssueSound, AudioGroups.Interface);
			}
			else
			{
				App.Audio.Play(ReplaceWithCommand.Rules.ReplaceSound, AudioGroups.Interface);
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
		if (!ReplaceWithCommand.HasShip)
		{
			return;
		}
		Ship ship = ReplaceWithCommand.Ship;
		Command existing;
		if (force || (ship.Commands.CanExecuteCommandsFrom(playerIndex) && ship.ExistsInSim(game.Sim)))
		{
			existing = ship.Commands[ReplaceCommandID];
			Command localMatching = ship.Commands[ReplaceWithCommand.UniqueID];
			if (existing != null)
			{
				if (localMatching != null)
				{
					if (localMatching.IsValid())
					{
						ship.Commands.SetConfirmed(localMatching, confirmed: true);
					}
					else
					{
						ship.Commands.RemoveCommand(localMatching);
					}
					_UpdateArrivalTimeMatches(localMatching);
				}
				else if (ReplaceWithCommand.IsValid())
				{
					ship.Commands.SetDisplayed(existing, displayed: false);
					ship.Commands.SetConfirmed(existing, confirmed: false);
					ship.Commands.InsertCommandAfter(ReplaceWithCommand, existing, confirmed: true);
					_UpdateArrivalTimeMatches(ReplaceWithCommand);
				}
				ship.Commands.RemoveCommand(existing);
			}
			else if (localMatching != null)
			{
				ship.Commands.RemoveCommand(localMatching);
			}
		}
		else
		{
			Command existing2 = ship.Commands[ReplaceCommandID];
			if (existing2 != null)
			{
				ship.Commands.SetDisplayed(existing2, displayed: true);
			}
			Command localMatching2 = ship.Commands[ReplaceWithCommand.UniqueID];
			if (localMatching2 != null)
			{
				ship.Commands.RemoveCommand(localMatching2);
			}
		}
		void _UpdateArrivalTimeMatches(Command newCommand)
		{
			foreach (var (shipID, cid) in existing.MatchArrivalTimesOf)
			{
				Command c = game.Sim.Ships[shipID]?.Commands.GetConfirmedCommand(cid);
				if (c != null && c.MatchArrivalTimesOf.TryGetValue(ship.UniqueID, out var cid2) && cid2 == ReplaceCommandID)
				{
					c.MatchArrivalTimesOf[ship.UniqueID] = newCommand.UniqueID;
				}
			}
			newCommand.MatchArrivalTimesOf.Clear();
			newCommand.MatchArrivalTimesOf.AddRange(existing.MatchArrivalTimesOf);
		}
	}
}
