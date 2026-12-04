namespace Halfling.Graphics;

/// <summary>
/// Specifies how the source and existing destination per-channel values, once multiplied
/// with their blend factors, will be combined together to produce the final target value.
/// </summary>
public enum BlendOperator : byte
{
	/// <summary>
	/// The source and existing destination values (after being multipled by their blend factors)
	/// will be summed together to produce the final target value.
	/// </summary>
	Add,
	/// <summary>
	/// The source value (after being multiplied by its blend factor) will be subtracted
	/// from the existing destination value (after being multiplied by its blend factor)
	/// to produce the final target value.
	/// </summary>
	SubtractSourceFromDest,
	/// <summary>
	/// The existing destination value (after being multiplied by its blend factor) will be
	/// subtracted from the source value (after being multiplied by its blend factor)
	/// to produce the final target value.
	/// </summary>
	SubtractDestFromSource,
	/// <summary>
	/// The final target value will be the lesser of the source and destination values
	/// (after being multiplied by their blend factors).
	/// </summary>
	Min,
	/// <summary>
	/// The final target value will be the greater of the source and destination values
	/// (after being multiplied by their blend factors).
	/// </summary>
	Max
}
