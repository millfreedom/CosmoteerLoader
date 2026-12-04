using Cosmoteer.Data;
using Cosmoteer.Ships.Buffs;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules describing how a BuffMultiProxyHandler should search for components to proxy.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class BuffMultiProxyRules
{
	[PortableHash]
	public BuffType[]? IncomingBuffTypes;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>[]? OutgoingBuffProviders;

	[PortableHash]
	public ID<PartComponentRules>[] ComponentIDs;

	[GenericConstructor]
	public BuffMultiProxyRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		if (reader.TryReadFromPath<ID<PartComponentRules>>("ComponentID", out var componentID))
		{
			ComponentIDs = new ID<PartComponentRules>[1] { componentID };
		}
		else
		{
			if (!reader.TryReadFromPath<ID<PartComponentRules>[]>("ComponentIDs", out var componentIDs))
			{
				throw new DeserializeException("ViaBuffs must specify either ComponentID or ComponentIDs.");
			}
			ComponentIDs = componentIDs;
		}
		if (reader.TryReadFromPath<ID<BuffType>[]>("IncomingBuffTypes", out var buffTypeIDs))
		{
			IncomingBuffTypes = new BuffType[buffTypeIDs.Length];
			for (int i = 0; i < buffTypeIDs.Length; i++)
			{
				IncomingBuffTypes[i] = GameApp.Rules.Buffs[buffTypeIDs[i]];
			}
		}
	}
}
