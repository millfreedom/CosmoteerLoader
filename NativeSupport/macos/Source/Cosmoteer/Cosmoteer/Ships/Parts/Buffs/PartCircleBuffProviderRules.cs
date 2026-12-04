using System.Collections.Generic;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// Stores rules for a buff provider that provides a buff to a specific circular area relative to the current part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CircleBuffProvider")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartCircleBuffProviderRules : BasePartBuffProviderRules
{
	[Serialize]
	[PortableHash]
	public float BuffRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2? BuffCenter;

	[PortableHash]
	public RelativePartCriteria[]? Criterias;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool BuffsSelf;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Falloff;

	/// <summary>
	/// Reads a PartCircleBuffProviderRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public PartCircleBuffProviderRules(GenericSerialReader reader, ProgressTracker? pt)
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
		Rect r = GetBuffCircle(provider).BoundingRect;
		return IntRect.FromEdges((int)Mathx.Floor(r.Left), (int)Mathx.Floor(r.Top), (int)Mathx.Ceiling(r.Right), (int)Mathx.Ceiling(r.Bottom));
	}

	/// <summary>
	/// Fills the specified collection with all of the cells in the specified provider's buff area.
	/// </summary>
	public override IEnumerable<IntVector2> GetExactArea(PartInfo provider)
	{
		IntRect approx = GetApproximateArea(provider).Value;
		Circle circle = GetBuffCircle(provider);
		for (int y = approx.Top; y < approx.Bottom; y++)
		{
			for (int x = approx.Left; x < approx.Right; x++)
			{
				if (circle.IntersectsWith(new Rect(x, y, 1f, 1f)))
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
		if (GetApproximateArea(provider).Value.Contains(in cell))
		{
			return GetBuffCircle(provider).IntersectsWith(new Rect((Vector2)cell, in Vector2.One));
		}
		return false;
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
		if (!((Rect)receiver.PhysicalRect).IntersectsWith(GetBuffCircle(provider)))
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
		Vector2 center = GetBuffCircle(provider).Center;
		float d = ((Rect)receiver.PhysicalRect).DistanceTo(in center);
		return Mathx.Pow(1f - d / BuffRadius, Falloff);
	}

	/// <summary>
	/// Returns the circular area buffed by this component.
	/// </summary>
	private Circle GetBuffCircle(PartInfo provider)
	{
		return new Circle(BuffCenter ?? ((Rect)provider.Rect).Center, BuffRadius);
	}
}
