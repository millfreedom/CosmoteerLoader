using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Localization;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts;

[ReflectiveSerialization(Explicit = true)]
internal class PartToolTipData
{
	[Serialize(Optional = true)]
	public KeyString? TitleKey;

	[Serialize(Optional = true)]
	public KeyString? DescriptionKey;

	[Serialize(Optional = true)]
	public Dictionary<ID<PartStatRules>, PartStatValues>? Stats;

	[Serialize(Optional = true)]
	public ID<PartFeature>[]? Features;

	[Serialize(Optional = true)]
	public List<PartStatsCategory>? StatsByCategory;

	[Serialize(Optional = true)]
	public KeyString? StatsNotesKey;
}
