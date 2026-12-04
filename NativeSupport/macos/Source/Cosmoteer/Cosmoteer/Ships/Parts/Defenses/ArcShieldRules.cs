using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Defenses;

/// <summary>
/// Stores rules for arc shields.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ArcShield")]
[ReflectivePortableHashing(Explicit = true)]
internal class ArcShieldRules : OperationalChainablePartComponentRules
{
	private readonly GraphicsArray<Quad>? _blueprintArcQuads;

	private readonly GraphicsArray<Quad>? _coverageArcQuads;

	[Serialize]
	[PortableHash]
	public ModifiableFloat Radius;

	[Serialize]
	[PortableHash]
	public ModifiableAngle Arc;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool BlockedByOperationalParts;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool BlockedByStructuralParts;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat> PenetrationResistance = new Range<ModifiableFloat>(0f);

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? DrainResourcesFrom;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ResourceDrainPerDamage = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat> ExplosiveDamageAbsorption = new Range<ModifiableFloat>(1f);

	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<DamageType>, Range<ModifiableFloat>> DamageResistances = new Dictionary<ID<DamageType>, Range<ModifiableFloat>>();

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? ShieldMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? HitMediaEffects;

	[Serialize(Optional = true)]
	public Sprite? BlueprintArcSprite;

	[Serialize(Optional = true)]
	public int BlueprintArcSpriteSegments;

	[Serialize(Optional = true)]
	public Sprite? CoverageArcSprite;

	[Serialize(Optional = true)]
	public int CoverageArcSpriteSegments;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? BlueprintArcToggle;

	[Serialize(Optional = true)]
	public bool InvertBlueprintToggle;

	/// <summary>
	/// Gets whether this PartComponentRules will create blueprint part components.
	/// If not overridden, this will be true if the CreateBlueprintComponent() method is overridden.
	/// </summary>
	public override bool HasBlueprintComponent => BlueprintArcSprite != null;

	/// <summary>
	/// Gets whether this PartComponentRules is able to draw ad-hoc blueprints.
	/// If not overridden, this will be true if the DrawBlueprint() method is overridden.
	/// </summary>
	public override bool IsBlueprintDrawable => BlueprintArcSprite != null;

	/// <summary>
	/// Reads an ArcShieldRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private ArcShieldRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		if (reader.TryReadFromPath<ModifiableFloat>("ExplosiveDamageResistance", out var expDmgResist))
		{
			DamageResistances.TryAdd(DamageType.Explosive, expDmgResist);
		}
		if (BlueprintArcSprite != null)
		{
			_blueprintArcQuads = CreateArcQuads(BlueprintArcSprite, BlueprintArcSpriteSegments, Arc.BaseValue, Radius.BaseValue);
		}
		if (CoverageArcSprite != null)
		{
			_coverageArcQuads = CreateArcQuads(CoverageArcSprite, CoverageArcSpriteSegments, Arc.BaseValue, Radius.BaseValue);
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new ArcShield(this);
	}

