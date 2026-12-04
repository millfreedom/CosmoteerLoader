using System.ComponentModel;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

/// <summary>
/// Modifies a value based on stored rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class ValueModifier
{
	/// <summary>
	/// The method of value modification.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ValueModificationMode ModificationMode;

	/// <summary>
	/// The minimum resultant value.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float MinValue = float.MinValue;

	/// <summary>
	/// The maximum resultant value.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float MaxValue = float.MaxValue;

	/// <summary>
	/// Returns a value, potentially modified by a buff or status.
	/// </summary>
	public abstract float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data) where TStatus : IConditionalValueSource<float>;

	protected float GetValue(float value, float modifierValue)
	{
		return Mathx.Clamp(ModificationMode switch
		{
			ValueModificationMode.Replace => modifierValue, 
			ValueModificationMode.Add => value + modifierValue, 
			ValueModificationMode.Subtract => value - modifierValue, 
			ValueModificationMode.Multiply => value * modifierValue, 
			ValueModificationMode.Divide => value / modifierValue, 
			ValueModificationMode.Lerp => Mathx.Lerp(MinValue, MaxValue, modifierValue), 
			ValueModificationMode.ReverseLerp => Mathx.Lerp(MaxValue, MinValue, modifierValue), 
			_ => throw new InvalidEnumArgumentException(), 
		}, MinValue, MaxValue);
	}
}
