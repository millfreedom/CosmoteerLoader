using System;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Halfling.Application.Bases;

/// <summary>
/// Extends GenericApp to contain and manage a SceneRoot, camera, and Viewport.
/// </summary>
public abstract class GenericAppWithScene : GenericApp
{
	/// <summary>
	/// Gets the scene's SceneRoot object.
	/// </summary>
	public SceneRoot Root { get; protected set; }

	/// <summary>
	/// Gets the camera component that controls what in the scene can be seen.
	/// </summary>
	public SceneCamera Camera { get; protected set; }

	/// <summary>
	/// Gets the Viewport into the scene.
	/// </summary>
	public SceneViewport Viewport { get; protected set; }

	/// <summary>
	/// Creates the GenericAppWithScene instance.
	/// </summary>
	protected GenericAppWithScene()
	{
		Root = new SceneRoot(GetRootName(), GetFixedUpdateInterval());
		SceneNode cameraNode = new SceneNode("Camera")
		{
			Components = { (SceneComponent)(Camera = new SceneCamera()) }
		};
		Root.Children.Add(cameraNode);
		Viewport = new SceneViewport(null, Camera);
	}

	/// <summary>
	/// Returns the name of the SceneRoot node.
	/// The default is "unnamed root".
	/// </summary>
	protected virtual string GetRootName()
	{
		return "unnamed root";
	}

	/// <summary>
	/// Returns the interval between fixed update events.
	/// </summary>
	protected virtual Time GetFixedUpdateInterval()
	{
		return 0.016666f;
	}

	/// <summary>
	/// Called when the application should handle user input.
	/// </summary>
	/// <param name="inputParent">Invoke this delegate to call the parent state's Input method.</param>
	protected override void Input(Action inputParent)
	{
		Viewport.Input();
	}

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	protected override void Draw(Action drawParent)
	{
		Viewport.Draw();
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		Root.Update();
	}
}
