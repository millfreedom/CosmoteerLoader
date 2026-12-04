using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Ships.Parts.Crew;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the source part of a set of crew.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetCrewSource")]
internal class MPSetCrewSourceInput : MPInput
{
	/// <summary>
	/// Gets a modifiable list of crews that should be assigned to the source.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<CrewSoul?> Crews { get; } = new List<CrewSoul>();

	/// <summary>
	/// Gets the CrewSource to which the crew should be assigned.
	/// </summary>
	[Serialize]
	public CrewSource? CrewSource { get; private set; }

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty
	{
		get
		{
			if (Crews.Count != 0)
			{
				return CrewSource == null;
			}
			return true;
		}
	}

	/// <summary>
	/// Needed for deserialization.
	/// </summary>
	private MPSetCrewSourceInput()
	{
	}

	/// <summary>
	/// Creates a new MPSetCrewSourceInput that sets the specified source to be the home of the specified crew.
	/// </summary>
	public MPSetCrewSourceInput(IEnumerable<CrewSoul> crew, CrewSource source)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		Crews.AddRange(crew);
		CrewSource = source;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (CrewSource?.Ship == null || !CrewSource.Ship.ExistsInSim(game.Sim) || !CrewSource.Ship.Commands.CanExecuteCrewCommandsFrom(playerIndex))
		{
			return;
		}
		foreach (CrewSoul c in Crews)
		{
			if (c?.CrewSource == CrewSource || c?.HomeShip == null || !c.HomeShip.ExistsInSim(game.Sim) || !c.HomeShip.Commands.CanExecuteCrewCommandsFrom(playerIndex) || !c.HasPathTo(CrewSource))
			{
				continue;
			}
			if (CrewSource.RemainingCapacity > 0)
			{
				c.CrewSource?.UnassignCrew(c);
				CrewSource.AssignCrew(c);
				c.Job?.UnassignCrew(c);
				_SyncHomeShip(c);
				continue;
			}
			if (c.CrewSource != null)
			{
				CrewSoul swapWith = CrewSource.AssignedCrew.LastOrDefault((CrewSoul item) => !Crews.Contains(item));
				if (swapWith != null)
				{
					CrewSource originalSource = c.CrewSource;
					if (swapWith.HasPathTo(originalSource))
					{
						swapWith.CrewSource.UnassignCrew(swapWith);
						c.CrewSource.UnassignCrew(c);
						CrewSource.AssignCrew(c);
						originalSource.AssignCrew(swapWith);
						c.Job?.UnassignCrew(c);
						swapWith.Job?.UnassignCrew(swapWith);
						_SyncHomeShip(c);
						_SyncHomeShip(swapWith);
					}
					continue;
				}
				break;
			}
			break;
		}
		void _SyncHomeShip(CrewSoul crewSoul)
		{
			if (crewSoul.HomeShip != CrewSource.Ship)
			{
				crewSoul.HomeShip?.Crew.UnassignCrew(crewSoul, killed: false);
				CrewSource.Ship.Crew.AssignCrew(crewSoul);
			}
		}
	}
}
