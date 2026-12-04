namespace Halfling.Windows;

/// <summary>
/// Specifies whether and how the application's rendering will be synchronized with the monitor's refresh rate.
/// </summary>
public enum VSyncMode
{
	/// <summary>
	/// Rendering will not be synchornized with the monitor's refresh rate. This provides the least latency
	/// and does not limit FPS, but may result in screen tearing and potentially uses more CPU/GPU power.
	/// </summary>
	Off,
	/// <summary>
	/// Rendering will be synchronized with the monitor's refresh rate. This limits FPS to the monitor's refresh
	/// rate and introduces some latency, but eliminates screen tearing.
	/// </summary>
	OnDoubleBuffered,
	/// <summary>
	/// Rendering will be synchronized with the monitor's refresh rate using an additional frame buffer.
	/// This limits FPS to the monitor's refresh rate and may add some additional latency on top of double-buffering
	/// but may increase and smooth out overall FPS. Triple-buffering uses a small amount of additional video memory.
	/// </summary>
	OnTripleBuffered
}
