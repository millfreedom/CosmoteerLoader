namespace Cosmoteer.Ships.Parts.Resources;

public enum ResourceTypeFlexibility
{
	/// <summary>
	/// The component's resource type is inflexible and cannot change.
	/// </summary>
	None,
	/// <summary>
	/// The component's resource type is flexible and can change.
	/// </summary>
	Flexible,
	/// <summary>
	/// The component contains other storages that are <see cref="F:Cosmoteer.Ships.Parts.Resources.ResourceTypeFlexibility.Flexible" />.
	/// </summary>
	ContainsFlexible
}
