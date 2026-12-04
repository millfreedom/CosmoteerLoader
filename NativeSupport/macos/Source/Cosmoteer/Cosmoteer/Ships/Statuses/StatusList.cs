using System;
using System.Collections;
using System.Collections.Generic;
using Halfling;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Statuses;

internal class StatusList<TLocation> : IEnumerable<Status<TLocation>>, IEnumerable, IStatusLocationInfo, IConditionalValueSource<float>, IValueSource<float>, IEnumerable<IStatus>
{
	private readonly List<Status<TLocation>> _data = new List<Status<TLocation>>();

	private float _combinedValueCache;

	private bool _isDirty;

	public Status<TLocation> this[int index] => _data[index];

	public int Count => _data.Count;

	public StatusType StatusType { get; }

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

	public StatusList(StatusType statusType)
	{
		StatusType = statusType;
	}

	public void Add(Status<TLocation> status, bool silent = false)
	{
		_data.Add(status);
		SetDirty();
		if (Count == 1 && !silent)
		{
			LocationPopulated?.Invoke(this, new StatusLocationEventArgs(this));
		}
	}

	public bool Remove(Status<TLocation> status, bool silent = false)
	{
		bool removed = _data.Remove(status);
		if (removed)
		{
			SetDirty();
			if (Count == 0 && !silent)
			{
				LocationEmptied?.Invoke(this, new StatusLocationEventArgs(this));
			}
		}
		return removed;
	}

	public void RemoveAt(int index)
	{
		_data.RemoveAt(index);
		SetDirty();
	}

	public void Clear()
	{
		_data.Clear();
		SetDirty();
	}

	public bool TryGetValueAt(IntVector2 cell, out float value)
	{
		value = float.NaN;
		if (_data.Count == 0)
		{
			return false;
		}
		value = CombinedValue;
		return true;
	}

	public void SetDirty()
	{
		if (!_isDirty)
		{
			_isDirty = true;
			CombinedValueChanged?.Invoke(this, new StatusLocationEventArgs(this));
		}
	}

	public List<Status<TLocation>>.Enumerator GetEnumerator()
	{
		return _data.GetEnumerator();
	}

	IEnumerator<Status<TLocation>> IEnumerable<Status<TLocation>>.GetEnumerator()
	{
		return _data.GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	IEnumerator<IStatus> IEnumerable<IStatus>.GetEnumerator()
	{
		return GetEnumerator();
	}

	private void UpdateCombinedValueCache()
	{
		_combinedValueCache = ((_data.Count > 0) ? Mathx.Clamp(_CombineData(), StatusType.ValueClampRange) : float.NaN);
		_isDirty = false;
		float _CombineData()
		{
			using List<Status<TLocation>>.Enumerator enumerator = _data.GetEnumerator();
			if (!enumerator.MoveNext())
			{
				return float.NaN;
			}
			float result = enumerator.Current.Value;
			while (enumerator.MoveNext())
			{
				result = StatusType.ValueCombiner.Combine(result, enumerator.Current.Value);
			}
			return result;
		}
	}
}
