using System;
using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation;

/// <summary>
/// A scene component that calls a custom callback during a specific draw bucket.
/// </summary>
internal class CustomDrawProxy : SceneComponent
{
	private readonly DrawCallback _callback;

	/// <summary>
	/// Gets or sets whether this component will be rendered by the SceneRoot.
	/// </summary>
	public new bool RenderingEnabled
	{
		get
		{
			return base.RenderingEnabled;
		}
		set
		{
			base.RenderingEnabled = value;
		}
	}

	/// <summary>
	/// Creates a new CustomDrawProxy that calls the specified callback method when doing a draw for the specified bucket.
	/// </summary>
	public CustomDrawProxy(int bucket, DrawCallback callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		RenderBucket = bucket;
		_callback = callback;
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		_callback(viewport, camera, root, viewRect);
	}
}
