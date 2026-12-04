using System;
using System.Linq;
using Cosmoteer.Mods;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Multiplayer;

/// <summary>
/// Stores data about a single mod.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ModData
{
	[Serialize]
	public readonly string Name;

	[Serialize]
	public readonly string ID;

	[Serialize]
	public readonly ModInstallSource InstallSource;

	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public readonly string? Version;

	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public readonly string? SteamID;

	/// <summary>
	/// Returns whether this mod is currently loaded.
	/// </summary>
	public bool IsLoaded => GameApp.Assets.LoadedMods.Keys.Any((ModData m) => m.ID == ID);

	public ModData(ModInfo modInfo)
	{
		Name = modInfo.Name;
		ID = modInfo.ID;
		InstallSource = modInfo.InstallSource;
		Version = modInfo.Version ?? "";
		SteamID = modInfo.SteamID;
	}

	[GenericConstructor]
	public ModData(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		Name = TextUtils.SanitizeModName(Name);
	}

	public bool Equals(ModData other)
	{
		if (string.Equals(ID, other.ID))
		{
			return string.Equals(Version, other.Version);
		}
		return false;
	}

	public override bool Equals(object? obj)
	{
		if (obj == null)
		{
			return false;
		}
		if (obj is ModData data)
		{
			return Equals(data);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return HashCode.Combine(ID, Version);
	}
}
