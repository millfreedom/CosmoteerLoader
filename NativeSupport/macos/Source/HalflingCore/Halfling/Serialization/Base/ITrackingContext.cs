namespace Halfling.Serialization.Base;

/// <summary>
/// Exposes a method that allows a tracking context to determine whether it matches another context.
/// </summary>
public interface ITrackingContext
{
	/// <summary>
	/// Returns whether the specified context object matches this ITrackingContext such that its associated tracked object may be used for that context.
	/// </summary>
	bool MatchesContext(object? context);
}
