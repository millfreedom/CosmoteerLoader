using System;

namespace Halfling.Scene2D;

/// <summary>
/// Stores arguments for a BeforeUpdate or AfterUpdate event.
/// </summary>
public class UpdateEventArgs : EventArgs
{
	/// <summary>
	/// Gets the SceneRoot object that was passed to the update call.
	/// </summary>
	public SceneRoot Root { get; }

	/// <summary>
	/// Creates a new UpdateEventArgs.
	/// </summary>
	public UpdateEventArgs(SceneRoot root)
	{
		Root = root;
	}
}
