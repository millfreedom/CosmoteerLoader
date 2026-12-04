using System;

namespace Cosmoteer.Input;

/// <summary>
/// Identifies the "context" of an input for the purposes of identifying conflicts.
/// </summary>
internal class InputContext
{
	/// <summary>
	/// Gets the InputContext(s) that contain this InputContext, if any.
	/// </summary>
	public InputContext[] Parents { get; }

	/// <summary>
	/// Creates a new InputContext with the specified parent context.
	/// </summary>
	public InputContext(params InputContext[] parents)
	{
		if (parents == null)
		{
			throw new ArgumentNullException("parents");
		}
		Parents = parents;
	}

	/// <summary>
	/// Returns whether an input with this context can conflict with an input in the specified other context.
	/// </summary>
	public bool ConflictsWith(InputContext other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		if (!IsDescendantOf(other))
		{
			return other.IsDescendantOf(this);
		}
		return true;
	}

	/// <summary>
	/// Returns whether this InputContext is a descendant of the specified InputContext.
	/// </summary>
	private bool IsDescendantOf(InputContext other)
	{
		if (other == this)
		{
			return true;
		}
		for (int i = 0; i < Parents.Length; i++)
		{
			if (Parents[i].IsDescendantOf(other))
			{
				return true;
			}
		}
		return false;
	}
}
