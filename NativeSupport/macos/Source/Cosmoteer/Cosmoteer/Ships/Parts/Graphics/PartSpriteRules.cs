using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Stores rules for a part sprite component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Sprite")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartSpriteRules : OperationalChainablePartComponentRules
{
	public readonly AtlasSprite[][] RandomDamageLevelSprites;

	public readonly bool HasDamageLevels;

	[Serialize]
	public ID<ShipRenderLayerRules> Layer;

	[Serialize(Optional = true)]
	public bool RandomUVRotation;

	[Serialize(Optional = true)]
	public bool UseConstructionProgressAsDamage;

	[Serialize(Optional = true)]
	public ComponentTriggerReferenceRules? ResetAnimationTrigger;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? GetColorFrom;

	/// <summary>
	/// Reads a PartSpriteRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public PartSpriteRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		AtlasSprite[] randomSprites;
		AtlasSprite[] dmgLvlSprites;
		if (reader.TryReadFromPath<AtlasSprite>("AtlasSprite", out var sprite))
		{
			RandomDamageLevelSprites = new AtlasSprite[1][] { new AtlasSprite[1] { sprite } };
		}
		else if (reader.TryReadFromPath<AtlasSprite[]>("RandomAtlasSprite", out randomSprites))
		{
			RandomDamageLevelSprites = new AtlasSprite[randomSprites.Length][];
			for (int i = 0; i < RandomDamageLevelSprites.Length; i++)
			{
				RandomDamageLevelSprites[i] = new AtlasSprite[1] { randomSprites[i] };
			}
		}
		else if (reader.TryReadFromPath<AtlasSprite[]>("DamageLevels", out dmgLvlSprites))
		{
			RandomDamageLevelSprites = new AtlasSprite[1][] { dmgLvlSprites };
		}
		else
		{
			if (!reader.TryReadFromPath<AtlasSprite[][]>("RandomDamageLevels", out var rndDmgLvlSprites))
			{
				throw new DeserializeException("Sprite component must define one of 'AtlasSprite', 'RandomAtlasSprite', 'DamageLevels', or 'RandomDamageLevels'.");
			}
			RandomDamageLevelSprites = rndDmgLvlSprites;
		}
		AtlasSprite[][] randomDamageLevelSprites = RandomDamageLevelSprites;
		foreach (AtlasSprite[] damageLevels in randomDamageLevelSprites)
		{
			if (damageLevels.Length > 1)
			{
				HasDamageLevels = true;
				break;
			}
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartSprite(this);
	}

	/// <summary>
	/// Returns all of the atlas sprites for this type of part component.
	/// </summary>
	public override IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		if (!(layerID == Layer))
		{
			yield break;
		}
		AtlasSprite[][] randomDamageLevelSprites = RandomDamageLevelSprites;
		foreach (AtlasSprite[] damageLevels in randomDamageLevelSprites)
		{
			AtlasSprite[] array = damageLevels;
			for (int j = 0; j < array.Length; j++)
			{
				yield return array[j];
			}
		}
	}

	/// <summary>
	/// Returns the AtlasSprite appropriate for the specified level of damage.
	/// </summary>
	public AtlasSprite GetAtlasSpriteForDamage(int randomIndex, float damageFraction)
	{
		AtlasSprite[] damageLevels = RandomDamageLevelSprites[randomIndex];
		int damageIndex = (int)(damageFraction * (float)damageLevels.Length);
		damageIndex = Mathx.Min(damageLevels.Length - 1, damageIndex);
		return damageLevels[damageIndex];
	}
}
