using System;

namespace Cosmoteer.Localization;

/// <summary>
/// Stores information about a particular language.
/// </summary>
internal class LanguageInfo
{
	/// <summary>
	/// Gets the ID for this language.
	/// </summary>
	public string ID { get; }

	/// <summary>
	/// Gets the localized name of this language.
	/// </summary>
	public string Name { get; }

	/// <summary>
	/// Creates a new LanguageInfo object.
	/// </summary>
	public LanguageInfo(string id, string name)
	{
		if (id == null)
		{
			throw new ArgumentNullException("id");
		}
		if (name == null)
		{
			throw new ArgumentNullException("name");
		}
		ID = id;
		Name = name;
	}

	/// <summary>
	/// Returns the string representation of this LanguageInfo.
	/// </summary>
	public override string ToString()
	{
		return ID + " \"" + Name + "\"";
	}
}
