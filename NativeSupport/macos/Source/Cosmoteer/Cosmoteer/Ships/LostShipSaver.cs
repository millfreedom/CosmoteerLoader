using System;
using System.IO;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Halfling;
using Halfling.IO;
using Halfling.Logging;
using Halfling.Performance;

namespace Cosmoteer.Ships;

/// <summary>
/// Handles saving of potentially-lost ship designs to the 'Lost Ships' folder.
/// </summary>
internal static class LostShipSaver
{
	private static readonly ThreadedTaskQueue _queue = new ThreadedTaskQueue(1);

	/// <summary>
	/// Gets whether the application can exit because all ships are done being saved.
	/// </summary>
	public static bool IsReadyToExit => !_queue.HasQueuedTasks;

	/// <summary>
	/// Should be called when a ship has been potentially lost and maybe should be saved to the Lost Ships folder.
	/// </summary>
	public static void OnShipPotentiallyLost(Ship ship, SimModeManager mode, bool disposeWhenDone, bool asynchronous)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (ship.Metadata.HasUnsavedChanges && Settings.SaveLostShips && mode.ShouldSaveLostShip(ship))
		{
			if (asynchronous)
			{
				_queue.Post(delegate
				{
					SaveLostShip(ship, disposeWhenDone);
				});
			}
			else
			{
				SaveLostShip(ship, disposeWhenDone);
			}
		}
		else if (disposeWhenDone)
		{
			ship.Dispose();
		}
	}

	/// <summary>
	/// Saves the specified ship as a lost ship.
	/// </summary>
	private static void SaveLostShip(Ship ship, bool disposeWhenDone)
	{
		try
		{
			Directory.CreateDirectory(Paths.LostShipsFolder);
			AbsolutePath path = GetFilepath(ship.Metadata.PlainShipName);
			ship.SaveDesignAs(path, dialogOnError: false, out var _);
			GameApp.RemoveOldFiles(Paths.LostShipsFolder, ".ship.png", Mathx.Max(Settings.LostShipsToKeep, 1));
		}
		catch (Exception ex)
		{
			Logger.LogError("Error saving lost ship:");
			Logger.LogError(ex.ToString());
		}
		if (disposeWhenDone)
		{
			ship.Dispose();
		}
	}

	/// <summary>
	/// Returns the path to which the specified ship should be saved.
	/// </summary>
	private static AbsolutePath GetFilepath(string shipName)
	{
		if (string.IsNullOrWhiteSpace(shipName))
		{
			shipName = Strings.GetText("Misc/DefaultShipName");
		}
		string filename = shipName + ".ship.png";
		AbsolutePath path = Paths.LostShipsFolder / filename;
		int counter = 2;
		while (File.Exists(path))
		{
			filename = shipName + $" ({counter})" + ".ship.png";
			path = Paths.LostShipsFolder / filename;
			counter++;
		}
		return path;
	}
}
