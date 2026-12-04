using Halfling;
using Halfling.Performance;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores rules for dynamically applying a frequency filter to an audio effect.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class DynamicFilterRules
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
	public DynamicFilterParams? Filter;

	public readonly FloatLookupTable DistanceLookupTable;

	public readonly FloatLookupTable ZoomLookupTable;

	/// <summary>
	/// Reads a DynamicFilterRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected DynamicFilterRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		DistanceLookupTable = new FloatLookupTable(MinDistance, MaxDistance, 100, (float t) => Mathx.Pow(1f - t, DistanceFalloff));
		ZoomLookupTable = new FloatLookupTable(MinZoom, MaxZoom, 100, (float t) => Mathx.Pow(1f - t, ZoomFalloff));
	}
}
