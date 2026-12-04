using System;

namespace Cosmoteer.Localization;

/// <summary>
/// Provides a text string via a callback method that is called once during construction and whenever the language is reloaded.
/// </summary>
internal class ReloadableFuncString : ReloadableString
{
	private readonly Func<string> _getText;

	/// <summary>
	/// Creates a new ReloadableFuncString that uses the specified callback method to generate the provided string.
	/// </summary>
	public ReloadableFuncString(Func<string> getText)
	{
		if (getText == null)
		{
			throw new ArgumentNullException("getText");
		}
		_getText = getText;
	}

	/// <summary>
	/// Returns the string to be provided. This will be called once upon first accessing the Text property and every time the language is reloaded.
	/// </summary>
	protected override string GetText()
	{
		return _getText();
	}
}
