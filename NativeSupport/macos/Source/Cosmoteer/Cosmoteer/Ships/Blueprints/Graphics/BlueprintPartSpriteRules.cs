using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Repairs;
using Cosmoteer.Ships.Repairs.Graphics;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// Stores rules for a blueprint part sprite component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BlueprintSprite")]
[ReflectivePortableHashing(Explicit = true)]
internal class BlueprintPartSpriteRules : PartComponentRules
{
	[Serialize(Alias = "")]
	public AtlasSprite AtlasSprite;

	[Serialize(Optional = true)]
	public UIToggleModePair? ShowOnlyInToggleMode;

	/// <summary>
	/// Creates a new blueprint component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartSprite(this);
	}

	/// <summary>
	/// Creates a new destroyed component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override DestroyedPartComponent CreateDestroyedComponent()
	{
		return new RedprintPartSprite(this);
	}

	/// <summary>
	/// Returns all of the blueprint atlas sprites for this type of part component.
	/// </summary>
	public override IEnumerable<AtlasSprite> GetBlueprintAtlasSprites()
	{
		yield return AtlasSprite;
	}

	/// <summary>
	/// Draws this component's blueprints at the specified location.
	/// </summary>
	public override void DrawBlueprint(in DrawBlueprintData data)
	{
		if (!ShowOnlyInToggleMode.HasValue || data.GetToggleMode(ShowOnlyInToggleMode.Value.ToggleID) == ShowOnlyInToggleMode.Value.Mode)
		{
			Vector2 partCenter = (Vector2)data.TopLeft + (Vector2)data.PartRules.GetSize(data.Rotation) / 2f;
			Vector2 spriteOffset = AtlasSprite.Offset;
			if (data.FlipX)
			{
				spriteOffset.X = 0f - spriteOffset.X;
			}
			Vector2 spriteCenter = partCenter + spriteOffset.RotateAroundOrigin(data.Radians);
			Vector2 spriteSize = AtlasSprite.Size;
			Rect rect = new Rect(spriteCenter - spriteSize / 2f, in spriteSize);
			ShipBlueprintRules blueprintRules = data.PartRules.ShipRules.Blueprints;
			App.Graphics.SetToMaterial(data.IsValid ? blueprintRules.Material : blueprintRules.InvalidMaterial);
			GraphicsManager graphics = App.Graphics;
			Texture[]? atlasTextures = blueprintRules.AtlasTextures;
			graphics.Texture = ((atlasTextures != null) ? atlasTextures[AtlasSprite.SubLayerIndex] : null);
			App.Graphics.Draw<AtlasQuad>(new AtlasQuad(rect, data.Radians, AtlasSprite.GetAnimationStartTime(null), 1f, AtlasSprite, data.PartRules.ShipRules.ShipScale, 0, data.FlipX));
		}
	}
}
