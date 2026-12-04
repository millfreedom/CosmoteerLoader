using Cosmoteer.Ships.Resources;

namespace Cosmoteer.Ships.Parts.Resources;

internal interface IManagedResourceComponent : ITypedResourceComponent, IPartComponent<Part>
{
	/// <summary>
	/// Whether the component is able to act as a manual resource supplier.
	/// This value must not change after object initialization.
	/// </summary>
	bool IsManualResourceSupplier { get; }

	/// <summary>
	/// Whether automatic supplying is currently enabled for this component, or null if it's not supported.
	/// </summary>
	bool? IsAutomaticSupplyEnabled { get; }

	/// <summary>
	/// Whether the component wraps other, independent storages.
	/// </summary>
	bool IsWrapperStorage { get; }

	/// <summary>
	/// Describes the flexibility of the component's resource type.
	/// </summary>
	ResourceTypeFlexibility ResourceFlexibility { get; }

	/// <summary>
	/// Whether the component's preferred resource type should always be shown when drawing its overlays.
	/// </summary>
	bool AlwaysShowPreferredType { get; }
}
