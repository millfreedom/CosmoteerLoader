namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Contains a method that is called before the ship is rendered to refresh this object's render geometry.
/// </summary>
internal interface IGeometryRefreshable
{
	/// <summary>
	/// Will be called before the ship is rendered to refresh this object's render geometry.
	/// </summary>
	void RefreshGeometry(Ship callingShip);
}
