using Cosmoteer.Ships;
using Halfling;
using Halfling.Performance;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores rules for dynamically adjusting the volume of an audio effect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class DynamicVolumeRules
{
	[Serialize(Optional = true)]
	public float MaxDistance = float.MaxValue;

	[Serialize(Optional = true)]
	public float MinDistance = float.MaxValue;

	[Serialize(Optional = true)]
	public float DistanceFalloff = 1f;

	[Serialize(Optional = true)]
	public bool UseCustomShapeForDistance;

	[Serialize(Optional = true)]
	public float MaxZoom = float.MaxValue;

	[Serialize(Optional = true)]
	public float MinZoom = float.MaxValue;

	[Serialize(Optional = true)]
	public float ZoomFalloff = 2f;

	[Serialize(Optional = true)]
	public bool PlayAtZeroVolume;

	[Serialize(Optional = true)]
	public ModifiableFloat ExteriorVolume = 1f;

	public readonly FloatLookupTable DistanceLookupTable;

	public readonly FloatLookupTable ZoomLookupTable;

	/// <summary>
	/// Reads a DynamicVolumeRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected DynamicVolumeRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		DistanceLookupTable = new FloatLookupTable(MinDistance, MaxDistance, 100, (float t) => Mathx.Pow(1f - t, DistanceFalloff));
		ZoomLookupTable = new FloatLookupTable(MinZoom, MaxZoom, 100, (float t) => Mathx.Pow(1f - t, ZoomFalloff));
	}
}
