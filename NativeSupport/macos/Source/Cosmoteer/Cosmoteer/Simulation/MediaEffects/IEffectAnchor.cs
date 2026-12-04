using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Contains members required by an object to which media effects can be anchored.
/// </summary>
internal interface IEffectAnchor
{
	/// <summary>
	/// Gets the roof opacity that should be passed via the effect's parameters, or null if it shouldn't be passed.
	/// </summary>
	float? RoofOpacity { get; }

	/// <summary>
	/// Gets the intensity dampen factor that should be passed via the effect's parameters.
	/// </summary>
	float IntensityDampenFactor { get; }

	/// <summary>
	/// Returns whether this object exists within the specified scene.
	/// </summary>
	bool ExistsInScene(SceneRoot root);

	/// <summary>
	/// Returns the world-relative location at which effects with the specified offset should appear.
	/// </summary>
	Vector2 GetWorldLocation(Vector2 locOffset);

	/// <summary>
	/// Returns the world-relative rotation at which effects with the specified offset should appear.
	/// </summary>
	Direction GetWorldRotation(Angle rotOffset);

	/// <summary>
	/// Returns the world-relative linear velocity of this object at the specified world-relative point.
	/// </summary>
	Vector2 GetLinearVelocityFromWorldPoint(Vector2 worldPoint);
}
