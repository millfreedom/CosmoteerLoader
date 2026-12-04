namespace Cosmoteer;

/// <summary>
/// Specifies which resources will be displayed during gameplay.
/// </summary>
internal enum ResourceDisplayMode
{
	/// <summary>
	/// No resources will be displayed.
	/// </summary>
	None,
	/// <summary>
	/// Only resources that are relevant to the current UI context (such as a nugget under the mouse cursor) will be displayed.
	/// </summary>
	Context,
	/// <summary>
	/// Every type of stackable resource will be displayed.
	/// </summary>
	All,
	/// <summary>
	/// Every type of stackable resource existing on the ship will be displayed.
	/// </summary>
	Owned,
	/// <summary>
	/// Every type of construction resource will be displayed.
	/// </summary>
	Construction
}
