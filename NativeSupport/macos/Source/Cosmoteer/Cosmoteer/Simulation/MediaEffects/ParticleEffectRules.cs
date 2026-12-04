using Cosmoteer.Data;
using Halfling.Particles;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores rules for an in-game particle effect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Particles")]
[TrackMultipleReferences]
internal class ParticleEffectRules : MediaEffectRules
{
	[Serialize(ReadContentOnly = true)]
	public readonly ParticleSystemDef Def = new ParticleSystemDef();

	[Serialize(ReadContentOnly = true)]
	public readonly ParticleEmitterDef EmitterDef = new ParticleEmitterDef();

	[Serialize]
	public ID<MediaEffectBucketsRules> Bucket = GameApp.Rules.EffectBuckets.BucketsInOrder[0];

	[Serialize(Optional = true)]
	public bool UseRealTime;

	/// <summary>
	/// Whether the emitter should be created with 1 accumulated particle emission.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EmitImmediately;

	[Serialize(Optional = true)]
	public ID<MediaEffectBucketsRules>? PenetratingBucket;

	[Serialize(Optional = true)]
	public float MinIntensity;

	[Serialize(Optional = true)]
	public bool IsFancy;

	[Serialize(Optional = true)]
	public bool IsFancyLight;

	[Serialize(Optional = true)]
	public bool IsSimpleLight;

	[Serialize(Optional = true)]
	public bool IsSimple;

	[Serialize(Optional = true)]
	public bool ToggleWithRoofOpacity;

	[Serialize(Optional = true)]
	public ParticleEffectSharing Sharing;

	[Serialize(Optional = true)]
	public bool UnsharedRenderInWorldSpace;

	[Serialize(Optional = true)]
	public bool DontEmitWhenOffScreen = true;

	[Serialize(Optional = true)]
	public float DontEmitWhenOffScreenSizeInflate = 5f;

	[Serialize(Optional = true)]
	public bool UseCustomShapeForOffScreenCheck;

	[Serialize(Optional = true)]
	public float MaxEmissionZoom = float.PositiveInfinity;

	[Serialize(Optional = true)]
	public int MaxParticleCount = int.MaxValue;

	[Serialize(Optional = true)]
	public bool ScaleEmissionWithIntensity;

	[Serialize(Optional = true)]
	public bool ScaleEmissionWithBeamLength;

	[Serialize(Optional = true)]
	public bool ScaleEmissionWithWorldVelocity;

	[Serialize(Optional = true)]
	public bool ScaleEmissionWithPartSize;

	[Serialize(Optional = true)]
	public bool ScaleEmissionWithPartPhysicalSize;

	[Serialize(Optional = true)]
	public bool CaptureBackBuffer;

	[Serialize(Optional = true)]
	public readonly EffectFilter? Filter;

	/// <summary>
	/// Creates a new empty ParticleEffectRules.
	/// </summary>
	public ParticleEffectRules()
	{
	}

	/// <summary>
	/// Creates and adds a MediaEffect component to the specified MultiMediaEffectNode.
	/// </summary>
	public override MediaEffect CreateEffect(MultiMediaEffectNode node, MediaEffectParams parameters)
	{
		ParticleEffect effect = new ParticleEffect(this, parameters);
		effect.Node = node;
		return effect;
	}

	/// <summary>
	/// Gets the MediaEffectBucket to use for this effect depending on the specified flags.
	/// </summary>
	public ID<MediaEffectBucketsRules> GetBucket(MediaEffectParams fxParams)
	{
		if (fxParams.IsPenetrating)
		{
			ID<MediaEffectBucketsRules>? penetratingBucket = PenetratingBucket;
			if (penetratingBucket.HasValue)
			{
				return penetratingBucket.GetValueOrDefault();
			}
		}
		return Bucket;
	}
}
