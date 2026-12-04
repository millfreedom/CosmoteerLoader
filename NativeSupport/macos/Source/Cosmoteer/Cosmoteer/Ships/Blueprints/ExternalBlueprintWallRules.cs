using System.Collections.Generic;
using Cosmoteer.Ships.Rendering;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Stores rules for rendering a ship's blueprint's external walls.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ExternalBlueprintWallRules
{
	[Serialize]
	public AmbiguousBlendSprite[] AmbiguousSprites;

	private Dictionary<byte, UnambiguousBlendSprite>? _unambiguousSprites;

	/// <summary>
	/// Returns the unambiguous blend sprite for the specified situation code.
	/// </summary>
	public UnambiguousBlendSprite GetUnambiguousSprite(byte sitCode)
	{
		if (_unambiguousSprites == null)
		{
			_unambiguousSprites = new Dictionary<byte, UnambiguousBlendSprite>();
			AmbiguousBlendSprite.CreateUnambiguousSprites(AmbiguousSprites, _unambiguousSprites, allowUndefinedBlendSprites: false);
		}
		return _unambiguousSprites[sitCode];
	}

	/// <summary>
	/// Returns all of the atlas sprites in this ExternalWallRules.
	/// </summary>
	public IEnumerable<AtlasSprite> GetAtlasSprites()
	{
		AmbiguousBlendSprite[] ambiguousSprites = AmbiguousSprites;
		foreach (AmbiguousBlendSprite abs in ambiguousSprites)
		{
			AtlasSprite[][] randomDamageLevelSprites = abs.RandomDamageLevelSprites;
			foreach (AtlasSprite[] damageLevels in randomDamageLevelSprites)
			{
				AtlasSprite[] array = damageLevels;
				for (int k = 0; k < array.Length; k++)
				{
					yield return array[k];
				}
			}
		}
	}
}
