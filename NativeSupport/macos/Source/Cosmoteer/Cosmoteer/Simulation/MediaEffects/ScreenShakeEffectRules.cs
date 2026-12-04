using Cosmoteer.Ships;
using Halfling;
using Halfling.Performance;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores rules for an in-game screen shake effect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ScreenShake")]
internal class ScreenShakeEffectRules : MediaEffectRules
{
	[Serialize(Optional = true)]
	public ModifiableFloat ShakeAmount = 1f;

	[Serialize(Optional = true)]
	public ModifiableTime Duration = 1f;

	[Serialize(Optional = true)]
	public ModifiableFloat DurationFalloff = 1f;

	[Serialize(Optional = true)]
	public float MaxDistance = float.MaxValue;

	[Serialize(Optional = true)]
	public float MinDistance = float.MaxValue;

	[Serialize(Optional = true)]
	public float DistanceFalloff = 1f;

	[Serialize(Optional = true)]
	public readonly EffectFilter? Filter;

	public readonly FloatLookupTable DistanceLookupTable;

	/// <summary>
	/// Reads a ScreenShakeEffectRules from a GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private ScreenShakeEffectRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		DistanceLookupTable = new FloatLookupTable(MinDistance, MaxDistance, 100, (float t) => Mathx.Pow(1f - t, DistanceFalloff));
	}

	/// <summary>
	/// Creates and adds a MediaEffect component to the specified MultiMediaEffectNode.
	/// </summary>
	public override MediaEffect CreateEffect(MultiMediaEffectNode node, MediaEffectParams parameters)
	{
		ScreenShakeEffect effect = new ScreenShakeEffect(this, parameters);
		effect.Node = node;
		return effect;
	}
}
