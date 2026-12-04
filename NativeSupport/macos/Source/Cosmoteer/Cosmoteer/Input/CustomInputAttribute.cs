using System;
using Cosmoteer.Localization;

namespace Cosmoteer.Input;

/// <summary>
/// Indicates that the attributed field is a CustomInput that should be displayed in the
/// input customization dialog.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
internal class CustomInputAttribute : Attribute
{
	private readonly string _nameKey;

	private readonly string? _descKey;

	/// <summary>
	/// Gets the name of the custom input.
	/// </summary>
	public KeyString Name => Strings.KeyString(_nameKey);

	/// <summary>
	/// Gets the description of the custom input, or null if it has no description.
	/// </summary>
	public KeyString? Description
	{
		get
		{
			if (_descKey == null)
			{
				return null;
			}
			return Strings.KeyString(_descKey);
		}
	}

	/// <summary>
	/// Creates an InputCategoryAttribute.
	/// </summary>
	public CustomInputAttribute(string nameKey, string? descKey = null)
	{
		if (nameKey == null)
		{
			throw new ArgumentNullException("nameKey");
		}
		_nameKey = nameKey;
		_descKey = descKey;
	}
}
