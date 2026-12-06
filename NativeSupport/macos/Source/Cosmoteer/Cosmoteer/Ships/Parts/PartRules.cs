using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui.Build;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Commands;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.IO;
using Halfling.Input;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Stores the rules for a single part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class PartRules : IRefundable
{
	private ReloadableFuncString? _toolTipText;

	private ReloadableFuncString? _secondaryToolTipText;

	private ReloadableFuncString? _descriptionlessToolTipText;

	private readonly int _unconditionalResourceCost;

	private readonly ConditionalResourceCost? _conditionalResourceCost;

	private readonly Dictionary<IntVector2, float>? _occupiedAreaByCell;

	private readonly AdjacencyFlags[] _orientedAllowedContiguity = new AdjacencyFlags[8];

	[Serialize]
	public KeyString NameKey;

	[Serialize(Optional = true)]
	public KeyString? IconNameKey;

	[Serialize(Optional = true)]
	public KeyString? JobsNameKey;

	[Serialize]
	[PortableHash]
	public ID<PartRules> ID;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartRules>[]? OtherIDs;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<PartRules>>? FlipWhenLoadingIDs;

	public readonly ID<EditorGroupRules>[]? EditorGroups;

	[Serialize(Optional = true)]
	public HashSet<ID<EditorGroupRules>>? DontStackInEditorGroups;

	/// <summary>
	/// The IDs of parts that will contain this part as a 'sub-part' within the ship editor.
	/// </summary>
	[Serialize(Optional = true)]
	public readonly EditorParentPart[]? EditorParentParts;

	[Serialize(Optional = true)]
	public ViKey[]? DefaultEditorHotkey;

	[Serialize]
	[PortableHash]
	public ID<PartRules> EditorReplacementPartID;

	[Serialize(Optional = true)]
	public KeyString? DescriptionKey;

	[Serialize]
	[PortableHash]
	public (ID<ResourceRules> Type, int Quantity)[] Resources;

	public Dictionary<ID<ResourceRules>, int> ResourcesByType;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsBuildable = true;

	[Serialize]
	[PortableHash]
	public float FractionalCostToRepair;

	[Serialize]
	[PortableHash]
	public IntVector2 Size;

	[Serialize(Optional = true)]
	[PortableHash]
	public IntRect? PhysicalRect;

	[Serialize(Optional = true)]
	[PortableHash]
	public IntRect? SaveRect;

	[Serialize(Optional = true)]
	[PortableHash]
	public AdjacencyFlags AllowedContiguity = AdjacencyFlags.Sides;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool GenerateRectCollider = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public PartRectType RectColliderRectType = PartRectType.Physical;

	[Serialize(Optional = true)]
	[PortableHash]
	public PartRectType BoundingRectType;

	[Serialize(Optional = true)]
	public Vector2? PartNetworkOverlayMidpoint;

	/// <summary>
	/// The value by which to multiply the calculated collider occupancy value of cells within the part.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float CellOccupancyFactor = 1f;

	[Serialize]
	public int SelectionPriority;

	[Serialize(Optional = true)]
	public ID<PartRules>? SelectionTypeID;

	[Serialize]
	public bool SelectionTypeByRotation;

	[Serialize(Optional = true)]
	public int[] SelectionTypeRotations = new int[1];

	[Serialize(Optional = true)]
	public bool IgnoreRotationForMirroredSelection;

	[Serialize]
	[PortableHash]
	public float Density;

	[Serialize]
	[PortableHash]
	public int MaxHealth;

	[Serialize]
	[PortableHash]
	public HealthType HealthType;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? ConstructionWork;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time ConstructionSwapDelay;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? WorkPerRepairedHealth;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? SalvageProgressMediaEffects;

	[Serialize(Optional = true)]
	public Time SalvageProgressMediaEffectsTimeout;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? ConstructionProgressMediaEffects;

	[Serialize(Optional = true)]
	public Time ConstructionProgressMediaEffectsTimeout;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? ConstructionFinishedMediaEffects;

	[Serialize]
	[PortableHash]
	public Range<ModifiableFloat> ExplosiveDamageAbsorption;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public Dictionary<ID<DamageType>, Range<ModifiableFloat>> DamageResistances = new Dictionary<ID<DamageType>, Range<ModifiableFloat>>();

	/// <summary>
	/// The part's base resistances to status types, interpolated by the current <see cref="P:Cosmoteer.Ships.Parts.Part.DamageFraction" />.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public Dictionary<ID<StatusType>, StatusResistance> StatusResistances = new Dictionary<ID<StatusType>, StatusResistance>();

	[Serialize(Optional = true, AlternateAliases = new string[] { "CreatePartWhenDestroyed" })]
	[PortableHash]
	public ID<PartRules> UnderlyingPart;

	[Serialize(Optional = true, AlternateAliases = new string[] { "CreatePartPerTileWhenDestroyed" })]
	[PortableHash]
	public ID<PartRules> UnderlyingPartPerTile;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool CreateUnderlyingWhenDestroyed = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartRules> TempConstructionPartPerTile;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartRules> CreatePartPerTileWhenGrabbed;

	[Serialize(Optional = true)]
	[PortableHash]
	public float DestroyedPartHealthFraction = 1f;

	[Serialize]
	[PortableHash]
	public float CrewKillChanceWhenDestroyed;

	[Serialize]
	[PortableHash]
	public float CrewThrowSpeedWhenDestroyed;

	[Serialize]
	[PortableHash]
	public Range<ModifiableFloat> InitialPenetrationResistance;

	[Serialize]
	[PortableHash]
	public Range<ModifiableFloat> ContinuingPenetrationResistance;

	[Serialize]
	[PortableHash]
	public DirectionalCrewSpeeds CrewSpeedFactor;

	[Serialize]
	[PortableHash]
	public DirectionalCrewSpeeds CrewCongestedSpeedFactor;

	/// <summary>
	/// The minimum values to multiply crew speed by within the part.
	/// </summary>
	[Serialize]
	[PortableHash]
	public DirectionalCrewSpeeds CrewMinimumSpeedFactor;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat FireDamageFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsCrewSalvageable = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool HasNonContiguousPathing;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<IntVector2>? BlockedTravelCells;

	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<IntVector2, TravelDirection[]>? BlockedTravelCellDirections;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ForceManhattanPathInPart;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly List<(ID<ProhibitCategory> Category, IntRect Rect)> ProhibitRects = new List<(ID<ProhibitCategory>, IntRect)>();

	[Serialize]
	[PortableHash]
	public HashSet<ID<ProhibitCategory>> ProhibitedBy;

	[Serialize(Optional = true)]
	[PortableHash]
	public int ContiguityOriginPriority;

	[Serialize]
	[PortableHash]
	public bool IsExternal;

	[Serialize]
	[PortableHash]
	public bool IsRotateable;

	[Serialize]
	[PortableHash]
	public bool IsFlippable;

	[Serialize]
	[PortableHash]
	public bool IsWalled;

	[Serialize]
	[PortableHash]
	public bool IsSelfDestructible;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsLowPriorityDeconstruction;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? ForceBrushCompatibility;

	[Serialize(Optional = true)]
	[PortableHash]
	public IntVector2[]? AllowedDoorLocations;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MaxDoors = int.MaxValue;

	[Serialize]
	[PortableHash]
	public bool GeneratorRequiresDoor;

	[Serialize]
	[PortableHash]
	public int AutoDoorMaxPathLength;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool NoAutoDoors;

	[Serialize(Optional = true)]
	public AccessWarningLevel DoorAccessWarningLevel = AccessWarningLevel.Strong;

	[Serialize]
	public AdjacencyFlags ExternalWalls;

	[Serialize(Optional = true)]
	public AdjacencyFlags? BlueprintExternalWalls;

	[Serialize(Optional = true)]
	public Dictionary<IntVector2, AdjacencyFlags>? ExternalWallsByCell;

	[Serialize(Optional = true)]
	public Dictionary<IntVector2, AdjacencyFlags>? BlueprintExternalWallsByCell;

	[Serialize]
	public AdjacencyFlags InternalWalls;

	[Serialize(Optional = true)]
	public AdjacencyFlags? BlueprintInternalWalls;

	[Serialize(Optional = true)]
	public Dictionary<IntVector2, AdjacencyFlags>? InternalWallsByCell;

	[Serialize(Optional = true)]
	public Dictionary<IntVector2, AdjacencyFlags>? BlueprintInternalWallsByCell;

	[Serialize(Optional = true)]
	public VirtualInternalCell[]? VirtualInternalCells;

	[Serialize]
	[PortableHash]
	public HashSet<ID<PartCategory>> TypeCategories;

	[Serialize]
	[PortableHash]
	public HashSet<ID<PartCategory>> RequiresCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<PartCategory>>? AffectsValidityOfCategories;

	/// <summary>
	/// ID of the <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentToggle" /> that determines whether this part should be considered for determining ship 'significance'.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? SignificanceToggle;

	[Serialize]
	public ISprite EditorIcon;

	[Serialize(Optional = true)]
	public ISprite? JobsIcon;

	[Serialize]
	[PortableHash]
	public int[] FlipHRotate;

	[Serialize]
	[PortableHash]
	public int[] FlipVRotate;

	[Serialize(Optional = true)]
	[PortableHash]
	public float AIValueFactor = 1f;

	[Serialize(Optional = true, Alias = "ReceivableBuffs")]
	[PortableHash]
	public HashSet<ID<BuffType>>? ReceivableBuffIDs;

	public readonly HashSet<BuffType>? ReceivableBuffs;

	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<BuffType>, float>? MinBuffValues;

	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<BuffType>, float>? MaxBuffValues;

	[PortableHash]
	public readonly List<PartComponentRules> Components = new List<PartComponentRules>();

	public readonly List<PartComponentRules> PhysicalComponents = new List<PartComponentRules>();

	public readonly List<PartComponentRules> BlueprintComponents = new List<PartComponentRules>();

	public readonly List<PartComponentRules> DestroyedComponents = new List<PartComponentRules>();

	public readonly List<PartComponentRules> BlueprintDrawableComponents = new List<PartComponentRules>();

	public readonly Dictionary<ID<PartComponentRules>, PartComponentRules> ComponentsByID = new Dictionary<ID<PartComponentRules>, PartComponentRules>();

	public readonly Dictionary<ID<PartToggleGuiRules>, PartUIToggleRules> UIToggleComponentsByID = new Dictionary<ID<PartToggleGuiRules>, PartUIToggleRules>();

	public readonly Dictionary<ID<PartColorGuiRules>, PartUIColorRules> UIColorComponentsByID = new Dictionary<ID<PartColorGuiRules>, PartUIColorRules>();

	public readonly Dictionary<ID<PartStatRules>, PartStatProviderRules> StatProviderComponentsByStatID = new Dictionary<ID<PartStatRules>, PartStatProviderRules>();

	[Serialize(Optional = true)]
	public Dictionary<ID<PartStatRules>, PartStatValues>? Stats;

	[Serialize(Optional = true)]
	public ID<PartFeature>[]? Features;

	[Serialize(Optional = true)]
	public List<PartStatsCategory>? StatsByCategory;

	[Serialize(Optional = true)]
	public KeyString? StatsNotesKey;

	[Serialize(Optional = true)]
	public PartToolTipData? SecondaryToolTip;

	public ShipRules ShipRules;

	public readonly List<PriorityInfo> PriorityInfos = new List<PriorityInfo>();

	public HashSet<IntVector2>? FlexResourceGridCells;

	public List<PartRules> EditorChildParts = new List<PartRules>();

	public readonly ModData? SourceMod;

	private int? p_costMinusUnderlying;

	public int Cost { get; }

	[Serialize(Optional = true)]
	[PortableHash]
	public float FractionalNonPlayerRefund { get; set; } = 0.25f;

	public bool NotInDemo => false;

	/// <summary>
	/// Returns an IntVector2 which is the maximum of each dimension of Size.
	/// </summary>
	public IntVector2 SquareSize
	{
		get
		{
			int size = Mathx.Max(Size.X, Size.Y);
			return new IntVector2(size, size);
		}
	}

	/// <summary>
	/// Gets whether this part is compatible with fancy "brushes" such as blocks and fills.
	/// </summary>
	public bool IsBrushCompatible
	{
		get
		{
			bool? forceBrushCompatibility = ForceBrushCompatibility;
			if (!forceBrushCompatibility.HasValue)
			{
				if (Size == IntVector2.One && AllowedContiguity == AdjacencyFlags.Sides)
				{
					if (AllowedDoorLocations != null)
					{
						return AllowedDoorLocations.Length == 0;
					}
					return true;
				}
				return false;
			}
			return forceBrushCompatibility == true;
		}
	}

	/// <summary>
	/// Returns the amount of health that this part has per tile.
	/// </summary>
	public float HealthPerTile => (float)MaxHealth / (float)(Size.X * Size.Y);

	/// <summary>
	/// Gets the total crew capacity of this part as a sum of all its CrewSource components.
	/// </summary>
	public int CrewCapacity { get; }

	/// <summary>
	/// Gets the total number of command points provided by this part as a sum of all its CommandProvider components.
	/// </summary>
	public int CommandPointsProvided { get; }

	/// <summary>
	/// Gets the total number of command points provided by this part as a sum of all its CommandConsumer components.
	/// </summary>
	public int CommandPointsUsed { get; }

	/// <summary>
	/// Gets the net delta of command points provided or used by this part.
	/// </summary>
	public int CommandPointsDelta => CommandPointsProvided - CommandPointsUsed;

	/// <summary>
	/// Gets whether parts of this type can be targeted by a CrewSource.
	/// </summary>
	public bool CanBeCrewSourceTarget { get; }

	/// <summary>
	/// Gets the types of resources that parts of this type can supply.
	/// </summary>
	public HashSet<ID<ResourceRules>>? CanBeResourceSupplierForTypes { get; }

	/// <summary>
	/// Gets whether parts of this type can be targeted by a resource supplier.
	/// </summary>
	public HashSet<ID<ResourceRules>>? CanBeResourceSupplierTargetForTypes { get; }

	/// <summary>
	/// Gets the types of resources that this part is a downstream supplier for, meaning that it is directly or indirectly involved in the production chain for those resource types.
	/// </summary>
	public HashSet<ID<ResourceRules>>? IsDownstreamResourceSupplierForTypes { get; set; }

	/// <summary>
	/// Gets whether there are any types of parts that can supply resources to this part.
	/// </summary>
	public bool HasPossibleSuppliers
	{
		get
		{
			if (CanBeResourceSupplierTargetForTypes != null)
			{
				foreach (var (rt, list2) in ShipRules.SupplierPartsByType)
				{
					if (list2.Count > 0 && CanBeResourceSupplierTargetForType(rt))
					{
						return true;
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether there are any types of parts that can receive resources from this part.
	/// </summary>
	public bool HasPossibleSupplierTargets
	{
		get
		{
			if (CanBeResourceSupplierForTypes != null)
			{
				foreach (var (rt, list2) in ShipRules.ConsumerPartsByType)
				{
					if (list2.Count > 0 && CanBeResourceSupplierForType(rt))
					{
						return true;
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this part is an "underlying" part, meaning that it has no parts that need to be built underneath it.
	/// </summary>
	public bool IsUnderlying
	{
		get
		{
			if (UnderlyingPart == default(ID<PartRules>))
			{
				return UnderlyingPartPerTile == default(ID<PartRules>);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the amount of each resource type needed to construct this part, minus those needed by its underlying parts.
	/// </summary>
	public Dictionary<ID<ResourceRules>, int> ResourcesMinusUnderlying
	{
		get
		{
			if (field == null)
			{
				field = new Dictionary<ID<ResourceRules>, int>();
				(ID<ResourceRules>, int)[] resources = Resources;
				for (int i = 0; i < resources.Length; i++)
				{
					var (type, amount) = resources[i];
					field.AddCount(type, amount);
				}
				if (UnderlyingPart != default(ID<PartRules>))
				{
					PartRules pr = ShipRules.PartsByID[UnderlyingPart];
					(ID<ResourceRules>, int)[] resources2 = pr.Resources;
					for (int j = 0; j < resources2.Length; j++)
					{
						(ID<ResourceRules>, int) tuple2 = resources2[j];
						ID<ResourceRules> type2 = tuple2.Item1;
						int amount2 = tuple2.Item2;
						int baseResources = field.GetCount(type2);
						field.SetCount(type2, Mathx.Max(baseResources - amount2, 0));
					}
				}
				else if (UnderlyingPartPerTile != default(ID<PartRules>))
				{
					PartRules pr2 = ShipRules.PartsByID[UnderlyingPartPerTile];
					IntVector2 size = GetPhysicalSize(0);
					int count = size.X * size.Y;
					(ID<ResourceRules>, int)[] resources3 = pr2.Resources;
					for (int k = 0; k < resources3.Length; k++)
					{
						(ID<ResourceRules>, int) tuple3 = resources3[k];
						ID<ResourceRules> type3 = tuple3.Item1;
						int amount3 = tuple3.Item2;
						int baseResources2 = field.GetCount(type3);
						field.SetCount(type3, Mathx.Max(baseResources2 - amount3 * count, 0));
					}
				}
			}
			return field;
		}
	}

	/// <summary>
	/// Gets the cost to construct this part, minus the cost to construct its underlying parts.
	/// </summary>
	public int CostMinusUnderlying
	{
		get
		{
			if (!p_costMinusUnderlying.HasValue)
			{
				int total = Cost;
				if (UnderlyingPart != default(ID<PartRules>))
				{
					PartRules pr = ShipRules.PartsByID[UnderlyingPart];
					total -= pr.CostMinusUnderlying;
				}
				else if (UnderlyingPartPerTile != default(ID<PartRules>))
				{
					PartRules pr2 = ShipRules.PartsByID[UnderlyingPartPerTile];
					IntVector2 size = GetPhysicalSize(0);
					int count = size.X * size.Y;
					total -= pr2.CostMinusUnderlying * count;
				}
				p_costMinusUnderlying = total;
			}
			return p_costMinusUnderlying.Value;
		}
	}

	/// <summary>
	/// Gets whether this part has any allowed door locations.
	/// </summary>
	public bool HasDoorLocations
	{
		get
		{
			if (AllowedDoorLocations != null)
			{
				return AllowedDoorLocations.Length != 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Stores additional physical cell occupancy data of the part, based on its custom colliders.
	/// </summary>
	public IReadOnlyDictionary<IntVector2, float>? OccupiedCellAreas => _occupiedAreaByCell;

	/// <summary>
	/// Primary tooltip for the part.
	/// </summary>
	public ITextProvider ToolTipText
	{
		get
		{
			if (_toolTipText == null)
			{
				_toolTipText = new ReloadableFuncString(() => GenerateTooltipText());
				SubscribeTooltipText(_toolTipText);
			}
			return _toolTipText;
		}
	}

	/// <summary>
	/// Tooltip for the part that has no description, only stats.
	/// </summary>
	public ITextProvider DescriptionlessToolTipText
	{
		get
		{
			if (_descriptionlessToolTipText == null)
			{
				_descriptionlessToolTipText = new ReloadableFuncString(() => GenerateTooltipText(showDescription: false));
				SubscribeTooltipText(_descriptionlessToolTipText);
			}
			return _descriptionlessToolTipText;
		}
	}

	/// <summary>
	/// Deserializes a PartRules from the specified ObjectText node.
	/// </summary>
	[ObjectTextConstructor]
	private PartRules(ObjectTextSerializer s, IOTNode node, ProgressTracker? pt)
	{
		s.ReflectiveRead(node, this, forceNoOption: false, pt);
		int dotIndex = ID.ToString().IndexOf('.');
		if (dotIndex < 1 || dotIndex >= ID.ToString().Length - 1)
		{
			throw new Exception($"Part ID '{ID}' must be in the form of 'author_name.part_name'.");
		}
		if (IsFlippable && !IsRotateable)
		{
			throw new Exception($"Part {ID} must be IsRotateable if it is IsFlippable.");
		}
		_CacheOrientedAllowedContiguity();
		(ID<ResourceRules>, int)[] resources = Resources;
		for (int i = 0; i < resources.Length; i++)
		{
			(ID<ResourceRules>, int) tuple = resources[i];
			ID<ResourceRules> id = tuple.Item1;
			int quantity = tuple.Item2;
			Cost += id.GetResourceRules().BuyPrice * quantity;
		}
		ID<EditorGroupRules> editorGroup;
		if (s.TryReadFromPath<ID<EditorGroupRules>[]>(node, "EditorGroups", out var editorGroups))
		{
			EditorGroups = editorGroups;
		}
		else if (s.TryReadFromPath<ID<EditorGroupRules>>(node, "EditorGroup", out editorGroup))
		{
			EditorGroups = new ID<EditorGroupRules>[1] { editorGroup };
		}
		if (s.TryReadFromPath<ModifiableFloat>(node, "ExplosiveDamageResistance", out var expDmgResist))
		{
			DamageResistances.TryAdd(DamageType.Explosive, expDmgResist);
		}
		using (SerialState state = SerialState.BeginOperation())
		{
			SerialState.CurrentOperation.SetCustomObject(this);
			if (!(node.FindAtPath("Components", state.GetOTContext(), out OTContext componentsContext) is OTGroupNode componentsNode))
			{
				throw new DeserializeException($"Node at path {node.PathWithFile}/Components ({node.FilePos}) must be a group.");
			}
			int index = 0;
			foreach (var (componentNode, context) in componentsNode.GetChildrenWithContext(componentsContext))
			{
				if (componentNode is OTVoidNode)
				{
					continue;
				}
				state.SetOTContext(context);
				state.SetCustomObject(new ID<PartComponentRules>(componentNode.Name));
				PartComponentRules pcr = s.Read<PartComponentRules>(componentNode);
				pcr.ComponentIndex = index++;
				Components.Add(pcr);
				ComponentsByID.Add(pcr.ID, pcr);
				pcr.SetSerialID();
				if (pcr.HasPhysicalComponent)
				{
					PhysicalComponents.Add(pcr);
				}
				if (pcr.HasBlueprintComponent)
				{
					BlueprintComponents.Add(pcr);
				}
				if (pcr.HasDestroyedComponent)
				{
					DestroyedComponents.Add(pcr);
				}
				if (pcr.IsBlueprintDrawable)
				{
					BlueprintDrawableComponents.Add(pcr);
				}
				if (pcr is PartUIToggleRules uiToggle)
				{
					UIToggleComponentsByID.Add(uiToggle.ToggleID, uiToggle);
				}
				if (pcr is PartUIColorRules uiColor)
				{
					UIColorComponentsByID.Add(uiColor.ColorID, uiColor);
				}
				if (pcr is PartStatProviderRules statProvider)
				{
					StatProviderComponentsByStatID.Add(statProvider.Stat, statProvider);
				}
				if (pcr is CrewSourceRules csr)
				{
					if (CrewCapacity != 0)
					{
						throw new InvalidOperationException("A part can only have one CrewSource component.");
					}
					CrewCapacity = csr.Crew;
				}
				else if (pcr is CommandProviderRules cpr)
				{
					CommandPointsProvided += cpr.CommandPoints;
				}
				else if (pcr is CommandConsumerRules ccr)
				{
					CommandPointsUsed += ccr.CommandPoints;
				}
				if (pcr.CanBeCrewSourceTarget)
				{
					CanBeCrewSourceTarget = true;
				}
				foreach (ID<ResourceRules> resourceType in pcr.CanBeResourceSupplierForTypes)
				{
					if (CanBeResourceSupplierForTypes == null)
					{
						CanBeResourceSupplierForTypes = new HashSet<ID<ResourceRules>>();
					}
					CanBeResourceSupplierForTypes.Add(resourceType);
				}
				foreach (ID<ResourceRules> resourceType2 in pcr.CanBeResourceSupplierTargetForTypes)
				{
					if (CanBeResourceSupplierTargetForTypes == null)
					{
						CanBeResourceSupplierTargetForTypes = new HashSet<ID<ResourceRules>>();
					}
					CanBeResourceSupplierTargetForTypes.Add(resourceType2);
				}
				pcr.GetStoredResourcesCosts(out int unconditionalCost, out ConditionalResourceCost conditionalCost);
				_unconditionalResourceCost += unconditionalCost;
				_conditionalResourceCost = (ConditionalResourceCost)Delegate.Combine(_conditionalResourceCost, conditionalCost);
			}
			BlueprintDrawableComponents.Sort((PartComponentRules a, PartComponentRules b) => a.BlueprintSortOrder.CompareTo(b.BlueprintSortOrder));
		}
		HashSet<ID<BuffType>> receivableBuffIDs = ReceivableBuffIDs;
		if (receivableBuffIDs != null && receivableBuffIDs.Count > 0)
		{
			ReceivableBuffs = new HashSet<BuffType>();
			foreach (ID<BuffType> id2 in ReceivableBuffIDs)
			{
				ReceivableBuffs.Add(GameApp.Rules.Buffs[id2]);
			}
		}
		IntRect baseRect = new IntRect(in IntVector2.Zero, in Size);
		if (PhysicalRect.HasValue && !baseRect.Contains(PhysicalRect.Value))
		{
			throw new InvalidOperationException($"The PhysicalRect of part '{ID}' is not contained within its base base rect as determined by the size of the part.");
		}
		ID<ProhibitCategory>[] prohibits = s.ReadOptionalFromPath<ID<ProhibitCategory>[]>(node, "Prohibits", null);
		if (s.TryReadFromPath<int>(node, "ProhibitLeft", out var prohibitLeft) && prohibitLeft > 0)
		{
			ID<ProhibitCategory>[] array = prohibits ?? throw new DeserializeException("ProhibitLeft used but Prohibits wasn't specified.");
			foreach (ID<ProhibitCategory> category in array)
			{
				ProhibitRects.Add((category, new IntRect(-prohibitLeft, 0, prohibitLeft, Size.Y)));
			}
		}
		if (s.TryReadFromPath<int>(node, "ProhibitRight", out var prohibitRight) && prohibitRight > 0)
		{
			ID<ProhibitCategory>[] array2 = prohibits ?? throw new DeserializeException("ProhibitRight used but Prohibits wasn't specified.");
			foreach (ID<ProhibitCategory> category2 in array2)
			{
				ProhibitRects.Add((category2, new IntRect(Size.X, 0, prohibitRight, Size.Y)));
			}
		}
		if (s.TryReadFromPath<int>(node, "ProhibitAbove", out var prohibitAbove) && prohibitAbove > 0)
		{
			ID<ProhibitCategory>[] array3 = prohibits ?? throw new DeserializeException("ProhibitAbove used but Prohibits wasn't specified.");
			foreach (ID<ProhibitCategory> category3 in array3)
			{
				ProhibitRects.Add((category3, new IntRect(0, -prohibitAbove, Size.X, prohibitAbove)));
			}
		}
		if (s.TryReadFromPath<int>(node, "ProhibitBelow", out var prohibitBelow) && prohibitBelow > 0)
		{
			ID<ProhibitCategory>[] array4 = prohibits ?? throw new DeserializeException("ProhibitBelow used but Prohibits wasn't specified.");
			foreach (ID<ProhibitCategory> category4 in array4)
			{
				ProhibitRects.Add((category4, new IntRect(0, Size.Y, Size.X, prohibitBelow)));
			}
		}
		if (CrewSpeedFactor.Left.Equals(0f))
		{
			CrewCongestedSpeedFactor.Left = 0f;
			CrewMinimumSpeedFactor.Left = 0f;
		}
		if (CrewSpeedFactor.Right.Equals(0f))
		{
			CrewCongestedSpeedFactor.Right = 0f;
			CrewMinimumSpeedFactor.Right = 0f;
		}
		if (CrewSpeedFactor.Up.Equals(0f))
		{
			CrewCongestedSpeedFactor.Up = 0f;
			CrewMinimumSpeedFactor.Up = 0f;
		}
		if (CrewSpeedFactor.Down.Equals(0f))
		{
			CrewCongestedSpeedFactor.Down = 0f;
			CrewMinimumSpeedFactor.Down = 0f;
		}
		PriorityInfos.Sort((PriorityInfo pi1, PriorityInfo pi2) => pi1.Sort.CompareTo(pi2.Sort));
		TypeCategories.Add(new ID<PartCategory>(ID.ToString()));
		if (OtherIDs != null)
		{
			ID<PartRules>[] otherIDs = OtherIDs;
			for (int num5 = 0; num5 < otherIDs.Length; num5++)
			{
				ID<PartRules> id3 = otherIDs[num5];
				TypeCategories.Add(new ID<PartCategory>(id3.ToString()));
			}
		}
		ResourcesByType = new Dictionary<ID<ResourceRules>, int>();
		(ID<ResourceRules>, int)[] resources2 = Resources;
		for (int num6 = 0; num6 < resources2.Length; num6++)
		{
			var (type, amount) = resources2[num6];
			ResourcesByType.AddCount(type, amount);
		}
		AbsolutePath filePath = node.FileRoot?.FilePath;
		if ((object)filePath != null)
		{
			SourceMod = GameApp.Assets.GetMatchingLoadedMod(filePath);
		}
		if (!GenerateRectCollider || (RectColliderRectType == PartRectType.Physical && PhysicalRect.HasValue))
		{
			_occupiedAreaByCell = _TryCalculateCellAreas();
		}
		void _CacheOrientedAllowedContiguity()
		{
			for (int j = 0; j < 4; j++)
			{
				_orientedAllowedContiguity[j] = AllowedContiguity.RotateFlip(j, flipX: false);
				_orientedAllowedContiguity[j + 4] = AllowedContiguity.RotateFlip(j, flipX: true);
			}
		}
		Dictionary<IntVector2, float>? _TryCalculateCellAreas()
		{
			IEnumerable<PolygonColliderRules> polygonColliders = PhysicalComponents.OfType<PolygonColliderRules>();
			PolygonColliderRules collider = polygonColliders.FirstOrDefault();
			if (collider == null)
			{
				return null;
			}
			Dictionary<IntVector2, float> areas = new Dictionary<IntVector2, float>();
			IntRect colliderCellBounds = IntRect.FromBounded(Rect.BoundPoints(collider.Vertices));
			Polygon intersection = new Polygon();
			IReadOnlyList<Vector2> clipVertices = (Polygon.IsClockwise(collider.Vertices) ? collider.Vertices : collider.Vertices.AsEnumerable().Reverse().ToArray());
			foreach (IntVector2 item in baseRect)
			{
				IntVector2 cell = item;
				if ((!GenerateRectCollider || !PhysicalRect.Value.Contains(in cell)) && colliderCellBounds.Contains(in cell))
				{
					Rect cellRect = new Rect((Vector2)cell, new Vector2(1f, 1f));
					Polygon cellPolygon = new Polygon(cellRect.TopLeftCorner, cellRect.TopRightCorner, cellRect.BottomRightCorner, cellRect.BottomLeftCorner);
					cellPolygon.ClipApproximate(clipVertices, ref intersection);
					areas.Add(cell, (intersection.Vertices.Count == 0) ? 0f : Mathx.Clamp01(intersection.Area * CellOccupancyFactor));
				}
			}
			return areas;
		}
	}

	/// <summary>
	/// Returns all of the IDs by which this part can be referenced.
	/// </summary>
	public IEnumerable<ID<PartRules>> GetAllIDs()
	{
		yield return ID;
		if (OtherIDs != null)
		{
			ID<PartRules>[] otherIDs = OtherIDs;
			for (int i = 0; i < otherIDs.Length; i++)
			{
				yield return otherIDs[i];
			}
		}
	}

	/// <summary>
	/// Returns whether the specified ID can be used for this part.
	/// </summary>
	public bool MatchesID(ID<PartRules> id)
	{
		if (ID == id)
		{
			return true;
		}
		if (OtherIDs != null)
		{
			ID<PartRules>[] otherIDs = OtherIDs;
			foreach (ID<PartRules> other in otherIDs)
			{
				if (other == id)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all components of this part, including components inside components.
	/// </summary>
	public IEnumerable<PartComponentRules> GetComponentsRecursive()
	{
		foreach (PartComponentRules pcr in Components)
		{
			yield return pcr;
			if (!(pcr is PartToggledComponentsRules c))
			{
				continue;
			}
			foreach (PartComponentRules item in _GetToggledComponents(c))
			{
				yield return item;
			}
		}
		static IEnumerable<PartComponentRules> _GetToggledComponents(PartToggledComponentsRules partToggledComponentsRules)
		{
			foreach (PartComponentRules pcr2 in partToggledComponentsRules.Components)
			{
				yield return pcr2;
				if (pcr2 is PartToggledComponentsRules c2)
				{
					foreach (PartComponentRules item2 in _GetToggledComponents(c2))
					{
						yield return item2;
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns the size of the part given the specified rotation.
	/// </summary>
	public IntVector2 GetSize(int rot)
	{
		if (rot < 0 || rot >= 4)
		{
			throw new ArgumentOutOfRangeException("rot");
		}
		switch (rot)
		{
		case 0:
		case 2:
			return Size;
		case 1:
		case 3:
			return new IntVector2(Size.Y, Size.X);
		default:
			throw new Exception("Internal error.");
		}
	}

	/// <summary>
	/// Returns the size of the part given the specified rect type and rotation.
	/// </summary>
	public IntVector2 GetSize(PartRectType rectType, int rot)
	{
		return rectType switch
		{
			PartRectType.Normal => GetSize(rot), 
			PartRectType.Physical => GetPhysicalSize(rot), 
			_ => throw new ArgumentOutOfRangeException("rectType", rectType, null), 
		};
	}

	/// <summary>
	/// Returns the physical size of the part given the specified rotation.
	/// </summary>
	public IntVector2 GetPhysicalSize(int rot)
	{
		if (rot < 0 || rot >= 4)
		{
			throw new ArgumentOutOfRangeException("rot");
		}
		if (!PhysicalRect.HasValue)
		{
			return GetSize(rot);
		}
		return Mathx.Abs(rot % 2) switch
		{
			0 => PhysicalRect.Value.Size, 
			1 => new IntVector2(PhysicalRect.Value.Height, PhysicalRect.Value.Width), 
			_ => throw new Exception("Internal error."), 
		};
	}

	/// <summary>
	/// Returns the rect for a part at the specified location and rotation.
	/// </summary>
	public IntRect GetRect(IntVector2 loc, int rot)
	{
		return new IntRect(in loc, GetSize(rot));
	}

	/// <summary>
	/// Returns the physical rect of the part given the specified location and rotation.
	/// </summary>
	public IntRect GetPhysicalRect(IntVector2 loc, int rot, bool flipX)
	{
		IntRect? physicalRect = PhysicalRect;
		if (physicalRect.HasValue)
		{
			IntRect physicalRect2 = physicalRect.GetValueOrDefault();
			return GetShipRelativeRect(physicalRect2, loc, rot, flipX);
		}
		return GetRect(loc, rot);
	}

	/// <summary>
	/// Returns the specified type of rect for a part at the specified location and rotation.
	/// </summary>
	public IntRect GetRect(PartRectType rectType, IntVector2 loc, int rot, bool flipX)
	{
		return rectType switch
		{
			PartRectType.Normal => GetRect(loc, rot), 
			PartRectType.Physical => GetPhysicalRect(loc, rot, flipX), 
			_ => throw new ArgumentOutOfRangeException("rectType", rectType, null), 
		};
	}

	/// <summary>
	/// Returns the physical area taken up by the part within a cell.
	/// </summary>
	/// <param name="shipCellLocation">The ship-relative coordinates of the cell.</param>
	/// <param name="partLocation">The ship-relative coordinates of the part.</param>
	public float GetPhysicalOccupancyInCell(IntVector2 shipCellLocation, IntVector2 partLocation, int rot, bool flipX)
	{
		if (GenerateRectCollider && ((Rect)GetRect(RectColliderRectType, partLocation, rot, flipX)).Contains((Vector2)shipCellLocation))
		{
			return 1f * CellOccupancyFactor;
		}
		if (_occupiedAreaByCell == null)
		{
			return 0f;
		}
		IntVector2 rulesCellLocation = GetRulesRelativeCell(shipCellLocation, partLocation, rot, flipX);
		return _occupiedAreaByCell.GetValueOrDefault(rulesCellLocation, 0f);
	}

	/// <summary>
	/// Returns the <see cref="F:Cosmoteer.Ships.Parts.PartRules.AllowedContiguity" /> oriented according to <paramref name="rot" /> and <paramref name="flipX" />.
	/// </summary>
	public AdjacencyFlags GetAllowedContiguity(int rot, bool flipX)
	{
		return _orientedAllowedContiguity[rot + (flipX ? 4 : 0)];
	}

	/// <summary>
	/// Returns an offset to apply to the serialized location when saving/loading ships.
	/// </summary>
	public IntVector2 GetSaveLocationOffset(int rot, bool flipX)
	{
		IntRect? saveRect = SaveRect;
		if (saveRect.HasValue)
		{
			IntRect saveRect2 = saveRect.GetValueOrDefault();
			return GetShipRelativeRect(saveRect2, IntVector2.Zero, rot, flipX).Location;
		}
		return IntVector2.Zero;
	}

	/// <summary>
	/// Returns an offset of the top-left corner of a part's physical rect compared to its normal rect.
	/// </summary>
	public IntVector2 GetPhysicalLocationOffset(int rot, bool flipX)
	{
		IntRect? physicalRect = PhysicalRect;
		if (physicalRect.HasValue)
		{
			IntRect physicalRect2 = physicalRect.GetValueOrDefault();
			return GetShipRelativeRect(physicalRect2, IntVector2.Zero, rot, flipX).Location;
		}
		return IntVector2.Zero;
	}

	/// <summary>
	/// Returns the cells that are prohibited by a part of this type at the specified location and rotation.
	/// </summary>
	public IEnumerable<(ID<ProhibitCategory> Category, IntVector2 Cell)> GetProhibitedCells(IntVector2 loc, int rot, bool flipX)
	{
		foreach (var prohibitRect in ProhibitRects)
		{
			ID<ProhibitCategory> cat = prohibitRect.Category;
			IntRect r = prohibitRect.Rect;
			IntRect transformed = GetShipRelativeRect(r, loc, rot, flipX);
			for (int y = transformed.Top; y < transformed.Bottom; y++)
			{
				for (int x = transformed.Left; x < transformed.Right; x++)
				{
					yield return (Category: cat, Cell: new IntVector2(x, y));
				}
			}
		}
	}

	/// <summary>
	/// Returns the cells that are prohibited by a part of this type at the specified location and rotation for the specified category.
	/// </summary>
	public IEnumerable<IntVector2> GetProhibitedCells(ID<ProhibitCategory> category, IntVector2 loc, int rot, bool flipX)
	{
		foreach (var (cat, r) in ProhibitRects)
		{
			if (!(cat == category))
			{
				continue;
			}
			IntRect transformed = GetShipRelativeRect(r, loc, rot, flipX);
			for (int y = transformed.Top; y < transformed.Bottom; y++)
			{
				for (int x = transformed.Left; x < transformed.Right; x++)
				{
					yield return new IntVector2(x, y);
				}
			}
		}
	}

	/// <summary>
	/// Returns the rects that are prohibited by a part of this type at the specified location and rotation.
	/// </summary>
	public IEnumerable<(ID<ProhibitCategory> Category, IntRect Rect)> GetProhibitedRects(IntVector2 loc, int rot, bool flipX)
	{
		foreach (var (cat, r) in ProhibitRects)
		{
			yield return (Category: cat, Rect: GetShipRelativeRect(r, loc, rot, flipX));
		}
	}

	/// <summary>
	/// Returns the rects that are prohibited by a part of this type at the specified location and rotation for the specified category.
	/// </summary>
	public IEnumerable<IntRect> GetProhibitedRects(ID<ProhibitCategory> category, IntVector2 loc, int rot, bool flipX)
	{
		foreach (var (cat, r) in ProhibitRects)
		{
			if (cat == category)
			{
				yield return GetShipRelativeRect(r, loc, rot, flipX);
			}
		}
	}

	/// <summary>
	/// Returns whether the specified cell is prohibited by a part of this type at the specified location and rotation.
	/// </summary>
	public bool IsCellProhibited(ID<ProhibitCategory> category, IntVector2 cell, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		IntVector2 rulesCell = GetRulesRelativeCell(cell, partLoc, partRot, partFlipX);
		foreach (var (cat, r) in ProhibitRects)
		{
			if (cat == category && r.Contains(in rulesCell))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Given the specified ship-relative cell, returns the rules-relative coordinate of that cell relative to a part of the specified location and rotation.
	/// </summary>
	public IntVector2 GetRulesRelativeCell(IntVector2 shipRelativeCell, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		shipRelativeCell -= partLoc;
		switch (partRot)
		{
		case 1:
			shipRelativeCell = new IntVector2(shipRelativeCell.Y, Size.Y - shipRelativeCell.X - 1);
			break;
		case 2:
			shipRelativeCell = new IntVector2(Size.X - shipRelativeCell.X - 1, Size.Y - shipRelativeCell.Y - 1);
			break;
		case 3:
			shipRelativeCell = new IntVector2(Size.X - shipRelativeCell.Y - 1, shipRelativeCell.X);
			break;
		default:
			throw new ArgumentOutOfRangeException("partRot");
		case 0:
			break;
		}
		if (partFlipX)
		{
			shipRelativeCell.X = Size.X - shipRelativeCell.X - 1;
		}
		return shipRelativeCell;
	}

	/// <summary>
	/// Given the specified ship-relative point, returns the rules-relative point relative to a part of the specified location and rotation.
	/// </summary>
	public Vector2 GetRulesRelativePoint(Vector2 shipPoint, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		shipPoint -= (Vector2)partLoc;
		switch (partRot)
		{
		case 1:
			shipPoint = new Vector2(shipPoint.Y, (float)Size.Y - shipPoint.X);
			break;
		case 2:
			shipPoint = new Vector2((float)Size.X - shipPoint.X, (float)Size.Y - shipPoint.Y);
			break;
		case 3:
			shipPoint = new Vector2((float)Size.X - shipPoint.Y, shipPoint.X);
			break;
		default:
			throw new ArgumentOutOfRangeException("partRot");
		case 0:
			break;
		}
		if (partFlipX)
		{
			shipPoint.X = (float)Size.X - shipPoint.X;
		}
		return shipPoint;
	}

	/// <summary>
	/// Given the specified ship-relative vector offset, returns the rules-relative offset relative to a part of the specified rotation and flip.
	/// </summary>
	public static Vector2 GetRulesRelativeOffset(Vector2 shipOffset, int partRot, bool partFlipX)
	{
		shipOffset = shipOffset.Rotate90(-partRot);
		if (partFlipX)
		{
			shipOffset.X = 0f - shipOffset.X;
		}
		return shipOffset;
	}

	/// <summary>
	/// Given the specified ship-relative direction, returns the rules-relative direction relative to a part of the specified rotation and flip.
	/// </summary>
	public static Direction GetRulesRelativeDirection(Direction shipDir, int partRot, bool partFlipX)
	{
		Direction ret = shipDir - (float)partRot * ((float)Math.PI / 2f);
		if (partFlipX)
		{
			ret = (Direction)(0f - (float)(ret - Angle.Ninety) + (float)Angle.Ninety);
		}
		return ret;
	}

	/// <summary>
	/// Given the specified ship-relative angle, returns the rules-relative angle relative to a part of the specified rotation and flip.
	/// </summary>
	public static Angle GetRulesRelativeAngle(Angle shipAngle, int partRot, bool partFlipX)
	{
		Angle ret = (float)shipAngle - (float)partRot * ((float)Math.PI / 2f);
		if (!partFlipX)
		{
			return ret;
		}
		return 0f - (float)ret;
	}

	/// <summary>
	/// Given the specified ship-relative rect, returns the rules-relative rect relative to a part of the specified location and rotation.
	/// </summary>
	public IntRect GetRulesRelativeRect(IntRect shipRelativeRect, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		shipRelativeRect.Location -= partLoc;
		switch (partRot)
		{
		case 1:
			shipRelativeRect = new IntRect(shipRelativeRect.Y, Size.Y - shipRelativeRect.X - shipRelativeRect.Width, shipRelativeRect.Height, shipRelativeRect.Width);
			break;
		case 2:
			shipRelativeRect.Location = new IntVector2(Size.X - shipRelativeRect.X - shipRelativeRect.Width, Size.Y - shipRelativeRect.Y - shipRelativeRect.Height);
			break;
		case 3:
			shipRelativeRect = new IntRect(Size.X - shipRelativeRect.Y - shipRelativeRect.Height, shipRelativeRect.X, shipRelativeRect.Height, shipRelativeRect.Width);
			break;
		default:
			throw new ArgumentOutOfRangeException("partRot");
		case 0:
			break;
		}
		if (partFlipX)
		{
			shipRelativeRect.X = Size.X - shipRelativeRect.X - shipRelativeRect.Width;
		}
		return shipRelativeRect;
	}

	/// <summary>
	/// Given the specified ship-relative rect, returns the rules-relative rect relative to a part of the specified location and rotation.
	/// </summary>
	public Rect GetRulesRelativeRect(Rect shipRelativeRect, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		shipRelativeRect.Location -= (Vector2)partLoc;
		switch (partRot)
		{
		case 1:
			shipRelativeRect = new Rect(shipRelativeRect.Y, (float)Size.Y - shipRelativeRect.X - shipRelativeRect.Width, shipRelativeRect.Height, shipRelativeRect.Width);
			break;
		case 2:
			shipRelativeRect.Location = new Vector2((float)Size.X - shipRelativeRect.X - shipRelativeRect.Width, (float)Size.Y - shipRelativeRect.Y - shipRelativeRect.Height);
			break;
		case 3:
			shipRelativeRect = new Rect((float)Size.X - shipRelativeRect.Y - shipRelativeRect.Height, shipRelativeRect.X, shipRelativeRect.Height, shipRelativeRect.Width);
			break;
		default:
			throw new ArgumentOutOfRangeException("partRot");
		case 0:
			break;
		}
		if (partFlipX)
		{
			shipRelativeRect.X = (float)Size.X - shipRelativeRect.X - shipRelativeRect.Width;
		}
		return shipRelativeRect;
	}

	/// <summary>
	/// Given the specified rules-relative cell, returns the ship-relative coordinate of that cell for a part of the specified location and rotation.
	/// </summary>
	public IntVector2 GetShipRelativeCell(IntVector2 rulesRelativeCell, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		if (partFlipX)
		{
			rulesRelativeCell.X = Size.X - rulesRelativeCell.X - 1;
		}
		switch (partRot)
		{
		case 1:
			rulesRelativeCell = new IntVector2(Size.Y - rulesRelativeCell.Y - 1, rulesRelativeCell.X);
			break;
		case 2:
			rulesRelativeCell = new IntVector2(Size.X - rulesRelativeCell.X - 1, Size.Y - rulesRelativeCell.Y - 1);
			break;
		case 3:
			rulesRelativeCell = new IntVector2(rulesRelativeCell.Y, Size.X - rulesRelativeCell.X - 1);
			break;
		default:
			throw new ArgumentOutOfRangeException("partRot");
		case 0:
			break;
		}
		return rulesRelativeCell + partLoc;
	}

	/// <summary>
	/// Given the specified rules-relative point, returns the ship-relative point for a part at the specified location and rotation.
	/// </summary>
	public Vector2 GetShipRelativePoint(Vector2 rulesPoint, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		if (partFlipX)
		{
			rulesPoint.X = (float)Size.X - rulesPoint.X;
		}
		switch (partRot)
		{
		case 1:
			rulesPoint = new Vector2((float)Size.Y - rulesPoint.Y, rulesPoint.X);
			break;
		case 2:
			rulesPoint = new Vector2((float)Size.X - rulesPoint.X, (float)Size.Y - rulesPoint.Y);
			break;
		case 3:
			rulesPoint = new Vector2(rulesPoint.Y, (float)Size.X - rulesPoint.X);
			break;
		default:
			throw new ArgumentOutOfRangeException("partRot");
		case 0:
			break;
		}
		return rulesPoint + (Vector2)partLoc;
	}

	/// <summary>
	/// Given the specified rules-relative vector offset, returns the ship-relative offset for a part at the specified rotation and flip.
	/// </summary>
	public static Vector2 GetShipRelativeOffset(Vector2 rulesOffset, int partRot, bool partFlipX)
	{
		if (partFlipX)
		{
			rulesOffset.X = 0f - rulesOffset.X;
		}
		return rulesOffset.Rotate90(partRot);
	}

	/// <summary>
	/// Given the specified rules-relative direction, returns the ship-relative direction for a part at the specified rotation and flip.
	/// </summary>
	public static Direction GetShipRelativeDirection(Direction rulesDir, int partRot, bool partFlipX)
	{
		if (partFlipX)
		{
			rulesDir = (Direction)(0f - (float)(rulesDir - Angle.Ninety) + (float)Angle.Ninety);
		}
		return rulesDir + (float)partRot * ((float)Math.PI / 2f);
	}

	/// <summary>
	/// Given the specified rules-relative angle offset, returns the ship-relative angle for a part at the specified rotation and flip.
	/// </summary>
	public static Angle GetShipRelativeAngle(Angle rulesAngle, int partRot, bool partFlipX)
	{
		if (partFlipX)
		{
			rulesAngle = 0f - (float)rulesAngle;
		}
		return (float)rulesAngle + (float)partRot * ((float)Math.PI / 2f);
	}

	/// <summary>
	/// Given the specified rules-relative rect, returns the ship-relative rect for a part of the specified location and rotation.
	/// </summary>
	public IntRect GetShipRelativeRect(IntRect rulesRelativeRect, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		if (partFlipX)
		{
			rulesRelativeRect.X = Size.X - rulesRelativeRect.X - rulesRelativeRect.Width;
		}
		switch (partRot)
		{
		case 1:
			rulesRelativeRect = new IntRect(Size.Y - rulesRelativeRect.Y - rulesRelativeRect.Height, rulesRelativeRect.X, rulesRelativeRect.Height, rulesRelativeRect.Width);
			break;
		case 2:
			rulesRelativeRect.Location = new IntVector2(Size.X - rulesRelativeRect.X - rulesRelativeRect.Width, Size.Y - rulesRelativeRect.Y - rulesRelativeRect.Height);
			break;
		case 3:
			rulesRelativeRect = new IntRect(rulesRelativeRect.Y, Size.X - rulesRelativeRect.X - rulesRelativeRect.Width, rulesRelativeRect.Height, rulesRelativeRect.Width);
			break;
		default:
			throw new ArgumentOutOfRangeException("partRot");
		case 0:
			break;
		}
		rulesRelativeRect.Location += partLoc;
		return rulesRelativeRect;
	}

	/// <summary>
	/// Given the specified rules-relative rect, returns the ship-relative rect for a part of the specified location and rotation.
	/// </summary>
	public Rect GetShipRelativeRect(Rect rulesRelativeRect, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		if (partFlipX)
		{
			rulesRelativeRect.X = (float)Size.X - rulesRelativeRect.X - rulesRelativeRect.Width;
		}
		switch (partRot)
		{
		case 1:
			rulesRelativeRect = new Rect((float)Size.Y - rulesRelativeRect.Y - rulesRelativeRect.Height, rulesRelativeRect.X, rulesRelativeRect.Height, rulesRelativeRect.Width);
			break;
		case 2:
			rulesRelativeRect.Location = new Vector2((float)Size.X - rulesRelativeRect.X - rulesRelativeRect.Width, (float)Size.Y - rulesRelativeRect.Y - rulesRelativeRect.Height);
			break;
		case 3:
			rulesRelativeRect = new Rect(rulesRelativeRect.Y, (float)Size.X - rulesRelativeRect.X - rulesRelativeRect.Width, rulesRelativeRect.Height, rulesRelativeRect.Width);
			break;
		default:
			throw new ArgumentOutOfRangeException("partRot");
		case 0:
			break;
		}
		rulesRelativeRect.Location += (Vector2)partLoc;
		return rulesRelativeRect;
	}

	/// <summary>
	/// Returns whether a door is allowed to be placed between a part of this type and the specified rules-relative cell.
	/// </summary>
	public bool AllowsDoorAt(IntVector2 rulesRelativeCell)
	{
		if (AllowedDoorLocations == null)
		{
			return GetAdjacentCells(AdjacencyFlags.Sides).Any((IntVector2 cell) => cell == rulesRelativeCell);
		}
		return Array.IndexOf(AllowedDoorLocations, rulesRelativeCell) >= 0;
	}

	/// <summary>
	/// Returns whether a door is allowed to be placed between a part of this type and the specified ship-relative cell.
	/// </summary>
	public bool AllowsDoorAt(IntVector2 shipRelativeCell, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		return AllowsDoorAt(GetRulesRelativeCell(shipRelativeCell, partLoc, partRot, partFlipX));
	}

	/// <summary>
	/// Returns whether a door is allowed to be placed at the specified location adjacent to a part of this type at the specified location and rotation.
	/// </summary>
	public bool AllowsDoorAt(DoorLocation doorLoc, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		IntVector2 outsideCell = doorLoc.IdentifyOutsideCell(GetRect(partLoc, partRot));
		return AllowsDoorAt(outsideCell, partLoc, partRot, partFlipX);
	}

	/// <summary>
	/// Returns whether a door is allowed at the specified location between the specified hypothetical parts.
	/// </summary>
	public static bool AllowsDoorBetween(DoorLocation doorLoc, PartRules? part1, IntVector2 part1Loc, int part1Rot, bool part1FlipX, PartRules? part2, IntVector2 part2Loc, int part2Rot, bool part2FlipX)
	{
		if (part1 == null || part2 == null)
		{
			return false;
		}
		if (part1Loc == part2Loc)
		{
			return false;
		}
		if (!part1.IsWalled && !part2.IsWalled && part1.IsExternal == part2.IsExternal)
		{
			return false;
		}
		IntVector2 part1Cell;
		IntVector2 part2Cell;
		if (part1.GetRect(part1Loc, part1Rot).Contains(in doorLoc.Cell))
		{
			part1Cell = doorLoc.OppositeCell;
			part2Cell = doorLoc.Cell;
		}
		else
		{
			part1Cell = doorLoc.Cell;
			part2Cell = doorLoc.OppositeCell;
		}
		if (part1.AllowsDoorAt(part1Cell, part1Loc, part1Rot, part1FlipX))
		{
			return part2.AllowsDoorAt(part2Cell, part2Loc, part2Rot, part2FlipX);
		}
		return false;
	}

	/// <summary>
	/// Returns all of the door locations that are valid for a part of this type at the specified location and rotation.
	/// </summary>
	public IEnumerable<DoorLocation> GetAllowedDoorLocations(IntVector2 partLoc, int partRot, bool partFlipX)
	{
		IntRect rect = GetRect(partLoc, partRot);
		foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(rect))
		{
			if (AllowsDoorAt(doorLoc, partLoc, partRot, partFlipX))
			{
				yield return doorLoc;
			}
		}
	}

	/// <summary>
	/// Returns whether crew travel through the specified cell is blocked for of a part of this type.
	/// </summary>
	public bool IsTravelBlocked(IntVector2 shipRelativeCell, TravelDirection shipRelativeDir, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		if (BlockedTravelCells == null && BlockedTravelCellDirections == null)
		{
			return false;
		}
		IntVector2 rulesRelativeCell = GetRulesRelativeCell(shipRelativeCell, partLoc, partRot, partFlipX);
		if (BlockedTravelCells != null && BlockedTravelCells.Contains(rulesRelativeCell))
		{
			return true;
		}
		if (BlockedTravelCellDirections != null && BlockedTravelCellDirections.TryGetValue(rulesRelativeCell, out TravelDirection[] blockedDirections))
		{
			TravelDirection rulesRelativeDir = shipRelativeDir.RotateFlip(partRot, partFlipX);
			for (int i = 0; i < blockedDirections.Length; i++)
			{
				if (blockedDirections[i] == rulesRelativeDir)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether a part of this type will be walled against a part of the specified type, assuming there is no door between them.
	/// </summary>
	public bool IsWalledAgainst(PartRules other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		if (!IsWalled && !other.IsWalled)
		{
			return IsExternal != other.IsExternal;
		}
		return true;
	}

	/// <summary>
	/// Returns all of the cells adjacent to a part of this type located at 0,0 and without rotation.
	/// </summary>
	public IEnumerable<IntVector2> GetAdjacentCells(AdjacencyFlags adjacency)
	{
		return new IntRect(in IntVector2.Zero, in Size).GetAdjacentCells(adjacency);
	}

	/// <summary>
	/// Returns the external wall flags for the specified cell.
	/// </summary>
	public AdjacencyFlags GetExternalWalls(IntVector2 shipRelativeCell, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		if (ExternalWallsByCell != null)
		{
			IntVector2 rulesRelativeCell = GetRulesRelativeCell(shipRelativeCell, partLoc, partRot, partFlipX);
			if (ExternalWallsByCell.TryGetValue(rulesRelativeCell, out var ret))
			{
				return ret.RotateFlip(partRot, partFlipX);
			}
		}
		if (GetPhysicalRect(partLoc, partRot, partFlipX).Contains(in shipRelativeCell))
		{
			return ExternalWalls.RotateFlip(partRot, partFlipX);
		}
		return AdjacencyFlags.None;
	}

	/// <summary>
	/// Returns the blueprint external wall flags for the specified cell.
	/// </summary>
	public AdjacencyFlags GetBlueprintExternalWalls(IntVector2 shipRelativeCell, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		Dictionary<IntVector2, AdjacencyFlags> externalWallsByCell = BlueprintExternalWallsByCell ?? ExternalWallsByCell;
		if (externalWallsByCell != null)
		{
			IntVector2 rulesRelativeCell = GetRulesRelativeCell(shipRelativeCell, partLoc, partRot, partFlipX);
			if (externalWallsByCell.TryGetValue(rulesRelativeCell, out var ret))
			{
				return ret.RotateFlip(partRot, partFlipX);
			}
		}
		if (GetPhysicalRect(partLoc, partRot, partFlipX).Contains(in shipRelativeCell))
		{
			return (BlueprintExternalWalls ?? ExternalWalls).RotateFlip(partRot, partFlipX);
		}
		return AdjacencyFlags.None;
	}

	/// <summary>
	/// Returns the internal wall flags for the specified cell.
	/// </summary>
	public AdjacencyFlags GetInternalWalls(IntVector2 shipRelativeCell, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		if (InternalWallsByCell != null)
		{
			IntVector2 rulesRelativeCell = GetRulesRelativeCell(shipRelativeCell, partLoc, partRot, partFlipX);
			if (InternalWallsByCell.TryGetValue(rulesRelativeCell, out var ret))
			{
				return ret.RotateFlip(partRot, partFlipX);
			}
		}
		if (GetPhysicalRect(partLoc, partRot, partFlipX).Contains(in shipRelativeCell))
		{
			return InternalWalls.RotateFlip(partRot, partFlipX);
		}
		return AdjacencyFlags.All;
	}

	/// <summary>
	/// Returns the blueprint internal wall flags for the specified cell.
	/// </summary>
	public AdjacencyFlags GetBlueprintInternalWalls(IntVector2 shipRelativeCell, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		Dictionary<IntVector2, AdjacencyFlags> internalWallsByCell = BlueprintInternalWallsByCell ?? InternalWallsByCell;
		if (internalWallsByCell != null)
		{
			IntVector2 rulesRelativeCell = GetRulesRelativeCell(shipRelativeCell, partLoc, partRot, partFlipX);
			if (internalWallsByCell.TryGetValue(rulesRelativeCell, out var ret))
			{
				return ret.RotateFlip(partRot, partFlipX);
			}
		}
		if (GetPhysicalRect(partLoc, partRot, partFlipX).Contains(in shipRelativeCell))
		{
			return (BlueprintInternalWalls ?? InternalWalls).RotateFlip(partRot, partFlipX);
		}
		return AdjacencyFlags.All;
	}

	/// <summary>
	/// Returns all of the atlas sprites for this type of part.
	/// </summary>
	public IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		foreach (AtlasSprite item in Components.SelectMany((PartComponentRules pcr) => pcr.GetAtlasSprites(layerID)))
		{
			yield return item;
		}
	}

	/// <summary>
	/// Returns only the indicator atlas sprites for this type of part.
	/// </summary>
	public IEnumerable<AtlasSprite> GetIndicatorAtlasSprites()
	{
		return Components.SelectMany((PartComponentRules pcr) => pcr.GetIndicatorAtlasSprites());
	}

	/// <summary>
	/// Returns all of the blueprints atlas sprites for this type of part.
	/// </summary>
	public IEnumerable<AtlasSprite> GetBlueprintsAtlasSprites()
	{
		foreach (AtlasSprite item in Components.SelectMany((PartComponentRules pcr) => pcr.GetBlueprintAtlasSprites()))
		{
			yield return item;
		}
	}

	/// <summary>
	/// Draws the blueprint for this type of part.
	/// </summary>
	/// <param name="topLeft"></param>
	/// <param name="radians"></param>
	/// <param name="rot"></param>
	/// <param name="flipX"></param>
	/// <param name="valid"></param>
	/// <param name="isAtCursor"></param>
	/// <param name="getPartAt">A function that will return the type of part at the specified location, or null if there is no part in that location.</param>
	/// <param name="getToggleMode">A function that will return a toggle mode for the rendered part.</param>
	/// <param name="ship"></param>
	public void DrawBlueprint(IntVector2 topLeft, float radians, int rot, bool flipX, bool valid, bool isAtCursor, Func<IntVector2, PartRectType, PartInfo?> getPartAt, Func<ID<PartToggleGuiRules>, int?> getToggleMode, Ship ship)
	{
		for (int i = 0; i < BlueprintDrawableComponents.Count; i++)
		{
			PartComponentRules pcr = BlueprintDrawableComponents[i];
			if ((!pcr.OnlyWithRotation.HasValue || pcr.OnlyWithRotation.Value == rot) && (!pcr.OnlyWithFlip.HasValue || pcr.OnlyWithFlip == flipX))
			{
				PartComponentRules partComponentRules = BlueprintDrawableComponents[i];
				PartComponentRules.DrawBlueprintData data = new PartComponentRules.DrawBlueprintData
				{
					PartRules = this,
					Ship = ship,
					TopLeft = topLeft,
					Radians = radians,
					Rotation = rot,
					FlipX = flipX,
					IsValid = valid,
					IsAtCursor = isAtCursor,
					GetPartAt = getPartAt,
					GetToggleMode = getToggleMode
				};
				partComponentRules.DrawBlueprint(in data);
			}
		}
	}

	/// <summary>
	/// Returns the highest crew speed factor of this part.
	/// </summary>
	public float GetMaxCrewSpeedFactor()
	{
		float max = CrewSpeedFactor.Up;
		max = Mathx.Max(max, CrewSpeedFactor.Left);
		max = Mathx.Max(max, CrewSpeedFactor.Right);
		max = Mathx.Max(max, CrewSpeedFactor.Down);
		max = Mathx.Max(max, CrewCongestedSpeedFactor.Up);
		max = Mathx.Max(max, CrewCongestedSpeedFactor.Left);
		max = Mathx.Max(max, CrewCongestedSpeedFactor.Right);
		max = Mathx.Max(max, CrewCongestedSpeedFactor.Down);
		max = Mathx.Max(max, CrewMinimumSpeedFactor.Up);
		max = Mathx.Max(max, CrewMinimumSpeedFactor.Left);
		max = Mathx.Max(max, CrewMinimumSpeedFactor.Right);
		return Mathx.Max(max, CrewMinimumSpeedFactor.Down);
	}

	/// <summary>
	/// Returns the lowest crew speed factor of this part.
	/// </summary>
	public float GetMinCrewSpeedFactor(bool includeZero)
	{
		float min = float.MaxValue;
		if (includeZero || CrewSpeedFactor.Up > 0f)
		{
			min = Mathx.Min(min, CrewSpeedFactor.Up);
		}
		if (includeZero || CrewSpeedFactor.Left > 0f)
		{
			min = Mathx.Min(min, CrewSpeedFactor.Left);
		}
		if (includeZero || CrewSpeedFactor.Right > 0f)
		{
			min = Mathx.Min(min, CrewSpeedFactor.Right);
		}
		if (includeZero || CrewSpeedFactor.Down > 0f)
		{
			min = Mathx.Min(min, CrewSpeedFactor.Down);
		}
		if (includeZero || CrewCongestedSpeedFactor.Up > 0f)
		{
			min = Mathx.Min(min, CrewCongestedSpeedFactor.Up);
		}
		if (includeZero || CrewCongestedSpeedFactor.Left > 0f)
		{
			min = Mathx.Min(min, CrewCongestedSpeedFactor.Left);
		}
		if (includeZero || CrewCongestedSpeedFactor.Right > 0f)
		{
			min = Mathx.Min(min, CrewCongestedSpeedFactor.Right);
		}
		if (includeZero || CrewCongestedSpeedFactor.Down > 0f)
		{
			min = Mathx.Min(min, CrewCongestedSpeedFactor.Down);
		}
		if (includeZero || CrewMinimumSpeedFactor.Up > 0f)
		{
			min = Mathx.Min(min, CrewMinimumSpeedFactor.Up);
		}
		if (includeZero || CrewMinimumSpeedFactor.Left > 0f)
		{
			min = Mathx.Min(min, CrewMinimumSpeedFactor.Left);
		}
		if (includeZero || CrewMinimumSpeedFactor.Right > 0f)
		{
			min = Mathx.Min(min, CrewMinimumSpeedFactor.Right);
		}
		if (includeZero || CrewMinimumSpeedFactor.Down > 0f)
		{
			min = Mathx.Min(min, CrewMinimumSpeedFactor.Down);
		}
		return min;
	}

	/// <summary>
	/// Returns the total weight of this part.
	/// </summary>
	public float GetTotalWeight()
	{
		float weight = 0f;
		if (GenerateRectCollider)
		{
			IntVector2 size = GetSize(RectColliderRectType, 0);
			weight += (float)(size.X * size.Y) * Density;
		}
		foreach (BaseColliderRules collider in Components.OfType<BaseColliderRules>())
		{
			weight += collider.GetWeight();
		}
		return weight * ShipRules.ShipScale.Squared();
	}

	/// <summary>
	/// Returns the secondary tooltip text for this part.  This is usually the overclock stats/description.
	/// </summary>
	public ITextProvider? GetSecondaryTooltipText()
	{
		if (SecondaryToolTip == null)
		{
			return null;
		}
		if (_secondaryToolTipText == null)
		{
			_secondaryToolTipText = new ReloadableFuncString(GenerateSecondaryTooltipText);
			Settings.PartToolTipsDefaultToStatsChanged += _Reload;
			Inputs.Design.ScrollTooltip.Pressed += _ReloadIfConditionalStats;
			Inputs.Design.ScrollTooltip.Released += _ReloadIfConditionalStats;
		}
		return _secondaryToolTipText;
		void _Reload(object? sender, EventArgs eventArgs)
		{
			_secondaryToolTipText.Reload();
		}
		void _ReloadIfConditionalStats(object? sender, EventArgs eventArgs)
		{
			if (!Settings.PartToolTipsDefaultToStats)
			{
				_Reload(sender, eventArgs);
			}
		}
	}

	/// <summary>
	/// Returns whether parts of this type can supply resources of the specified type.
	/// </summary>
	public bool CanBeResourceSupplierForType(ID<ResourceRules> resourceType)
	{
		if (CanBeResourceSupplierForTypes == null)
		{
			return false;
		}
		if (CanBeResourceSupplierForTypes.Contains(resourceType))
		{
			return true;
		}
		if (resourceType == ResourceRules.Stackable)
		{
			foreach (ID<ResourceRules> rt in CanBeResourceSupplierForTypes)
			{
				if (rt.GetResourceRules().IsStackable)
				{
					return true;
				}
			}
		}
		else if (CanBeResourceSupplierForTypes.Contains(ResourceRules.Stackable) && resourceType.GetResourceRules().IsStackable)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether parts of this type can be targeted by resource suppliers of the specified type.
	/// </summary>
	public bool CanBeResourceSupplierTargetForType(ID<ResourceRules> resourceType)
	{
		if (CanBeResourceSupplierTargetForTypes == null)
		{
			return false;
		}
		if (CanBeResourceSupplierTargetForTypes.Contains(resourceType))
		{
			return true;
		}
		if (resourceType == ResourceRules.Stackable)
		{
			foreach (ID<ResourceRules> rt in CanBeResourceSupplierTargetForTypes)
			{
				if (rt.GetResourceRules().IsStackable)
				{
					return true;
				}
			}
		}
		else if (CanBeResourceSupplierTargetForTypes.Contains(ResourceRules.Stackable) && resourceType.GetResourceRules().IsStackable)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether parts of this type can supply resources to parts of the specified type.
	/// </summary>
	public bool CanBeResourceSupplierOf(PartRules part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (CanBeResourceSupplierForTypes == null || part.CanBeResourceSupplierTargetForTypes == null)
		{
			return false;
		}
		foreach (ID<ResourceRules> rt in CanBeResourceSupplierForTypes)
		{
			if (part.CanBeResourceSupplierTargetForType(rt))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether this part is a downstream supplier for the specified type of resource, meaning it is directly or indirectly involved in the production chain for that type.
	/// </summary>
	public bool IsDownstreamResourceSupplierForType(ID<ResourceRules> resourceType)
	{
		return IsDownstreamResourceSupplierForTypes?.Contains(resourceType) ?? false;
	}

	/// <summary>
	/// Returns the maximum total cost of all the resources that can possibly be stored in parts of this type.
	/// </summary>
	public int GetStoredResourcesCost(Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		if (getToggleMode == null)
		{
			throw new ArgumentNullException("getToggleMode");
		}
		int total = _unconditionalResourceCost;
		_conditionalResourceCost?.Invoke(this, getToggleMode, ref total);
		return total;
	}

	/// <summary>
	/// Outputs the unconditional and conditional costs for resources stored by this part.
	/// </summary>
	public void GetStoredResourcesCosts(out int unconditionalCost, out ConditionalResourceCost? conditionalCost)
	{
		unconditionalCost = _unconditionalResourceCost;
		conditionalCost = _conditionalResourceCost;
	}

	/// <summary>
	/// Returns the string ID of this PartRules.
	/// </summary>
	public override string ToString()
	{
		return ID.ToString();
	}

	/// <summary>
	/// Creates the tooltip text.
	/// </summary>
	private string GenerateTooltipText(bool showDescription = true)
	{
		bool showStats = Settings.PartToolTipsDefaultToStats || (bool)Inputs.Design.ScrollTooltip;
		string costEquation = ((Resources.Length != 0) ? ShipCost.GetCostEquation(Resources, Cost) : null);
		StringBuilder sb = (showStats ? GenerateToolTipText(NameKey, costEquation, showDescription ? DescriptionKey : null, Stats, this, Features, StatsByCategory, StatsNotesKey) : GenerateToolTipText(NameKey, costEquation, showDescription ? DescriptionKey : null, null, null, null, null, null));
		if (showStats)
		{
			if (SourceMod != null)
			{
				if (GameApp.IsDeveloperMode)
				{
					StringBuilder stringBuilder = sb;
					StringBuilder stringBuilder2 = stringBuilder;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(39, 3, stringBuilder);
					handler.AppendLiteral("<gray><s14>\n\nMOD: ");
					handler.AppendFormatted(SourceMod.Name);
					handler.AppendLiteral(" (");
					handler.AppendFormatted(SourceMod.ID);
					handler.AppendLiteral(")\nID: ");
					handler.AppendFormatted(ID);
					handler.AppendLiteral("</s14></gray>");
					stringBuilder2.Append(ref handler);
				}
				else
				{
					StringBuilder stringBuilder = sb;
					StringBuilder stringBuilder3 = stringBuilder;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(31, 1, stringBuilder);
					handler.AppendLiteral("<gray><s14>\n\nMOD: ");
					handler.AppendFormatted(SourceMod.Name);
					handler.AppendLiteral("</s14></gray>");
					stringBuilder3.Append(ref handler);
				}
			}
			else if (GameApp.IsDeveloperMode)
			{
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder4 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(30, 1, stringBuilder);
				handler.AppendLiteral("<gray><s14>\n\nID: ");
				handler.AppendFormatted(ID);
				handler.AppendLiteral("</s14></gray>");
				stringBuilder4.Append(ref handler);
			}
		}
		CustomInput ci = Inputs.GetPartHotkey(this);
		CustomInputInfo cii = ci.Primary ?? ci.Secondary;
		if (cii != null)
		{
			StringBuilder stringBuilder = sb;
			StringBuilder stringBuilder5 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 1, stringBuilder);
			handler.AppendLiteral("\n\n");
			handler.AppendFormatted(Strings.FormatText("BuildBox/PartHotkeyFmt", cii));
			stringBuilder5.Append(ref handler);
		}
		if (!showStats && !Settings.PartToolTipsDefaultToStats)
		{
			StringBuilder stringBuilder = sb;
			StringBuilder stringBuilder6 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 1, stringBuilder);
			handler.AppendLiteral("\n\n");
			handler.AppendFormatted(Strings.GetText("BuildBox/ShowPartStats"));
			stringBuilder6.Append(ref handler);
		}
		return sb.ToString();
	}

	private string GenerateSecondaryTooltipText()
	{
		bool showStats = Settings.PartToolTipsDefaultToStats || (bool)Inputs.Design.ScrollTooltip;
		PartToolTipData data = SecondaryToolTip;
		StringBuilder sb = (showStats ? GenerateToolTipText(data.TitleKey, null, data.DescriptionKey, data.Stats, null, data.Features, data.StatsByCategory, data.StatsNotesKey) : GenerateToolTipText(data.TitleKey, null, data.DescriptionKey, null, null, null, null, null));
		return sb.ToString();
	}

	private static StringBuilder GenerateToolTipText(KeyString? titleKey, string? cost, KeyString? descriptionKey, Dictionary<ID<PartStatRules>, PartStatValues>? stats, PartRules? builtinStatsPart, ID<PartFeature>[]? features, List<PartStatsCategory>? statCategories, KeyString? notesKey)
	{
		StringBuilder sb = new StringBuilder();
		if (titleKey != null)
		{
			StringBuilder stringBuilder = sb;
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(7, 1, stringBuilder);
			handler.AppendLiteral("<b>");
			handler.AppendFormatted(StringTools.EscapeForXml(titleKey.Text));
			handler.AppendLiteral("</b>");
			stringBuilder2.AppendLine(ref handler);
		}
		if (cost != null)
		{
			sb.AppendLine(cost);
		}
		if (descriptionKey != null)
		{
			if (sb.Length > 0)
			{
				sb.Append('\n');
			}
			sb.AppendLine(descriptionKey.Text);
		}
		if (stats != null || builtinStatsPart != null)
		{
			bool appendedStats = false;
			PartStatRules[] partStats = GameApp.Rules.Game.GameGui.PartStats;
			foreach (PartStatRules statRules in partStats)
			{
				if (((stats != null && stats.TryGetValue(statRules.ID, out PartStatValues statValues)) || (builtinStatsPart != null && statRules.TryGetDefaultBuiltinStatValues(builtinStatsPart, out statValues))) && statValues.Values.Length != 0)
				{
					StringBuilder stringBuilder = sb;
					StringBuilder stringBuilder3 = stringBuilder;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder);
					handler.AppendLiteral("\n");
					handler.AppendFormatted(Strings.FormatText(statRules.FormatKey, Array.ConvertAll(statValues.Values, (Converter<float, object>)((float v) => v))));
					stringBuilder3.Append(ref handler);
					appendedStats = true;
				}
			}
			if (appendedStats)
			{
				sb.Append('\n');
			}
		}
		if (features != null && features.Length > 0)
		{
			AppendFeatures(sb, features);
		}
		if (statCategories != null)
		{
			foreach (PartStatsCategory category in statCategories)
			{
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder4 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
				handler.AppendLiteral("\n<b>");
				handler.AppendFormatted(category.NameKey);
				handler.AppendLiteral("</b>");
				stringBuilder4.AppendLine(ref handler);
				PartStatRules[] partStats2 = GameApp.Rules.Game.GameGui.PartStats;
				foreach (PartStatRules statRules2 in partStats2)
				{
					if (category.Stats.TryGetValue(statRules2.ID, out PartStatValues statValues2) && statValues2.Values.Length != 0)
					{
						stringBuilder = sb;
						StringBuilder stringBuilder5 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(0, 1, stringBuilder);
						handler.AppendFormatted(Strings.FormatText(statRules2.FormatKey, Array.ConvertAll(statValues2.Values, (Converter<float, object>)((float v) => v))));
						stringBuilder5.AppendLine(ref handler);
					}
				}
				ID<PartFeature>[] features2 = category.Features;
				if (features2 != null && features2.Length > 0)
				{
					AppendFeatures(sb, category.Features);
				}
			}
		}
		if (notesKey != null)
		{
			sb.Append((sb.Length > 0) ? $"\n{notesKey}" : $"{notesKey}");
		}
		return sb.TrimEnd();
	}

	private static void AppendFeatures(StringBuilder sb, ID<PartFeature>[] features)
	{
		sb.AppendLine(Strings.GetText("PartFeatures/Features"));
		for (int i = 0; i < features.Length; i++)
		{
			ID<PartFeature> id = features[i];
			string value = (GameApp.Rules.Game.GameGui.PartFeatures.TryGetValue(id, out string key) ? Strings.GetText(key) : id.ToString());
			sb.AppendLine(Strings.FormatText("PartFeatures/FeatureFmt", value));
		}
	}

	/// <summary>
	/// Subscribes the tooltip to reloading events.
	/// </summary>
	private static void SubscribeTooltipText(ReloadableFuncString toolTipText)
	{
		Settings.PartToolTipsDefaultToStatsChanged += _Reload;
		Inputs.Design.ScrollTooltip.Pressed += _ReloadIfConditionalStats;
		Inputs.Design.ScrollTooltip.Released += _ReloadIfConditionalStats;
		void _Reload(object? sender, EventArgs eventArgs)
		{
			toolTipText.Reload();
		}
		void _ReloadIfConditionalStats(object? sender, EventArgs eventArgs)
		{
			if (!Settings.PartToolTipsDefaultToStats)
			{
				_Reload(sender, eventArgs);
			}
		}
	}
}
