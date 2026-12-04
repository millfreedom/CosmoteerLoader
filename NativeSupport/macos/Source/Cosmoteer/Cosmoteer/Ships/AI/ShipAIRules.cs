using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI;

/// <summary>
/// The base class for rules governing ship AIs.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class ShipAIRules
{
	[Serialize(Optional = true)]
	public KeyString? NameKey;

	[Serialize]
	[PortableHash]
	public Range<Time> UpdateInterval;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsAvailableInCreativeMode;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsCreativeModeDefault;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsAvailableInMultiplayer;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsMultiplayerDefault;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly List<AIStrategyModuleRules> StrategyModules = new List<AIStrategyModuleRules>();

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly List<AITacticsModuleRules> TacticsModules = new List<AITacticsModuleRules>();

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly List<AITargetingModuleRules> TargetingModules = new List<AITargetingModuleRules>();

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly List<AICommsModuleRules> CommsModules = new List<AICommsModuleRules>();

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly List<AIStasisModuleRules> StasisModules = new List<AIStasisModuleRules>();

	public ID<ShipAIRules> ID;

	/// <summary>
	/// Reads a new ShipAIRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected ShipAIRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		ID = (ID<ShipAIRules>)SerialState.CurrentOperation.GetCustomObject("Key");
	}
}
