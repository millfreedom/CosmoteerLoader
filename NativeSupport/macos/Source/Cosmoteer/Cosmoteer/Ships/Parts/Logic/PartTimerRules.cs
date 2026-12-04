using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part timer component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Timer")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartTimerRules : OperationalPartComponentRules
{
	/// <summary>
	/// Exposes whether the timer is currently counting down.
	/// </summary>
	public static ID<IComponentToggleProvider> IsRunningID = new ID<IComponentToggleProvider>("IsRunning");

	[Serialize]
	[PortableHash]
	public ModifiableTime Duration;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AutoStart;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Repeats;

	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules? StartTrigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules? StopTrigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules? ResetTrigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat? DurationAfterResetTrigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool TriggerWhenStarted;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool StartExpired;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InvertToggle;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartTimer(this);
	}
}
