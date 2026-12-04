using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Graphics;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Blueprints.Graphics;

internal class BlueprintToggledBlendSpritesOverlayRenderer : IBlueprintOverlayRenderer, IDisposable
{
	private record struct BlendSpriteData(AtlasSprite Sprite, AtlasQuad Quad);

	private readonly List<BlendSpriteData> _data = new List<BlendSpriteData>();

	public void RefreshData(Ship ship, IReadOnlyList<PartOverlayRenderData> parts, IBlueprintOverlaySettingsProvider settings, BlueprintOverlayFlags flags)
	{
		_data.Clear();
		foreach (PartOverlayRenderData partData in parts)
		{
			foreach (BlueprintPartToggledBlendSpritesRules rules in partData.Info.Rules.Components.OfType<BlueprintPartToggledBlendSpritesRules>())
			{
				CalculateBlendSpriteData(partData, rules);
			}
		}
	}

	public void DrawEarly(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
	}

	public void Draw(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
		ShipBlueprintRules blueprintRules = ship.Rules.Blueprints;
		App.Graphics.SetToMaterial(settings.IsValid ? blueprintRules.Material : blueprintRules.InvalidMaterial);
		foreach (BlendSpriteData spriteData in _data)
		{
			GraphicsManager graphics = App.Graphics;
			Texture[]? atlasTextures = blueprintRules.AtlasTextures;
			graphics.Texture = ((atlasTextures != null) ? atlasTextures[spriteData.Sprite.SubLayerIndex] : null);
			App.Graphics.Draw<AtlasQuad>(spriteData.Quad);
		}
	}

	public void DrawLate(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
	}

	public void DrawLimited(Ship ship, IBlueprintOverlaySettingsProvider settings)
	{
	}

	public void Dispose()
	{
	}

	private void CalculateBlendSpriteData(PartOverlayRenderData data, BlueprintPartToggledBlendSpritesRules rules)
	{
		AtlasSprite[]? damageLevelSprites = rules.GetUnambiguousSprite(GetSituationCode(rules, data.Part)).DamageLevelSprites;
		AtlasSprite sprite = ((damageLevelSprites != null) ? damageLevelSprites[0] : null);
		if (sprite != null)
		{
			PartInfo info = data.Info;
			Vector2 partCenter = (Vector2)info.Location + (Vector2)data.Info.Rules.GetSize(data.Info.Rotation) / 2f;
			Vector2 spriteOffset = sprite.Offset;
			if (data.Info.FlipX)
			{
				spriteOffset.X = 0f - spriteOffset.X;
			}
			Vector2 spriteCenter = partCenter + (rules.Location - (Vector2)data.Info.Rules.Size / 2f + spriteOffset).RotateAroundOrigin((float)data.Info.Rotation * ((float)Math.PI / 2f));
			Vector2 spriteSize = sprite.Size;
			Rect rect = new Rect(spriteCenter - spriteSize / 2f, in spriteSize);
			AtlasQuad quad = new AtlasQuad(rect, sprite.GetAnimationStartTime(null), 1f, sprite, data.Info.Rules.ShipRules.ShipScale, 0, data.Info.FlipX);
			_data.Add(new BlendSpriteData(sprite, quad));
		}
	}

	private static IEnumerable<IPartComponentToggle> EnumerateToggles(BlueprintPartToggledBlendSpritesRules rules, BlueprintPart part)
	{
		ID<PartComponentRules>[] situationToggles = rules.SituationToggles;
		foreach (ID<PartComponentRules> toggleID in situationToggles)
		{
			yield return part.GetComponent<IPartComponentToggle>(toggleID);
		}
	}

	private static uint GetSituationCode(BlueprintPartToggledBlendSpritesRules rules, BlueprintPart? part)
	{
		if (part != null)
		{
			return PartToggledBlendSpritesRules.CalculateSituationCode(EnumerateToggles(rules, part));
		}
		return 0u;
	}
}
