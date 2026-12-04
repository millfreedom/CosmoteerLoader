namespace Halfling.Graphics;

/// <summary>
/// Specifies how modifications to a resource should be optimized.
/// </summary>
public enum PerformanceMode
{
	/// <summary>
	/// The resource will never change. Any modifications to the resource will be ignored or throw an exception.
	/// </summary>
	Immutable,
	/// <summary>
	/// The resource might change occasionally, but only rarely.
	/// </summary>
	Static,
	/// <summary>
	/// The resource is likely to change frequently, such as once per frame or more.
	/// </summary>
	Dynamic,
	/// <summary>
	/// The resource is likely to change frequently, such as once per frame or more.
	/// Whenever the resource is used for rendering, all of its previous data will be discarded and should be re-updated in its entirety.
	/// Resources of this type can't be read from.
	/// </summary>
	DynamicStreaming
}
