using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Source.Ships.Parts.Regions;

/// <summary>
/// An <see cref="T:Cosmoteer.Source.Ships.Parts.Regions.IPartRelativeRegion" /> describing a region within a distance from a rect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "EdgeDistance")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartRelativeEdgeDistance : IPartRelativeRegion
{
	[Serialize]
	[PortableHash]
	public float Distance;

	[Serialize(Optional = true)]
	[PortableHash]
	public PartRectType RectType;

	[Serialize(Optional = true)]
	public IMaterial? BlueprintMaterial;

	public IntRect GetApproximateArea(PartInfo origin)
	{
		return origin.GetRect(RectType).Inflate((int)Mathx.Ceiling(Distance));
	}

	public void GetExactArea(PartInfo origin, ICollection<IntVector2> cells)
	{
		float sqrDistance = Mathx.Pow(Distance, 2f);
		Rect originRect = origin.GetRect(RectType);
		foreach (IntVector2 item in GetApproximateArea(origin))
		{
			IntVector2 cell = item;
			if (originRect.DistanceSquaredTo((Vector2)cell + Vector2.Half) <= sqrDistance)
			{
				cells.Add(cell);
			}
		}
	}

	public IEnumerable<(IntVector2 Cell, float Factor)> GetExactAreaAndFactors(PartInfo origin)
	{
		Rect originRect = origin.GetRect(RectType);
		foreach (IntVector2 item in GetApproximateArea(origin))
		{
			IntVector2 cell = item;
			float cellDistance = originRect.DistanceTo((Vector2)cell + Vector2.Half);
			if (cellDistance <= Distance)
			{
				yield return (Cell: cell, Factor: cellDistance / Distance);
			}
		}
	}

	public bool IsInRegion(PartInfo origin, IntRect rect)
	{
		float sqrDistance = Mathx.Pow(Distance, 2f);
		return ((Rect)origin.GetRect(RectType)).DistanceSquaredTo((Rect)rect) <= sqrDistance;
	}

	public bool IsInRegion(PartInfo origin, IntVector2 cell)
	{
		float sqrDistance = Mathx.Pow(Distance, 2f);
		return ((Rect)origin.GetRect(RectType)).DistanceSquaredTo((Vector2)cell + Vector2.Half) <= sqrDistance;
	}

	public float GetDistanceFactor(PartInfo origin, IntVector2 cell)
	{
		float distanceTo = ((Rect)origin.GetRect(RectType)).DistanceTo((Vector2)cell + Vector2.Half);
		return distanceTo / Distance;
	}

	public void DrawBlueprintArea(in PartComponentRules.DrawBlueprintData data)
	{
		if (BlueprintMaterial == null)
		{
			return;
		}
		PartInfo info = new PartInfo(data.PartRules, data.TopLeft, data.Rotation, data.FlipX);
		App.Graphics.SetToMaterial(BlueprintMaterial);
		foreach (IntVector2 item in EnumerateCells(info))
		{
			IntVector2 cell = item;
			App.Graphics.Draw<Quad>(new Quad(new Rect((Vector2)cell, in Vector2.One)));
		}
	}

	private IEnumerable<IntVector2> EnumerateCells(PartInfo origin)
	{
		float sqrDistance = Mathx.Pow(Distance, 2f);
		Rect originRect = origin.GetRect(RectType);
		foreach (IntVector2 item in GetApproximateArea(origin))
		{
			IntVector2 cell = item;
			if (originRect.DistanceSquaredTo((Vector2)cell + Vector2.Half) <= sqrDistance)
			{
				yield return cell;
			}
		}
	}

	void IPartRelativeRegion.DrawBlueprintArea(in PartComponentRules.DrawBlueprintData data)
	{
		DrawBlueprintArea(in data);
	}
}
