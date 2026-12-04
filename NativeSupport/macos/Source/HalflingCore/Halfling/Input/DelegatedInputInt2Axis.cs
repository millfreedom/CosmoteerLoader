using System;
using Halfling.Geometry;

namespace Halfling.Input;

/// <summary>
/// Implements InputInt2Axis by delegating the Value and PrevValue properites to callback methods.
/// </summary>
public class DelegatedInputInt2Axis : WrappingInputInt2Axis
{
	/// <summary>
	/// Creates a new DelegatedInputInt2Axis that delegates the Value and PrevValue properties to the specified callbacks.
	/// </summary>
	public DelegatedInputInt2Axis(InputManager im, Func<IntVector2> value, Func<IntVector2> prevValue)
		: base(im, new DelegatedInputIntAxis(im, () => value().X, () => prevValue().X), new DelegatedInputIntAxis(im, () => value().Y, () => prevValue().Y))
	{
	}
}
