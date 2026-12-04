using Halfling;

namespace Cosmoteer.Ships.Rendering;

internal class UnambiguousToggledBlendSprites
{
	public static readonly UnambiguousToggledBlendSprites Empty = new UnambiguousToggledBlendSprites();

	public AtlasSprite[]? DamageLevelSprites;

	public float MinDamageFraction;

	public float MaxDamageFraction;

	public AtlasSprite? GetAtlasSpriteForDamage(float damageFraction)
	{
		AtlasSprite[] damageLevelSprites = DamageLevelSprites;
		if (damageLevelSprites == null || damageLevelSprites.Length <= 0 || damageFraction < MinDamageFraction || damageFraction > MaxDamageFraction)
		{
			return null;
		}
		damageFraction = Mathx.InverseLerp(MinDamageFraction, MaxDamageFraction, damageFraction);
		int index = (int)(damageFraction * (float)DamageLevelSprites.Length);
		index = Mathx.Min(DamageLevelSprites.Length - 1, index);
		return DamageLevelSprites[index];
	}
}
