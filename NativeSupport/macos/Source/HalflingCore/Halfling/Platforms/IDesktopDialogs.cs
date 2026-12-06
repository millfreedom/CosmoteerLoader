namespace Halfling.Platforms;

public interface IDesktopDialogs
{
	/// <summary>
	/// Returns the selected path and one-based filter index, or null if the dialog was canceled.
	/// </summary>
	(string Filename, int FilterIndex)? ChooseFile(bool save, string? filter, string? initialDirectory,
		string? filename, int filterIndex, bool restoreDirectory);
}
