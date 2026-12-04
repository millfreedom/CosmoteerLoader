namespace Halfling.Graphics;

/// <summary>
/// Specifies what modification to make to the stencil buffer if a stencil test passes.
/// </summary>
public enum StencilModification : byte
{
	/// <summary>
	/// The stencil buffer will not be modified.
	/// </summary>
	None,
	/// <summary>
	/// The current value in the stencil buffer will be zeroed.
	/// </summary>
	Zero,
	/// <summary>
	/// The current value in the stencil buffer will be replaced with the reference value.
	/// </summary>
	ReplaceWithReference,
	/// <summary>
	/// The current value in the stencil buffer will be incremented by one.
	/// </summary>
	Increment,
	/// <summary>
	/// The current value in the stencil buffer will be decremented by one.
	/// </summary>
	Decrement,
	/// <summary>
	/// The current value in the stencil buffer will be bitwise-inverted.
	/// </summary>
	Invert
}
