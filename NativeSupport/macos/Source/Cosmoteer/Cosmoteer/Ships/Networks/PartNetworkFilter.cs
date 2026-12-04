using System;
using System.Linq;
using Cosmoteer.Data;
using Halfling.Collections;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Networks;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class PartNetworkFilter
{
	/// <summary>
	/// The network categories that components must match one or more of to be considered valid.
	/// If this is null, all categories will be allowed.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartNetworkCategory>[]? Categories { get; private set; }

	/// <summary>
	/// Whether components with no network categories will be included.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowUncategorized { get; private set; } = true;

	[GenericConstructor]
	protected PartNetworkFilter(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		Categories = Categories?.Order().ToArray();
	}

	/// <summary>
	/// Returns whether a filterable object matches this filter's criteria.
	/// </summary>
	public bool IsMatch(IPartNetworkFilterable filterable)
	{
		if (filterable.Categories == null || filterable.Categories.None())
		{
			return AllowUncategorized;
		}
		if (Categories == null)
		{
			return true;
		}
		foreach (ID<PartNetworkCategory> category in filterable.Categories)
		{
			if (Categories.Contains(category))
			{
				return true;
			}
		}
		return false;
	}

	public override bool Equals(object? obj)
	{
		if (!(obj is PartNetworkFilter filter))
		{
			return false;
		}
		if (AllowUncategorized != filter.AllowUncategorized)
		{
			return false;
		}
		if (Categories == null || filter.Categories == null)
		{
			return Categories == filter.Categories;
		}
		return Categories.SequenceEqual(filter.Categories);
	}

	public override int GetHashCode()
	{
		int hash = AllowUncategorized.GetHashCode();
		if (Categories != null)
		{
			hash = HashCode.Combine(hash, Categories.GetSequenceHashCode());
		}
		return hash;
	}
}
