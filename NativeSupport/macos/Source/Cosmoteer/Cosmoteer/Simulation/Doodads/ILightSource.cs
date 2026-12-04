using Halfling.Geometry;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Exposes the location of a light source in the scene.
/// </summary>
internal interface ILightSource
{
	/// <summary>
	/// Gets the location of the light source.
	/// </summary>
	Vector3 LightSource { get; }
}
