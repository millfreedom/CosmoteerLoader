namespace Halfling.ObjectText;

/// <summary>
/// Extends the IOTGroupedNode and IOTNodeEx interfaces with additional internal members.
/// </summary>
internal interface IOTGroupedNodeEx : IOTGroupedNode, IOTNode, IOTNodeEx
{
	/// <summary>
	/// Gets or sets whether this OTNode has a terminating semicolon or comma.
	/// </summary>
	bool HasTerminator { get; set; }
}
