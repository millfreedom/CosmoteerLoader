using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Factions;

/// <summary>
/// Stores rules for a single faction.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class FactionRules
{
	[Serialize]
	[PortableHash]
	public ID<FactionRules> ID;

	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public ISprite Icon;

	[Serialize]
	public Color BorderColor;

	[Serialize]
	[PortableHash]
	public int MilitaryPlayerIndex;

	[Serialize]
	[PortableHash]
	public int CivilianPlayerIndex;

	public string TextIconName => $"faction_{ID}";

	public string TextIconXml => "<image name='" + TextIconName + "'/>";

	/// <summary>
	/// Reads a FactionRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected FactionRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		Dictionary<ID<FactionRules>, FactionRules> rulesById = SerialState.CurrentOperation.GetCustomObject<Dictionary<ID<FactionRules>, FactionRules>>();
		lock (rulesById)
		{
			rulesById.Add(ID, this);
		}
		Sprite textIconSprite = new Sprite(Icon)
		{
			Size = Icon.Size / Mathx.Max(Icon.Size.X, Icon.Size.Y)
		};
		TextAssetLibrary.AddImage(TextIconName, textIconSprite, proportionalSize: true);
		if (MilitaryPlayerIndex < 100 || CivilianPlayerIndex < 100)
		{
			throw new InvalidOperationException("Faction player indexes cannot be less than " + 100);
		}
	}

	/// <summary>
	/// Returns whether the specified player index is one used by this faction.
	/// </summary>
	public bool MatchesPlayer(int playerIndex)
	{
		if (playerIndex != MilitaryPlayerIndex)
		{
			return playerIndex == CivilianPlayerIndex;
		}
		return true;
	}

	/// <summary>
	/// Returns the faction associated with the specified player index, or null if there is none.
	/// </summary>
	public static FactionRules? GetFaction(int playerIndex)
	{
		FactionRules[] factions = GameApp.Rules.Factions;
		foreach (FactionRules fr in factions)
		{
			if (playerIndex == fr.MilitaryPlayerIndex || playerIndex == fr.CivilianPlayerIndex)
			{
				return fr;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the specified ship's faction, or null if it does not belong to a faction.
	/// </summary>
	public static FactionRules? GetShipFaction(Ship ship)
	{
		return GetFaction(ship.Metadata.PlayerIndex);
	}

	/// <summary>
	/// Returns the specified ship's faction, or null if it does not belong to a faction.
	/// </summary>
	public static FactionRules? GetShipFaction(MetaShip ship)
	{
		return GetFaction(ship.PlayerIndex);
	}
}
