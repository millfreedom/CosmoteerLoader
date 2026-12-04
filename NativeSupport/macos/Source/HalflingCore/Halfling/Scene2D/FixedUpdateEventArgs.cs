using System;
using Halfling.Timing;

namespace Halfling.Scene2D;

/// <summary>
/// Stores arguments for a BeforeFixedUpdate or AfterFixedUpdate event.
/// </summary>
public class FixedUpdateEventArgs : EventArgs
{
	/// <summary>
	/// Gets the FixedUpdater that was passed to the fixed update call.
	/// </summary>
	public FixedUpdater FixedUpdater { get; }

	/// <summary>
	/// Gets the SceneRoot object that was passed to the fixed update call.
	/// </summary>
	public SceneRoot Root { get; }

	/// <summary>
	/// Creates a new FixedUpdateEventArgs.
	/// </summary>
	public FixedUpdateEventArgs(FixedUpdater fixedUpdater, SceneRoot root)
	{
		FixedUpdater = fixedUpdater;
		Root = root;
	}
}
