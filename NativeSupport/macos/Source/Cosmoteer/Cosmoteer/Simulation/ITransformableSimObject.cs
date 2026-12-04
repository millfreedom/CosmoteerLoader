using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Simulation;

/// <summary>
/// Exposes methods and properties that allow a SimObject to be moved, rotated, and scaled with the selection tool.
/// </summary>
internal interface ITransformableSimObject : ISelectableSimObject
{
	/// <summary>
	/// Gets the world-relative center of this object.
	/// </summary>
	Vector2 WorldCenter { get; }

	/// <summary>
	/// Gets the world-relative rotation of this object.
	/// </summary>
	Direction WorldRotation { get; }

	/// <summary>
	/// Gets the world-relative scale of this object.
	/// </summary>
	float WorldScale { get; }

	/// <summary>
	/// Gets the minimum world-relative scale of this object.
	/// </summary>
	float MinWorldScale => 0f;

	/// <summary>
	/// Gets the maximum world-relative scale of this object.
	/// </summary>
	float MaxWorldScale => float.MaxValue;

	/// <summary>
	/// Gets whether this object can be moved.
	/// </summary>
	bool CanMove => true;

	/// <summary>
	/// Gets whether this object can be rotated.
	/// </summary>
	bool CanRotate => true;

	/// <summary>
	/// Gets whether this object can be scaled.
	/// </summary>
	bool CanScale => true;

	/// <summary>
	/// Outputs the local center, rotation, and scale given the specified world-relative center, rotation, and scale.
	/// Use the local coordinates when calling SetLocalTransform().
	/// </summary>
	void GetLocalTransform(Vector2 worldCenter, Direction worldRot, float worldScale, out Vector2 localCenter, out Direction localRot, out float localScale)
	{
		localCenter = worldCenter;
		localRot = worldRot;
		localScale = worldScale;
	}

	/// <summary>
	/// Attempts to set this object's local center, rotation, and scale. Use GetLocalTransform() to convert world coordinates to local coordinates.
	/// </summary>
	/// <returns>Whether the transform was successful.</returns>
	bool SetLocalTransform(Vector2 localCenter, Direction localRot, float localScale);

	/// <summary>
	/// Draws a "ghost" of this object at the specified location and rotation.
	/// </summary>
	void DrawGhost(Vector2 worldCenter, Direction worldRot, float worldScale, Color color);
}
