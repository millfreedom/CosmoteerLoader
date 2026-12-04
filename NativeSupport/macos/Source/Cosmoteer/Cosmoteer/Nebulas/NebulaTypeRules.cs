using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Nebulas;

/// <summary>
/// Stores the rules for a particular type of nebula.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class NebulaTypeRules
{
	[Serialize]
	[PortableHash]
	public ID<NebulaTypeRules> ID;

	[Serialize(Optional = true)]
	public KeyString? ToolTipKey;

	[Serialize(Optional = true)]
	public ISprite? HudIcon;

	[Serialize(Optional = true)]
	public ISprite? HudHiddenIcon;

	[Serialize(Optional = true)]
	public string? HudTextKey;

	[Serialize(Optional = true)]
	[PortableHash]
	public float DefaultLogicalFeather;

	[Serialize(Optional = true)]
	public Range<float> DefaultVisualFeather;

	[Serialize(Optional = true)]
	public Range<float> DefaultVisualFeatherOverZoom = 1f;

	[Serialize(Optional = true)]
	public float DefaultVisualFeatherOverZoomExponent = 1f;

	[Serialize]
	public int SharpCurveEdges;

	[Serialize]
	public int DullCurveEdges;

	[Serialize(Optional = true)]
	[PortableHash]
	public float SightRangeFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float RadarRangeFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? HidesToOutsideObserversThreshold;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? HidesRadarToOutsideObserversThreshold;

	[Serialize(Optional = true)]
	[PortableHash]
	public float LinearDampingFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float AngularDampingFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public NebulaActiveEffectRules[]? ActiveEffects;

	[Serialize(Optional = true)]
	[PortableHash]
	public NebulaBuffRules[]? Buffs;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? ProhibitFtlJumpInThreshold;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? ProhibitFtlJumpOutThreshold;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? DefaultAvoidDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AIShouldAvoid;

	[Serialize(Optional = true)]
	[PortableHash]
	public float PathfindTravelCost = 1f;

	[Serialize(Optional = true)]
	public float LodBias = 1f;

	[Serialize(Optional = true)]
	public IMaterial? MaterialLow;

	[Serialize(Optional = true)]
	public IMaterial? DiffuseMaterialLow;

	[Serialize(Optional = true)]
	public IMaterial? NormalsMaterialLow;

	[Serialize(Optional = true)]
	public IMaterial? SimpleMaterialLow;

	[Serialize(Optional = true)]
	public IMaterial? MaterialMiddle;

	[Serialize(Optional = true)]
	public IMaterial? DiffuseMaterialMiddle;

	[Serialize(Optional = true)]
	public IMaterial? NormalsMaterialMiddle;

	[Serialize(Optional = true)]
	public IMaterial? SimpleMaterialMiddle;

	[Serialize(Optional = true)]
	public IMaterial? MaterialHigh;

	[Serialize(Optional = true)]
	public IMaterial? DiffuseMaterialHigh;

	[Serialize(Optional = true)]
	public IMaterial? NormalsMaterialHigh;

	[Serialize(Optional = true)]
	public IMaterial? SimpleMaterialHigh;

	[Serialize(Optional = true)]
	public IMaterial? MaterialMinimap;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? AmbientMediaEffects;

	/// <summary>
	/// Reads a NebulaTypeRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected NebulaTypeRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		Dictionary<ID<NebulaTypeRules>, NebulaTypeRules> rulesById = SerialState.CurrentOperation.GetCustomObject<Dictionary<ID<NebulaTypeRules>, NebulaTypeRules>>();
		lock (rulesById)
		{
			rulesById.Add(ID, this);
		}
	}

	/// <summary>
	/// Returns the default distance to use for the specified feather type.
	/// </summary>
	public float GetDefaultFeatherDistance(NebulaFeatherType featherType)
	{
		return featherType switch
		{
			NebulaFeatherType.LogicalFeather => DefaultLogicalFeather, 
			NebulaFeatherType.AvoidDistance => DefaultAvoidDistance ?? DefaultLogicalFeather, 
			_ => throw new ArgumentOutOfRangeException("featherType", featherType, null), 
		};
	}
}
