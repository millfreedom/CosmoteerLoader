using Halfling.Scene2D;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// An interface that must be implemented by an object that renders the background.
/// </summary>
internal interface IBackgroundScene
{
	/// <summary>
	/// Gets or sets the opacity of the background dimming overlay.
	/// </summary>
	float BackgroundDimOpacity { get; }

	/// <summary>
	/// Gets the node to which the scene camera is attached.
	/// </summary>
	SceneNode CameraNode { get; }

	/// <summary>
	/// Gets the minimum scale of the camera.
	/// </summary>
	float MinCameraScale { get; }

	/// <summary>
	/// Gets whether the game is currently rendering the miniview as opposed to the main view.
	/// </summary>
	bool IsRenderingMiniview { get; }
}
