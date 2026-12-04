using System;
using Halfling.Geometry;

namespace Halfling.Scene2D;

/// <summary>
/// Stores data for a BeforeInput or AfterInput event.
/// </summary>
public class InputEventArgs : EventArgs
{
	/// <summary>
	/// Gets the world-relative mouse cursor location.
	/// </summary>
	public Vector2 WorldMouseLocation { get; }

	/// <summary>
	/// Gets the SceneViewport object that was passed to the input call.
	/// </summary>
	public SceneViewport Viewport { get; }

	/// <summary>
	/// Gets the SceneRoot object that was passed to the input call.
	/// </summary>
	public SceneRoot Root { get; }

	/// <summary>
	/// Creates a new InputEventArgs.
	/// </summary>
	public InputEventArgs(Vector2 worldMouseLoc, SceneViewport viewport, SceneRoot root)
	{
		WorldMouseLocation = worldMouseLoc;
		Viewport = viewport;
		Root = root;
	}
}
