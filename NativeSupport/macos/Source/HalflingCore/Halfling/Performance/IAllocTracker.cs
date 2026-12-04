namespace Halfling.Performance;

/// <summary>
/// Tracks whether memory is currently allocated.
/// </summary>
public interface IAllocTracker
{
	/// <summary>
	/// Returns whether the specified memory is currently allocated.
	/// </summary>
	bool IsAllocated(nint basePtr, int length);
}
