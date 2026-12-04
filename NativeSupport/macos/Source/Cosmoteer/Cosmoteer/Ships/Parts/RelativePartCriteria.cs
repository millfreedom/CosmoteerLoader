using System.Collections.Generic;
using Cosmoteer.Data;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Defines the criteria that decides when one part can reference another part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class RelativePartCriteria
{
	[PortableHash]
	public readonly List<ID<PartRules>>? IDs;

	[PortableHash]
	public readonly List<ID<PartCategory>>? Categories;

	[PortableHash]
	public readonly List<ID<PartRules>>? ExcludeIDs;

	[PortableHash]
	public readonly List<ID<PartCategory>>? ExcludeCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? Rot;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? FlipX;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<int>? Left;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<int>? Right;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<int>? Top;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<int>? Bottom;

	/// <summary>
	/// Reads a RelativePartCriteria from the specified reader.
	/// </summary>
	[GenericConstructor]
	public RelativePartCriteria(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		reader.TryReadFromPath<List<ID<PartRules>>>("IDs", out IDs);
		if (reader.TryReadFromPath<ID<PartRules>>("ID", out var id))
		{
			if (IDs == null)
			{
				IDs = new List<ID<PartRules>>();
			}
			IDs.Add(id);
		}
		reader.TryReadFromPath<List<ID<PartCategory>>>("Categories", out Categories);
		if (reader.TryReadFromPath<ID<PartCategory>>("Category", out var category))
		{
			if (Categories == null)
			{
				Categories = new List<ID<PartCategory>>();
			}
			Categories.Add(category);
		}
		reader.TryReadFromPath<List<ID<PartRules>>>("ExcludeIDs", out ExcludeIDs);
		if (reader.TryReadFromPath<ID<PartRules>>("ExcludeID", out var excludeID))
		{
			if (IDs == null)
			{
				IDs = new List<ID<PartRules>>();
			}
			IDs.Add(excludeID);
		}
		reader.TryReadFromPath<List<ID<PartCategory>>>("ExcludeCategories", out ExcludeCategories);
		if (reader.TryReadFromPath<ID<PartCategory>>("ExcludeCategory", out var excludeCategory))
		{
			if (ExcludeCategories == null)
			{
				ExcludeCategories = new List<ID<PartCategory>>();
			}
			ExcludeCategories.Add(excludeCategory);
		}
	}

	/// <summary>
	/// Returns whether the specified 'checkPart' matches this criteria relative to the specified 'sourcePart'.
	/// </summary>
	public bool IsMatch(PartInfo sourcePart, PartInfo checkPart)
	{
		if (IDs != null && !_HasAnyID(IDs))
		{
			return false;
		}
		if (ExcludeIDs != null && _HasAnyID(ExcludeIDs))
		{
			return false;
		}
		if (Categories != null && !_HasAnyCategory(Categories))
		{
			return false;
		}
		if (ExcludeCategories != null && _HasAnyCategory(ExcludeCategories))
		{
			return false;
		}
		int? rot = Rot;
		if (rot.HasValue)
		{
			int rot2 = rot.GetValueOrDefault();
			int relRot = Mathx.Wrap(checkPart.Rotation - sourcePart.Rotation, 0, 3);
			if (relRot != rot2)
			{
				return false;
			}
		}
		bool? flipX = FlipX;
		if (flipX.HasValue)
		{
			bool flipX2 = flipX == true;
			bool relFlipX = checkPart.FlipX != sourcePart.FlipX;
			if (relFlipX != flipX2)
			{
				return false;
			}
		}
		IntRect relRect = sourcePart.Rules.GetRulesRelativeRect(checkPart.Rect, sourcePart.Location, sourcePart.Rotation, sourcePart.FlipX);
		if (Left.HasValue && (relRect.Left < Left.Value.Min || relRect.Left > Left.Value.Max))
		{
			return false;
		}
		if (Right.HasValue && (relRect.Right < Right.Value.Min || relRect.Right > Right.Value.Max))
		{
			return false;
		}
		if (Top.HasValue && (relRect.Top < Top.Value.Min || relRect.Top > Top.Value.Max))
		{
			return false;
		}
		if (Bottom.HasValue && (relRect.Bottom < Bottom.Value.Min || relRect.Bottom > Bottom.Value.Max))
		{
			return false;
		}
		return true;
		bool _HasAnyCategory(List<ID<PartCategory>> categories)
		{
			for (int i = 0; i < categories.Count; i++)
			{
				if (checkPart.Rules.TypeCategories.Contains(categories[i]))
				{
					return true;
				}
			}
			return false;
		}
		bool _HasAnyID(List<ID<PartRules>> ids)
		{
			for (int i = 0; i < ids.Count; i++)
			{
				if (checkPart.Rules.ID == ids[i])
				{
					return true;
				}
			}
			return false;
		}
	}
}
