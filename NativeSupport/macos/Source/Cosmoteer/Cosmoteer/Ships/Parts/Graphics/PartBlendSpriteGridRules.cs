using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Stores rules for a part blend sprite grid component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BlendSpriteGrid")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartBlendSpriteGridRules : PartBlendSpriteRules
{
	public IntVector2 GridSize;

	[Serialize(Optional = true)]
	public Vector2 GridSpacing = Vector2.One;

	/// <summary>
	/// Reads a PartBlendSpriteGridRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public PartBlendSpriteGridRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		if (reader.TryReadFromPath<IntVector2>("GridSize", out GridSize))
		{
			if (!reader.HasPath("Location"))
			{
				Location = Vector2.Half;
			}
			return;
		}
		PartRectType rectType = reader.ReadOptionalFromPath("RectType", PartRectType.Normal);
		IntRect rect = PartRules.GetRect(rectType, IntVector2.Zero, 0, flipX: false);
		GridSize = rect.Size;
		CellOffset += rect.Location;
		if (!reader.HasPath("Location"))
		{
			Location = (Vector2)rect.Location + Vector2.Half;
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartBlendSpriteGrid(this);
	}
}
