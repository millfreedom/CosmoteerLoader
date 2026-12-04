using System;
using Halfling.ObjectText;

namespace Halfling.Serialization;

/// <summary>
/// Exposes a method that allows an object to be saved.
/// </summary>
public interface IObjectSaver
{
	/// <summary>
	/// Writes the specified object of the specified type, but does not actually save out the file.
	/// </summary>
	void Write(object obj, Type type, IOTFormatter? formatter = null);

	/// <summary>
	/// Saves the files written to by this object saver.
	/// </summary>
	void SaveFiles();
}
