using System.Collections.Generic;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// Stores rules for a buff provider that provides buffs to all parts within a grid range.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "GridBuffProvider")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartGridBuffProviderRules : BasePartBuffProviderRules
{
	[Serialize]
	[PortableHash]
	public int GridDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowDiagonals;

	[PortableHash]
	public RelativePartCriteria[]? Criterias;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool BuffsSelf;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Falloff;

	/// <summary>
	/// Reads a PartGridBuffProviderRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PartGridBuffProviderRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
		if (!reader.TryReadFromPath<RelativePartCriteria[]>("Criterias", out Criterias) && reader.TryReadFromPath<RelativePartCriteria>("Criteria", out var criteria))
		{
			Criterias = new RelativePartCriteria[1] { criteria };
		}
	}

	/// <summary>
	/// Returns the approximate ship-relative area in which the buff can have an effect.
	/// This value is assumed to not change for as long as the buff provider is added to the BuffManager.
	/// </summary>
	public override IntRect? GetApproximateArea(PartInfo provider)
	{
		return provider.PhysicalRect.Inflate(GridDistance);
	}

	/// <summary>
	/// Fills the specified collection with all of the cells in the specified provider's buff area.
	/// </summary>
	public override IEnumerable<IntVector2> GetExactArea(PartInfo provider)
	{
		IntRect approx = GetApproximateArea(provider).Value;
		for (int y = approx.Top; y < approx.Bottom; y++)
		{
			for (int x = approx.Left; x < approx.Right; x++)
			{
				IntRect r = new IntRect(x, y, 1, 1);
				if (GetDistance(provider, r) <= GridDistance)
				{
					yield return new IntVector2(x, y);
				}
			}
		}
	}

	/// <summary>
	/// Returns whether the buff provider can buff the specified cell.
	/// </summary>
	public override bool CanBuffCell(PartInfo provider, IntVector2 cell)
	{
		IntRect r = new IntRect(in cell, in IntVector2.One);
		return GetDistance(provider, r) <= GridDistance;
	}

	/// <summary>
	/// Returns whether this buff provider can buff the specified part.
	/// This is assumed to not change for as long as the buff provider is added to the BuffManager.
	/// </summary>
	public override bool ShouldBuff(PartInfo provider, PartInfo receiver)
	{
		if (!BuffsSelf && provider == receiver)
		{
			return false;
		}
		if (GetDistance(provider, receiver) > GridDistance)
		{
			return false;
		}
		if (Criterias != null)
		{
			RelativePartCriteria[] criterias = Criterias;
			foreach (RelativePartCriteria criteria in criterias)
			{
				if (criteria.IsMatch(provider, receiver))
				{
					return true;
				}
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns the factor of the buff for the specified receiver.
	/// This value is assumed to not change for as long as the buff provider is added to the BuffManager.
	/// </summary>
	public override float GetBuffValueFactor(PartInfo provider, PartInfo receiver)
	{
		if (Falloff.Equals(0f))
		{
			return 1f;
		}
		float d = GetDistance(provider, receiver);
		return Mathx.Pow(1f - (d - 1f) / (float)GridDistance, Falloff);
	}

	/// <summary>
	/// Returns the distance (in tiles) between the specified provider and receiver.
	/// </summary>
	private int GetDistance(PartInfo provider, PartInfo receiver)
	{
		IntRect receivingRect = receiver.PhysicalRect;
		return GetDistance(provider, receivingRect);
	}

	/// <summary>
	/// Returns the distance (in tiles) between the specified provider and receiver.
	/// </summary>
	private int GetDistance(PartInfo provider, IntRect receivingRect)
	{
		IntRect providingRect = provider.PhysicalRect;
		int xDist = ((providingRect.Left >= receivingRect.Right) ? (providingRect.Left - receivingRect.Right + 1) : ((receivingRect.Left >= providingRect.Right) ? (receivingRect.Left - providingRect.Right + 1) : 0));
		int yDist = ((providingRect.Top >= receivingRect.Bottom) ? (providingRect.Top - receivingRect.Bottom + 1) : ((receivingRect.Top >= providingRect.Bottom) ? (receivingRect.Top - providingRect.Bottom + 1) : 0));
		if (!AllowDiagonals)
		{
			return xDist + yDist;
		}
		return Mathx.Max(xDist, yDist);
	}
}
