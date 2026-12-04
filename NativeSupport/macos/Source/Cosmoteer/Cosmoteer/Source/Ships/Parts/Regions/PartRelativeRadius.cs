using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Source.Ships.Parts.Regions;

/// <summary>
/// An <see cref="T:Cosmoteer.Source.Ships.Parts.Regions.IPartRelativeRegion" /> describing a circular region.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Radius")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartRelativeRadius : IPartRelativeRegion
{
	[Serialize]
	[PortableHash]
	public float Radius;

	[Serialize(Optional = true)]
	public CircleRenderer? BlueprintRenderer;

	public IntRect GetApproximateArea(PartInfo origin)
	{
		Vector2 center = origin.LocalCenter;
		Vector2 boundingSize = new Vector2
		{
			X = ((Mathx.Floor(center.X) < center.X) ? (Radius * 2f + 1f) : (Radius * 2f)),
			Y = ((Mathx.Floor(center.Y) < center.Y) ? (Radius * 2f + 1f) : (Radius * 2f))
		};
		Rect rect = Rect.CenteredOn(origin.LocalCenter, in boundingSize);
		return IntRect.FromRounded(rect);
	}

	public void GetExactArea(PartInfo origin, ICollection<IntVector2> cells)
	{
		float sqrRadius = Mathx.Pow(Radius, 2f);
		Vector2 center = origin.LocalCenter;
		foreach (IntVector2 item in GetApproximateArea(origin))
		{
			IntVector2 cell = item;
			if (center.DistanceSquaredTo((Vector2)cell + new Vector2(0.5f, 0.5f)) <= sqrRadius)
			{
				cells.Add(cell);
			}
		}
	}

	public IEnumerable<(IntVector2 Cell, float Factor)> GetExactAreaAndFactors(PartInfo origin)
	{
		Vector2 center = origin.LocalCenter;
		foreach (IntVector2 item in GetApproximateArea(origin))
		{
			IntVector2 cell = item;
			float cellDistance = center.DistanceTo((Vector2)cell + new Vector2(0.5f, 0.5f));
			if (cellDistance <= Radius)
			{
				yield return (Cell: cell, Factor: cellDistance / Radius);
			}
		}
	}

	public bool IsInRegion(PartInfo origin, IntRect rect)
	{
		Vector2 center = origin.LocalCenter;
		return center.DistanceSquaredTo((Vector2)rect.ClampAndRoundPoint(center) + new Vector2(0.5f, 0.5f)) <= Radius * Radius;
	}

	public bool IsInRegion(PartInfo origin, IntVector2 cell)
	{
		return origin.LocalCenter.DistanceSquaredTo((Vector2)cell + new Vector2(0.5f, 0.5f)) <= Radius * Radius;
	}

	public float GetDistanceFactor(PartInfo origin, IntVector2 cell)
	{
		float distance = origin.LocalCenter.DistanceTo((Vector2)cell + new Vector2(0.5f, 0.5f));
		return distance / Radius;
	}

	public void DrawBlueprintArea(in PartComponentRules.DrawBlueprintData data)
	{
		if (BlueprintRenderer != null)
		{
			BlueprintRenderer.Arc = Arc.ThreeSixty;
			BlueprintRenderer.Thickness = Radius;
			BlueprintRenderer.Draw(App.Graphics, (Vector2)data.TopLeft + (Vector2)data.PartRules.Size / 2f, Color.White);
		}
	}

	void IPartRelativeRegion.DrawBlueprintArea(in PartComponentRules.DrawBlueprintData data)
	{
		DrawBlueprintArea(in data);
	}
}
