using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Resources;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Updates a ship with a ResourcesUpdateInfo.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "UpdateResources")]
internal class MPUpdateResourcesInput : MPInput
{
	private static readonly ConditionalWeakTable<Ship, List<ResourcesUpdateInfo>> s_localOptimisticUpdates = new ConditionalWeakTable<Ship, List<ResourcesUpdateInfo>>();

	/// <summary>
	/// Gets the ResourcesUpdateInfo containing
	/// </summary>
	[Serialize]
	public ResourcesUpdateInfo UpdateInfo { get; private set; }

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => !UpdateInfo.HasModifications;

	/// <summary>
	/// Invoked when the resources were successfully updated.
	/// </summary>
	public event EventHandler<EventArgs>? ResourcesUpdated;

	/// <summary>
	/// Creates a new MPUpdateResourcesInput that makes the specified set of resource modifications.
	/// </summary>
	public MPUpdateResourcesInput(ResourcesUpdateInfo rui)
	{
		if (rui == null)
		{
			throw new ArgumentNullException("rui");
		}
		UpdateInfo = rui.Clone();
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		ResourcesUpdateInfo rui = UpdateInfo;
		rui.ApplyOptimistic();
		rui.Retain();
		List<ResourcesUpdateInfo> localOptimisticUpdates = s_localOptimisticUpdates.GetOrCreateValue(rui.Ship);
		localOptimisticUpdates.Add(rui);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		ResourcesUpdateInfo rui = UpdateInfo;
		if (!rui.HasShip || !rui.Ship.ExistsInSim(game.Sim, falseIfNoParts: false) || !rui.Ship.Commands.IsCommandableBy(playerIndex))
		{
			return;
		}
		bool isLocal = playerID == game.NetManager.LocalPlayerID;
		List<ResourcesUpdateInfo> localOptimisticUpdates = s_localOptimisticUpdates.GetOrCreateValue(rui.Ship);
		for (int i = localOptimisticUpdates.Count - 1; i >= 0; i--)
		{
			using ResourcesUpdateInfo reversed = localOptimisticUpdates[i].Reverse();
			reversed.ApplyOptimistic();
		}
		if (isLocal && localOptimisticUpdates.Count > 0 && localOptimisticUpdates[0].MatchesUpdates(rui))
		{
			localOptimisticUpdates[0].Release();
			localOptimisticUpdates.RemoveAt(0);
		}
		if (rui.CanApply())
		{
			rui.Apply();
			ResourcesUpdated?.Invoke(this, EventArgs.Empty);
		}
		for (int j = 0; j < localOptimisticUpdates.Count; j++)
		{
			ResourcesUpdateInfo lou = localOptimisticUpdates[j];
			if (lou.CanApplyOptimistic())
			{
				lou.ApplyOptimistic();
				continue;
			}
			localOptimisticUpdates.RemoveAt(j);
			lou.Release();
			j--;
		}
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this MPInput.
	/// </summary>
	public override void Dispose()
	{
		UpdateInfo.Release();
	}

	/// <summary>
	/// If overridden, returns any local data that should be copied over to the local copy of this MPInput once executed.
	/// </summary>
	public override object? GetLocalData()
	{
		return ResourcesUpdated;
	}

	/// <summary>
	/// Called to set the local data returned from the GetLocalData() method.
	/// </summary>
	public override void SetLocalData(object? obj)
	{
		ResourcesUpdated = (EventHandler<EventArgs>)obj;
	}
}
