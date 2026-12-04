namespace Halfling.Scene2D;

/// <summary>
/// Stores data for an event about a SceneRoot.
/// </summary>
public class RootEventArgs : NodeEventArgs
{
	/// <summary>
	/// Gets the SceneRoot that is the object of the event.
	/// </summary>
	public SceneRoot Root => (SceneRoot)Node;

	/// <summary>
	/// Creates a new RootEventArgs.
	/// </summary>
	public RootEventArgs(SceneRoot root)
		: base(root)
	{
	}
}
