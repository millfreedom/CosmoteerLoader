using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Game.Multiplayer;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// A value that uniquely identifies a command.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct CommandID(MessengerID? PlayerID, int SequenceNum) : IComparable<CommandID>
{
	/// <summary>
	/// The ID of the player that issued the command, or null if it was not issued by a player
	/// and was created by the simulation logic itself.
	/// </summary>
	[Serialize]
	public MessengerID? PlayerID = PlayerID;

	/// <summary>
	/// A sequence number unique for all commands with the same PlayerID.
	/// </summary>
	[Serialize]
	public int SequenceNum = SequenceNum;

	/// <summary>
	/// Generates the integrity hash for this CommandID.
	/// </summary>
	public readonly void GetIntegrityHash(IntegrityHash iHash)
	{
		((ulong)(PlayerID ?? MessengerID.Zero)).GetIntegrityHash(iHash);
		SequenceNum.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Compares this CommandID to the specified other CommandID.
	/// </summary>
	public int CompareTo(CommandID other)
	{
		MessengerID? playerID = PlayerID;
		if (playerID.HasValue)
		{
			MessengerID ourPlayerID = playerID.GetValueOrDefault();
			playerID = other.PlayerID;
			if (!playerID.HasValue)
			{
				return 1;
			}
			MessengerID theirPlayerID = playerID.GetValueOrDefault();
			int ret = ourPlayerID.CompareTo(theirPlayerID);
			if (ret != 0)
			{
				return ret;
			}
		}
		else if (other.PlayerID.HasValue)
		{
			return -1;
		}
		return SequenceNum.CompareTo(other.SequenceNum);
	}

	/// <summary>
	/// Returns a string representation of this CommandID.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{{PlayerID?.ToString() ?? "NULL"}, {SequenceNum}}}";
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out MessengerID? PlayerID, out int SequenceNum)
	{
		PlayerID = this.PlayerID;
		SequenceNum = this.SequenceNum;
	}
}
