using System.Collections.Generic;
using System.IO;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Halfling;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Data;

/// <summary>
/// Stores information about a single built-in ship that can be spawned.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class BuiltinShipRules
{
	[PortableHash]
	public ID<BuiltinShipRules> ID;

	[PortableHash]
	public List<ID<BuiltinShipRules>>? OtherIDs;

	[Serialize(Optional = true)]
	[PortableHash]
	public string? IDPrefix;

	[Serialize]
	[PortableHash]
	public ShipFile File;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<FactionRules>? Faction;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? Tier;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? SpawnTier;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? Difficulty;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<BuiltinShipTag>>? Tags;

	public StasisLandmarkIcons? StasisLandmarkIcons;

	/// <summary>
	/// Reads a BuiltinShipRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected BuiltinShipRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (!System.IO.File.Exists(App.Platform?.ResolveAssetPath(File.FilePath) ?? File.FilePath))
		{
			throw new DeserializeException($"Ship file at path '{File.FilePath}' does not exist.");
		}
		string idString = reader.ReadOptionalFromPath("ID", File.ShipName);
		if (IDPrefix != null)
		{
			idString = IDPrefix + " " + idString;
		}
		ID = new ID<BuiltinShipRules>(idString);
		if (reader.TryReadFromPath<List<string>>("OtherIDs", out var otherIDStrings))
		{
			OtherIDs = new List<ID<BuiltinShipRules>>();
			foreach (string otherIDString in otherIDStrings)
			{
				OtherIDs.Add(new ID<BuiltinShipRules>(otherIDString));
			}
		}
		if (reader.TryReadFromPath<AbsolutePath>("StasisIcon", out var iconPath))
		{
			TextureFactory textures = App.Graphics.Textures;
			string? filepath = iconPath;
			int? mipLevels = 2;
			TextureSampleMode? sampleMode = TextureSampleMode.Linear;
			Texture icon = textures.Load(filepath, mipLevels, null, null, null, null, sampleMode);
			ObjectIndicatorRules oir = GameApp.Rules.Game.GameGui.ObjectIndicators;
			ShipFlightDirection flightDir = reader.ReadOptionalFromPath("FlightDirection", ShipFlightDirection.Up);
			StasisLandmarkIcons = new StasisLandmarkIcons(new Sprite(oir.NeutralShipDotNormalSprite)
			{
				Texture = icon
			}, new Sprite(oir.NeutralShipDotHighlightedSprite)
			{
				Texture = icon
			}, new Sprite(oir.NeutralShipDotPressedSprite)
			{
				Texture = icon
			}, flightDir.ToDirection());
		}
	}
}
