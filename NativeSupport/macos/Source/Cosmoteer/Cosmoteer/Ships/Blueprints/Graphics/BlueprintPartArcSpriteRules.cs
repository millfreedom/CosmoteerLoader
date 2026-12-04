using System;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Blueprints.Graphics;

[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ArcSprite")]
[ReflectivePortableHashing(Explicit = true)]
internal class BlueprintPartArcSpriteRules : ChainablePartComponentRules
{
	private readonly GraphicsArray<Quad> _blueprintArcQuads;

	[Serialize]
	public float Radius;

	[Serialize]
	public Angle Arc;

	[Serialize]
	public Sprite Sprite;

	[Serialize]
	public int SpriteSegments;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? VisibilityToggle;

	[GenericConstructor]
	private BlueprintPartArcSpriteRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		_blueprintArcQuads = ArcShieldRules.CreateArcQuads(Sprite, SpriteSegments, Arc, Radius);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new RulesRenderedCustomBlueprint(this);
	}

	public override void DrawBlueprint(in DrawBlueprintData data)
	{
		if (!IsBlueprintVisible(data.PartRules, data.GetToggleMode))
		{
			return;
		}
		Vector2 loc = data.PartRules.GetShipRelativePoint(GetTotalLocation(data.PartRules), IntVector2.Zero, data.Rotation, data.FlipX) + (Vector2)data.TopLeft;
		Direction dir = Cosmoteer.Ships.Parts.PartRules.GetShipRelativeDirection(GetTotalRotation(data.PartRules), data.Rotation, data.FlipX);
		using (App.Graphics.PushTransformMultiply(Matrix.Translation(in loc) * Matrix.RotationZ(dir)))
		{
			App.Graphics.SetToMaterial(Sprite);
			App.Graphics.Draw(_blueprintArcQuads);
		}
	}

	private bool IsBlueprintVisible(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		ID<PartComponentRules>? visibilityToggle = VisibilityToggle;
		if (visibilityToggle.HasValue)
		{
			ID<PartComponentRules> visibilityToggleID = visibilityToggle.GetValueOrDefault();
			if (!partRules.ComponentsByID.TryGetValue(visibilityToggleID, out PartComponentRules toggleRules))
			{
				throw new InvalidOperationException($"Part {partRules.ID} has no component {visibilityToggleID}");
			}
			if (!(toggleRules is IBlueprintComponentToggle bct))
			{
				throw new InvalidOperationException($"Component {visibilityToggleID} does not support sharing blueprint toggle state.");
			}
			return bct.IsBlueprintToggleOn(partRules, getToggleMode);
		}
		return true;
	}
}
