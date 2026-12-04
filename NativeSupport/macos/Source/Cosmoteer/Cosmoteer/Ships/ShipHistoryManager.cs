using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Halfling.Collections;

namespace Cosmoteer.Ships;

/// <summary>
/// Manages the ship's construction undo and redo histories.
/// </summary>
internal class ShipHistoryManager
{
	private const int MAX_UNDO_HISTORY = 100;

	private readonly UpdateShipFlags _flags;

	private readonly List<ShipUpdateInfo> _undoHistory = new List<ShipUpdateInfo>();

	private readonly List<ShipUpdateInfo> _redoHistory = new List<ShipUpdateInfo>();

	/// <summary>
	/// Gets the ship that owns this ShipHistoryManager.
	/// </summary>
	public Ship Ship { get; }

	/// <summary>
	/// Gets whether there are any undo operations to be performed.
	/// </summary>
	public bool HasUndo => _undoHistory.Count > 0;

	/// <summary>
	/// Gets whether there are any redo operations to be performed.
	/// </summary>
	public bool HasRedo => _redoHistory.Count > 0;

	/// <summary>
	/// Gets the ShipUpdateInfo that will undo the most recent update.
	/// </summary>
	public ShipUpdateInfo LatestUndo => _undoHistory.Last();

	/// <summary>
	/// Gets the ShipUpdateInfo that will redo the most recent undo.
	/// </summary>
	public ShipUpdateInfo LatestRedo => _redoHistory.Last();

	/// <summary>
	/// Creates a new ShipHistoryManager for the specified Ship.
	/// </summary>
	public ShipHistoryManager(Ship ship, UpdateShipFlags flags)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		_flags = flags;
	}

	/// <summary>
	/// Clears the undo and redo histories.
	/// </summary>
	public void Clear()
	{
		ClearUndo();
		ClearRedo();
	}

	/// <summary>
	/// Clears the undo history.
	/// </summary>
	public void ClearUndo()
	{
		for (int i = 0; i < _undoHistory.Count; i++)
		{
			_undoHistory[i].Release();
		}
		_undoHistory.Clear();
	}

	/// <summary>
	/// Clears the redo history.
	/// </summary>
	public void ClearRedo()
	{
		for (int i = 0; i < _redoHistory.Count; i++)
		{
			_redoHistory[i].Release();
		}
		_redoHistory.Clear();
	}

	/// <summary>
	/// Should be called before a ShipUpdateInfo is applied to make its application reversible by undo.
	/// </summary>
	public void RegisterUpdate(ShipUpdateInfo sui, bool mirrorPhysical = false)
	{
		if (sui == null)
		{
			throw new ArgumentNullException("sui");
		}
		if (!sui.HasModifications)
		{
			return;
		}
		ShipUpdateInfo reversed = sui.Reverse();
		if (reversed.HasModifications)
		{
			if (mirrorPhysical)
			{
				reversed.SetPhysicalToBlueprints();
			}
			ClearRedo();
			TrimOldUndo(1);
			_undoHistory.Add(reversed);
		}
		else
		{
			reversed.Release();
		}
	}

	/// <summary>
	/// Reverses the most recent ship update that hasn't already been undone.
	/// This does *not* modify the player's money.
	/// </summary>
	public void PerformUndo()
	{
		if (!HasUndo)
		{
			throw new InvalidOperationException("Nothing to undo!");
		}
		using ShipUpdateInfo undo = Pop(_undoHistory);
		if (!undo.CanApply(Ship.Sim.Mode.GetConstructionMode(Ship)))
		{
			throw new InvalidOperationException("Can't apply undo.");
		}
		_redoHistory.Add(undo.Reverse());
		Ship.Game.NetManager.EnqueueInput(new MPUpdateShipInput(undo, _flags));
		Ship.Metadata.HasUnsavedChanges = true;
	}

	/// <summary>
	/// Reverses the most recent undo.
	/// This does *not* modify the player's money.
	/// </summary>
	public void PerformRedo()
	{
		if (!HasRedo)
		{
			throw new InvalidOperationException("Nothing to redo!");
		}
		using ShipUpdateInfo redo = Pop(_redoHistory);
		if (!redo.CanApply(Ship.Sim.Mode.GetConstructionMode(Ship)))
		{
			throw new InvalidOperationException("Can't apply redo.");
		}
		_undoHistory.Add(redo.Reverse());
		Ship.Game.NetManager.EnqueueInput(new MPUpdateShipInput(redo, _flags));
		Ship.Metadata.HasUnsavedChanges = true;
	}

	/// <summary>
	/// Pops the latest ShipUndoInfo off the specified history list.
	/// </summary>
	private static ShipUpdateInfo Pop(List<ShipUpdateInfo> history)
	{
		ShipUpdateInfo ret = history[history.Count - 1];
		history.RemoveAt(history.Count - 1);
		return ret;
	}

	/// <summary>
	/// Removes the oldest entries in the undo history such that there will be no more entries than MAX_UNDO_HISTORY.
	/// </summary>
	/// <param name="toBeAdded">The number of entries that are about to be added, for the sake of calculating how many need to be removed.</param>
	private void TrimOldUndo(int toBeAdded)
	{
		while (_undoHistory.Count > 0 && _undoHistory.Count + toBeAdded > 100)
		{
			_undoHistory[0].Release();
			_undoHistory.RemoveAt(0);
		}
	}
}
