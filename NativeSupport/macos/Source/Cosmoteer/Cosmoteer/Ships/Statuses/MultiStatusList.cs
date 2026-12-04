using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// Contains a collection of status lists, allowing them to be treated as a single <see cref="T:Cosmoteer.Ships.Statuses.IStatusLocationInfo" />.
/// </summary>
internal class MultiStatusList<TLocation> : IEnumerable<Status<TLocation>>, IEnumerable, IStatusLocationInfo, IConditionalValueSource<float>, IValueSource<float>, IEnumerable<IStatus>
{
	private readonly List<StatusList<TLocation>> _statusLists = new List<StatusList<TLocation>>();

	private float _combinedValueCache;

	private bool _isDirty;

	private int _populatedListCount;

	public StatusType StatusType => _statusLists[0].StatusType;

	public int Count
	{
		get
		{
			int count = 0;
			foreach (StatusList<TLocation> list in _statusLists)
			{
				count += list.Count;
			}
			return count;
		}
	}

	public float CombinedValue
	{
		get
		{
			if (_isDirty)
			{
				UpdateCombinedValueCache();
			}
			return _combinedValueCache;
		}
	}

	public event EventHandler<StatusLocationEventArgs>? LocationPopulated;

	public event EventHandler<StatusLocationEventArgs>? LocationEmptied;

	public event EventHandler<StatusLocationEventArgs>? CombinedValueChanged;

	public MultiStatusList()
	{
	}

	public MultiStatusList(StatusList<TLocation> initialList)
	{
		Add(initialList);
	}

	public void Add(StatusList<TLocation> statusList)
	{
		_statusLists.Add(statusList);
		if (statusList.Count > 0)
		{
			_isDirty = true;
			_populatedListCount++;
			if (_populatedListCount == 1)
			{
				LocationPopulated?.Invoke(this, new StatusLocationEventArgs(this));
			}
		}
		statusList.CombinedValueChanged += OnSublistCombinedValueChanged;
		statusList.LocationEmptied += OnSublistEmptied;
		statusList.LocationPopulated += OnSublistPopulated;
	}

	public bool TryGetValueAt(IntVector2 cell, out float value)
	{
		foreach (StatusList<TLocation> list in _statusLists)
		{
			if (list.Count == 0)
			{
				continue;
			}
			if (typeof(TLocation) == typeof(IntVector2))
			{
				if (!(Unsafe.As<Status<IntVector2>>(list[0]).Location != cell))
				{
					value = list.CombinedValue;
					return true;
				}
				continue;
			}
			if (typeof(TLocation) == typeof(Part))
			{
				Part location = Unsafe.As<Status<Part>>(list[0]).Location;
				if (location.Rect.Contains(in cell))
				{
					value = list.CombinedValue;
					return true;
				}
				continue;
			}
			throw new NotSupportedException();
		}
		value = float.NaN;
		return false;
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	IEnumerator<IStatus> IEnumerable<IStatus>.GetEnumerator()
	{
		return GetEnumerator();
	}

	public IEnumerator<Status<TLocation>> GetEnumerator()
	{
		foreach (StatusList<TLocation> list in _statusLists)
		{
			foreach (Status<TLocation> item in list)
			{
				yield return item;
			}
		}
	}

	private void OnSublistPopulated(object? sender, StatusLocationEventArgs e)
	{
		_populatedListCount++;
		if (_populatedListCount == 1)
		{
			LocationPopulated?.Invoke(sender, new StatusLocationEventArgs(this));
		}
	}

	private void OnSublistEmptied(object? sender, StatusLocationEventArgs e)
	{
		_populatedListCount--;
		if (_populatedListCount == 0)
		{
			LocationEmptied?.Invoke(sender, new StatusLocationEventArgs(this));
		}
	}

	private void OnSublistCombinedValueChanged(object? sender, StatusLocationEventArgs e)
	{
		_isDirty = true;
		CombinedValueChanged?.Invoke(sender, new StatusLocationEventArgs(this));
	}

	private void UpdateCombinedValueCache()
	{
		bool isInitial = true;
		float result = float.NaN;
		foreach (StatusList<TLocation> list in _statusLists)
		{
			if (list.Count != 0)
			{
				if (isInitial)
				{
					result = list.CombinedValue;
					isInitial = false;
				}
				else
				{
					result = StatusType.ValueCombiner.Combine(result, list.CombinedValue);
				}
			}
		}
		_combinedValueCache = result;
		_isDirty = false;
	}
}
