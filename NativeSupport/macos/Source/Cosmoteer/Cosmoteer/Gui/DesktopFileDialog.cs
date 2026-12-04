using System.Threading;
using Halfling;

namespace Cosmoteer.Gui;

internal static class DesktopFileDialog
{
	private static int s_openDialogs;

	internal static bool IsOpen => Volatile.Read(ref s_openDialogs) != 0;

	internal static string? Open(string filter, string? initialDirectory = null, bool restoreDirectory = false)
	{
		return ChooseFile(save: false, filter, initialDirectory,
			filename: null, filterIndex: 1, restoreDirectory)?.Filename;
	}

	internal static (string Filename, int FilterIndex)? Save(string filter, string? initialDirectory = null,
		string? filename = null, int filterIndex = 1, bool restoreDirectory = false)
	{
		return ChooseFile(save: true, filter, initialDirectory, filename, filterIndex, restoreDirectory);
	}

	private static (string Filename, int FilterIndex)? ChooseFile(bool save, string filter, string? initialDirectory,
		string? filename, int filterIndex, bool restoreDirectory)
	{
		Interlocked.Increment(ref s_openDialogs);
		try
		{
			return App.Platform.DesktopDialogs.ChooseFile(save, filter, initialDirectory, filename, filterIndex, restoreDirectory);
		}
		finally
		{
			Interlocked.Decrement(ref s_openDialogs);
		}
	}
}
