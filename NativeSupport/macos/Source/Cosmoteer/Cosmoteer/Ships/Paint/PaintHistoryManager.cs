using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Halfling.Collections;

namespace Cosmoteer.Ships.Paint;

/// <summary>
/// Manages the ship's paint undo and redo histories.
/// </summary>
internal class PaintHistoryManager
{
	private const int MAX_UNDO_HISTORY = 100;

	private readonly List<PaintUpdateInfo> _undoHistory = new List<PaintUpdateInfo>();

	private readonly List<PaintUpdateInfo> _redoHistory = new List<PaintUpdateInfo>();

	/// <summary>
	/// Gets the ship that owns this PaintHistoryManager.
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
	/// Gets the PaintUpdateInfo that will undo the most recent update.
	/// </summary>
	public PaintUpdateInfo LatestUndo => _undoHistory.Last();

	/// <summary>
	/// Gets the PaintUpdateInfo that will redo the most recent undo.
	/// </summary>
	public PaintUpdateInfo LatestRedo => _redoHistory.Last();

	/// <summary>
	/// Creates a new PaintHistoryManager for the specified Ship.
	/// </summary>
	public PaintHistoryManager(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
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
	/// Should be called before a PaintUpdateInfo is applied to make its application reversible by undo.
	/// </summary>
	public void RegisterUpdate(PaintUpdateInfo pui)
	{
		if (pui == null)
		{
			throw new ArgumentNullException("pui");
		}
		if (pui.HasModifications)
		{
			PaintUpdateInfo reversed = pui.Reverse();
			if (reversed.HasModifications)
			{
				ClearRedo();
				TrimOldUndo(1);
				_undoHistory.Add(reversed);
			}
			else
			{
				reversed.Release();
			}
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
		using PaintUpdateInfo undo = Pop(_undoHistory);
		if (!undo.CanApply())
		{
			throw new InvalidOperationException("Can't apply undo.");
		}
		_redoHistory.Add(undo.Reverse());
		Ship.Game.NetManager.EnqueueInput(new MPUpdatePaintInput(undo));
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
		using PaintUpdateInfo redo = Pop(_redoHistory);
		if (!redo.CanApply())
		{
			throw new InvalidOperationException("Can't apply redo.");
		}
		_undoHistory.Add(redo.Reverse());
		Ship.Game.NetManager.EnqueueInput(new MPUpdatePaintInput(redo));
		Ship.Metadata.HasUnsavedChanges = true;
	}

	/// <summary>
	/// Pops the latest PaintUpdateInfo off the specified history list.
	/// </summary>
	private static PaintUpdateInfo Pop(List<PaintUpdateInfo> history)
	{
		PaintUpdateInfo ret = history[history.Count - 1];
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
