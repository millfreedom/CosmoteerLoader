using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// Stores rules for a buff provider that provides a buff to its whole ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "WholeShipProvider")]
[ReflectivePortableHashing(Explicit = true)]
internal class WholeShipBuffProviderRules : BasePartBuffProviderRules
{
	[PortableHash]
	public RelativePartCriteria[]? Criterias;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool BuffsSelf;

	/// <summary>
	/// Reads a WholeShipBuffProviderRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected WholeShipBuffProviderRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Returns the approximate ship-relative area in which the buff can have an effect, or null if it can affect the whole ship.
	/// This value is assumed to not change for as long as the buff provider is added to the BuffManager.
	/// </summary>
	public override IntRect? GetApproximateArea(PartInfo provider)
	{
		return null;
	}

	/// <summary>
	/// Fills the specified collection with all of the cells in the specified provider's buff area.
	/// </summary>
	public override IEnumerable<IntVector2> GetExactArea(PartInfo provider)
	{
		yield break;
	}

	/// <summary>
	/// Returns whether the buff provider can buff the specified cell.
	/// </summary>
	public override bool CanBuffCell(PartInfo provider, IntVector2 cell)
	{
		return true;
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
