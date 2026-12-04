namespace Halfling.ObjectText;

/// <summary>
/// Extends the IOTListedNode and IOTNodeEx interface with additional internal members.
/// </summary>
internal interface IOTListedNodeEx : IOTListedNode, IOTNode, IOTNodeEx
{
	/// <summary>
	/// Gets or sets whether this OTNode has a terminating comma or semicolon.
	/// </summary>
	bool HasTerminator { get; set; }
}
