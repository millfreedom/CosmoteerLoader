using System;
using Cosmoteer.Data;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Stores rules for a part component whose location and rotation can be defined relative to that of another part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class ChainablePartComponentRules : PartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2 Location;

	[Serialize(Optional = true)]
	[PortableHash]
	public Direction Rotation;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? ChainedTo;

	/// <summary>
	/// Returns the cumulative location of a part component of this type, taking into account those components
	/// that this component is directly or indirectly chained to.
	/// </summary>
	public override Vector2 GetTotalLocation(PartRules part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (ChainedTo.HasValue)
		{
			PartComponentRules attached = part.ComponentsByID[ChainedTo.Value];
			return Location.RotateAroundOrigin(attached.GetTotalRotation(part)) + attached.GetTotalLocation(part);
		}
		return Location;
	}

	/// <summary>
	/// Returns the cumulative rotation of a part component of this type, taking into account those components
	/// that this component is directly or indirectly chained to.
	/// </summary>
	public override Direction GetTotalRotation(PartRules part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (ChainedTo.HasValue)
		{
			PartComponentRules attached = part.ComponentsByID[ChainedTo.Value];
			return attached.GetTotalRotation(part) + (Angle)Rotation;
		}
		return Rotation;
	}
}
