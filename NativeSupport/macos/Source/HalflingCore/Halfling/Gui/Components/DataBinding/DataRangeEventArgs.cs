using System;

namespace Halfling.Gui.Components.DataBinding;

/// <summary>
/// Stores information about the data elements that have been changed.
/// </summary>
public class DataRangeEventArgs : EventArgs
{
	/// <summary>
	/// Gets the starting index of the data elements effected.
	/// </summary>
	public int StartIndex { get; }

	/// <summary>
	/// Gets the number of data elements effected.
	/// </summary>
	public int Count { get; }

	/// <summary>
	/// Initializes a new DataRangeEventArgs.
	/// </summary>
	public DataRangeEventArgs(int startIndex, int count)
	{
		StartIndex = startIndex;
		Count = count;
	}
}
