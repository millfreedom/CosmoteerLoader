namespace Halfling.Windows;

/// <summary>
/// Contains information about a particular monitor on which the game can render.
/// </summary>
public struct MonitorInfo
{
	/// <summary>
	/// Set Window.MonitorIndex to this value to cause the game to render on this monitor when in ExclusiveFullScreen or BorderlessFullScreen modes.
	/// </summary>
	public int MonitorIndex;

	/// <summary>
	/// The human-friendly name of this monitor.
	/// </summary>
	public string Name;

	/// <summary>
	/// Initializes a new MonitorInfo.
	/// </summary>
	public MonitorInfo(int monitorIndex, string name)
	{
		MonitorIndex = monitorIndex;
		Name = name;
	}

	/// <summary>
	/// Returns the string representation of this MonitorInfo.
	/// </summary>
	public override readonly string ToString()
	{
		return $"#{MonitorIndex} {Name}";
	}
}
