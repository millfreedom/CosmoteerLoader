using System;
using Halfling.Network;
using Halfling.Timing;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Provides information about a player in a multiplayer game.
/// </summary>
internal abstract class MPPlayer
{
	protected readonly GameRoot _game;

	/// <summary>
	/// Gets the unique ID of this player.
	/// </summary>
	public abstract MessengerID PlayerID { get; }

	/// <summary>
	/// Gets this player's name.
	/// </summary>
	public abstract string Name { get; }

	/// <summary>
	/// Gets whether this player has left the game.
	/// </summary>
	public abstract bool HasLeftGame { get; }

	/// <summary>
	/// Gets the current round-trip latency of this player to the game host.
	/// </summary>
	public abstract Time Latency { get; }

	/// <summary>
	/// Gets whether this player is delaying the game.
	/// </summary>
	public abstract bool IsDelayingGame { get; }

	/// <summary>
	/// Gets whether this player is an observer.
	/// </summary>
	public abstract bool IsObserver { get; }

	/// <summary>
	/// Gets whether this player has the comms panel open
	/// </summary>
	public abstract bool IsInComms { get; }

	/// <summary>
	/// Initializes a new MPPlayer for the specified game.
	/// </summary>
	protected MPPlayer(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
	}
}
