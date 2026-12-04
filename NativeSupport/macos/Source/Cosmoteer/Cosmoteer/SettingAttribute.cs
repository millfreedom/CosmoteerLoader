using System;

namespace Cosmoteer;

/// <summary>
/// Indicates that the attributed field is a setting that should be saved.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
internal class SettingAttribute : Attribute
{
	/// <summary>
	/// If not null, overrides the name of the setting.
	/// </summary>
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets whether this setting should be printed in the game log.
	/// </summary>
	public bool WriteToLog { get; set; } = true;
}
