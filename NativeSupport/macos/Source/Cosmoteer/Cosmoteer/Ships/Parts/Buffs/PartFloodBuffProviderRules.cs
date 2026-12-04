using System.Collections.Generic;
using Cosmoteer.Source.Ships.Parts.Regions;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// Rules for a buff provider that provides chainable buffs in an area around its provider and receivers.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FloodFillBuffProvider")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartFloodBuffProviderRules : BasePartBuffProviderRules
{
	[Serialize]
	[PortableHash]
	public IPartRelativeRegion BuffRegion;

	[PortableHash]
	public RelativePartCriteria[]? Criterias;

	/// <summary>
	/// The region around the initial source provider that this provider can flood-fill to. Infinite if null.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public IPartRelativeRegion? FloodFillLimitRegion;

	/// <summary>
	/// The maximum number of parts aside from the source that can be chained through to provide a buff, including the receiver.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public int? ChainLengthLimit;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool BuffsSelf;

	[GenericConstructor]
	protected PartFloodBuffProviderRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
		if (!reader.TryReadFromPath<RelativePartCriteria[]>("Criterias", out Criterias) && reader.TryReadFromPath<RelativePartCriteria>("Criteria", out var criteria))
		{
			Criterias = new RelativePartCriteria[1] { criteria };
		}
	}

	public override PartComponent CreateComponent()
	{
		return new PartFloodBuffProvider(this);
	}

	public override IntRect? GetApproximateArea(PartInfo provider)
	{
		return BuffRegion.GetApproximateArea(provider);
	}

	public override IEnumerable<IntVector2> GetExactArea(PartInfo provider)
	{
		List<IntVector2> cells = new List<IntVector2>();
		BuffRegion.GetExactArea(provider, cells);
		return cells;
	}

	public override bool CanBuffCell(PartInfo provider, IntVector2 cell)
	{
		return BuffRegion.IsInRegion(provider, cell);
	}

	public override bool ShouldBuff(PartInfo provider, PartInfo receiver)
	{
		return ShouldBuff(provider, receiver, provider);
	}

	/// <summary>
	/// Returns whether <paramref name="provider" /> should buff <paramref name="receiver" />, using <paramref name="proxy" /> according to this ruleset.
	/// </summary>
	/// <param name="provider">The root source of the buff.</param>
	/// <param name="receiver">The target receiver of the buff.</param>
	/// <param name="proxy">The part that the flood fill is proxying through.</param>
	public bool ShouldBuff(PartInfo provider, PartInfo receiver, PartInfo proxy)
	{
		if (!BuffsSelf && provider == receiver)
		{
			return false;
		}
		if (!BuffRegion.IsInRegion(proxy, receiver.PhysicalRect))
		{
			return false;
		}
		if (FloodFillLimitRegion != null && !FloodFillLimitRegion.IsInRegion(provider, receiver.PhysicalRect))
		{
			return false;
		}
		if (Criterias == null)
		{
			return true;
		}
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
}
