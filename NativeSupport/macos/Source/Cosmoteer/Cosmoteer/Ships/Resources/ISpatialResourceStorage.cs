using Cosmoteer.Ships.Parts.Resources;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Represents a resource storage that may have a spatial representation.
/// </summary>
internal interface ISpatialResourceStorage : ISpatialResourceStorageContainer, ISimpleResourceStorage, ITypedResourceComponent
{
}
