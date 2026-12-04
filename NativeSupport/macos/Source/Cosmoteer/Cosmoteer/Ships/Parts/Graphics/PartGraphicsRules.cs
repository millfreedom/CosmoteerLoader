using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Stores rules for a part graphics component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Graphics")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartGraphicsRules : OperationalChainablePartComponentRules
{
	/// <summary>
	/// Stores a list of sprites, one of which is rendered depending on the damage level of the part.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class DamageLevelSprites
	{
		[Serialize]
		public AtlasSprite[] DamageLevels;

		[Serialize]
		public ID<ShipRenderLayerRules> Layer;

		[Serialize(Optional = true)]
		public Vector2 Offset;

		[Serialize(Optional = true)]
		public bool RandomUVRotation;

		[Serialize(Optional = true, DefaultValue = 0f)]
		public float MinDamageFraction;

		[Serialize(Optional = true, DefaultValue = 1f)]
		public float MaxDamageFraction;

		/// <summary>
		/// Returns the AtlasSprite appropriate for the specified level of damage.
		/// </summary>
		public AtlasSprite? GetAtlasSpriteForDamage(float damageFraction)
		{
			if (DamageLevels.Length == 0 || damageFraction > MaxDamageFraction)
			{
				return null;
			}
			damageFraction = Mathx.InverseLerp(MinDamageFraction, MaxDamageFraction, damageFraction);
			int index = (int)(damageFraction * (float)DamageLevels.Length);
			index = Mathx.Min(DamageLevels.Length - 1, index);
			return DamageLevels[index];
		}
	}

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? DoodadToggle;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? AnimationToggle;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? AnimationSpeedFactor;

	[Serialize(Optional = true)]
	public Range<float> AnimationSpeedFactorRenormalize = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	public ComponentTriggerReferenceRules? ResetAnimationTrigger;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? GetColorFrom;

	[Serialize(Optional = true)]
	public bool ShowToggledDoodadsWhenNotOperational;

	[Serialize(Optional = true)]
	public bool UseConstructionProgressAsDamage;

	[Serialize(Optional = true)]
	public DamageLevelSprites? Floor;

	[Serialize(Optional = true)]
	public DamageLevelSprites? OperationalDoodad;

	[Serialize(Optional = true)]
	public DamageLevelSprites? NonOperationalDoodad;

	[Serialize(Optional = true)]
	public DamageLevelSprites? ToggleOnDoodad;

	[Serialize(Optional = true)]
	public DamageLevelSprites? ToggleOffDoodad;

	[Serialize(Optional = true)]
	public DamageLevelSprites? OperationalLighting;

	[Serialize(Optional = true)]
	public DamageLevelSprites? Walls;

	[Serialize(Optional = true)]
	public DamageLevelSprites? WallsStencil;

	[Serialize(Optional = true)]
	public DamageLevelSprites? Roof;

	[Serialize(Optional = true)]
	public DamageLevelSprites? OperationalRoofDoodad;

	[Serialize(Optional = true)]
	public DamageLevelSprites? NonOperationalRoofDoodad;

	[Serialize(Optional = true)]
	public DamageLevelSprites? OperationalRoofLighting;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartGraphics(this);
	}

	/// <summary>
	/// Returns all of the atlas sprites for this type of part component.
	/// </summary>
	public override IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		if (Floor != null && layerID == Floor.Layer)
		{
			AtlasSprite[] damageLevels = Floor.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
		if (OperationalDoodad != null && layerID == OperationalDoodad.Layer)
		{
			AtlasSprite[] damageLevels = OperationalDoodad.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
		if (NonOperationalDoodad != null && layerID == NonOperationalDoodad.Layer)
		{
			AtlasSprite[] damageLevels = NonOperationalDoodad.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
		if (ToggleOnDoodad != null && layerID == ToggleOnDoodad.Layer)
		{
			AtlasSprite[] damageLevels = ToggleOnDoodad.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
		if (ToggleOffDoodad != null && layerID == ToggleOffDoodad.Layer)
		{
			AtlasSprite[] damageLevels = ToggleOffDoodad.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
		if (OperationalLighting != null && layerID == OperationalLighting.Layer)
		{
			AtlasSprite[] damageLevels = OperationalLighting.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
		if (Walls != null && layerID == Walls.Layer)
		{
			AtlasSprite[] damageLevels = Walls.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
		if (WallsStencil != null && layerID == WallsStencil.Layer)
		{
			AtlasSprite[] damageLevels = WallsStencil.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
		if (Roof != null && layerID == Roof.Layer)
		{
			AtlasSprite[] damageLevels = Roof.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
		if (OperationalRoofDoodad != null && layerID == OperationalRoofDoodad.Layer)
		{
			AtlasSprite[] damageLevels = OperationalRoofDoodad.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
		if (NonOperationalRoofDoodad != null && layerID == NonOperationalRoofDoodad.Layer)
		{
			AtlasSprite[] damageLevels = NonOperationalRoofDoodad.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
		if (OperationalRoofLighting != null && layerID == OperationalRoofLighting.Layer)
		{
			AtlasSprite[] damageLevels = OperationalRoofLighting.DamageLevels;
			for (int i = 0; i < damageLevels.Length; i++)
			{
				yield return damageLevels[i];
			}
		}
	}
}
