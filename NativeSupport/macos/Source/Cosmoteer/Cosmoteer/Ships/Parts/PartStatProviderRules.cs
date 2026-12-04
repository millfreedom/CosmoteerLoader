using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Logic.Values;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.PartStatProvider" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartStatProvider" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "StatProvider")]
internal class PartStatProviderRules : OperationalPartComponentRules
{
	[Serialize]
	public ID<PartStatRules> Stat;

	[Serialize]
	public ID<PartComponentRules> ValueFrom;

	public override PartComponent CreateComponent()
	{
		return new PartStatProvider(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartStatProvider(this);
	}
}
