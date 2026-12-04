using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Source.Ships.Parts.Regions;

/// <summary>
/// An <see cref="T:Cosmoteer.Source.Ships.Parts.Regions.IPartRelativeRegion" /> describing a rectangular region.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Area")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartRelativeArea : IPartRelativeRegion
{
	[Serialize]
	[PortableHash]
	public IntRect Area;

	[Serialize(Optional = true)]
	public IMaterial? BlueprintMaterial;

	public IntRect GetApproximateArea(PartInfo origin)
	{
		return origin.Rules.GetShipRelativeRect(Area, origin.Location, origin.Rotation, origin.FlipX);
	}

	public void GetExactArea(PartInfo origin, ICollection<IntVector2> cells)
	{
		cells.AddRange(GetApproximateArea(origin));
	}

	public IEnumerable<(IntVector2 Cell, float Factor)> GetExactAreaAndFactors(PartInfo origin)
	{
		foreach (IntVector2 cell in GetApproximateArea(origin))
		{
			yield return (Cell: cell, Factor: GetDistanceFactor(origin, cell));
		}
	}

	public bool IsInRegion(PartInfo origin, IntRect rect)
	{
		return rect.IntersectsWith(GetApproximateArea(origin));
	}

	public bool IsInRegion(PartInfo origin, IntVector2 cell)
	{
		return GetApproximateArea(origin).Contains(in cell);
	}

	public float GetDistanceFactor(PartInfo origin, IntVector2 cell)
	{
		Circle boundingCircle = ((Rect)origin.Rules.GetShipRelativeRect(Area, origin.Location, origin.Rotation, origin.FlipX)).BoundingCircle;
		return boundingCircle.DistanceTo((Vector2)cell) / boundingCircle.Radius;
	}

	public void DrawBlueprintArea(in PartComponentRules.DrawBlueprintData data)
	{
		if (BlueprintMaterial != null)
		{
			Rect rect = new Rect((Vector2)(data.TopLeft + Area.TopLeft), (Vector2)Area.Size);
			App.Graphics.SetToMaterial(BlueprintMaterial);
			App.Graphics.Draw<Quad>(new Quad(rect));
		}
	}

	void IPartRelativeRegion.DrawBlueprintArea(in PartComponentRules.DrawBlueprintData data)
	{
		DrawBlueprintArea(in data);
	}
}
