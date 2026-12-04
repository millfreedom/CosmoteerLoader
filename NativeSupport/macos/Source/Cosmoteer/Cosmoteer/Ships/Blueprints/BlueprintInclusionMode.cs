using Halfling.Serialization;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Defines when a component's blueprint variant should be included in the <see cref="T:Cosmoteer.Ships.Blueprints.BlueprintPart" />.
/// </summary>
public enum BlueprintInclusionMode
{
	/// <summary>
	/// Never create the blueprint component.
	/// </summary>
	[Serialize(AlternateAliases = new string[] { "false" })]
	None,
	/// <summary>
	/// Create the blueprint component for any non-lightweight blueprint updates.
	/// </summary>
	[Serialize(AlternateAliases = new string[] { "true" })]
	Normal,
	/// <summary>
	/// Create the blueprint component for any blueprint updates, including lightweight validity checks.
	/// </summary>
	All
}
