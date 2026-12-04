namespace Halfling.Platforms;

/// <summary>
/// Identifies the particular type of platform-specific exception.
/// </summary>
public enum PlatformExceptionType
{
	/// <summary>
	/// The exception is not a platform-specific exception.
	/// </summary>
	None,
	/// <summary>
	/// The exception indicates that the process ran out of memory in unmanaged code.
	/// </summary>
	OutOfMemory,
	/// <summary>
	/// The exception indicates that the GPU crashed.
	/// </summary>
	GpuCrash
}
