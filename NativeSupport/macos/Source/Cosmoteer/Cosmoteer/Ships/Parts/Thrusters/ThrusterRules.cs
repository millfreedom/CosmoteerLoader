using System.Collections.Generic;
using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Thrusters;

/// <summary>
/// Stores rules for a thruster part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Thruster")]
[ReflectivePortableHashing(Explicit = true)]
internal class ThrusterRules : OperationalChainablePartComponentRules
{
	/// <summary>
	/// Stores the fuel usage for a particular fuel source.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class FuelUsageRules
	{
		[Serialize]
		[PortableHash]
		public ID<PartComponentRules> FuelStorage;

		[Serialize]
		[PortableHash]
		public ModifiableFloat FuelUsagePerSecond;
	}

	[Serialize]
	[PortableHash]
	public ModifiableFloat Force;

	[Serialize]
	[PortableHash]
	public ModifiableFloat MinActivation;

	[Serialize]
	[PortableHash]
	public ModifiableFloat MaxActivation;

	[Serialize]
	[PortableHash]
	public ModifiableFloat MinUncommandedActivation;

	[Serialize]
	[PortableHash]
	public ModifiableFloat MaxUncommandedActivation;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime ActivationIncreaseTime = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime ActivationDecreaseTime = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime ActivationRecoveryTime = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? SoftOperationalToggle;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public List<FuelUsageRules> FuelUsage = new List<FuelUsageRules>();

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ValueOutputFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowAutoFire = true;

	/// <summary>
	/// Reads a ThrusterRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected ThrusterRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (reader.TryReadFromPath<ID<PartComponentRules>>("FuelStorage", out var fuelStorage))
		{
			FuelUsage.Add(new FuelUsageRules
			{
				FuelStorage = fuelStorage,
				FuelUsagePerSecond = reader.ReadFromPath<ModifiableFloat>("FuelUsagePerSecond")
			});
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new Thruster(this);
	}
}
