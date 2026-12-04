using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Ships.Parts.Resources;

namespace Cosmoteer.Ships.Resources;

internal static class ManagedResourceComponentExtensions
{
	public static bool IsStorage(this IManagedResourceComponent component, [NotNullWhen(true)] out ISimpleResourceStorage? storage)
	{
		return component.IsT<ISimpleResourceStorage>(out storage);
	}

	public static bool IsSpatial(this IManagedResourceComponent component, [NotNullWhen(true)] out ISpatialResourceStorageContainer? spatialComponent)
	{
		return component.IsT<ISpatialResourceStorageContainer>(out spatialComponent);
	}

	public static bool IsSpatialStorage(this IManagedResourceComponent component, [NotNullWhen(true)] out ISpatialResourceStorage? spatialStorage)
	{
		return component.IsT<ISpatialResourceStorage>(out spatialStorage);
	}

	public static bool IsComposite(this IManagedResourceComponent component, [NotNullWhen(true)] out ICompositeResourceStorageContainer? composite)
	{
		return component.IsT<ICompositeResourceStorageContainer>(out composite);
	}

	private static bool IsT<T>(this IManagedResourceComponent component, [NotNullWhen(true)] out T? componentT) where T : class
	{
		return (componentT = component as T) != null;
	}
}
