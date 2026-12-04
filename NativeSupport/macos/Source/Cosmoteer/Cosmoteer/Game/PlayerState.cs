using System;
using Cosmoteer.Game.Multiplayer;
using Halfling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Game;

/// <summary>
/// Stores data about the state of a player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PlayerState
{
	/// <summary>
	/// Gets the GameRoot that owns this PlayerState.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the index of this player.
	/// </summary>
	[Serialize]
	public int Index { get; private set; }

	/// <summary>
	/// Gets or sets the team to which this player belongs.
	/// Unless changed, this will be its Index.
	/// </summary>
	[Serialize(Optional = true)]
	public int Team { get; set; }

	/// <summary>
	/// Gets or sets how much money the player has.
	/// </summary>
	[Serialize(Optional = true)]
	public int Money { get; set; }

	/// <summary>
	/// Gets or sets how much money is anticipated to be added to or subtracted from the player's current Money.
	/// </summary>
	public int AnticipatedMoneyDelta { get; set; }

	/// <summary>
	/// Gets or sets whether this PlayerState has yet to be created deterministically.
	/// </summary>
	public bool ExistsDeterministically
	{
		get;
		set
		{
			if (value != field)
			{
				if (field)
				{
					throw new InvalidOperationException("Cannot set ExistsDeterministically to false after making PlayerState deterministic.");
				}
				field = value;
			}
		}
	}

	/// <summary>
	/// Creates a new LocalPlayerState.
	/// </summary>
	public PlayerState(GameRoot game, int index)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		Index = index;
		Team = index;
	}

	/// <summary>
	/// Reads a PlayerState from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected PlayerState(GenericSerialReader reader)
	{
		Game = SerialState.CurrentOperation.GetCustomObject<GameRoot>();
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Generates the integrity hash for the PlayerState.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		Index.GetIntegrityHash(iHash);
		Team.GetIntegrityHash(iHash);
		Money.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Adds the specified amount of money to the player's current total.
	/// </summary>
	/// <returns>The player's new money total.</returns>
	public int AddMoney(int amount)
	{
		Money = (int)Mathx.Clamp((long)Money + (long)amount, -2147483648L, 2147483647L);
		Game.EventHub.OnPlayerMoneyChanged(this);
		return Money;
	}
}
