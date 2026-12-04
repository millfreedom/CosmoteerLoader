using Cosmoteer.Data;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for PartTransformLerp.cs
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ValueTween")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartValueTweenRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules>? IsOnToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public float OffValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public float OnValue = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? StartingValue;

	[Serialize]
	[PortableHash]
	public float OnTweenDuration;

	[Serialize]
	[PortableHash]
	public float OffTweenDuration;

	public float OnTimeScaleMultiplier;

	public float OffTimeScaleMultiplier;

	/// <summary>
	/// Deserializes a PartValueTweenRules from the specified ObjectText node.
	/// </summary>
	[ObjectTextConstructor]
	private PartValueTweenRules(ObjectTextSerializer s, IOTNode node)
	{
		s.ReflectiveRead(node, this);
		OnTimeScaleMultiplier = (OnValue - OffValue) / OnTweenDuration;
		OffTimeScaleMultiplier = (OffValue - OnValue) / OffTweenDuration;
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartValueTween(this);
	}
}
