using System;

namespace Halfling;

/// <summary>
/// Supports cloning, which creates a new instance of a class with the same value as an existing instance.
/// </summary>
public interface ICloneable<out T> : ICloneable
{
	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	new T Clone();
}
