using System;
using System.Text;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Input;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Input;

/// <summary>
/// Stores serialization info for either primary or secondary inputs of a CustomInput.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CustomInputInfo : IEquatable<CustomInputInfo>
{
	[Serialize(Optional = true)]
	public readonly ViKey[]? Keys;

	[Serialize(Optional = true)]
	public readonly MouseButton[]? MouseButtons;

	public CustomInputInfo(ViKey[]? keys, MouseButton[]? mouseButtons)
	{
		Keys = (ViKey[])keys?.Clone();
		MouseButtons = (MouseButton[])mouseButtons?.Clone();
	}

	public CustomInputInfo(params ViKey[]? keys)
	{
		Keys = (ViKey[])keys?.Clone();
	}

	public CustomInputInfo(ViKey key)
	{
		Keys = new ViKey[1] { key };
	}

	public CustomInputInfo(MouseButton mouseButton)
	{
		MouseButtons = new MouseButton[1] { mouseButton };
	}

	public CustomInputInfo(ViKey key, MouseButton mouseButton)
	{
		Keys = new ViKey[1] { key };
		MouseButtons = new MouseButton[1] { mouseButton };
	}

	/// <summary>
	/// Returns the name to display for the specified key, preferring its localized name
	/// and falling back to the name provided by the OS for the current keyboard layout.
	/// </summary>
	public static string GetKeyName(ViKey key)
	{
		if (Strings.TryGetText("Inputs/KeyNames/" + key, out string text))
		{
			return text;
		}
		return App.Keyboard.GetKeyLabel(key) ?? key.ToString();
	}

	/// <summary>
	/// Returns whether this CustomInputInfo is equivalent to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is CustomInputInfo other)
		{
			return Equals(other);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this CustomInputInfo is equivalent to the specified CustomInputInfo.
	/// </summary>
	public bool Equals(CustomInputInfo? other)
	{
		if (other == null)
		{
			return false;
		}
		if ((Keys?.Length ?? 0) != (other.Keys?.Length ?? 0))
		{
			return false;
		}
		if ((MouseButtons?.Length ?? 0) != (other.MouseButtons?.Length ?? 0))
		{
			return false;
		}
		for (int i = 0; i < (Keys?.Length ?? 0); i++)
		{
			if (Keys[i] != other.Keys[i])
			{
				return false;
			}
		}
		for (int j = 0; j < (MouseButtons?.Length ?? 0); j++)
		{
			if (MouseButtons[j] != other.MouseButtons[j])
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Not supported.
	/// </summary>
	public override int GetHashCode()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the string representation of this CustomInputInfo.
	/// </summary>
	public override string ToString()
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			if (Keys != null)
			{
				ViKey[] keys = Keys;
				foreach (ViKey key in keys)
				{
					if (sb.Length > 0)
					{
						sb.Append(" <gray>+</gray> ");
					}
					sb.Append(GetKeyName(key));
				}
			}
			if (MouseButtons != null)
			{
				MouseButton[] mouseButtons = MouseButtons;
				for (int j = 0; j < mouseButtons.Length; j++)
				{
					MouseButton mb = mouseButtons[j];
					if (sb.Length > 0)
					{
						sb.Append(" <gray>+</gray> ");
					}
					if (Strings.TryGetText("Inputs/MouseButtonNames/" + mb, out string text))
					{
						sb.Append(text);
					}
					else
					{
						sb.Append(mb);
					}
				}
			}
			return sb.ToString();
		}
	}

	/// <summary>
	/// Returns whether activating this CustomInputInfo will also activate the specified other CustomInputInfo.
	/// </summary>
	public bool WillTrigger(CustomInputInfo other, bool otherUsesExclusiveModifiers)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		if (other.Keys != null)
		{
			ViKey[] keys = other.Keys;
			foreach (ViKey key in keys)
			{
				if (Keys == null || !Keys.Contains(key, null))
				{
					return false;
				}
			}
		}
		if (other.MouseButtons != null)
		{
			MouseButton[] mouseButtons = other.MouseButtons;
			foreach (MouseButton btn in mouseButtons)
			{
				if (MouseButtons == null || !MouseButtons.Contains(btn, null))
				{
					return false;
				}
			}
		}
		if (otherUsesExclusiveModifiers && Keys != null)
		{
			ViKey[] keys2 = Keys;
			foreach (ViKey key2 in keys2)
			{
				if ((key2 == ViKey.PlatformCmdCtrl || App.Keyboard.HotkeyExclusiveModifiers.Contains(key2.ToKey())) && (other.Keys == null || !other.Keys.Contains(key2, null)))
				{
					return false;
				}
			}
		}
		return true;
	}
}
