namespace Halfling.ObjectText;

/// <summary>
/// Extends the IOTNode interface with additional internal methods.
/// </summary>
internal interface IOTNodeEx : IOTNode
{
	/// <summary>
	/// Sets the parent of this node.
	/// </summary>
	void SetParent(OTParentNode? parent);
}
