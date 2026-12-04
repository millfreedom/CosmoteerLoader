using Cosmoteer.Data;

namespace Cosmoteer;

/// <summary>
/// Contains all of the hardcoded part categories.
/// </summary>
internal class DamageType
{
	public static readonly ID<DamageType> Salvage = new ID<DamageType>("salvage");

	public static readonly ID<DamageType> Default = new ID<DamageType>("default");

	public static readonly ID<DamageType> Explosive = new ID<DamageType>("explosive");

	private DamageType()
	{
	}
}
