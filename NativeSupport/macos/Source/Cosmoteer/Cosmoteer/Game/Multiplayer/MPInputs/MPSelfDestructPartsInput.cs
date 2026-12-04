using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Halfling.Network;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Causes parts to self-destruct.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SelfDestructParts")]
internal class MPSelfDestructPartsInput : MPInput
{
	/// <summary>
	/// Gets a modifiable list of parts to self-destruct.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<Part> Parts { get; } = new List<Part>();

	/// <summary>
	/// Gets or sets the duration of the self-destruct.
	/// </summary>
	[Serialize]
	public Time Duration { get; set; } = 1f;

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => Parts.Count == 0;

	/// <summary>
	/// Creates a new MPSelfDestructPartsInput.
	/// </summary>
	public MPSelfDestructPartsInput()
	{
	}

	/// <summary>
	/// Creates a new MPSelfDestructPartsInput that self-destructs the specified part.
	/// </summary>
	public MPSelfDestructPartsInput(Part part)
	{
		Parts.Add(part);
	}

	/// <summary>
	/// Creates a new MPSelfDestructPartsInput that self-destructs the specified parts.
	/// </summary>
	public MPSelfDestructPartsInput(IEnumerable<Part> parts)
	{
		Parts.AddRange(parts);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Parts.Count == 0)
		{
			throw new Exception("Expecte at least one part.");
		}
		for (int i = 0; i < Parts.Count; i++)
		{
			Part p = Parts[i];
			if (force || (p?.Ship != null && (game.Sim.Mode.AllowUnlimitedSelfDestruct() ? p.Ship.Commands.IsCommandableBy(playerIndex) : p.Ship.Commands.CanExecuteCommandsFrom(playerIndex)) && p.Ship.ExistsInSim(game.Sim)))
			{
				p.SelfDestruct(0f, Duration);
			}
		}
	}
}
