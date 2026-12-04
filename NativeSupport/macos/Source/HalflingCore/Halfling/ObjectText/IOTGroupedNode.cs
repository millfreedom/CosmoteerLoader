using System;

namespace Halfling.ObjectText;

/// <summary>
/// Exposes methods belonging to a OTNode contained in a group.
/// </summary>
public interface IOTGroupedNode : IOTNode
{
	/// <summary>
	/// Gets the parent OTGroupNode of this OTNode.
	/// </summary>
	new OTGroupNode? Parent { get; }

	/// <summary>
	/// Gets or sets the name of this OTNode.
	/// </summary>
	new string Name { get; set; }

	/// <summary>
	/// Invoked when the OTNode's name has changed.
	/// </summary>
	event EventHandler<EventArgs> NameChanged;
}
