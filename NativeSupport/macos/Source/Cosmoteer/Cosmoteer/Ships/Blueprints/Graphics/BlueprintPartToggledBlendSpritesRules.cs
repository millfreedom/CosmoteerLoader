using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Repairs;
using Cosmoteer.Ships.Repairs.Graphics;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Blueprints.Graphics.BlueprintPartToggledBlendSprites" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Blueprints.Graphics.BlueprintPartToggledBlendSprites" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "BlueprintToggledBlendSprites")]
internal class BlueprintPartToggledBlendSpritesRules : PartComponentRules
{
	[Serialize(Optional = true)]
	public Vector2 Location;

	[Serialize]
	public ID<PartComponentRules>[] SituationToggles;

	[Serialize]
	public AmbiguousToggledBlendSprites[] AmbiguousSprites;

	[Serialize(Optional = true)]
	public bool AllowUndefinedBlendSprites;

	private Dictionary<uint, UnambiguousToggledBlendSprites>? _unambiguousSprites;

	static BlueprintPartToggledBlendSpritesRules()
	{
		BlueprintOverlayManager.RegisterOverlay(0, () => new BlueprintToggledBlendSpritesOverlayRenderer());
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartToggledBlendSprites(this);
	}

	public override DestroyedPartComponent CreateDestroyedComponent()
	{
		return new RedprintPartToggledBlendSprites(this);
	}

	public UnambiguousToggledBlendSprites GetUnambiguousSprite(uint situationCode)
	{
		if (_unambiguousSprites == null)
		{
			_unambiguousSprites = new Dictionary<uint, UnambiguousToggledBlendSprites>();
			AmbiguousToggledBlendSprites.CreateUnambiguousSprites(SituationToggles.Length, AmbiguousSprites, _unambiguousSprites, AllowUndefinedBlendSprites);
		}
		return _unambiguousSprites[situationCode];
	}

	public override IEnumerable<AtlasSprite> GetBlueprintAtlasSprites()
	{
		AmbiguousToggledBlendSprites[] ambiguousSprites = AmbiguousSprites;
		foreach (AmbiguousToggledBlendSprites ambiguousSprite in ambiguousSprites)
		{
			AtlasSprite[] damageLevelSprites = ambiguousSprite.DamageLevelSprites;
			for (int j = 0; j < damageLevelSprites.Length; j++)
			{
				yield return damageLevelSprites[j];
			}
		}
	}
}
