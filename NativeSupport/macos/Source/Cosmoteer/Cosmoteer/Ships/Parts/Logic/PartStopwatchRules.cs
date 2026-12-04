using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a static value part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Stopwatch")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartStopwatchRules : OperationalPartComponentRules
{
	[Serialize]
	public float Max;

	[Serialize(Optional = true)]
	public float TimeScaleMultiplier = 1f;

	[Serialize(Optional = true)]
	public float StartValue;

	[Serialize(Optional = true)]
	public bool ResetOnOperational;

	[Serialize(Optional = true)]
	public bool ResetOnNotOperational;

	[Serialize(Optional = true)]
	public ComponentTriggerReferenceRules? ResetTrigger;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartStopwatch(this);
	}
}
