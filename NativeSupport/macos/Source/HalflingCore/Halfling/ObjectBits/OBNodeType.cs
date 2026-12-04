namespace Halfling.ObjectBits;

/// <summary>
/// Identifies what kind of data or children an ObjectBits node stores.
/// </summary>
public enum OBNodeType : byte
{
	/// <summary>
	/// The node exists but has not yet been given and data or children.
	/// </summary>
	Unset,
	/// <summary>
	/// The node stores an array of byte data.
	/// </summary>
	Data,
	/// <summary>
	/// The node stores a sequential, index-able list of child nodes.
	/// </summary>
	ChildList,
	/// <summary>
	/// The node stores a map of string keys to child nodes.
	/// </summary>
	ChildMap,
	/// <summary>
	/// A link node simply links to another single node.
	/// </summary>
	Link,
	/// <summary>
	/// The node has explicitly been set to be NULL, which
	/// doesn't have any children or data, but may carry special
	/// meaning to the application.
	/// </summary>
	Null
}
