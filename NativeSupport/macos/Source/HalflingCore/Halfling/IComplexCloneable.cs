using System.Collections.Generic;

namespace Halfling;

/// <summary>
/// Exposes a Clone method that takes a dictionary containing existing clones.
/// Used for cloning complex graphs of objects.
/// </summary>
public interface IComplexCloneable<out T>
{
	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	/// <param name="clones">A dictionary containing all existing clones. This object will check to see if it exists in the dictionary before returning a newly-created clone.</param>
	T Clone(IDictionary<object, object> clones);
}
