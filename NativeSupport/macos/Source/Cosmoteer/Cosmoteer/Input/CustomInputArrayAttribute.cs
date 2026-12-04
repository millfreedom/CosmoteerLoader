using System;
using Cosmoteer.Localization;

namespace Cosmoteer.Input;

/// <summary>
/// Indicates that the attributed field is an array of CustomInput objects that should be displayed in the
/// input customization dialog.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
internal class CustomInputArrayAttribute : Attribute
{
	private readonly string _nameFmtKey;

	private readonly string? _descFmtKey;

	/// <summary>
	/// Gets or sets the offset to be added to the array index when determining the parameter to pass to the NameFmt and DescriptionFmt strings.
	/// </summary>
	public int IndexOffset { get; set; }

	/// <summary>
	/// Creates an InputCategoryAttribute.
	/// </summary>
	public CustomInputArrayAttribute(string nameFmtKey, string? descFmtKey = null)
	{
		if (nameFmtKey == null)
		{
			throw new ArgumentNullException("nameFmtKey");
		}
		_nameFmtKey = nameFmtKey;
		_descFmtKey = descFmtKey;
	}

	/// <summary>
	/// Returns a FormattedKeyString that provides the name of the input formatted with the specified arguments.
	/// </summary>
	public FormattedKeyString FormatName(params object[] args)
	{
		return new FormattedKeyString(_nameFmtKey, args);
	}

	/// <summary>
	/// Returns a FormattedKeyString that provides the description of the input formatted with the specified arguments.
	/// Returns null if there is no description key set.
	/// </summary>
	public FormattedKeyString? FormatDescription(params object[] args)
	{
		if (_descFmtKey == null)
		{
			return null;
		}
		return new FormattedKeyString(_descFmtKey, args);
	}
}
