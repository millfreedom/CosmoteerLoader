using System;
using System.Collections;
using System.Collections.Generic;
using Halfling;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Resources;

/// <inheritdoc cref="T:Cosmoteer.Ships.Resources.IReadOnlyCostedQuantities" />
public class CostedQuantities : IReadOnlyCostedQuantities, IEnumerable<CostedQuantity>, IEnumerable, IDisposable
{
	[Serialize(Alias = "", ReadContentOnly = true)]
	private readonly List<CostedQuantity> _data;

	public int Count => _data.Count;

	public CostedQuantity this[int index]
	{
		get
		{
			return _data[index];
		}
		set
		{
			_data[index] = value;
		}
	}

	static CostedQuantities()
	{
		ObjectPool<CostedQuantities>.Allocator = () => new CostedQuantities();
		ObjectPool<CostedQuantities>.Deinitializer = (CostedQuantities obj) =>
		{
			obj.Clear();
		};
	}

	/// <summary>
	/// Private to enforce <see cref="M:Cosmoteer.Ships.Resources.CostedQuantities.Alloc" /> usage.
	/// </summary>
	private CostedQuantities()
	{
		_data = new List<CostedQuantity>();
	}

	/// <summary>
	/// Return a usable <see cref="T:Cosmoteer.Ships.Resources.CostedQuantities" /> from the object pool.
	/// </summary>
	public static CostedQuantities Alloc()
	{
		return ObjectPool<CostedQuantities>.Alloc();
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Resources.CostedQuantities.Alloc" />
	public static CostedQuantities Alloc(CostedQuantity item)
	{
		CostedQuantities ret = Alloc();
		ret.Add(item);
		return ret;
	}

	/// <summary>
	/// <inheritdoc cref="M:Cosmoteer.Ships.Resources.CostedQuantities.Alloc" />
	/// Initialises the collection with a copy of <paramref name="items" />.
	/// </summary>
	public static CostedQuantities Alloc(IEnumerable<CostedQuantity> items)
	{
		ArgumentNullException.ThrowIfNull(items, "items");
		CostedQuantities ret = Alloc();
		foreach (CostedQuantity item in items)
		{
			ret.Add(item);
		}
		return ret;
	}

	[GenericConstructor]
	public static CostedQuantities ReadFrom(GenericSerialReader reader)
	{
		CostedQuantities ret = Alloc();
		reader.ReadContent(ret);
		return ret;
	}

	public void Add(CostedQuantity item)
	{
		IncrementOrInsert(item.Quantity, item.PricePerUnit);
	}

	/// <summary>
	/// Adds <paramref name="quantity" /> to the collection at <paramref name="price" />.
	/// </summary>
	/// <remarks> If an item of matching price exists, updates the existing item's quantity.</remarks>
	public void Add(int quantity, int price)
	{
		IncrementOrInsert(quantity, price);
	}

	/// <summary>
	/// Adds all entries from another <see cref="T:Cosmoteer.Ships.Resources.IReadOnlyCostedQuantities" /> to this collection.
	/// </summary>
	public void Add(IReadOnlyCostedQuantities source)
	{
		Add(this, source);
	}

	/// <summary>
	/// Removes up to the specified <paramref name="quantity" /> from the collection.
	/// </summary>
	/// <returns>The actual quantity removed and its total value.</returns>
	public CostedQuantityTotal RemoveQuantity(int quantity)
	{
		CostedQuantityTotal total = default;
		int i = Count - 1;
		while (i >= 0 && quantity > 0)
		{
			int toCancel = Mathx.Min(_data[i].Quantity, quantity);
			total.TotalValue += toCancel * _data[i].PricePerUnit;
			quantity -= toCancel;
			total.Quantity += toCancel;
			RemoveQuantity(i, toCancel);
			i--;
		}
		return total;
	}

	/// <summary>
	/// Remove all items from the collection.
	/// </summary>
	public void Clear()
	{
		_data.Clear();
	}

	public CostedQuantityTotal GetTotals()
	{
		CostedQuantityTotal total = default;
		for (int i = 0; i < Count; i++)
		{
			total.Quantity += _data[i].Quantity;
			total.TotalValue += _data[i].Quantity * _data[i].PricePerUnit;
		}
		return total;
	}

	public int GetTotalValue()
	{
		int total = 0;
		for (int i = 0; i < Count; i++)
		{
			total += _data[i].Quantity * _data[i].PricePerUnit;
		}
		return total;
	}

	public int GetTotalCost(int quantity)
	{
		int total = 0;
		for (int i = 0; i < Count; i++)
		{
			if (quantity <= 0)
			{
				break;
			}
			int bundleQuantity = Mathx.Min(quantity, _data[i].Quantity);
			total += bundleQuantity * _data[i].PricePerUnit;
			quantity -= bundleQuantity;
		}
		return total;
	}

	public int GetTotalRefund(int quantity)
	{
		int total = 0;
		int i = Count - 1;
		while (i >= 0 && quantity > 0)
		{
			int bundleQuantity = Mathx.Min(quantity, _data[i].Quantity);
			total += bundleQuantity * _data[i].PricePerUnit;
			quantity -= bundleQuantity;
			i--;
		}
		if (quantity > 0)
		{
			throw new InvalidOperationException("Amount refunded exceeded total amount available for refund.");
		}
		return total;
	}

	public int GetTotalQuantity()
	{
		int total = 0;
		for (int i = 0; i < Count; i++)
		{
			total += _data[i].Quantity;
		}
		return total;
	}

	public bool Contains(CostedQuantity item)
	{
		return _data.Contains(item);
	}

	public void CopyTo(CostedQuantity[] array, int arrayIndex)
	{
		_data.CopyTo(array, arrayIndex);
	}

	public bool Remove(CostedQuantity item)
	{
		return _data.Remove(item);
	}

	public void Dispose()
	{
		ObjectPool<CostedQuantities>.Recycle(this);
	}

	public List<CostedQuantity>.Enumerator GetEnumerator()
	{
		return _data.GetEnumerator();
	}

	IEnumerator<CostedQuantity> IEnumerable<CostedQuantity>.GetEnumerator()
	{
		return _data.GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	private void IncrementOrInsert(int quantity, int price)
	{
		for (int i = 0; i < _data.Count; i++)
		{
			if (price < _data[i].PricePerUnit)
			{
				_data.Insert(i, new CostedQuantity(quantity, price));
				return;
			}
			if (price == _data[i].PricePerUnit)
			{
				_data[i] = new CostedQuantity(_data[i].Quantity + quantity, price);
				return;
			}
		}
		_data.Add(new CostedQuantity(quantity, price));
	}

	private void RemoveQuantity(int index, int quantity)
	{
		if (quantity >= _data[index].Quantity)
		{
			_data.RemoveAt(index);
		}
		else
		{
			_data[index] = new CostedQuantity(_data[index].Quantity - quantity, _data[index].PricePerUnit);
		}
	}

	private static void Add(CostedQuantities dest, IReadOnlyCostedQuantities source)
	{
		int nextDestIndex = 0;
		for (int si = 0; si < source.Count; si++)
		{
			for (int di = nextDestIndex; di <= dest.Count; di++)
			{
				if (di == dest.Count)
				{
					dest._data.Add(source[si]);
					nextDestIndex = dest.Count;
					break;
				}
				if (source[si].PricePerUnit <= dest[di].PricePerUnit)
				{
					if (source[si].PricePerUnit < dest[di].PricePerUnit)
					{
						dest._data.Insert(di, source[si]);
						nextDestIndex = di;
						break;
					}
					if (source[si].PricePerUnit == dest[di].PricePerUnit)
					{
						dest._data[di] = new CostedQuantity(dest[di].Quantity + source[si].Quantity, dest[di].PricePerUnit);
						nextDestIndex = di + 1;
						break;
					}
				}
			}
		}
	}
}
