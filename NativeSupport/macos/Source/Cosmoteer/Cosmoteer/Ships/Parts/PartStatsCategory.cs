using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Localization;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Stores a category of part stats.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PartStatsCategory
{
	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public Dictionary<ID<PartStatRules>, PartStatValues> Stats;

	[Serialize(Optional = true)]
	public ID<PartFeature>[]? Features;
}
