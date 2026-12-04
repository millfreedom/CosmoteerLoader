using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Halfling.Geometry;
using Halfling.Logging;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// Manages all statuses on a ship.
/// </summary>
internal class ShipStatusManager : PermanentShipComponent, IGenericSerializable, IGenericContentDeserializable
{
	private readonly Dictionary<StatusType, TileStatusHandler> _tileHandlers = new Dictionary<StatusType, TileStatusHandler>();

	private readonly Dictionary<StatusType, PartStatusHandler> _partHandlers = new Dictionary<StatusType, PartStatusHandler>();

	private readonly List<IFixedUpdateableSceneObject> _updateableHandlers = new List<IFixedUpdateableSceneObject>();

	private readonly List<IFixedUpdateableSceneObject> _pendingUpdateableHandlers = new List<IFixedUpdateableSceneObject>();

	public IEnumerable<TileStatusHandler> TileHandlers => _tileHandlers.Values;

	public IEnumerable<PartStatusHandler> PartHandlers => _partHandlers.Values;

	public ShipStatusManager(Ship ship)
		: base(ship)
	{
		FixedUpdateBucket = 6;
		FixedUpdatingEnabled = true;
		ship.Components.Add(this);
	}

	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		_WriteHandlers<TileStatusHandler>("TileHandlers", _tileHandlers);
		_WriteHandlers<PartStatusHandler>("PartHandlers", _partHandlers);
		void _WriteHandlers<T>(string path, Dictionary<StatusType, T> handlers) where T : notnull
		{
			Dictionary<ID<StatusType>, T> data = new Dictionary<ID<StatusType>, T>(handlers.Count);
			foreach (var (statusType2, handler) in handlers)
			{
				data.Add(statusType2.ID, handler);
			}
			writer.WriteToPath(path, data);
		}
	}

	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		reader.ReflectiveRead(this, forceNoOption: false, progressTracker, member);
		_ReadHandlers<TileStatusHandler>("TileHandlers", _tileHandlers);
		_ReadHandlers<PartStatusHandler>("PartHandlers", _partHandlers);
		_updateableHandlers.AddRange(_tileHandlers.Values);
		_updateableHandlers.AddRange(_partHandlers.Values);
		void _ReadHandlers<T>(string path, Dictionary<StatusType, T> handlers) where T : class
		{
			Dictionary<ID<StatusType>, T> data = reader.ReadFromPath<Dictionary<ID<StatusType>, T>>(path);
			foreach (var (id, handler) in data)
			{
				_TryAddHandler<T>(handlers, id, handler);
			}
		}
		static void _TryAddHandler<T>(Dictionary<StatusType, T> handlers, ID<StatusType> id, T handler)
		{
			if (!GameApp.Rules.Statuses.TryGetStatusType(id, out StatusType statusType))
			{
				Logger.Log($"Unable to find StatusType for id '{id}' - discarding");
			}
			else
			{
				handlers.Add(statusType, handler);
			}
		}
	}

	/// <summary>
	/// Returns the current number of instances of a <paramref name="statusType" /> on the ship.
	/// </summary>
	public int GetStatusCount(StatusType statusType, bool tickingOnly = false)
	{
		TileStatusHandler handler;
		PartStatusHandler handler2;
		return statusType.Layer switch
		{
			StatusLayer.Tile => TryGetTileHandler(statusType, out handler) ? (tickingOnly ? handler.TickingStatusCount : handler.StatusCount) : 0, 
			StatusLayer.Part => TryGetPartHandler(statusType, out handler2) ? (tickingOnly ? handler2.TickingStatusCount : handler2.StatusCount) : 0, 
			_ => throw new InvalidEnumArgumentException("Layer", (int)statusType.Layer, typeof(StatusLayer)), 
		};
	}

	/// <summary>
	/// Returns the current number of instances of a <paramref name="statusType" /> on the ship with a value of at least <paramref name="minValue" />.
	/// </summary>
	/// <remarks>Iterates active statuses. May be slow for large numbers of status instances.</remarks>
	public int GetStatusCount(StatusType statusType, float minValue)
	{
		TileStatusHandler handler;
		PartStatusHandler handler2;
		return statusType.Layer switch
		{
			StatusLayer.Tile => TryGetTileHandler(statusType, out handler) ? handler.GetActiveStatusLocations().Count(((IntVector2 location, IStatusLocationInfo info) s) => s.info.Value >= minValue) : 0, 
			StatusLayer.Part => TryGetPartHandler(statusType, out handler2) ? handler2.GetActiveStatusLocations().Count(((Part location, IStatusLocationInfo info) s) => s.info.Value >= minValue) : 0, 
			_ => throw new InvalidEnumArgumentException("Layer", (int)statusType.Layer, typeof(StatusLayer)), 
		};
	}

	/// <summary>
	/// Returns whether any instances exist of a <paramref name="statusType" /> on the ship with a value of at least <paramref name="minValue" />.
	/// </summary>
	/// <remarks>Iterates active statuses. May be slow for large numbers of status instances.</remarks>
	public bool HasStatus(StatusType statusType, float minValue)
	{
		TileStatusHandler handler;
		PartStatusHandler handler2;
		return statusType.Layer switch
		{
			StatusLayer.Tile => TryGetTileHandler(statusType, out handler) && handler.GetActiveStatusLocations().Any(((IntVector2 location, IStatusLocationInfo info) s) => s.info.Value >= minValue), 
			StatusLayer.Part => TryGetPartHandler(statusType, out handler2) && handler2.GetActiveStatusLocations().Any(((Part location, IStatusLocationInfo info) s) => s.info.Value >= minValue), 
			_ => throw new InvalidEnumArgumentException("Layer", (int)statusType.Layer, typeof(StatusLayer)), 
		};
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Statuses.StatusHandler`1.ApplyStatus(`0,Halfling.Timing.Time,System.Single,Cosmoteer.Ships.Ship,Cosmoteer.Ships.Parts.Part,System.Nullable{System.Int32},Cosmoteer.Ships.Parts.Colliders.BaseCollider,System.Boolean,System.Nullable{Halfling.Timing.Time},System.Single)" />
	public void ApplyStatus(StatusType statusType, IntVector2 location, Time duration, float value, Ship? sourceShip, Part? sourcePart, int? sourcePlayerIndex, BaseCollider? resistingCollider = null, bool ignoreResistances = false, Time? initialDuration = null, float maxValue = float.MaxValue)
	{
		GetTileHandler(statusType).ApplyStatus(location, duration, value, sourceShip, sourcePart, sourcePlayerIndex, resistingCollider, ignoreResistances, initialDuration, maxValue);
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Statuses.StatusHandler`1.ApplyStatus(`0,Halfling.Timing.Time,System.Single,Cosmoteer.Ships.Ship,Cosmoteer.Ships.Parts.Part,System.Nullable{System.Int32},Cosmoteer.Ships.Parts.Colliders.BaseCollider,System.Boolean,System.Nullable{Halfling.Timing.Time},System.Single)" />
	public void ApplyStatus(StatusType statusType, Part location, Time duration, float value, Ship? sourceShip, Part? sourcePart, int? sourcePlayerIndex, BaseCollider? resistingCollider = null, bool ignoreResistances = false, Time? initialDuration = null, float maxValue = float.MaxValue)
	{
		GetPartHandler(statusType).ApplyStatus(location, duration, value, sourceShip, sourcePart, sourcePlayerIndex, resistingCollider, ignoreResistances, initialDuration, maxValue);
	}

	/// <summary>
	/// Returns the handler associated with a tile-layer <paramref name="statusType" />, creating it if it does not exist.
	/// </summary>
	/// <exception cref="T:System.ArgumentException">The <paramref name="statusType" /> is not on the tile layer.</exception>
	public TileStatusHandler GetTileHandler(StatusType statusType)
	{
		if (statusType.Layer != StatusLayer.Tile)
		{
			throw new ArgumentException("Status type is not on tile layer", "statusType");
		}
		if (!_tileHandlers.TryGetValue(statusType, out TileStatusHandler handler))
		{
			handler = new TileStatusHandler(statusType, Ship);
			_tileHandlers.Add(statusType, handler);
			_pendingUpdateableHandlers.Add(handler);
			if (IsActive)
			{
				((IActivationCallbacks)handler).OnActivation();
			}
		}
		return handler;
	}

	/// <summary>
	/// Returns the handler associated with a part-layer <paramref name="statusType" />, creating it if it does not exist.
	/// </summary>
	/// <exception cref="T:System.ArgumentException">The <paramref name="statusType" /> is not on the part layer.</exception>
	public PartStatusHandler GetPartHandler(StatusType statusType)
	{
		if (statusType.Layer != StatusLayer.Part)
		{
			throw new ArgumentException("Status type is not on part layer", "statusType");
		}
		if (!_partHandlers.TryGetValue(statusType, out PartStatusHandler handler))
		{
			handler = new PartStatusHandler(statusType, Ship);
			_partHandlers.Add(statusType, handler);
			_pendingUpdateableHandlers.Add(handler);
			if (IsActive)
			{
				((IActivationCallbacks)handler).OnActivation();
			}
		}
		return handler;
	}

	/// <summary>
	/// Returns whether the handler associated with a tile-layer <paramref name="statusType" /> exists, outputting it if so.
	/// </summary>
	/// <exception cref="T:System.ArgumentException">The <paramref name="statusType" /> is not on the tile layer.</exception>
	public bool TryGetTileHandler(StatusType statusType, [NotNullWhen(true)] out TileStatusHandler? handler)
	{
		if (statusType.Layer != StatusLayer.Tile)
		{
			throw new ArgumentException("Status type is not on tile layer", "statusType");
		}
		return _tileHandlers.TryGetValue(statusType, out handler);
	}

	/// <summary>
	/// Returns whether the handler associated with a part-layer <paramref name="statusType" /> exists, outputting it if so.
	/// </summary>
	/// <exception cref="T:System.ArgumentException">The <paramref name="statusType" /> is not on the part layer.</exception>
	public bool TryGetPartHandler(StatusType statusType, [NotNullWhen(true)] out PartStatusHandler? handler)
	{
		if (statusType.Layer != StatusLayer.Part)
		{
			throw new ArgumentException("Status type is not on part layer", "statusType");
		}
		return _partHandlers.TryGetValue(statusType, out handler);
	}

	/// <summary>
	/// Attempts to retrieve the non-empty <see cref="T:Cosmoteer.Ships.Statuses.IStatusLocationInfo" /> at a <paramref name="part" /> location and returns whether it succeeded.
	/// </summary>
	public bool TryGetLocationInfo(StatusType statusType, Part? part, [NotNullWhen(true)] out IStatusLocationInfo? locationInfo)
	{
		if (statusType.Layer != StatusLayer.Part)
		{
			throw new ArgumentException("Status type is not on part layer", "statusType");
		}
		locationInfo = null;
		if (part != null && _partHandlers.TryGetValue(statusType, out PartStatusHandler handler))
		{
			return handler.TryGetActiveLocationInfo(part, out locationInfo);
		}
		return false;
	}

	/// <summary>
	/// Attempts to retrieve the non-empty <see cref="T:Cosmoteer.Ships.Statuses.IStatusLocationInfo" /> at a <paramref name="cell" /> location and returns whether it succeeded.
	/// </summary>
	public bool TryGetLocationInfo(StatusType statusType, IntVector2 cell, [NotNullWhen(true)] out IStatusLocationInfo? locationInfo)
	{
		if (statusType.Layer == StatusLayer.Part)
		{
			return TryGetLocationInfo(statusType, Ship.Parts[cell], out locationInfo);
		}
		locationInfo = null;
		if (_tileHandlers.TryGetValue(statusType, out TileStatusHandler handler))
		{
			return handler.TryGetActiveLocationInfo(cell, out locationInfo);
		}
		return false;
	}

	/// <summary>
	/// Clears the source player data for all statuses matching a source player index of status types where
	/// <see cref="F:Cosmoteer.Ships.Statuses.StatusType.ClearPlayerSourcesOnAggressionLoss" /> is true, or all status types if the <paramref name="force" /> parameter is true.
	/// </summary>
	public void ClearPlayerSources(int playerIndex, bool force = false)
	{
		foreach (TileStatusHandler handler in TileHandlers)
		{
			handler.ClearPlayerSources(playerIndex, force);
		}
		foreach (PartStatusHandler handler2 in PartHandlers)
		{
			handler2.ClearPlayerSources(playerIndex, force);
		}
	}

	/// <summary>
	/// Clears all status instances of status types where <see cref="F:Cosmoteer.Ships.Statuses.StatusType.ClearOnShipJunked" /> is true.
	/// </summary>
	public void ClearOnShipJunked()
	{
		_ClearStatuses();
		Sim.EnqueueDeterministic(Ship.UniqueID, _ClearStatuses);
		void _ClearStatuses()
		{
			foreach (TileStatusHandler handler in TileHandlers)
			{
				if (handler.StatusType.ClearOnShipJunked)
				{
					handler.ClearStatuses();
				}
			}
			foreach (PartStatusHandler handler2 in PartHandlers)
			{
				if (handler2.StatusType.ClearOnShipJunked)
				{
					handler2.ClearStatuses();
				}
			}
		}
	}

	public void GetIntegrityHash(IntegrityHash iHash)
	{
		foreach (TileStatusHandler handler in _tileHandlers.Values)
		{
			handler.GetIntegrityHash(iHash);
		}
		foreach (PartStatusHandler handler2 in _partHandlers.Values)
		{
			handler2.GetIntegrityHash(iHash);
		}
	}

	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_updateableHandlers.AddRange(_pendingUpdateableHandlers);
		_pendingUpdateableHandlers.Clear();
		foreach (IFixedUpdateableSceneObject updateable in _updateableHandlers)
		{
			updateable.FixedUpdate(fixedUpdater, root);
		}
	}

	protected override void OnComponentDeactivated()
	{
		_DeactivateHandlers<TileStatusHandler>(TileHandlers);
		_DeactivateHandlers<PartStatusHandler>(PartHandlers);
		static void _DeactivateHandlers<T>(IEnumerable<T> handlers) where T : notnull, IActivationCallbacks
		{
			foreach (T handler2 in handlers)
			{
				handler2.OnDeactivation();
			}
		}
	}

	protected override void OnComponentActivated()
	{
		_ActivateHandlers<TileStatusHandler>(TileHandlers);
		_ActivateHandlers<PartStatusHandler>(PartHandlers);
		static void _ActivateHandlers<T>(IEnumerable<T> handlers) where T : notnull, IActivationCallbacks
		{
			foreach (T handler2 in handlers)
			{
				handler2.OnActivation();
			}
		}
	}
}
