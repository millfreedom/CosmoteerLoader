using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Updates a ship's paint with a PaintUpdateInfo.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "UpdatePaint")]
internal class MPUpdatePaintInput : MPInput
{
	private static readonly ConditionalWeakTable<Ship, List<PaintUpdateInfo>> s_localOptimisticUpdates = new ConditionalWeakTable<Ship, List<PaintUpdateInfo>>();

	/// <summary>
	/// Gets the PaintUpdateInfo containing the paint modifications to make.
	/// </summary>
	[Serialize]
	public PaintUpdateInfo UpdateInfo { get; private set; }

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => !UpdateInfo.HasModifications;

	/// <summary>
	/// Invoked when the paint is successfully updated.
	/// </summary>
	public event EventHandler<EventArgs>? PaintUpdated;

	/// <summary>
	/// Creates a new MPUpdatePaintInput that makes the specified set of paint modifications.
	/// </summary>
	public MPUpdatePaintInput(PaintUpdateInfo pui)
	{
		if (pui == null)
		{
			throw new ArgumentNullException("pui");
		}
		UpdateInfo = pui.Clone();
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		PaintUpdateInfo pui = UpdateInfo;
		pui.Apply();
		pui.Retain();
		List<PaintUpdateInfo> localOptimisticUpdates = s_localOptimisticUpdates.GetOrCreateValue(pui.Ship);
		localOptimisticUpdates.Add(pui);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		PaintUpdateInfo pui = UpdateInfo;
		if (!pui.HasShip || !pui.Ship.ExistsInSim(game.Sim, falseIfNoParts: false) || !pui.Ship.Commands.IsCommandableBy(playerIndex))
		{
			return;
		}
		bool isLocal = playerID == game.NetManager.LocalPlayerID;
		List<PaintUpdateInfo> localOptimisticUpdates = s_localOptimisticUpdates.GetOrCreateValue(pui.Ship);
		for (int i = localOptimisticUpdates.Count - 1; i >= 0; i--)
		{
			using PaintUpdateInfo reversed = localOptimisticUpdates[i].Reverse();
			reversed.Apply();
		}
		if (isLocal && localOptimisticUpdates.Count > 0 && localOptimisticUpdates[0].MatchesUpdates(pui))
		{
			localOptimisticUpdates[0].Release();
			localOptimisticUpdates.RemoveAt(0);
		}
		if (pui.CanApply())
		{
			pui.Apply();
			PaintUpdated?.Invoke(this, EventArgs.Empty);
		}
		for (int j = 0; j < localOptimisticUpdates.Count; j++)
		{
			PaintUpdateInfo lou = localOptimisticUpdates[j];
			if (lou.CanApply())
			{
				lou.Apply();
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
}
