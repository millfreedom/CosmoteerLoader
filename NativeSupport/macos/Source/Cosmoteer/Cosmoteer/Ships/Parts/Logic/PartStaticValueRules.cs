using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Logic.Values;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a static value part component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "StaticValue")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartStaticValueRules : PartComponentRules
{
	[Serialize]
	public float Value;

	public override bool IncludeInLightweightBlueprintUpdates => true;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartStaticValue(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartStaticValue(this);
	}
}
