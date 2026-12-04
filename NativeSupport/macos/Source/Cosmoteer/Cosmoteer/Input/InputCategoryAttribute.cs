using System;
using Cosmoteer.Localization;

namespace Cosmoteer.Input;

/// <summary>
/// Indicates that the attributed class is an input category that should be displayed in the
/// input customization dialog.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
internal class InputCategoryAttribute : Attribute
{
	private readonly string _nameKey;

	/// <summary>
	/// Gets the name of the input category.
	/// </summary>
	public KeyString Name => Strings.KeyString(_nameKey);

	/// <summary>
	/// Creates an InputCategoryAttribute.
	/// </summary>
	public InputCategoryAttribute(string nameKey)
	{
		if (nameKey == null)
		{
			throw new ArgumentNullException("nameKey");
		}
		_nameKey = nameKey;
	}
}
