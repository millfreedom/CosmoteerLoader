using System;
using Halfling.Geometry;

namespace Halfling.Scene2D;

/// <summary>
/// Stores arguments for a BeforeDraw or AfterDraw event.
/// </summary>
public class DrawEventArgs : EventArgs
{
	/// <summary>
	/// Gets the SceneViewport object that was passed to the draw call.
	/// </summary>
	public SceneViewport Viewport { get; }

	/// <summary>
	/// Gets the camera component that was passed to the draw call.
	/// </summary>
	public SceneCamera Camera { get; }

	/// <summary>
	/// Gets the SceneRoot object that was passed to the draw call.
	/// </summary>
	public SceneRoot Root { get; }

	/// <summary>
	/// Gets the viewing rect that was passed to the draw call.
	/// </summary>
	public RotRect ViewRect { get; }

	/// <summary>
	/// Creates a new DrawEventArgs.
	/// </summary>
	public DrawEventArgs(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		Viewport = viewport;
		Camera = camera;
		Root = root;
		ViewRect = viewRect;
	}
}
