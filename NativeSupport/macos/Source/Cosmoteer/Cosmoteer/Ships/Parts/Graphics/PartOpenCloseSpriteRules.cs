using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Stores rules for a part open/close sprite component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "OpenCloseSprite")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartOpenCloseSpriteRules : OperationalChainablePartComponentRules
{
	public AtlasSprite[] OpenDamageLevelSprites;

	public AtlasSprite[] ClosedDamageLevelSprites;

	[Serialize]
	public ID<ShipRenderLayerRules> Layer;

	/// <summary>
	/// Reads a PartOpenCloseSpriteRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public PartOpenCloseSpriteRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		if (reader.TryReadFromPath<AtlasSprite>("OpenAtlasSprite", out var openSprite))
		{
			OpenDamageLevelSprites = new AtlasSprite[1] { openSprite };
		}
		else
		{
			if (!reader.TryReadFromPath<AtlasSprite[]>("OpenDamageLevels", out var openSprites))
			{
				throw new DeserializeException("OpenCloseSprite component must define one of 'OpenAtlasSprite' or 'OpenDamageLevels'.");
			}
			OpenDamageLevelSprites = openSprites;
		}
		if (reader.TryReadFromPath<AtlasSprite>("ClosedAtlasSprite", out var closedSprite))
		{
			ClosedDamageLevelSprites = new AtlasSprite[1] { closedSprite };
			return;
		}
		if (reader.TryReadFromPath<AtlasSprite[]>("ClosedDamageLevels", out var closedSprites))
		{
			ClosedDamageLevelSprites = closedSprites;
			return;
		}
		throw new DeserializeException("OpenCloseSprite component must define one of 'ClosedAtlasSprite' or 'ClosedDamageLevels'.");
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartOpenCloseSprite(this);
	}

	/// <summary>
	/// Returns all of the atlas sprites for this type of part component.
	/// </summary>
	public override IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		if (layerID == Layer)
		{
			AtlasSprite[] openDamageLevelSprites = OpenDamageLevelSprites;
			for (int i = 0; i < openDamageLevelSprites.Length; i++)
			{
				yield return openDamageLevelSprites[i];
			}
			openDamageLevelSprites = ClosedDamageLevelSprites;
			for (int i = 0; i < openDamageLevelSprites.Length; i++)
			{
				yield return openDamageLevelSprites[i];
			}
		}
	}

	/// <summary>
	/// Returns the AtlasSprite appropriate for the specified level of damage.
	/// </summary>
	public AtlasSprite GetOpenAtlasSpriteForDamage(float damageFraction)
	{
		int damageIndex = (int)(damageFraction * (float)OpenDamageLevelSprites.Length);
		damageIndex = Mathx.Min(OpenDamageLevelSprites.Length - 1, damageIndex);
		return OpenDamageLevelSprites[damageIndex];
	}

	/// <summary>
	/// Returns the AtlasSprite appropriate for the specified level of damage.
	/// </summary>
	public AtlasSprite GetClosedAtlasSpriteForDamage(float damageFraction)
	{
		int damageIndex = (int)(damageFraction * (float)ClosedDamageLevelSprites.Length);
		damageIndex = Mathx.Min(ClosedDamageLevelSprites.Length - 1, damageIndex);
		return ClosedDamageLevelSprites[damageIndex];
	}
}
