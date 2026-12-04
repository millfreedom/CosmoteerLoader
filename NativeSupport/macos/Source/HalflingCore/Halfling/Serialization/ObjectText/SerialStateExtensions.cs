using Halfling.ObjectText;

namespace Halfling.Serialization.ObjectText;

/// <summary>
/// Extension methods for SerialState to support ObjectText inheritance context.
/// </summary>
public static class SerialStateExtensions
{
	private static readonly object s_inheritanceContextKey = new object();

	/// <summary>
	/// Sets the ObjectText inheritance context for the current operation.
	/// This context will be used when navigating ObjectText paths that contain ':' characters.
	/// </summary>
	public static void SetOTContext(this SerialState state, OTContext? context)
	{
		state.SetCustomObject(s_inheritanceContextKey, context);
	}

	/// <summary>
	/// Gets the ObjectText inheritance context for the current operation or any parent operation.
	/// Returns null if no context has been set.
	/// </summary>
	public static OTContext? GetOTContext(this SerialState state)
	{
		if (state.TryGetCustomObject(s_inheritanceContextKey, out object context))
		{
			return (OTContext)context;
		}
		return null;
	}
}
