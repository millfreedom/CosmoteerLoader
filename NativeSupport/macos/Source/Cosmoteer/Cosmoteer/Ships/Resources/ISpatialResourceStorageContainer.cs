using System.Diagnostics.CodeAnalysis;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Represents an object that can be queried for <see cref="T:Cosmoteer.Ships.Resources.ISpatialResourceStorage" /> objects at specific locations. 
/// </summary>
internal interface ISpatialResourceStorageContainer
{
	Rect? UIRect { get; }

	bool TryGetStorageAt(Vector2 shipPoint, [NotNullWhen(true)] out ISpatialResourceStorage? storage);
}