	/// <summary>
	/// Creates a new blueprint component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new RulesRenderedCustomBlueprint(this);
	}

	/// <summary>
	/// Draws this component's blueprints at the specified location.
	/// </summary>
	public override void DrawBlueprint(in DrawBlueprintData data)
	{
		if (_blueprintArcQuads == null || !IsBlueprintVisible(data.PartRules, data.GetToggleMode))
		{
			return;
		}
		Vector2 loc = data.PartRules.GetShipRelativePoint(GetTotalLocation(data.PartRules), IntVector2.Zero, data.Rotation, data.FlipX) + (Vector2)data.TopLeft;
		Direction dir = Cosmoteer.Ships.Parts.PartRules.GetShipRelativeDirection(GetTotalRotation(data.PartRules), data.Rotation, data.FlipX);
		using (App.Graphics.PushTransformMultiply(Matrix.Translation(in loc) * Matrix.RotationZ(dir)))
		{
			App.Graphics.SetToMaterial(BlueprintArcSprite);
			App.Graphics.Draw(_blueprintArcQuads);
		}
	}

	/// <summary>
	/// Draws a coverage arc for a shield of this type at the specified location and rotation.
	/// Assumes a world transform has been set to transform a hypothetical ship at 0,0,0 to the desired location.
	/// </summary>
	public void DrawCoverageArc(Vector2 componentLoc, Direction componentRot, Color colorScale)
	{
		if (_coverageArcQuads != null)
		{
			using (App.Graphics.PushTransformMultiply(Matrix.Translation(in componentLoc) * Matrix.RotationZ(componentRot)))
			{
				App.Graphics.SetToMaterial(CoverageArcSprite);
				GraphicsManager graphics = App.Graphics;
				graphics.Color *= colorScale;
				App.Graphics.Draw(_coverageArcQuads);
			}
		}
	}

	/// <summary>
	/// Creates the arc quads for the specified arc sprite.
	/// </summary>
	public static GraphicsArray<Quad> CreateArcQuads(ISprite sprite, int segments, Angle arc, float radius)
	{
		Quad[] quads = new Quad[segments];
		for (int i = 0; i < segments; i++)
		{
			Quad quad = new Quad(Vector2.Zero, sprite);
			Angle segmentAngle = (float)arc / (float)segments;
			Angle halfArc = (float)arc / 2f;
			Angle leftEdgeAngle = (float)segmentAngle * (float)i - (float)halfArc;
			Angle rightEdgeAngle = (float)segmentAngle * (float)(i + 1) - (float)halfArc;
			Vector2 leftEdgeVector = Vector2.FromAngle(leftEdgeAngle);
			Vector2 rightEdgeVector = Vector2.FromAngle(rightEdgeAngle);
			float radiusMinusHeight = radius - sprite.Size.Y;
			quad.V1.Location = leftEdgeVector * radius;
			quad.V2.Location = rightEdgeVector * radius;
			quad.V3.Location = leftEdgeVector * radiusMinusHeight;
			quad.V4.Location = rightEdgeVector * radiusMinusHeight;
			float uvLeftEdge = Mathx.Lerp(sprite.UVRect.XRange, (float)i / (float)segments);
			float uvRightEdge = Mathx.Lerp(sprite.UVRect.XRange, (float)(i + 1) / (float)segments);
			ref Vector2 textureUV = ref quad.V1.TextureUV;
			float x = (quad.V3.TextureUV.X = uvLeftEdge);
			textureUV.X = x;
			ref Vector2 textureUV2 = ref quad.V2.TextureUV;
			x = (quad.V4.TextureUV.X = uvRightEdge);
			textureUV2.X = x;
			if (i == 0)
			{
				quad.V1.Color.A = 0f;
				quad.V3.Color.A = 0f;
			}
			else if (i == segments - 1)
			{
				quad.V2.Color.A = 0f;
				quad.V4.Color.A = 0f;
			}
			quads[i] = quad;
		}
		return App.Graphics.CreateGraphicsArray(quads, PerformanceMode.Immutable);
	}

	private bool IsBlueprintVisible(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		ID<PartComponentRules>? blueprintArcToggle = BlueprintArcToggle;
		if (blueprintArcToggle.HasValue)
		{
			ID<PartComponentRules> arcToggle = blueprintArcToggle.GetValueOrDefault();
			if (!partRules.ComponentsByID.TryGetValue(arcToggle, out PartComponentRules toggleRules))
			{
				throw new InvalidOperationException($"Part {partRules.ID} has no component {arcToggle}");
			}
			if (!(toggleRules is IBlueprintComponentToggle bct))
			{
				throw new InvalidOperationException($"Component {arcToggle} does not support sharing blueprint toggle state.");
			}
			return bct.IsBlueprintToggleOn(partRules, getToggleMode) != InvertBlueprintToggle;
		}
		return true;
	}
}
