using System.Collections.Generic;
using Cosmoteer.Data;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Nebulas;

/// <summary>
/// Stores rules that apply to all nebula types.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class NebulaRules
{
	[Serialize]
	[PortableHash]
	public float DefaultTriangleSize;

	[Serialize]
	[PortableHash]
	public IntVector2 RegionSize;

	[Serialize]
	[PortableHash]
	public int MaxPathfindIterations;

	[Serialize]
	[PortableHash]
	public int MaxStasisPathfindsPerTick;

	[Serialize]
	public float MinToolTipZoom;

	[Serialize]
	[PortableHash]
	public HashSet<ID<NebulaTypeRules>> StasisIgnoredNebulaTypes;

	[Serialize]
	[PortableHash]
	public NebulaTypeRules[] NebulaTypes;

	/// <summary>
	/// The largest DefaultAvoidDistance value of all nebula types.
	/// </summary>
	public float MaxDefaultAvoidDistance { get; }

	/// <summary>
	/// Reads the NebulaRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public NebulaRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		NebulaTypeRules[] nebulaTypes = NebulaTypes;
		foreach (NebulaTypeRules type in nebulaTypes)
		{
			float? defaultAvoidDistance = type.DefaultAvoidDistance;
			if (defaultAvoidDistance.HasValue)
			{
				float avoidDist = defaultAvoidDistance.GetValueOrDefault();
				MaxDefaultAvoidDistance = Mathx.Max(MaxDefaultAvoidDistance, avoidDist);
			}
		}
	}
}
