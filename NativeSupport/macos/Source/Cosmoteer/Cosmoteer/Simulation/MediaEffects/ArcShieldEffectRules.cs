using Cosmoteer.Data;
using Cosmoteer.Ships;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores rules for an effect that displays a curved arc shield.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ArcShield")]
internal class ArcShieldEffectRules : MediaEffectRules
{
	[Serialize(Optional = true)]
	public float FadeInTime;

	[Serialize(Optional = true)]
	public float HoldTime;

	[Serialize(Optional = true)]
	public float FadeOutTime;

	[Serialize(Optional = true)]
	public Color FadeFromColor = Color.TransparentWhite;

	[Serialize(Optional = true)]
	public Color FadeToColor = Color.TransparentWhite;

	[Serialize(Optional = true)]
	public float FadeFromScale = 1f;

	[Serialize(Optional = true)]
	public float FadeToScale = 1f;

	[Serialize]
	public ModifiableFloat Radius;

	[Serialize]
	public ModifiableAngle Arc;

	[Serialize(Optional = true)]
	public bool ArcAngleAffectsUVs;

	[Serialize(Optional = true)]
	public float UPerNinetyDegrees = 1f;

	[Serialize]
	public Sprite ArcSprite;

	[Serialize]
	public int ArcSpriteSegments;

	[Serialize]
	public ID<MediaEffectBucketsRules> Bucket;

	/// <summary>
	/// Creates and adds a MediaEffect component to the specified MultiMediaEffectNode.
	/// </summary>
	public override MediaEffect CreateEffect(MultiMediaEffectNode node, MediaEffectParams parameters)
	{
		ArcShieldEffect effect = new ArcShieldEffect(this, parameters);
		effect.Node = node;
		return effect;
	}
}
