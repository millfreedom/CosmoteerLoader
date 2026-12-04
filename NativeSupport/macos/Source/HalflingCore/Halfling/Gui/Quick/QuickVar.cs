namespace Halfling.Gui.Quick;

/// <summary>
/// Wraps a variable so that it can be retrieved and modified in a QuickGuiCallback.
/// </summary>
public class QuickVar<T>
{
	/// <summary>
	/// The value of the variable. Modifying this field will cause the modified value to be persisted between QuickGuiCallback calls.
	/// </summary>
	public T Value;

	/// <summary>
	/// Creates a new QuickVar object containing the specified variable value.
	/// </summary>
	public QuickVar(T value)
	{
		Value = value;
	}

	/// <summary>
	/// Implicitly unwraps a QuickVar into its stored variable.
	/// </summary>
	/// <param name="qv"></param>
	public static implicit operator T(QuickVar<T> qv)
	{
		return qv.Value;
	}
}
