using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Galaxies;

/// <summary>
/// Picks a random controlling faction for each galaxy map node.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RandomNodeFactions")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class RandomNodeFactionsSpawner : GalaxySpawner
{
	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<FactionRules>, Range<float>>? FactionStrengths;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool GuaranteeFactions = true;

	/// <summary>
	/// Spawns into the specified map using the specified random number generator.
	/// </summary>
	/// <param name="onNodeCreated">Should be called for every MapNode that is created.</param>
	protected override void DoSpawn(MapRoot map, Rand rand, Action<MapNode>? onNodeCreated)
	{
		foreach (MapNode node in map.Nodes)
		{
			do
			{
				FactionRules[] factions = GameApp.Rules.Factions;
				foreach (FactionRules fr in factions)
				{
					if (FactionStrengths != null)
					{
						if (FactionStrengths.TryGetValue(fr.ID, out var range))
						{
							float str = rand.Single(range);
							if (str > 0f)
							{
								node.SetFactionStrength(fr.ID, str);
							}
						}
					}
					else
					{
						float str2 = rand.Single(-1f, 1f);
						if (str2 > 0f)
						{
							node.SetFactionStrength(fr.ID, str2);
						}
					}
				}
			}
			while (GuaranteeFactions && node.FactionStrengths.Count == 0);
		}
	}
}
