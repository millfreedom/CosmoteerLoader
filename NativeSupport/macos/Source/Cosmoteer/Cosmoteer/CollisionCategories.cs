using Cosmoteer.Ships.Parts;
using Halfling.Physics2D.Dynamics;

namespace Cosmoteer;

/// <summary>
/// Contains collision category constants.
/// </summary>
internal static class CollisionCategories
{
	public const Category Ships = Category.Cat1;

	public const Category OperationalParts = Category.Cat2;

	public const Category StructuralParts = Category.Cat3;

	public const Category LowParts = Category.Cat4;

	public const Category HighParts = Category.Cat5;

	public const Category Bullets = Category.Cat6;

	public const Category TargetableBullets = Category.Cat7;

	public const Category AntiBullets = Category.Cat8;

	public const Category Shields = Category.Cat9;

	public const Category SpaceCrew = Category.Cat10;

	public const Category Nuggets = Category.Cat11;

	public const Category AntiBeam = Category.Cat12;

	/// <summary>
	/// Returns the appropriate collision categories for the specified type of part.
	/// </summary>
	public static Category GetCollisionCategoriesFor(PartRules part, bool isHigh)
	{
		Category ret = Category.Cat1;
		ret = ((part.HealthType != HealthType.Operational) ? (ret | Category.Cat3) : (ret | Category.Cat2));
		if (isHigh)
		{
			return ret | Category.Cat5;
		}
		return ret | Category.Cat4;
	}
}
