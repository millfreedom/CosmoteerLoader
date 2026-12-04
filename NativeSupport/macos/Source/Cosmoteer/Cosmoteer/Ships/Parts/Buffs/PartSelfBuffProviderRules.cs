using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// Stores rules for a buff provider that provides a buff to its own part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SelfBuffProvider")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartSelfBuffProviderRules : BasePartBuffProviderRules
{
	/// <summary>
	/// Reads a PartSelfBuffProviderRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PartSelfBuffProviderRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Returns the approximate ship-relative area in which the buff can have an effect.
	/// This value is assumed to not change for as long as the buff provider is added to the BuffManager.
	/// </summary>
	public override IntRect? GetApproximateArea(PartInfo provider)
	{
		return provider.PhysicalRect;
	}

	/// <summary>
	/// Fills the specified collection with all of the cells in the specified provider's buff area.
	/// </summary>
	public override IEnumerable<IntVector2> GetExactArea(PartInfo provider)
	{
		IntRect area = provider.PhysicalRect;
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
		return provider.PhysicalRect.Contains(in cell);
	}

	/// <summary>
	/// Returns whether this buff provider can buff the specified part.
	/// This is assumed to not change for as long as the buff provider is added to the BuffManager.
	/// </summary>
	public override bool ShouldBuff(PartInfo provider, PartInfo receiver)
	{
		return provider == receiver;
	}
}
