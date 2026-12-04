using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Stores information about a specific part to be added or removed.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct PartInfo : IComparable<PartInfo>, IGenericSerializable, IGenericContentDeserializable
{
	[Serialize]
	public PartRules Rules;

	[Serialize]
	public IntVector2 Location;

	[Serialize]
	public int Rotation;

	[Serialize]
	public bool FlipX;

	public readonly IntRect Rect => Rules.GetRect(Location, Rotation);

	public readonly IntRect PhysicalRect => Rules.GetPhysicalRect(Location, Rotation, FlipX);

	public readonly Vector2 LocalCenter => ((Rect)Rect).Center;

	public PartInfo(PartRules rules, IntVector2 loc, int rot, bool flipX)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		Location = loc;
		Rotation = rot;
		FlipX = flipX;
	}

	public PartInfo(CommonBasePart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		Rules = part.Rules;
		Location = part.Location;
		Rotation = part.Rotation;
		FlipX = part.FlipX;
	}

	public PartInfo(PartSaveData psd, ShipRules shipRules)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		Rules = shipRules.PartsByID[psd.ID];
		Location = psd.Location - Rules.GetSaveLocationOffset(psd.Rotation, psd.FlipX);
		Rotation = psd.Rotation;
		FlipX = psd.FlipX;
	}

	/// <summary>
	/// Returns this <see cref="T:Cosmoteer.Ships.Parts.PartInfo" />'s rect or, if specified, its physical rect.
	/// </summary>
	public readonly IntRect GetRect(PartRectType rectType)
	{
		return Rules.GetRect(rectType, Location, Rotation, FlipX);
	}

	public readonly int CompareTo(PartInfo other)
	{
		int ret = Location.X.CompareTo(other.Location.X);
		if (ret == 0)
		{
			return Location.Y.CompareTo(other.Location.Y);
		}
		return ret;
	}

	/// <summary>
	/// Gets the part on the specified ship that matches this PartInfo.
	/// </summary>
	public readonly TPart? GetPart<TPart>(CommonBasePartsManager<TPart> parts, bool ignoreRotationAndFlip = false) where TPart : CommonBasePart
	{
		if (ignoreRotationAndFlip)
		{
			return parts.GetExactPart(Rules, Rect);
		}
		return parts.GetExactPart(Rules, Location, Rotation, FlipX);
	}

	/// <summary>
	/// Gets the part on the specified ship that matches this PartInfo.
	/// </summary>
	public readonly Part? GetPart(Ship ship, bool ignoreRotationAndFlip = false)
	{
		if (ignoreRotationAndFlip)
		{
			return ship.Parts.GetExactPart(Rules, Rect);
		}
		return ship.Parts.GetExactPart(Rules, Location, Rotation, FlipX);
	}

	/// <summary>
	/// Gets the blueprint part on the specified ship that matches this PartInfo.
	/// </summary>
	public readonly BlueprintPart? GetBlueprintPart(Ship ship, bool ignoreRotationAndFlip = false)
	{
		if (ignoreRotationAndFlip)
		{
			return ship.BlueprintParts.GetExactPart(Rules, Rect);
		}
		return ship.BlueprintParts.GetExactPart(Rules, Location, Rotation, FlipX);
	}

	/// <summary>
	/// Returns the result of rotating this PartInfo the specified number of 90-degree rotations around the specified cell.
	/// </summary>
	public readonly PartInfo RotateAround(IntVector2 point, int rotations)
	{
		IntRect rect = Rect;
		rect.Size -= IntVector2.One;
		int rot = (Rules.IsRotateable ? Mathx.Wrap(Rotation + rotations, 0, 3) : Rotation);
		rect = rect.Rotate90Around(in point, rotations);
		return new PartInfo(Rules, rect.Location, rot, FlipX);
	}

	/// <summary>
	/// Returns the result of mirroring this PartInfo across the vertical centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the vertical centerline.</param>
	public readonly PartInfo MirrorX(Range<int> shipBounds)
	{
		PartInfo ret = default;
		ret.Rules = Rules;
		ret.Location.X = shipBounds.Min + (shipBounds.Max - Location.X) - Rules.GetSize(Rotation).X;
		ret.Location.Y = Location.Y;
		if (Rules.IsFlippable)
		{
			ret.FlipX = !FlipX;
			ret.Rotation = Rotation switch
			{
				0 => 0, 
				1 => 3, 
				2 => 2, 
				3 => 1, 
				_ => throw new InvalidOperationException("Rotation must be in the range [0, 3]."), 
			};
		}
		else
		{
			ret.Rotation = (Rules.IsRotateable ? Rules.FlipHRotate[Rotation] : 0);
			ret.FlipX = false;
		}
		return ret;
	}

	/// <summary>
	/// Returns the result of mirroring this PartInfo across the horizontal centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the horizontal centerline.</param>
	public readonly PartInfo MirrorY(Range<int> shipBounds)
	{
		PartInfo ret = default;
		ret.Rules = Rules;
		ret.Location.X = Location.X;
		ret.Location.Y = shipBounds.Min + (shipBounds.Max - Location.Y) - Rules.GetSize(Rotation).Y;
		if (Rules.IsFlippable)
		{
			ret.FlipX = !FlipX;
			ret.Rotation = Rotation switch
			{
				0 => 2, 
				1 => 1, 
				2 => 0, 
				3 => 3, 
				_ => throw new InvalidOperationException("Rotation must be in the range [0, 3]."), 
			};
		}
		else
		{
			ret.Rotation = (Rules.IsRotateable ? Rules.FlipVRotate[Rotation] : 0);
			ret.FlipX = false;
		}
		return ret;
	}

	/// <summary>
	/// Returns the result of mirroring this PartInfo across the diagonal NE/SW centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the diagonal NE/SW centerline.</param>
	public readonly PartInfo MirrorNESW(Range<int> shipBounds)
	{
		PartInfo ret = default;
		ret.Rules = Rules;
		IntVector2 size = Rules.GetSize(Rotation);
		ret.Location.X = shipBounds.Min + (shipBounds.Max - Location.Y) - size.Y;
		ret.Location.Y = shipBounds.Min + (shipBounds.Max - Location.X) - size.X;
		if (Rules.IsFlippable)
		{
			ret.FlipX = !FlipX;
			ret.Rotation = Rotation switch
			{
				0 => 1, 
				1 => 0, 
				2 => 3, 
				3 => 2, 
				_ => throw new InvalidOperationException("Rotation must be in the range [0, 3]."), 
			};
		}
		else
		{
			ret.Rotation = (Rules.IsRotateable ? Rules.FlipVRotate[Mathx.Wrap(Rotation + 1, 4)] : 0);
			ret.FlipX = false;
		}
		return ret;
	}

	/// <summary>
	/// Returns the result of mirroring this PartInfo across the diagonal NW/SE centerline of the ship.
	/// </summary>
	/// <param name="shipBounds">The boundaries of the ship which will determine the diagonal NW/SE centerline.</param>
	public readonly PartInfo MirrorNWSE(Range<int> shipBounds)
	{
		PartInfo ret = default;
		ret.Rules = Rules;
		ret.Location.X = Location.Y - shipBounds.Min - shipBounds.Max;
		ret.Location.Y = shipBounds.Max + Location.X + shipBounds.Min;
		if (Rules.IsFlippable)
		{
			ret.FlipX = !FlipX;
			ret.Rotation = Rotation switch
			{
				0 => 3, 
				1 => 2, 
				2 => 1, 
				3 => 0, 
				_ => throw new InvalidOperationException("Rotation must be in the range [0, 3]."), 
			};
		}
		else
		{
			ret.Rotation = (Rules.IsRotateable ? Rules.FlipHRotate[Mathx.Wrap(Rotation + 1, 4)] : 0);
			ret.FlipX = false;
		}
		return ret;
	}

	/// <summary>
	/// Returns all of the parts that must exist for this part to be ready for construction.
	/// </summary>
	public IEnumerable<PartInfo> GetUnderlyingConstructions()
	{
		if (Rules.UnderlyingPart != default(ID<PartRules>))
		{
			PartRules rules = Rules.ShipRules.PartsByID[Rules.UnderlyingPart];
			int rot = (rules.IsRotateable ? Rotation : 0);
			bool flipX = rules.IsFlippable && FlipX;
			yield return new PartInfo(rules, Location, rot, flipX);
		}
		else
		{
			if (!(Rules.UnderlyingPartPerTile != default(ID<PartRules>)))
			{
				yield break;
			}
			PartRules rules2 = Rules.ShipRules.PartsByID[Rules.UnderlyingPartPerTile];
			int rot2 = (rules2.IsRotateable ? Rotation : 0);
			bool flipX2 = rules2.IsFlippable && FlipX;
			foreach (IntVector2 cell in PhysicalRect)
			{
				yield return new PartInfo(rules2, cell, rot2, flipX2);
			}
		}
	}

	readonly void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? pt, MemberInfo? member)
	{
		writer.WriteToPath("ShipRulesID", Rules.ShipRules.ID);
		writer.WriteToPath("RulesID", Rules.ID);
		writer.WriteToPath("Rotation", Rotation);
		writer.WriteToPath("FlipX", FlipX);
		writer.WriteToPath("Location", Location + Rules.GetSaveLocationOffset(Rotation, FlipX));
	}

	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		ShipRules shipRules = GameApp.Rules.GetShipRules(reader.ReadFromPath<ID<ShipRules>>("ShipRulesID"));
		Rules = shipRules.PartsByID[reader.ReadFromPath<ID<PartRules>>("RulesID")];
		Rotation = reader.ReadOptionalFromPath("Rotation", 0);
		FlipX = reader.ReadOptionalFromPath("FlipX", defaultValue: false);
		Location = reader.ReadFromPath<IntVector2>("Location") - Rules.GetSaveLocationOffset(Rotation, FlipX);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator PartInfo(CommonBasePart part)
	{
		return new PartInfo(part.Rules, part.Location, part.Rotation, part.FlipX);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	[return: NotNullIfNotNull("part")]
	public static implicit operator PartInfo?(CommonBasePart? part)
	{
		if (part != null)
		{
			return new PartInfo(part.Rules, part.Location, part.Rotation, part.FlipX);
		}
		return null;
	}
}
