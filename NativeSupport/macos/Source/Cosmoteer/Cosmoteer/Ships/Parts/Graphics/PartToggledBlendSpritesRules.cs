using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Graphics.PartToggledBlendSprites" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Graphics.PartToggledBlendSprites" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "ToggledBlendSprites")]
internal class PartToggledBlendSpritesRules : OperationalChainablePartComponentRules
{
	[Serialize]
	public ID<PartComponentRules>[] SituationToggles;

	[Serialize]
	public ID<ShipRenderLayerRules> Layer;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? GetColorFrom;

	[Serialize]
	public AmbiguousToggledBlendSprites[] AmbiguousSprites;

	[Serialize(Optional = true)]
	public bool AllowUndefinedBlendSprites;

	private Dictionary<uint, UnambiguousToggledBlendSprites>? _unambiguousSprites;

	[ObjectTextConstructor]
	public PartToggledBlendSpritesRules(ObjectTextSerializer serializer, IOTNode node, ProgressTracker? pt, MemberInfo? member)
	{
		serializer.ReflectiveRead(node, this, forceNoOption: false, pt, member);
		AmbiguousToggledBlendSprites[] ambiguousSprites = AmbiguousSprites;
		foreach (AmbiguousToggledBlendSprites sprites in ambiguousSprites)
		{
			if (sprites.SituationCode.Length != SituationToggles.Length)
			{
				throw new DeserializeException($"Blend sprite situation code length must be equal to {"SituationToggles"} length. (Expected: {SituationToggles.Length}, Actual: {sprites.SituationCode.Length})");
			}
		}
	}

	public override PartComponent CreateComponent()
	{
		return new PartToggledBlendSprites(this);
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

	public override IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		if (layerID != Layer)
		{
			yield break;
		}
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

	public uint CalculateSituationCode(Part part)
	{
		return CalculateSituationCode(_EnumerateSituationToggles());
		IEnumerable<IPartComponentToggle> _EnumerateSituationToggles()
		{
			for (int i = 0; i < SituationToggles.Length; i++)
			{
				yield return part.GetComponent<IPartComponentToggle>(SituationToggles[i]);
			}
		}
	}

	public static uint CalculateSituationCode(IEnumerable<IPartComponentToggle> toggles)
	{
		uint sitCode = 0u;
		foreach (IPartComponentToggle toggle in toggles)
		{
			if (sitCode != 0)
			{
				sitCode = BitOperations.RotateLeft(sitCode, 1);
			}
			if (toggle.IsToggleOn)
			{
				sitCode |= 1;
			}
		}
		return sitCode;
	}
}
