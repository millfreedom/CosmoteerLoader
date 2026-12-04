using Cosmoteer.Data;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores rules for a turreted weapon part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TurretWeapon")]
[ReflectivePortableHashing(Explicit = true)]
internal class TurretWeaponRules : WeaponRules
{
	private readonly GraphicsArray<Quad>? _blueprintArcQuads;

	[Serialize]
	[PortableHash]
	public ModifiableAngle FiringArc;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowCustomCoverageArcEditing = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ForceCustomCoverageWidthZero;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? TargetingRange;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableAngle? TargetingArc;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? ValidRange;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableAngle? ValidArc;

	[Serialize]
	[PortableHash]
	public ModifiableAngle RotateSpeed;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ReturnToCenter = true;

	[Serialize]
	[PortableHash]
	public ModifiableAngle FireThresholdAngle;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowFireWithBlockedLOS;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowFireInFogOfWar;

	[Serialize(Optional = true)]
	public ISprite? BlueprintArcSprite;

	[Serialize(Optional = true)]
	public float BlueprintArcRadius;

	[Serialize(Optional = true)]
	public int BlueprintArcSpriteSegments;

	[Serialize(Optional = true)]
	public CircleRenderer? CoverageSectorArc;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat TargetSearchesPerSecond = 2f;

	[Serialize(Optional = true)]
	[PortableHash]
	public int InstantSearchesAfterTargetLost = 1;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableInt TargetChecksPerSearch = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time HoldTargetWhileFiring;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time HoldTargetAfterCancel;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? AllowRotationToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ResetRotationIfNotAllowed;

	[Serialize(Optional = true)]
	[PortableHash]
	public float TargetPathThickness;

	[Serialize]
	[PortableHash]
	public WeaponAutoTargetRules[] AutoTargets;

	[Serialize(Optional = true)]
	[PortableHash]
	public float AutoTargetCrewSafetyDist;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool PreventOverlappingTargets;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AimIncludesEmitterOffset = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowAimAtProhibitedTarget;

	/// <summary>
	/// Gets whether this PartComponentRules is able to draw ad-hoc blueprints.
	/// If not overridden, this will be true if the DrawBlueprint() method is overridden.
	/// </summary>
	public override bool IsBlueprintDrawable => BlueprintArcSprite != null;

	/// <summary>
	/// Gets whether the player can customize where within its coverage arc this turret rests when it has nothing to aim at.
	/// Only turrets that return to a resting rotation and whose arc can have width have a meaningful rest position.
	/// </summary>
	public bool CanEditCustomCoverageRestPosition
	{
		get
		{
			if (CanEditCustomCoverage && AllowCustomCoverageArcEditing && ReturnToCenter)
			{
				return !ForceCustomCoverageWidthZero;
			}
			return false;
		}
	}

	/// <summary>
	/// Reads a TurretWeaponRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected TurretWeaponRules(GenericSerialReader reader)
		: base(reader)
	{
		if (BlueprintArcSprite != null)
		{
			_blueprintArcQuads = CreateArcQuads(BlueprintArcSprite, BlueprintArcSpriteSegments);
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new TurretWeapon(this);
	}

	/// <summary>
	/// Draws this component's blueprints at the specified location.
	/// </summary>
	public override void DrawBlueprint(in DrawBlueprintData data)
	{
		if (!data.IsAtCursor || _blueprintArcQuads == null)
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
	/// Creates the arc quads for the specified arc sprite.
	/// </summary>
	private GraphicsArray<Quad> CreateArcQuads(ISprite sprite, int segments)
	{
		Angle firingArc = ValidArc?.GetValue<IConditionalValueSource<float>>(ValueModificationData.Default) ?? FiringArc.GetValue<IConditionalValueSource<float>>(ValueModificationData.Default);
		Quad[] quads = new Quad[segments];
		for (int i = 0; i < segments; i++)
		{
			Quad quad = new Quad(Vector2.Zero, sprite);
			Angle segmentAngle = (float)firingArc / (float)segments;
			Angle halfArc = (float)firingArc / 2f;
			Angle leftEdgeAngle = (float)segmentAngle * (float)i - (float)halfArc;
			Angle rightEdgeAngle = (float)segmentAngle * (float)(i + 1) - (float)halfArc;
			Vector2 leftEdgeVector = Vector2.FromAngle(leftEdgeAngle);
			Vector2 rightEdgeVector = Vector2.FromAngle(rightEdgeAngle);
			quad.V1.Location = leftEdgeVector * BlueprintArcRadius;
			quad.V2.Location = rightEdgeVector * BlueprintArcRadius;
			quad.V3.Location = Vector3.Zero;
			quad.V4.Location = Vector3.Zero;
			float uvLeftEdge = (float)i / (float)segments;
			float uvRightEdge = (float)(i + 1) / (float)segments;
			ref Vector2 textureUV = ref quad.V1.TextureUV;
			float x = (quad.V3.TextureUV.X = uvLeftEdge);
			textureUV.X = x;
			ref Vector2 textureUV2 = ref quad.V2.TextureUV;
			x = (quad.V4.TextureUV.X = uvRightEdge);
			textureUV2.X = x;
			quads[i] = quad;
		}
		return App.Graphics.CreateGraphicsArray(quads, PerformanceMode.Immutable);
	}
}
