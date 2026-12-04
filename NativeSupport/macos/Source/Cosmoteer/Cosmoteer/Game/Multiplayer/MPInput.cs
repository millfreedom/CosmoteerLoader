using System;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// The base class for multiplayer inputs that cause modifications to the game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true)]
internal abstract class MPInput : IDisposable
{
	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public virtual bool IsEmpty => false;

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public virtual void ExecuteLocalImmediate(GameRoot game)
	{
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public abstract void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false);

	/// <summary>
	/// Releases any unmanaged resources allocated by this MPInput.
	/// </summary>
	public virtual void Dispose()
	{
	}

	/// <summary>
	/// If overridden, returns any local data that should be copied over to the local copy of this MPInput once executed.
	/// </summary>
	public virtual object? GetLocalData()
	{
		return null;
	}

	/// <summary>
	/// Called to set the local data returned from the GetLocalData() method.
	/// </summary>
	public virtual void SetLocalData(object? obj)
	{
	}
}
