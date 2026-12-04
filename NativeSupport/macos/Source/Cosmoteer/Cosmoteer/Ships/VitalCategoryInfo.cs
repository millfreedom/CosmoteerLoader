using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Parts;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores information about a vital part category that should give a warning if missing.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class VitalCategoryInfo
{
	[Serialize]
	public ID<PartCategory> Category;

	[Serialize]
	public KeyString WarningKey;
}
