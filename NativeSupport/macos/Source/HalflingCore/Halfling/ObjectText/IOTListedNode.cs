namespace Halfling.ObjectText;

/// <summary>
/// Exposes methods belonging to a OTNode contained in a list.
/// </summary>
public interface IOTListedNode : IOTNode
{
	/// <summary>
	/// Gets the parent OTListNode of this OTNode.
	/// </summary>
	new OTListNode? Parent { get; }
}
