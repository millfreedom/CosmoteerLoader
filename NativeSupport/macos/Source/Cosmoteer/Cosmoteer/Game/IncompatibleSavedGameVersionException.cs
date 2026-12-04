using System;
using Cosmoteer.Localization;

namespace Cosmoteer.Game;

/// <summary>
/// An exception thrown when a saved game version is incompatible with the current version of Cosmoteer.
/// </summary>
public class IncompatibleSavedGameVersionException : Exception
{
	public IncompatibleSavedGameVersionException()
		: base(Strings.GetText("Misc/SavedGameIncompatible"))
	{
	}
}
