namespace Halfling.Graphics;

/// <summary>
/// Specifies under what conditions a stencil test will pass.
/// </summary>
public enum StencilComparison : byte
{
	/// <summary>
	/// The stencil buffer test will always pass.
	/// </summary>
	AlwaysPass,
	/// <summary>
	/// The stencil buffer test will always fail.
	/// </summary>
	AlwaysFail,
	/// <summary>
	/// The stencil reference is greater than the buffer value.
	/// </summary>
	Greater,
	/// <summary>
	/// The stencil reference is greater than or equal to the buffer value.
	/// </summary>
	GreaterEqual,
	/// <summary>
	/// The stencil reference is equal to the buffer value.
	/// </summary>
	Equal,
	/// <summary>
	/// The stencil reference is less than or equal to the buffer value.
	/// </summary>
	LessEqual,
	/// <summary>
	/// The stencil reference is less than the buffer value.
	/// </summary>
	Less,
	/// <summary>
	/// The stencil reference is not equal to the buffer value.
	/// </summary>
	NotEqual
}
