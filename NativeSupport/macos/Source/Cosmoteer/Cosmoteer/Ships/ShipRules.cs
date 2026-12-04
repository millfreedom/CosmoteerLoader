using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores rules about ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class ShipRules
{
	/// <summary>
	/// Stores a category with its associated limit.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	private class CategoryLimit
	{
		[Serialize]
		[PortableHash]
		public readonly ID<PartCategory> Category;

		[Serialize(Optional = true, DefaultValue = 0)]
		[PortableHash]
		public readonly int Min;

		[Serialize(Optional = true, DefaultValue = int.MaxValue)]
		[PortableHash]
		public readonly int Max;
	}

	/// <summary>
	/// Stores a category with its associated nouns.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class CategoryNounData
	{
		[Serialize]
		public readonly ID<PartCategory> Category;

		[Serialize]
		public readonly KeyString SingularKey;

		[Serialize]
		public readonly KeyString PluralKey;
	}

	[Serialize]
	[PortableHash]
	public ID<ShipRules> ID;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<ShipRules>[]? OtherIDs;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ShipScale;

	[Serialize]
	public KeyString NameKey;

	[Serialize(ProgressWeight = 100f)]
	[ParallelDeserialize]
	[PortableHash]
	public PartRules[] Parts;

	[Serialize]
	[PortableHash]
	public DoorRules[] Doors;

	[Serialize]
	[PortableHash]
	public ID<DoorRules> DefaultDoorID;

	[Serialize]
	public ExternalWallRules ExternalWalls;

	[Serialize]
	public ExternalWallRules ExternalRoofWalls;

	[Serialize]
	[PortableHash]
	public IntRect MaxBorders;

	[Serialize]
	[PortableHash]
	public float MaxAbsLinearVelocity;

	[Serialize]
	[PortableHash]
	public float MaxAbsAngularVelocity;

	[Serialize]
	public Dictionary<ID<ShipRenderLayerRules>, ShipRenderLayerRules> RenderLayers;

	[Serialize]
	public ShipBlueprintRules Blueprints;

	[Serialize]
	public ShipRedprintRules Redprints;

	[Serialize(Optional = true)]
	[PortableHash]
	public ILinearDragSolverRules? LinearDrag;

	[Serialize(Optional = true)]
	[PortableHash]
	public IAngularDragSolverRules? AngularDrag;

	[Serialize]
	[PortableHash]
	public float Restitution;

	[Serialize(Optional = true)]
	[PortableHash]
	public float RotationalInertiaFactor = 1f;

	[Serialize]
	[PortableHash]
	public Range<Time> ThrusterUpdateInterval;

	[Serialize]
	[PortableHash]
	public Range<float> ThrusterUpdateIntervalOverrideSpeedRange;

	[Serialize]
	[PortableHash]
	public int ThrusterSolverIterations;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MaxLinearMagicAcceleration;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MaxAngularMagicAcceleration;

	[Serialize]
	[PortableHash]
	public Time UncommandedThrusterShutdownDelay;

	[Serialize]
	[PortableHash]
	public float MaxRampUpTimeForDeceleration;

	[Serialize]
	[PortableHash]
	public float TargetReachedDistanceSizeRatio;

	[Serialize]
	[PortableHash]
	public float TargetResetDistanceSizeRatio;

	[Serialize]
	[PortableHash]
	public float AdjustRotationVelocity;

	[Serialize]
	[PortableHash]
	public float VelocityCalculateFactor;

	[Serialize]
	[PortableHash]
	public float TooCloseVelocityOverrideStrength;

	[Serialize]
	[PortableHash]
	public float AngularVelocityCalculateFactor;

	[Serialize]
	[PortableHash]
	public float RetroVelocityCalculateFactor;

	[Serialize]
	[PortableHash]
	public float RetroAngularVelocityCalculateFactor;

	[Serialize]
	[PortableHash]
	public Range<Angle> AngleSatisfiedThreshold;

	[Serialize]
	[PortableHash]
	public Range<float> HorizontalSatisfiedThreshold;

	[Serialize]
	[PortableHash]
	public Range<float> DecelerationDistanceDtRange;

	[Serialize]
	[PortableHash]
	public float DecelerationDistanceDtSpeedRatio;

	[Serialize]
	[PortableHash]
	public int ForwardThrustRatioHistoryCount;

	[Serialize]
	[PortableHash]
	public float ArrivalTimeOptimisticBuffer;

	[Serialize]
	[PortableHash]
	public float ArrivalTimeRampDown;

	[Serialize]
	[PortableHash]
	public float OrbitModeRadiusFactor;

	[Serialize]
	[PortableHash]
	public int MaxPartSearchIterations;

	[Serialize]
	[PortableHash]
	public Time SupplierSearchInterval;

	[Serialize]
	[PortableHash]
	public float SelfDestructForce;

	[Serialize]
	[PortableHash]
	public float BaseSightRadius;

	[Serialize]
	[PortableHash]
	public float BaseRadarRadius;

	[Serialize]
	[PortableHash]
	public float MinCommsRadius;

	[Serialize]
	[PortableHash]
	public float WeaponActivationEnemyCheckRadius;

	[Serialize]
	[PortableHash]
	public float DefaultTargetingRangeExtension;

	[Serialize]
	[PortableHash]
	public float MapJumpFuelCostPerMass;

	[Serialize]
	[PortableHash]
	public float MapJumpFuelCostPerMassDistance;

	[Serialize]
	[PortableHash]
	public float MapJumpDistanceExponent;

	[Serialize]
	[PortableHash]
	public float LocalJumpFuelCostPerMass;

	[Serialize]
	[PortableHash]
	public float LocalJumpFuelCostPerMassDistance;

	[Serialize]
	[PortableHash]
	public float LocalJumpDistanceExponent;

	[Serialize]
	[PortableHash]
	public float LocalJumpMinDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ImmuneToEnvDamage;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AlwaysVisibleInNebulas;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsAsteroid;

	[Serialize]
	[PortableHash]
	public bool JunkBlocksWeaponLOS;

	[Serialize]
	[PortableHash]
	public ShipRoofRules Roofs;

	[Serialize]
	public ShipFtlEffectRules FtlEffects;

	[Serialize]
	[PortableHash]
	public int DefaultCollectNuggetPriority;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartRules>? AssociateCollectNuggetJobWithPart;

	[Serialize]
	[PortableHash]
	public int DefaultEjectNuggetPriority;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartRules>? AssociateEjectNuggetJobWithPart;

	[Serialize]
	[PortableHash]
	public int DefaultSalvagePriority;

	[Serialize]
	[PortableHash]
	public int DefaultConstructPriority;

	[Serialize]
	[PortableHash]
	public int DefaultDeconstructPriority;

	[Serialize]
	[PortableHash]
	public int DefaultRepairPriority;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartRules>? AssociateSalvageJobWithPart;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartRules>? AssociateConstructJobWithPart;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartRules>? AssociateDeconstructJobWithPart;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartRules>? AssociateRepairJobWithPart;

	[Serialize]
	[PortableHash]
	public float DefaultConstructionWorkPerHealth;

	[Serialize]
	[PortableHash]
	public float DefaultWorkPerRepairedHealth;

	[Serialize]
	[PortableHash]
	public int ConstructionResourceSearchesPerTick;

	[Serialize]
	[PortableHash]
	public int ConstructionNuggetSinkSearchesPerTick;

	[Serialize]
	[PortableHash]
	public float MaxCrewExitShipSpeed;

	[Serialize(Optional = true)]
	[PortableHash]
	public ConstructionMode? OverrideConstructionMode;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool SalvagingDisabledSuppressesResourceDrops;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time WeaponFireRevealDuration;

	[Serialize(Alias = "CategoryLimits")]
	[PortableHash]
	private CategoryLimit[] _categoryLimits;

	[Serialize(Alias = "CategoryNouns")]
	private CategoryNounData[] _categoryNouns;

	[Serialize(Optional = true)]
	public VitalCategoryInfo[]? VitalCategories;

	public readonly List<ShipRenderLayerRules> LowestRenderLayers = new List<ShipRenderLayerRules>();

	public readonly List<ShipRenderLayerRules> LowRenderLayers = new List<ShipRenderLayerRules>();

	public readonly List<ShipRenderLayerRules> MiddleRenderLayers = new List<ShipRenderLayerRules>();

	public readonly List<ShipRenderLayerRules> HighRenderLayers = new List<ShipRenderLayerRules>();

	public readonly List<ShipRenderLayerRules> HighestRenderLayers = new List<ShipRenderLayerRules>();

	/// <summary>
	/// Parameters for constructing the <see cref="F:Cosmoteer.Ships.ShipRules.IndicatorAtlases" />.
	/// </summary>
	[Serialize]
	public AtlasTextureParams IndicatorAtlasParams;

	/// <summary>
	/// The atlas textures for rendering indicators on ships.
	/// </summary>
	public Texture[]? IndicatorAtlases;

	/// <summary>
	/// The status indicator <see cref="F:Cosmoteer.Ships.Statuses.StatusTypes.AtlasTextures" />, followed by atlases for sprites returned by <see cref="M:Cosmoteer.Ships.ShipRules.GetIndicatorAtlasSprites" />.
	/// </summary>
	public Texture[]? CombinedIndicatorAtlases;

	public readonly Dictionary<PriorityKey, int> DefaultPriorities = new Dictionary<PriorityKey, int>();

	public readonly Dictionary<ID<ResourceRules>, List<PartRules>> SupplierPartsByType = new Dictionary<ID<ResourceRules>, List<PartRules>>();

	public readonly Dictionary<ID<ResourceRules>, List<PartRules>> ConsumerPartsByType = new Dictionary<ID<ResourceRules>, List<PartRules>>();

	public readonly HashSet<ID<ResourceRules>> ConstructionResources = new HashSet<ID<ResourceRules>>();

	public Dictionary<ID<PartCategory>, int> CategoryMinimums { get; }

	public Dictionary<ID<PartCategory>, int> CategoryMaximums { get; }

	public ReadOnlyDictionary<ID<PartRules>, PartRules> PartsByID { get; }

	public ReadOnlyDictionary<ID<DoorRules>, DoorRules> DoorsByID { get; }

	/// <summary>
	/// Gets the default door to use when auto-creating doors or assigning a type to a legacy ship save,
	/// or null if the ship has no default door.
	/// </summary>
	public DoorRules? DefaultDoor
	{
		get
		{
			DoorsByID.TryGetValue(DefaultDoorID, out DoorRules ret);
			return ret;
		}
	}

	/// <summary>
	/// Gets the fastest crew speed factor of all parts.
	/// </summary>
	public float FastestCrewSpeedFactor { get; }

	/// <summary>
	/// Gets the slowest crew speed factor of all parts.
	/// </summary>
	public float SlowestCrewSpeedFactor { get; }

	/// <summary>
	/// Gets the maximum borders of this ship in diagonal coordinates.
	/// </summary>
	public IntRect MaxDiagonalBorders => IntRect.FromEdges(MaxBorders.Left + MaxBorders.Top, MaxBorders.Top - MaxBorders.Right, MaxBorders.Right + MaxBorders.Bottom, MaxBorders.Bottom - MaxBorders.Left);

	/// <summary>
	/// Deserializes a ShipRules object from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private ShipRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		using (pt?.BeginSubOperation(1f, null, 0.5f))
		{
			reader.ReflectiveRead(this, forceNoOption: false, pt);
		}
		int dotIndex = ID.ToString().IndexOf('.');
		if (dotIndex < 1 || dotIndex >= ID.ToString().Length - 1)
		{
			throw new Exception($"Ship ID '{ID}' must be in the form of 'author_name.ship_name'.");
		}
		if (GameApp.IsDemo && !DemoWhitelists.ShipIDs.Contains(ID.ToString()))
		{
			throw new Exception($"Ship ID '{ID}' cannot be used in the Demo.");
		}
		Dictionary<ID<ShipRules>, ShipRules> rulesById = SerialState.CurrentOperation.GetCustomObject<Dictionary<ID<ShipRules>, ShipRules>>();
		lock (rulesById)
		{
			rulesById.Add(ID, this);
			if (OtherIDs != null)
			{
				ID<ShipRules>[] otherIDs = OtherIDs;
				foreach (ID<ShipRules> id in otherIDs)
				{
					rulesById.Add(id, this);
				}
			}
		}
		Dictionary<ID<PartRules>, PartRules> partsByID = new Dictionary<ID<PartRules>, PartRules>();
		PartRules[] parts = Parts;
		foreach (PartRules part in parts)
		{
			if (GameApp.IsDemo && !part.NotInDemo && !DemoWhitelists.PartIDs.Contains((ID.ToString(), part.ID.ToString())))
			{
				throw new Exception($"Part ID '{ID}/{part.ID}' cannot be used in the Demo.");
			}
			foreach (ID<PartRules> id2 in part.GetAllIDs())
			{
				if (!partsByID.TryAdd(id2, part))
				{
					throw new InvalidOperationException("Duplicate part ID: " + id2);
				}
			}
			(ID<ResourceRules>, int)[] resources = part.Resources;
			for (int k = 0; k < resources.Length; k++)
			{
				(ID<ResourceRules>, int) resource = resources[k];
				ConstructionResources.Add(resource.Item1);
			}
		}
		PartsByID = new ReadOnlyDictionary<ID<PartRules>, PartRules>(partsByID);
		Dictionary<ID<DoorRules>, DoorRules> doorsByID = new Dictionary<ID<DoorRules>, DoorRules>();
		DoorRules[] doors = Doors;
		foreach (DoorRules door in doors)
		{
			foreach (ID<DoorRules> id3 in door.GetAllIDs())
			{
				if (!doorsByID.TryAdd(id3, door))
				{
					throw new InvalidOperationException("Duplicate door ID: " + id3);
				}
			}
		}
		DoorsByID = new ReadOnlyDictionary<ID<DoorRules>, DoorRules>(doorsByID);
		CategoryMinimums = new Dictionary<ID<PartCategory>, int>();
		CategoryMaximums = new Dictionary<ID<PartCategory>, int>();
		CategoryLimit[] categoryLimits = _categoryLimits;
		foreach (CategoryLimit catLimit in categoryLimits)
		{
			CategoryMinimums.Add(catLimit.Category, catLimit.Min);
			CategoryMaximums.Add(catLimit.Category, catLimit.Max);
		}
		FastestCrewSpeedFactor = Parts.Max((PartRules p) => p.GetMaxCrewSpeedFactor());
		SlowestCrewSpeedFactor = Parts.Min((PartRules p) => p.GetMinCrewSpeedFactor(includeZero: false));
		PartRules[] parts2 = Parts;
		foreach (PartRules partRules in parts2)
		{
			partRules.ShipRules = this;
		}
		DoorRules[] doors2 = Doors;
		foreach (DoorRules doorRules in doors2)
		{
			doorRules.ShipRules = this;
		}
		List<Action> atlasTasks = new List<Action>();
		foreach (KeyValuePair<ID<ShipRenderLayerRules>, ShipRenderLayerRules> renderLayer in RenderLayers)
		{
			ID<ShipRenderLayerRules> layerID;
			ShipRenderLayerRules layer;
			(layerID, layer) = renderLayer;
			atlasTasks.Add(() =>
			{
				AtlasTools.BuildAtlases(GetAtlasSprites(layerID), layer.AtlasTextureParams, layer.HasNormals, out Texture[] baseAtlases, out Texture[] normalsXYAtlases, out Texture[] normalsZAAtlases);
				if (baseAtlases != null)
				{
					layer.AtlasTextures = new (Texture, Texture, Texture)[baseAtlases.Length];
					for (int n = 0; n < layer.AtlasTextures.Length; n++)
					{
						layer.AtlasTextures[n] = (Base: baseAtlases[n], NormalsXY: (normalsXYAtlases != null) ? normalsXYAtlases[n] : null, NormalsZA: (normalsZAAtlases != null) ? normalsZAAtlases[n] : null);
						baseAtlases[n].DebugName = $"{layerID}#{n} (RGB)";
						if (normalsXYAtlases != null)
						{
							normalsXYAtlases[n].DebugName = $"{layerID}#{n} (XY normals)";
						}
						if (normalsZAAtlases != null)
						{
							normalsZAAtlases[n].DebugName = $"{layerID}#{n} (ZA normals)";
						}
					}
				}
			});
		}
		atlasTasks.Add(() =>
		{
			AtlasTools.BuildAtlases(GetBlueprintsAtlasSprites(), Blueprints.AtlasTextureParams, loadNormals: false, out Texture[] baseAtlases, out Texture[] _, out Texture[] _);
			if (baseAtlases != null)
			{
				Blueprints.AtlasTextures = baseAtlases;
				Redprints.AtlasTextures = baseAtlases;
				for (int n = 0; n < baseAtlases.Length; n++)
				{
					baseAtlases[n].DebugName = $"blueprints#{n}";
				}
			}
		});
		atlasTasks.Add(() =>
		{
			AtlasTools.BuildAtlases(Redprints.GetIndicatorsAtlasSprites(), Redprints.RepairIndicatorAtlasTextureParams, loadNormals: false, out Texture[] baseAtlases, out Texture[] _, out Texture[] _);
			if (baseAtlases != null)
			{
				Redprints.IndicatorsAtlasTextures = baseAtlases;
				for (int n = 0; n < baseAtlases.Length; n++)
				{
					baseAtlases[n].DebugName = $"indicators#{n}";
				}
			}
		});
		atlasTasks.Add(() =>
		{
			AtlasSprite[] array = GetIndicatorAtlasSprites().ToArray();
			AtlasTools.BuildAtlases(array, IndicatorAtlasParams, loadNormals: false, out IndicatorAtlases, out Texture[] normalsXYAtlases, out Texture[] normalsZAAtlases);
			if (IndicatorAtlases != null)
			{
				Texture[] atlasTextures = GameApp.Rules.Statuses.AtlasTextures;
				int num6 = atlasTextures.Length;
				AtlasSprite[] array2 = array;
				for (int n = 0; n < array2.Length; n++)
				{
					array2[n].SubLayerIndex += num6;
				}
				normalsZAAtlases = atlasTextures;
				normalsXYAtlases = IndicatorAtlases;
				int num7 = 0;
				Texture[] array3 = new Texture[normalsZAAtlases.Length + normalsXYAtlases.Length];
				ReadOnlySpan<Texture> readOnlySpan = new ReadOnlySpan<Texture>(normalsZAAtlases);
				readOnlySpan.CopyTo(new Span<Texture>(array3).Slice(num7, readOnlySpan.Length));
				num7 += readOnlySpan.Length;
				ReadOnlySpan<Texture> readOnlySpan2 = new ReadOnlySpan<Texture>(normalsXYAtlases);
				readOnlySpan2.CopyTo(new Span<Texture>(array3).Slice(num7, readOnlySpan2.Length));
				num7 += readOnlySpan2.Length;
				CombinedIndicatorAtlases = array3;
			}
		});
		using (pt?.BeginSubOperation(atlasTasks.Count, "Atlases", 0.5f))
		{
			if (ParallelDeserializeAttribute.EnableParallelDeserialization)
			{
				List<Task> parallelTasks = new List<Task>();
				for (int i2 = 0; i2 < atlasTasks.Count; i2++)
				{
					parallelTasks.Add(Task.Run(atlasTasks[i2]));
				}
				if (pt != null)
				{
					using (pt.BeginSubOperation(parallelTasks.Count))
					{
						while (parallelTasks.Count > 0)
						{
							int i3 = Task.WaitAny(parallelTasks.ToArray());
							parallelTasks.RemoveAt(i3);
							pt.IncreaseProgress(1f);
						}
					}
				}
				else
				{
					Task.WaitAll(parallelTasks.ToArray());
				}
			}
			else
			{
				for (int i4 = 0; i4 < atlasTasks.Count; i4++)
				{
					using (pt?.BeginSubOperation(1f, i4.ToString()))
					{
						atlasTasks[i4]();
					}
				}
			}
		}
		foreach (ShipRenderLayerRules layer2 in RenderLayers.Values)
		{
			switch (layer2.RenderStage)
			{
			case ShipRenderStage.Lowest:
			{
				int insertIndex = LowestRenderLayers.BinarySearch(layer2);
				if (insertIndex < 0)
				{
					insertIndex = ~insertIndex;
				}
				LowestRenderLayers.Insert(insertIndex, layer2);
				break;
			}
			case ShipRenderStage.Low:
			{
				int insertIndex = LowRenderLayers.BinarySearch(layer2);
				if (insertIndex < 0)
				{
					insertIndex = ~insertIndex;
				}
				LowRenderLayers.Insert(insertIndex, layer2);
				break;
			}
			case ShipRenderStage.Middle:
			{
				int insertIndex = MiddleRenderLayers.BinarySearch(layer2);
				if (insertIndex < 0)
				{
					insertIndex = ~insertIndex;
				}
				MiddleRenderLayers.Insert(insertIndex, layer2);
				break;
			}
			case ShipRenderStage.High:
			{
				int insertIndex = HighRenderLayers.BinarySearch(layer2);
				if (insertIndex < 0)
				{
					insertIndex = ~insertIndex;
				}
				HighRenderLayers.Insert(insertIndex, layer2);
				break;
			}
			case ShipRenderStage.Highest:
			{
				int insertIndex = HighestRenderLayers.BinarySearch(layer2);
				if (insertIndex < 0)
				{
					insertIndex = ~insertIndex;
				}
				HighestRenderLayers.Insert(insertIndex, layer2);
				break;
			}
			default:
				throw new NotSupportedException($"Unknown ShipRenderStage '{layer2.RenderStage}'.");
			}
		}
		if (AssociateCollectNuggetJobWithPart.HasValue)
		{
			PartRules part2 = PartsByID[AssociateCollectNuggetJobWithPart.Value];
			AssociateCollectNuggetJobWithPart = part2.ID;
			PriorityKey key = new PriorityKey(part2.ID, ResourceTransferJob.FakeCollectJobComponentID);
			part2.PriorityInfos.Add(new PriorityInfo(key, Strings.KeyString("JobNames/CollectNuggets"), DefaultCollectNuggetPriority, -1));
		}
		if (AssociateEjectNuggetJobWithPart.HasValue)
		{
			PartRules part3 = PartsByID[AssociateEjectNuggetJobWithPart.Value];
			AssociateEjectNuggetJobWithPart = part3.ID;
			PriorityKey key2 = new PriorityKey(part3.ID, ResourceTransferJob.FakeEjectJobComponentID);
			part3.PriorityInfos.Add(new PriorityInfo(key2, Strings.KeyString("JobNames/EjectNuggets"), DefaultEjectNuggetPriority, -1));
		}
		if (AssociateSalvageJobWithPart.HasValue)
		{
			PartRules part4 = PartsByID[AssociateSalvageJobWithPart.Value];
			AssociateSalvageJobWithPart = part4.ID;
			PriorityKey key3 = new PriorityKey(part4.ID, SalvageJob.FakeSalvageComponentID);
			part4.PriorityInfos.Add(new PriorityInfo(key3, Strings.KeyString("JobNames/Salvage"), DefaultSalvagePriority, -1));
		}
		if (AssociateConstructJobWithPart.HasValue)
		{
			PartRules part5 = PartsByID[AssociateConstructJobWithPart.Value];
			AssociateConstructJobWithPart = part5.ID;
			PriorityKey key4 = new PriorityKey(part5.ID, ConstructPartJob.FakeComponentID);
			part5.PriorityInfos.Add(new PriorityInfo(key4, Strings.KeyString("JobNames/Construct"), DefaultConstructPriority, -1));
		}
		if (AssociateDeconstructJobWithPart.HasValue)
		{
			PartRules part6 = partsByID[AssociateDeconstructJobWithPart.Value];
			AssociateDeconstructJobWithPart = part6.ID;
			PriorityKey key5 = new PriorityKey(part6.ID, SalvageJob.FakeDeconstructComponentID);
			part6.PriorityInfos.Add(new PriorityInfo(key5, Strings.KeyString("JobNames/Deconstruct"), DefaultDeconstructPriority, -1));
		}
		if (AssociateRepairJobWithPart.HasValue)
		{
			PartRules part7 = PartsByID[AssociateRepairJobWithPart.Value];
			AssociateRepairJobWithPart = part7.ID;
			PriorityKey key6 = new PriorityKey(part7.ID, RepairPartJob.FakeComponentID);
			part7.PriorityInfos.Add(new PriorityInfo(key6, Strings.KeyString("JobNames/Repair"), DefaultRepairPriority, -1));
		}
		_AddStatusJobPriorities();
		PartRules[] parts3 = Parts;
		foreach (PartRules part8 in parts3)
		{
			foreach (PriorityInfo info in part8.PriorityInfos)
			{
				DefaultPriorities.TryAdd(info.Key, info.DefaultPriority);
			}
		}
		PartRules[] parts4 = Parts;
		foreach (PartRules part9 in parts4)
		{
			if (part9.CanBeResourceSupplierForTypes == null)
			{
				continue;
			}
			foreach (ID<ResourceRules> upstreamType in part9.CanBeResourceSupplierForTypes)
			{
				_MarkDownstreamSuppliers(part9, upstreamType, upstreamType);
			}
		}
		PartRules[] parts5 = Parts;
		foreach (PartRules part10 in parts5)
		{
			if (part10.CanBeResourceSupplierForTypes != null)
			{
				foreach (ID<ResourceRules> id4 in part10.CanBeResourceSupplierForTypes)
				{
					if (!SupplierPartsByType.TryGetValue(id4, out List<PartRules> list))
					{
						SupplierPartsByType.Add(id4, list = new List<PartRules>());
					}
					list.Add(part10);
				}
			}
			if (part10.CanBeResourceSupplierTargetForTypes == null)
			{
				continue;
			}
			foreach (ID<ResourceRules> id5 in part10.CanBeResourceSupplierTargetForTypes)
			{
				if (!ConsumerPartsByType.TryGetValue(id5, out List<PartRules> list2))
				{
					ConsumerPartsByType.Add(id5, list2 = new List<PartRules>());
				}
				list2.Add(part10);
			}
		}
		_PopulateEditorChildParts();
		void _AddStatusJobPriorities()
		{
			foreach (StatusType statusType in GameApp.Rules.Statuses)
			{
				StatusType.StatusResourceSinkRules sinkRules = statusType.ResourceSink;
				if (sinkRules != null)
				{
					ID<PartRules>? associateJobWithPart = sinkRules.AssociateJobWithPart;
					if (associateJobWithPart.HasValue)
					{
						ID<PartRules> jobPart = associateJobWithPart.GetValueOrDefault();
						if (PartsByID.TryGetValue(jobPart, out PartRules partRules2))
						{
							PriorityKey key7 = new PriorityKey(partRules2.ID, StatusDeliveryJob.FakeComponentID);
							partRules2.PriorityInfos.Add(new PriorityInfo(key7, sinkRules.JobNameKey, sinkRules.DefaultPriority, sinkRules.PrioritySortOrder));
						}
					}
				}
			}
		}
		void _MarkDownstreamSuppliers(PartRules partRules2, ID<ResourceRules> iD2, ID<ResourceRules> neededType)
		{
			if (!partRules2.CanBeResourceSupplierTargetForType(neededType))
			{
				if (partRules2.IsDownstreamResourceSupplierForTypes == null)
				{
					HashSet<ID<ResourceRules>> hashSet = (partRules2.IsDownstreamResourceSupplierForTypes = new HashSet<ID<ResourceRules>>());
				}
				if (partRules2.IsDownstreamResourceSupplierForTypes.Add(iD2) && partRules2.CanBeResourceSupplierTargetForTypes != null)
				{
					foreach (ID<ResourceRules> needsType in partRules2.CanBeResourceSupplierTargetForTypes)
					{
						PartRules[] parts6 = Parts;
						foreach (PartRules supplierPart in parts6)
						{
							if (supplierPart.CanBeResourceSupplierForType(needsType))
							{
								_MarkDownstreamSuppliers(supplierPart, iD2, needsType);
							}
						}
					}
				}
			}
		}
		void _PopulateEditorChildParts()
		{
			PartRules[] parts6 = Parts;
			foreach (PartRules part11 in parts6)
			{
				EditorParentPart[] editorParentParts = part11.EditorParentParts;
				if (editorParentParts != null && editorParentParts.Length > 0)
				{
					EditorParentPart[] editorParentParts2 = part11.EditorParentParts;
					for (int num6 = 0; num6 < editorParentParts2.Length; num6++)
					{
						EditorParentPart parent = editorParentParts2[num6];
						if (PartsByID.TryGetValue(parent.Parent, out PartRules parentRules))
						{
							parentRules.EditorChildParts.Add(part11);
						}
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns the maximum number of parts that can exist in the specified category.
	/// </summary>
	public int GetCategoryMax(ID<PartCategory> category)
	{
		return CategoryMaximums.GetValueOrDefault(category, int.MaxValue);
	}

	/// <summary>
	/// Returns the minimum number of parts that a ship must have in the specified category.
	/// </summary>
	public int GetCategoryMin(ID<PartCategory> category)
	{
		return CategoryMinimums.GetValueOrDefault(category, 0);
	}

	/// <summary>
	/// Returns the singular noun for the specified category.
	/// </summary>
	public ITextProvider GetCategorySingularNoun(ID<PartCategory> category)
	{
		ITextProvider textProvider = _categoryNouns.FirstOrDefault((CategoryNounData cnd) => cnd.Category == category)?.SingularKey;
		return textProvider ?? new SimpleTextProvider(category.ToString(), null);
	}

	/// <summary>
	/// Returns the plural noun for the specified category.
	/// </summary>
	public ITextProvider GetCategoryPluralNoun(ID<PartCategory> category)
	{
		ITextProvider textProvider = _categoryNouns.FirstOrDefault((CategoryNounData cnd) => cnd.Category == category)?.PluralKey;
		return textProvider ?? new SimpleTextProvider(category.ToString(), null);
	}

	/// <summary>
	/// Returns all of the atlas sprites for the ship.
	/// </summary>
	public IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		foreach (AtlasSprite item in Parts.SelectMany((PartRules p) => p.GetAtlasSprites(layerID)))
		{
			yield return item;
		}
		foreach (AtlasSprite item2 in Doors.SelectMany((DoorRules d) => d.GetAtlasSprites(layerID)))
		{
			yield return item2;
		}
		foreach (AtlasSprite atlasSprite in ExternalWalls.GetAtlasSprites(layerID))
		{
			yield return atlasSprite;
		}
		foreach (AtlasSprite atlasSprite2 in ExternalRoofWalls.GetAtlasSprites(layerID))
		{
			yield return atlasSprite2;
		}
	}

	/// <summary>
	/// Returns only the indicator atlas sprites for this ship.
	/// </summary>
	public IEnumerable<AtlasSprite> GetIndicatorAtlasSprites()
	{
		foreach (AtlasSprite item in Parts.SelectMany((PartRules p) => p.GetIndicatorAtlasSprites()))
		{
			yield return item;
		}
	}

	/// <summary>
	/// Returns all of the atlas sprites for the blueprints.
	/// </summary>
	public IEnumerable<AtlasSprite> GetBlueprintsAtlasSprites()
	{
		foreach (AtlasSprite item in Parts.SelectMany((PartRules p) => p.GetBlueprintsAtlasSprites()))
		{
			yield return item;
		}
		foreach (AtlasSprite item2 in Doors.SelectMany((DoorRules d) => d.GetBlueprintsAtlasSprites()))
		{
			yield return item2;
		}
		foreach (AtlasSprite atlasSprite in Blueprints.ExternalWalls.GetAtlasSprites())
		{
			yield return atlasSprite;
		}
	}

	/// <summary>
	/// Upgrades the specified PartSaveData with any necessary changes and returns the upgrading PartSaveData.
	/// </summary>
	/// <param name="idChanged">Outputs true if the ID of the part has changed.</param>
	/// <returns>True if the PartSaveData is valid.</returns>
	public bool TryUpgradePartSaveData(ref PartSaveData psd, out bool idChanged)
	{
		idChanged = false;
		if (PartsByID.TryGetValue(psd.ID, out PartRules pr))
		{
			HashSet<ID<PartRules>>? flipWhenLoadingIDs = pr.FlipWhenLoadingIDs;
			if (flipWhenLoadingIDs != null && flipWhenLoadingIDs.Contains(psd.ID))
			{
				psd.FlipX = true;
			}
			if (psd.ID != pr.ID)
			{
				psd.ID = pr.ID;
				idChanged = true;
			}
			if (!pr.IsRotateable)
			{
				psd.Rotation = 0;
			}
			if (!pr.IsFlippable)
			{
				psd.FlipX = false;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Upgrades the specified PartSaveData with any necessary changes and returns the upgrading PartSaveData.
	/// </summary>
	/// <returns>True if the PartSaveData is valid.</returns>
	public bool TryUpgradePartSaveData(ref PartSaveData psd, ICollection<PartSaveData>? checkCollection)
	{
		if (TryUpgradePartSaveData(ref psd, out var idChanged))
		{
			if (idChanged && checkCollection != null)
			{
				return !checkCollection.Contains(psd);
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Upgrades the specified PartSaveData with any necessary changes and returns the upgrading PartSaveData.
	/// </summary>
	/// <returns>True if the PartSaveData is valid.</returns>
	public bool TryUpgradePartSaveData<TId>(ref PartSaveData psd, TId tupleValue, ICollection<(PartSaveData, TId)>? checkCollection)
	{
		if (TryUpgradePartSaveData(ref psd, out var idChanged))
		{
			if (idChanged && checkCollection != null)
			{
				return !checkCollection.Contains((psd, tupleValue));
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Upgrades the specified PartSaveData with any necessary changes and returns the upgrading PartSaveData.
	/// </summary>
	/// <returns>True if the PartSaveData is valid.</returns>
	public bool TryUpgradePartSaveData<TId, TState>(ref PartSaveData psd, TId tupleValue, PartStateDictionary<(PartSaveData, TId), TState>? checkCollection) where TState : struct, IEquatable<TState>
	{
		if (TryUpgradePartSaveData(ref psd, out var idChanged))
		{
			if (idChanged && checkCollection != null)
			{
				return !checkCollection.ContainsKey((psd, tupleValue));
			}
			return true;
		}
		return false;
	}
}
