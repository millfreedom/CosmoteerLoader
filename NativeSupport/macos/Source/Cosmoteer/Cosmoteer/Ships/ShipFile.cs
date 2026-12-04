using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Cosmoteer.Game;
using Halfling;
using Halfling.IO;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores information about a particular saved ship file.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ShipFile : IComparable<ShipFile>, IPortableHashable
{
	/// <summary>
	/// Gets the path of the saved ship file.
	/// </summary>
	[Serialize(Alias = "")]
	public AbsolutePath FilePath { get; private set; }

	/// <summary>
	/// Gets the name of the saved ship.
	/// </summary>
	public string ShipName
	{
		get
		{
			string ret = Ship.GetNameFromFilename(FilePath);
			if (ret == null)
			{
				throw new Exception("Unable to determine ship name from file path: " + FilePath);
			}
			return ret;
		}
	}

	/// <summary>
	/// Creates a new ShipFile for the ship file at the specified path.
	/// </summary>
	public ShipFile(AbsolutePath filePath)
	{
		if (filePath == null)
		{
			throw new ArgumentNullException("filePath");
		}
		if (!File.Exists(App.Platform?.ResolveAssetPath(filePath) ?? filePath))
		{
			throw new ArgumentException($"Ship file '{filePath}' does not exist.");
		}
		FilePath = filePath;
	}

	internal static bool CanUseFolderName(FilePath folder, string name, string? source = null)
	{
		if (!Halfling.IO.FilePath.IsValidFileName(name) || name is "." or "..")
			return false;
		try
		{
			CheckDestination(new AbsolutePath(folder, name), source);
			return true;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			return false;
		}
	}

	internal static string CheckDestination(string destination, string? source = null)
	{
		string? folder = Path.GetDirectoryName(destination);
		if (folder != null)
		{
			string resolvedFolder = App.Platform?.ResolveAssetPath(folder) ?? folder;
			if (!Directory.Exists(resolvedFolder))
				RejectDestinationConflict(resolvedFolder, source: null);
			destination = Path.Combine(resolvedFolder, Path.GetFileName(destination));
		}
		RejectDestinationConflict(destination, source);
		return destination;
	}

	internal static string ResolveImportDestination(string destination)
	{
		string resolved = App.Platform?.ResolveAssetPath(destination) ?? destination;
		if (File.Exists(resolved))
			return resolved;
		return CheckDestination(destination);
	}

	private static void RejectDestinationConflict(string destination, string? source)
	{
		if (string.Equals(destination, source, StringComparison.Ordinal))
			return;

		string? folder = Path.GetDirectoryName(destination);
		if (folder == null || !Directory.Exists(folder))
			return;

		string name = Path.GetFileName(destination);
		foreach (string entry in Directory.EnumerateFileSystemEntries(folder))
		{
			// A case-only rename may reuse the source entry, but never another sibling.
			if (string.Equals(Path.GetFileName(entry), name, StringComparison.OrdinalIgnoreCase) &&
				!string.Equals(entry, source, StringComparison.Ordinal))
				throw new IOException($"Cannot use '{destination}' because '{entry}' already exists.");
		}
	}

	/// <summary>
	/// Loads the ship's blueprints from its save file.
	/// </summary>
	public Ship LoadShipBlueprints(ObjectID id = default(ObjectID))
	{
		Ship ret = Ship.Load(FilePath, 0, blueprintsOnly: true, centerOnZero: false, spawnWithCrew: true, initializeToMax: false, builtByPlayer: false, null, id);
		ret.UpdateBlueprintValidity();
		return ret;
	}

	/// <summary>
	/// Asynchronously loads the ship's blueprints from its save file.
	/// </summary>
	public Task<Ship> LoadShipBlueprintsAsync(ObjectID id = default(ObjectID))
	{
		return Task.Run(() => LoadShipBlueprints(id));
	}

	/// <summary>
	/// Loads the full physical ship from its save file.
	/// </summary>
	public Ship LoadFullShip(int playerIndex = 0, bool blueprintsOnly = false, bool centerOnZero = false, bool spawnWithCrew = true, bool initializeToMax = false, bool builtByPlayer = false, ulong? randSeed = null, ObjectID id = default(ObjectID))
	{
		return Ship.Load(FilePath, playerIndex, blueprintsOnly, centerOnZero, spawnWithCrew, initializeToMax, builtByPlayer, randSeed, id);
	}

	/// <summary>
	/// Asynchronously loads the full physical ship from its save file.
	/// </summary>
	public Task<Ship> LoadFullShipAsync(int playerIndex = 0, bool blueprintsOnly = false, bool centerOnZero = false, bool spawnWithCrew = true, bool initializeToMax = false, bool builtByPlayer = false, ulong? randSeed = null, ObjectID id = default(ObjectID))
	{
		return Task.Run(() => Ship.Load(FilePath, playerIndex, blueprintsOnly, centerOnZero, spawnWithCrew, initializeToMax, builtByPlayer, randSeed, id));
	}

	/// <summary>
	/// Compares this ShipFile to the specified other ShipFile.
	/// </summary>
	public int CompareTo(ShipFile? other)
	{
		if (other == null)
		{
			return 1;
		}
		return string.Compare(ShipName, other.ShipName, StringComparison.CurrentCulture);
	}

	/// <summary>
	/// Returns a hash value of this object that is portable across platforms.
	/// </summary>
	int IPortableHashable.GetPortableHash(PortableHasher hasher, MemberInfo? member)
	{
		FileInfo fi = new FileInfo(App.Platform?.ResolveAssetPath(FilePath) ?? FilePath);
		int hash = 17;
		hash = hash * 23 + hasher.GetPortableHash(Path.GetFileName(FilePath));
		return hash * 23 + hasher.GetPortableHash(fi.Length);
	}
}
