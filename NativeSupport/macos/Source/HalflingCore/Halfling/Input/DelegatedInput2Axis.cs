using System;
using Halfling.Geometry;

namespace Halfling.Input;

/// <summary>
/// Implements Input2Axis by delegating the Value and PrevValue properites to callback methods.
/// </summary>
public class DelegatedInput2Axis : WrappingInput2Axis
{
	/// <summary>
	/// Creates a new DelegatedInput2Axis that delegates the Value and PrevValue properties to the specified callbacks.
	/// </summary>
	public DelegatedInput2Axis(InputManager im, Func<Vector2> value, Func<Vector2> prevValue)
		: base(im, new DelegatedInputAxis(im, () => value().X, () => prevValue().X), new DelegatedInputAxis(im, () => value().Y, () => prevValue().Y))
	{
	}
}
