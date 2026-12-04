using Halfling.Gui.Components.Children;

namespace Halfling.Gui.Components.Hierarchy;

/// <summary>
/// Exposes a RaiseToFront method.
/// </summary>
public interface IChildRaiseable
{
	/// <summary>
	/// Raises the specified child to the front of this list so that it
	/// handles user input first and is rendered on top of the other children.
	/// </summary>
	void RaiseToFront(IChildWidget child);
}
