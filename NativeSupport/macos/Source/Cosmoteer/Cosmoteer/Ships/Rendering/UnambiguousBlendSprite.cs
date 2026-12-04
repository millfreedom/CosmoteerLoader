using Halfling;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores the damage levels for an unambiguous blend sprite that maps to a specific unambiguous situation code.
/// </summary>
internal class UnambiguousBlendSprite
{
	public static readonly UnambiguousBlendSprite Empty = new UnambiguousBlendSprite();

	public AtlasSprite[][]? RandomDamageLevelSprites;

	public float MinDamageFraction;

	public float MaxDamageFraction;

	/// <summary>
	/// Returns the AtlasSprite appropriate for the specified level of damage.
	/// </summary>
	public AtlasSprite? GetAtlasSpriteForDamage(int randomIndex, float damageFraction)
	{
		if (RandomDamageLevelSprites == null || RandomDamageLevelSprites.Length == 0 || damageFraction > MaxDamageFraction)
		{
			return null;
		}
		AtlasSprite[] damageLevels = RandomDamageLevelSprites[randomIndex];
		if (damageLevels.Length == 0)
		{
			return null;
		}
		damageFraction = Mathx.InverseLerp(MinDamageFraction, MaxDamageFraction, damageFraction);
		int index = (int)(damageFraction * (float)damageLevels.Length);
		index = Mathx.Min(damageLevels.Length - 1, index);
		return damageLevels[index];
	}
}
