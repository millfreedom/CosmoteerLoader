using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Stores rules for a multi-resource component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MultiResourceStorage")]
[ReflectivePortableHashing(Explicit = true)]
internal class MultiResourceStorageRules : BaseResourceStorageRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>[]? ResourceStorages;

	[Serialize(Optional = true)]
	[PortableHash]
	public BuffMultiProxyRules? ViaBuffs;

	[Serialize(Optional = true)]
	[PortableHash]
	public MultiResourceStorageMode AddMode;

	[Serialize(Optional = true)]
	[PortableHash]
	public MultiResourceStorageMode RemoveMode = MultiResourceStorageMode.InReverseOrder;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool CycleStorageOnAdd;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool CycleStorageOnRemove;

	[Serialize(Optional = true)]
	public int LimitMaxResources = int.MaxValue;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new MultiResourceStorage(this);
	}
}
