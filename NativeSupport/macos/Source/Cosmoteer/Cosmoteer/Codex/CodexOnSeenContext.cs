using System.Reflection;
using System.Runtime.InteropServices;
using Cosmoteer.Scripting;

namespace Cosmoteer.Codex;

/// <summary>
/// Defines the functions that are accessible to codex page OnSeen scripts.
/// </summary>
[StructLayout(LayoutKind.Sequential, Size = 1)]
internal readonly struct CodexOnSeenContext
{
	/// <summary>
	/// Sets the value of the specified setting.
	/// </summary>
	[ScriptVariable("SetSetting")]
	public static void SetSetting(string settingName, object settingValue)
	{
		PropertyInfo pi = typeof(Settings).GetProperty(settingName, BindingFlags.Static | BindingFlags.Public);
		if (pi == null || !pi.IsDefined(typeof(SettingAttribute)))
		{
			throw new ScriptException("Setting '" + settingName + "' does not exist.");
		}
		pi.SetValue(null, settingValue);
	}
}
