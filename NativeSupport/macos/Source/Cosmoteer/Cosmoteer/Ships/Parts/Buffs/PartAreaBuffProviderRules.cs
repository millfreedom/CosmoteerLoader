using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// Stores rules for a buff provider that provides a buff to a specific rectangular area relative to the current part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AreaBuffProvider")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartAreaBuffProviderRules : BasePartBuffProviderRules
{
	[Serialize]
	[PortableHash]
	public IntRect BuffArea;

	[PortableHash]
	public RelativePartCriteria[]? Criterias;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool BuffsSelf;

	/// <summary>
	/// Reads a PartAreaBuffProviderRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PartAreaBuffProviderRules(GenericSerialReader reader, ProgressTracker? pt)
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
		return provider.Rules.GetShipRelativeRect(BuffArea, provider.Location, provider.Rotation, provider.FlipX);
	}

	/// <summary>
	/// Fills the specified collection with all of the cells in the specified provider's buff area.
	/// </summary>
	public override IEnumerable<IntVector2> GetExactArea(PartInfo provider)
	{
		IntRect area = GetApproximateArea(provider).Value;
		for (int y = area.Top; y < area.Bottom; y++)
		{
			for (int x = area.Left; x < area.Right; x++)
			{
				yield return new IntVector2(x, y);
			}
		}
	}

	/// <summary>
	/// Returns whether the buff provider can buff the specified cell.
	/// </summary>
	public override bool CanBuffCell(PartInfo provider, IntVector2 cell)
	{
		return GetApproximateArea(provider).Value.Contains(in cell);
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
		if (!receiver.PhysicalRect.IntersectsWith(GetApproximateArea(provider).Value))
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
}
