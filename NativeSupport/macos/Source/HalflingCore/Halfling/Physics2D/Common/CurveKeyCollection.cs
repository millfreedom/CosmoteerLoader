using System;
using System.Collections;
using System.Collections.Generic;

namespace Halfling.Physics2D.Common;

public class CurveKeyCollection : ICollection<CurveKey>, IEnumerable<CurveKey>, IEnumerable
{
	private List<CurveKey> innerlist;

	public CurveKey this[int index]
	{
		get
		{
			return innerlist[index];
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException();
			}
			if (index >= innerlist.Count)
			{
				throw new IndexOutOfRangeException();
			}
			if (innerlist[index].Position == value.Position)
			{
				innerlist[index] = value;
				return;
			}
			innerlist.RemoveAt(index);
			innerlist.Add(value);
		}
	}

	public int Count => innerlist.Count;

	public bool IsReadOnly => field;

	public CurveKeyCollection()
	{
		innerlist = new List<CurveKey>();
	}

	public void Add(CurveKey item)
	{
		if (item == null)
		{
			throw new ArgumentNullException("Value cannot be null.", (Exception?)null);
		}
		if (innerlist.Count == 0)
		{
			innerlist.Add(item);
			return;
		}
		for (int i = 0; i < innerlist.Count; i++)
		{
			if (item.Position < innerlist[i].Position)
			{
				innerlist.Insert(i, item);
				return;
			}
		}
		innerlist.Add(item);
	}

	public void Clear()
	{
		innerlist.Clear();
	}

	public bool Contains(CurveKey item)
	{
		return innerlist.Contains(item);
	}

	public void CopyTo(CurveKey[] array, int arrayIndex)
	{
		innerlist.CopyTo(array, arrayIndex);
	}

	public IEnumerator<CurveKey> GetEnumerator()
	{
		return innerlist.GetEnumerator();
	}

	public bool Remove(CurveKey item)
	{
		return innerlist.Remove(item);
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return innerlist.GetEnumerator();
	}

	public CurveKeyCollection Clone()
	{
		CurveKeyCollection ckc = new CurveKeyCollection();
		foreach (CurveKey key in innerlist)
		{
			ckc.Add(key);
		}
		return ckc;
	}

	public int IndexOf(CurveKey item)
	{
		return innerlist.IndexOf(item);
	}

	public void RemoveAt(int index)
	{
		if (index != Count && index > -1)
		{
			innerlist.RemoveAt(index);
			return;
		}
		throw new ArgumentOutOfRangeException("Index was out of range. Must be non-negative and less than the size of the collection.\r\nParameter name: index", (Exception?)null);
	}
}
