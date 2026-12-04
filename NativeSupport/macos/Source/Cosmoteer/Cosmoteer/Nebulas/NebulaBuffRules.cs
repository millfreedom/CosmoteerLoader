using Cosmoteer.Data;
using Cosmoteer.Ships.Buffs;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Nebulas;

/// <summary>s
/// Stores rules and acts as an IBuffProvider for a buff provided by a nebula.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class NebulaBuffRules
{
	[Serialize(Alias = "BuffType")]
	[PortableHash]
	public ID<BuffType> BuffTypeID;

	public BuffType BuffType;

	[Serialize]
	[PortableHash]
	public float BuffAmount;

	/// <summary>
	/// Reads a NebulaBuffRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected NebulaBuffRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		BuffType = GameApp.Rules.Buffs[BuffTypeID];
	}
}
