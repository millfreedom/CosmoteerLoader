using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Cosmoteer.Bullets;
using Cosmoteer.Codex;
using Cosmoteer.Crew;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Generators.Planets;
using Cosmoteer.Gui;
using Cosmoteer.Modes.Career;
using Cosmoteer.Modes.Creative;
using Cosmoteer.Modes.Pvp.BuildBattle;
using Cosmoteer.Modes.Pvp.Domination;
using Cosmoteer.Modes.Pvp.Elimination;
using Cosmoteer.Modes.Pvp.Pointmatch.Arena;
using Cosmoteer.Music;
using Cosmoteer.Nebulas;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Formations;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.IO;
using Halfling.Logging;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Data;

/// <summary>
/// Stores the rules of the game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class Rules
{
	[Serialize]
	public MediaEffectBucketsRules EffectBuckets;

	[Serialize]
	public Shader LitSpriteShader;

	[Serialize]
	public Shader SpriteNormalsShader;

	[Serialize(Optional = true)]
	public Shader? LightBufferShader;

	/// <summary>
	/// The material used to render indicator sprites.
	/// </summary>
	[Serialize]
	public Material IndicatorMaterial;

	[Serialize]
	public WidgetRules Widgets;

	[Serialize]
	[PortableHash]
	public Dictionary<ID<BuffType>, BuffType> Buffs;

	[Serialize]
	[PortableHash]
	public StatusTypes Statuses;

	[Serialize]
	[ParallelDeserialize]
	[PortableHash]
	public ResourceRules[] Resources;

	[Serialize]
	[PortableHash]
	public ID<ResourceRules> FtlFuelResource;

	[Serialize]
	[PortableHash]
	public NuggetRules Nuggets;

	[Serialize]
	[PortableHash]
	public NebulaRules Nebulas;

	[Serialize(ProgressWeight = 50f)]
	[ParallelDeserialize]
	[PortableHash]
	public ShipRules[] Ships;

	[Serialize]
	[ParallelDeserialize]
	[PortableHash]
	public DoodadRules[] Doodads;

	[Serialize]
	[ParallelDeserialize]
	[PortableHash]
	public FactionRules[] Factions;

	[Serialize]
	public AbsolutePath BuiltInShipsFolder;

	[Serialize]
	[PortableHash]
	public CrewRules Crew;

	[Serialize]
	[PortableHash]
	public RoleRules Roles;

	[Serialize]
	[PortableHash]
	public CommandRules Commands;

	[Serialize]
	[PortableHash]
	public BuiltInFormation[] Formations;

	[Serialize]
	public CustomFormationSlotRules[] CustomFormations;

	[Serialize]
	[PortableHash]
	public GameRules Game;

	[Serialize]
	[PortableHash]
	public SimRules Simulation;

	[Serialize]
	public MapRules GalaxyMap;

	[Serialize]
	[PortableHash]
	public CareerModeRules CareerMode;

	[Serialize]
	[PortableHash]
	public CreativeModeRules CreativeMode;

	[Serialize]
	[PortableHash]
	public EliminationModeRules EliminationMode;

	[Serialize]
	[PortableHash]
	public ArenaModeRules ArenaMode;

	[Serialize]
	[PortableHash]
	public DominationModeRules DominationMode;

	[Serialize]
	[PortableHash]
	public BuildBattleModeRules BuildBattleMode;

	[Serialize]
	public CodexRules Codex;

	[Serialize]
	[ParallelDeserialize]
	[PortableHash]
	public Dictionary<ID<ShipAIRules>, ShipAIRules> ShipAIs;

	[Serialize]
	[PortableHash]
	public BuiltinShipsDatabase BuiltinShips;

	[Serialize]
	public PlanetRules Planets;

	[Serialize]
	public MenuRules Menus;

	[Serialize]
	public Dictionary<string, TextSprite> TextSprites;

	[Serialize]
	[ParallelDeserialize]
	public PostShaderRules[] PostShaders;

	[Serialize]
	public MusicRules Music;

	[Serialize]
	public int DecalLayers;

	private int? p_rulesHash;

	private readonly Dictionary<ID<ShipRules>, ShipRules> _shipRulesById = new Dictionary<ID<ShipRules>, ShipRules>();

	private readonly Dictionary<ID<BulletRules>, BulletRules> _bulletRulesById = new Dictionary<ID<BulletRules>, BulletRules>();

	private readonly Dictionary<ID<ResourceRules>, ResourceRules> _resourceRulesById = new Dictionary<ID<ResourceRules>, ResourceRules>();

	private readonly Dictionary<ID<DoodadRules>, DoodadRules> _doodadRulesById = new Dictionary<ID<DoodadRules>, DoodadRules>();

	private readonly Dictionary<ID<NebulaTypeRules>, NebulaTypeRules> _nebulaTypeRulesById = new Dictionary<ID<NebulaTypeRules>, NebulaTypeRules>();

	private readonly Dictionary<ID<FactionRules>, FactionRules> _factionRulesByID = new Dictionary<ID<FactionRules>, FactionRules>();

	private readonly ConcurrentDictionary<int, HitEffectRules> _hitEffectRulesByID = new ConcurrentDictionary<int, HitEffectRules>();

	/// <summary>
	/// Gets the cross-platform hash value for the game rules.
	/// </summary>
	public int RulesHash
	{
		get
		{
			StreamReader reader;
			if (!p_rulesHash.HasValue)
			{
				PortableHasher hasher = new PortableHasher();
				if (Environment.GetCommandLineArgs().Contains("--save-hash-log"))
				{
					StreamWriter writer = new StreamWriter(_GetHashlogPath());
					try
					{
						writer.WriteLine("0.30.5a");
						writer.WriteLine(BuildInfo.GitCommitHash);
						hasher.ObjectHashed += (object obj, int hash) =>
						{
							if (!hasher.IsInNondeterministicSection)
							{
								writer.WriteLine(_GetHashString(obj, hash));
							}
						};
						p_rulesHash = hasher.GetPortableHash(this);
					}
					finally
					{
						if (writer != null)
						{
							((IDisposable)writer).Dispose();
						}
					}
				}
				else if (Environment.GetCommandLineArgs().Contains("--check-hash-log"))
				{
					reader = new StreamReader(_GetHashlogPath());
					try
					{
						_ValidateHashLine("0.30.5a");
						_ValidateHashLine(BuildInfo.GitCommitHash);
						hasher.ObjectHashed += (object obj, int hash) =>
						{
							if (!hasher.IsInNondeterministicSection)
							{
								string actual = _GetHashString(obj, hash);
								_ValidateHashLine(actual);
							}
						};
						p_rulesHash = hasher.GetPortableHash(this);
					}
					finally
					{
						if (reader != null)
						{
							((IDisposable)reader).Dispose();
						}
					}
				}
				else
				{
					p_rulesHash = hasher.GetPortableHash(this);
				}
				Logger.Log($"Rules hash: {p_rulesHash}");
			}
			return p_rulesHash.Value;
			static string _GetHashString(object obj, int hash)
			{
				return $"{hash} ({obj})";
			}
			static string _GetHashlogPath()
			{
				return Paths.LogsFolder / "hashlog.txt";
			}
			void _ValidateHashLine(string actual)
			{
				string expected = reader.ReadLine();
			}
		}
	}

	/// <summary>
	/// Deserializes a Rules object from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private Rules(GenericSerialReader reader, ProgressTracker? pt)
	{
		SerialState.CurrentOperation.GetCustomObject<Action<Rules>>()(this);
		using (SerialState state = SerialState.BeginOperation())
		{
			state.SetCustomObject(_shipRulesById);
			state.SetCustomObject(_bulletRulesById);
			state.SetCustomObject(_resourceRulesById);
			state.SetCustomObject(_doodadRulesById);
			state.SetCustomObject(_nebulaTypeRulesById);
			state.SetCustomObject(_factionRulesByID);
			state.SetCustomObject(_hitEffectRulesByID);
			reader.ReflectiveRead(this, forceNoOption: false, pt);
		}
		foreach (var (name, sprite) in TextSprites)
		{
			TextAssetLibrary.AddImage(name, sprite.Sprite, sprite.ProportionalSize);
		}
	}

	/// <summary>
	/// Returns the ShipRules object matching the specified ID.
	/// </summary>
	public ShipRules GetShipRules(ID<ShipRules> id)
	{
		return _shipRulesById[id];
	}

	/// <summary>
	/// Attempts to retrieve the ShipRules matching the specified ID.
	/// </summary>
	public bool TryGetShipRules(ID<ShipRules> id, [MaybeNullWhen(false)] out ShipRules rules)
	{
		return _shipRulesById.TryGetValue(id, out rules);
	}

	/// <summary>
	/// Returns whether there is a ShipRules matching the specified ID.
	/// </summary>
	public bool HasShipRules(ID<ShipRules> id)
	{
		return _shipRulesById.ContainsKey(id);
	}

	/// <summary>
	/// Returns the BulletRules object matching the specified ID.
	/// </summary>
	public BulletRules GetBulletRules(ID<BulletRules> id)
	{
		return _bulletRulesById[id];
	}

	/// <summary>
	/// Attempts to retrieve the BulletRules matching the specified ID.
	/// </summary>
	public bool TryGetBulletRules(ID<BulletRules> id, [MaybeNullWhen(false)] out BulletRules rules)
	{
		return _bulletRulesById.TryGetValue(id, out rules);
	}

	/// <summary>
	/// Returns whether there is a BulletRules matching the specified ID.
	/// </summary>
	public bool HasBulletRules(ID<BulletRules> id)
	{
		return _bulletRulesById.ContainsKey(id);
	}

	/// <summary>
	/// Returns the ResourceRules with the specified ID.
	/// </summary>
	public ResourceRules GetResourceRules(ID<ResourceRules> id)
	{
		return _resourceRulesById[id];
	}

	/// <summary>
	/// Attempts to retrieve the ResourceRules matching the specified ID.
	/// </summary>
	public bool TryGetResourceRules(ID<ResourceRules> id, [MaybeNullWhen(false)] out ResourceRules rules)
	{
		return _resourceRulesById.TryGetValue(id, out rules);
	}

	/// <summary>
	/// Returns whether there is a ResourceRules matching the specified ID.
	/// </summary>
	public bool HasResourceRules(ID<ResourceRules> id)
	{
		return _resourceRulesById.ContainsKey(id);
	}

	/// <summary>
	/// Returns the DoodadRules with the specified ID.
	/// </summary>
	public DoodadRules GetDoodadRules(ID<DoodadRules> id)
	{
		return _doodadRulesById[id];
	}

	/// <summary>
	/// Attempts to retrieve the DoodadRules matching the specified ID.
	/// </summary>
	public bool TryGetDoodadRules(ID<DoodadRules> id, [MaybeNullWhen(false)] out DoodadRules rules)
	{
		return _doodadRulesById.TryGetValue(id, out rules);
	}

	/// <summary>
	/// Returns whether there is a DoodadRules matching the specified ID.
	/// </summary>
	public bool HasDoodadRules(ID<DoodadRules> id)
	{
		return _doodadRulesById.ContainsKey(id);
	}

	/// <summary>
	/// Returns the NebulaTypeRules with the specified ID.
	/// </summary>
	public NebulaTypeRules GetNebulaTypeRules(ID<NebulaTypeRules> id)
	{
		return _nebulaTypeRulesById[id];
	}

	/// <summary>
	/// Attempts to retrieve the NebulaTypeRules matching the specified ID.
	/// </summary>
	public bool TryGetNebulaTypeRules(ID<NebulaTypeRules> id, [MaybeNullWhen(false)] out NebulaTypeRules rules)
	{
		return _nebulaTypeRulesById.TryGetValue(id, out rules);
	}

	/// <summary>
	/// Returns whether there is a NebulaTypeRules matching the specified ID.
	/// </summary>
	public bool HasNebulaTypeRules(ID<NebulaTypeRules> id)
	{
		return _nebulaTypeRulesById.ContainsKey(id);
	}

	/// <summary>
	/// Returns the FactionRules with the specified ID.
	/// </summary>
	public FactionRules GetFactionRules(ID<FactionRules> id)
	{
		return _factionRulesByID[id];
	}

	/// <summary>
	/// Attempts to retrieve the FactionRules matching the specified ID.
	/// </summary>
	public bool TryGetFactionRules(ID<FactionRules> id, [MaybeNullWhen(false)] out FactionRules rules)
	{
		return _factionRulesByID.TryGetValue(id, out rules);
	}

	/// <summary>
	/// Returns whether there is a FactionRules matching the specified ID.
	/// </summary>
	public bool HasFactionRules(ID<FactionRules> id)
	{
		return _factionRulesByID.ContainsKey(id);
	}

	/// <summary>
	/// Returns the <see cref="T:Cosmoteer.Simulation.HitEffects.HitEffectRules" /> specified by <paramref name="id" />.
	/// </summary>
	public HitEffectRules GetHitEffectRules(int id)
	{
		return _hitEffectRulesByID[id];
	}

	/// <summary>
	/// Attempts to retrieve the <see cref="T:Cosmoteer.Simulation.HitEffects.HitEffectRules" /> specified by <paramref name="id" /> and returns whether it was successful.
	/// </summary>
	public bool TryGetHitEffectRules(int id, [NotNullWhen(true)] out HitEffectRules? rules)
	{
		return _hitEffectRulesByID.TryGetValue(id, out rules);
	}

	/// <summary>
	/// Returns whether there is a HitEffectRules matching the specified ID.
	/// </summary>
	public bool HasHitEffectRules(int id)
	{
		return _hitEffectRulesByID.ContainsKey(id);
	}
}
