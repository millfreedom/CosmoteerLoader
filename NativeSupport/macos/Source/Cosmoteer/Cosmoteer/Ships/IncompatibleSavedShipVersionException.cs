using System;
using Cosmoteer.Localization;

namespace Cosmoteer.Ships;

/// <summary>
/// An exception thrown when a saved ship version is incompatible with the current version of Cosmoteer.
/// </summary>
public class IncompatibleSavedShipVersionException : Exception
{
	public IncompatibleSavedShipVersionException()
		: base(Strings.GetText("Misc/SavedShipIncompatible"))
	{
	}
}
