using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Source.Ships.Parts.Regions;

/// <summary>
/// An <see cref="T:Cosmoteer.Source.Ships.Parts.Regions.IPartRelativeRegion" /> describing a region within a certain grid distance.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Grid")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartRelativeGrid : IPartRelativeRegion
{
	[Serialize]
	[PortableHash]
	public int GridDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowDiagonals;

	[Serialize(Optional = true)]
	public IMaterial? BlueprintMaterial;

	public IntRect GetApproximateArea(PartInfo origin)
	{
		return origin.PhysicalRect.Inflate(GridDistance);
	}

	public void GetExactArea(PartInfo origin, ICollection<IntVector2> cells)
	{
		IntRect approx = GetApproximateArea(origin);
		IntRect providerRect = origin.PhysicalRect;
		for (int y = approx.Top; y < approx.Bottom; y++)
		{
			for (int x = approx.Left; x < approx.Right; x++)
			{
				IntRect r = new IntRect(x, y, 1, 1);
				if (GetDistance(providerRect, r) <= GridDistance)
				{
					cells.Add(new IntVector2(x, y));
				}
			}
		}
	}

	public IEnumerable<(IntVector2 Cell, float Factor)> GetExactAreaAndFactors(PartInfo origin)
	{
		IntRect approx = GetApproximateArea(origin);
		IntRect providerRect = origin.PhysicalRect;
		for (int y = approx.Top; y < approx.Bottom; y++)
		{
			for (int x = approx.Left; x < approx.Right; x++)
			{
				IntRect r = new IntRect(x, y, 1, 1);
				int cellDistance = GetDistance(providerRect, r);
				if (cellDistance <= GridDistance)
				{
					yield return (Cell: new IntVector2(x, y), Factor: cellDistance);
				}
			}
		}
	}

	public bool IsInRegion(PartInfo origin, IntRect rect)
	{
		return GetDistance(origin.PhysicalRect, rect) <= GridDistance;
	}

	public bool IsInRegion(PartInfo origin, IntVector2 cell)
	{
		IntRect r = new IntRect(in cell, in IntVector2.One);
		return GetDistance(origin.PhysicalRect, r) <= GridDistance;
	}

	public float GetDistanceFactor(PartInfo origin, IntVector2 cell)
	{
		return (float)GetDistance(origin.PhysicalRect, new IntRect(in cell, in IntVector2.One)) / (float)GridDistance;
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

	private int GetDistance(IntRect providerRect, IntRect receiverRect)
	{
		int xDist = ((providerRect.Left >= receiverRect.Right) ? (providerRect.Left - receiverRect.Right + 1) : ((receiverRect.Left >= providerRect.Right) ? (receiverRect.Left - providerRect.Right + 1) : 0));
		int yDist = ((providerRect.Top >= receiverRect.Bottom) ? (providerRect.Top - receiverRect.Bottom + 1) : ((receiverRect.Top >= providerRect.Bottom) ? (receiverRect.Top - providerRect.Bottom + 1) : 0));
		if (!AllowDiagonals)
		{
			return xDist + yDist;
		}
		return Mathx.Max(xDist, yDist);
	}

	private IEnumerable<IntVector2> EnumerateCells(PartInfo origin)
	{
		IntRect approx = GetApproximateArea(origin);
		IntRect providerRect = origin.PhysicalRect;
		for (int y = approx.Top; y < approx.Bottom; y++)
		{
			for (int x = approx.Left; x < approx.Right; x++)
			{
				IntRect r = new IntRect(x, y, 1, 1);
				if (GetDistance(providerRect, r) <= GridDistance)
				{
					yield return new IntVector2(x, y);
				}
			}
		}
	}

	void IPartRelativeRegion.DrawBlueprintArea(in PartComponentRules.DrawBlueprintData data)
	{
		DrawBlueprintArea(in data);
	}
}
