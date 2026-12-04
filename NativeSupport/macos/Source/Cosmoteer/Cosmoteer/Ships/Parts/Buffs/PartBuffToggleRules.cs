using Cosmoteer.Data;
using Cosmoteer.Ships.Buffs;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// Stores rules for a PartBuffToggle component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BuffToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartBuffToggleRules : PartComponentRules
{
	[PortableHash]
	public BuffType BuffType;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinBuffValue = float.NegativeInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MaxBuffValue = float.PositiveInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Invert;

	[GenericConstructor]
	protected PartBuffToggleRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		ID<BuffType> buffTypeID = reader.ReadFromPath<ID<BuffType>>("BuffType");
		BuffType = GameApp.Rules.Buffs[buffTypeID];
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartBuffToggle(this);
	}
}
