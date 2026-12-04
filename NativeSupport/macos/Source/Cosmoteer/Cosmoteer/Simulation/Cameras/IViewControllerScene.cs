using Cosmoteer.Game;
using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// The interface that must be implemented by a scene that has a ViewController.
/// </summary>
internal interface IViewControllerScene
{
	/// <summary>
	/// Gets the GameRoot that contains this scene.
	/// </summary>
	GameRoot? Game { get; }

	/// <summary>
	/// Gets the world-relative mouse location.
	/// </summary>
	Vector2 WorldMouseLoc { get; }

	/// <summary>
	/// Gets the viewport for this scene.
	/// </summary>
	SceneViewport Viewport { get; }

	/// <summary>
	/// Gets the volume at which the zoom sound should be played.
	/// </summary>
	float ZoomSoundVolume { get; }

	/// <summary>
	/// Clamps the specified world-relative view location to within reasonable boundaries.
	/// </summary>
	Vector2 ClampWorldViewLoc(Vector2 worldLoc);
}
