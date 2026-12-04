using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Paint;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.Collections;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Input;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores various metadata about a ship.
/// </summary>
internal class ShipMetadata : SimpleShipComponent
{
	private string p_shipName;

	/// <summary>
	/// Gets or sets the name of this ship as a plain (non-XML) string.
	/// </summary>
	[Serialize(Alias = "ShipName")]
	public string PlainShipName
	{
		get
		{
			return p_shipName;
		}
		set
		{
			if (!IsValidShipName(value))
			{
				throw new InvalidOperationException("Ship name '" + value + "' is not a valid ship name.");
			}
			if (value != p_shipName)
			{
				p_shipName = value;
				Ship.Name = "Ship: " + value;
			}
		}
	}

	/// <summary>
	/// Gets this ship's name in a format safe for use in XML strings.
	/// </summary>
	public string XmlShipName => StringTools.EscapeForXml(PlainShipName);

	/// <summary>
	/// Gets or sets the name of this ship's author.
	/// </summary>
	[Serialize(Optional = true)]
	public string Author
	{
		get;
		set
		{
			field = value ?? throw new ArgumentNullException("value");
		}
	} = Settings.DefaultAuthorName;

	/// <summary>
	/// Gets or sets this ship's text description.
	/// </summary>
	[Serialize(Optional = true)]
	public string Description
	{
		get;
		set
		{
			field = value.Substring(0, Mathx.Min(1000, value.Length));
		}
	} = "";

	/// <summary>
	/// Gets or sets the index number of the player that controls this ship.
	/// </summary>
	[Serialize]
	public int PlayerIndex
	{
		get;
		set
		{
			if (field != value)
			{
				int oldIndex = field;
				field = value;
				Ship.IndicatorSource?.RefreshActive();
				Sim?.Ships.InvalidateTeamSightAndRadarCircles(Ship.Metadata.Team);
				PlayerIndexChanged?.Invoke(this, new ValueChangedEventArgs<int>(oldIndex, value));
			}
		}
	}

	/// <summary>
	/// Gets or sets the index number of the player who originally controlled this ship, which will be used to restore the ship to that players control when loading a game.
	/// </summary>
	[Serialize(Optional = true)]
	public int? OriginalPlayerIndex { get; set; }

	/// <summary>
	/// Gets the team index that determines what other ships are friendly with this ship.
	/// </summary>
	public int Team => Game?.GetPlayerState(PlayerIndex, deterministic: false).Team ?? PlayerIndex;

	/// <summary>
	/// Gets or sets the base color to use for the ship's roof.
	/// </summary>
	[Serialize(Optional = true)]
	public Color RoofBaseColor
	{
		get;
		set
		{
			if (!(value != field))
			{
				return;
			}
			field = value;
			if (Ship.Crew == null)
			{
				return;
			}
			foreach (CrewSoul c in Ship.Crew.OffShipAssigned)
			{
				if (c.Form is SpaceCrew)
				{
					c.Form.OnGraphicsRefreshNeeded();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the base texture to use for the ship's roof.
	/// </summary>
	public Texture? RoofBaseTexture { get; set; }

	/// <summary>
	/// Gets a modifiable array of the decal colors for each decal layer.
	/// </summary>
	public Color[] RoofDecalColors { get; } = new Color[GameApp.Rules.DecalLayers];

	/// <summary>
	/// Gets or sets the direction in which the ship will fly over long distances.
	/// </summary>
	[Serialize(Optional = true)]
	public MPValue<ShipFlightDirection> FlightDirection { get; set; } = new MPValue<ShipFlightDirection>(ShipFlightDirection.Up);

	/// <summary>
	/// Gets or sets the default radius to use when issuing an attack command, or null to automatically compute the radius.
	/// </summary>
	[Serialize(Optional = true)]
	public MPValue<float?> DefaultAttackRadius { get; set; }

	/// <summary>
	/// Gets or sets the default rotation to use when issuing an attack command, or null to automatically compute the rotation.
	/// </summary>
	[Serialize(Optional = true)]
	public MPValue<Direction?> DefaultAttackRotation { get; set; }

	/// <summary>
	/// Gets or sets the default follow angle to use when issuing an attack command, or null to automatically compute the follow angle.
	/// </summary>
	[Serialize(Optional = true)]
	public MPValue<Direction?> DefaultAttackFollowAngle { get; set; }

	/// <summary>
	/// Gets or sets whether mirror-mode for the build UI is enabled.
	/// </summary>
	[Serialize(Optional = true)]
	public bool BuildMirrorEnabled { get; set; }

	/// <summary>
	/// Gets or sets the axis used for mirror-mode in the build UI.
	/// </summary>
	[Serialize(Optional = true)]
	public MirrorAxis BuildMirrorAxis { get; set; } = MirrorAxis.Vertical;

	/// <summary>
	/// Gets or sets a range, the average of which indicates the vertical centerline of the ship for the purposes of mirroring in build mode.
	/// If null, the ship's blueprint boundaries will be used to compute the centerline.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<int>? BuildCenterlineX { get; set; }

	/// <summary>
	/// Gets or sets a range, the average of which indicates the horizontal centerline of the ship for the purposes of mirroring in build mode.
	/// If null, the ship's blueprint boundaries will be used to compute the centerline.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<int>? BuildCenterlineY { get; set; }

	/// <summary>
	/// Gets or sets a range, the average of which indicates the north-east/south-west diagonal centerline of the ship for the purposes of mirroring in build mode.
	/// If null, the ship's blueprint boundaries will be used to compute the centerline.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<int>? BuildCenterlineNESW { get; set; }

	/// <summary>
	/// Gets or sets a range, the average of which indicates the north-west/south-east diagonal centerline of the ship for the purposes of mirroring in build mode.
	/// If null, the ship's blueprint boundaries will be used to compute the centerline.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<int>? BuildCenterlineNWSE { get; set; }

	/// <summary>
	/// Gets or sets whether mirror-mode for the paint UI is enabled.
	/// </summary>
	[Serialize(Optional = true)]
	public bool PaintMirrorEnabled { get; set; }

	/// <summary>
	/// Gets or sets the axis used for mirror-mode in the paint UI.
	/// </summary>
	[Serialize(Optional = true)]
	public MirrorAxis PaintMirrorAxis { get; set; } = MirrorAxis.Vertical;

	/// <summary>
	/// Gets or sets a range, the average of which indicates the vertical centerline of the ship for the purposes of mirroring in paint mode.
	/// If null, the ship's boundaries will be used to compute the centerline.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<int>? PaintCenterlineX { get; set; }

	/// <summary>
	/// Gets or sets a range, the average of which indicates the horizontal centerline of the ship for the purposes of mirroring in paint mode.
	/// If null, the ship's boundaries will be used to compute the centerline.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<int>? PaintCenterlineY { get; set; }

	/// <summary>
	/// Gets or sets a range, the average of which indicates the north-east/south-west diagonal centerline of the ship for the purposes of mirroring in paint mode.
	/// If null, the ship's boundaries will be used to compute the centerline.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<int>? PaintCenterlineNESW { get; set; }

	/// <summary>
	/// Gets or sets a range, the average of which indicates the north-west/south-east diagonal centerline of the ship for the purposes of mirroring in paint mode.
	/// If null, the ship's boundaries will be used to compute the centerline.
	/// </summary>
	[Serialize(Optional = true)]
	public Range<int>? PaintCenterlineNWSE { get; set; }

	/// <summary>
	/// Gets a modifiable collection of the control groups to which this ship belongs.
	/// </summary>
	public Dictionary<MetadataPlayerKey, HashSet<int>> ControlGroupsByPlayer { get; } = new Dictionary<MetadataPlayerKey, HashSet<int>>();

	/// <summary>
	/// Gets a modifiable collection of part control groups for this ship's parts.
	/// </summary>
	public Dictionary<int, HashSet<PartSaveData>> PartControlGroups { get; } = new Dictionary<int, HashSet<PartSaveData>>();

	/// <summary>
	/// Gets a modifiable collection of part U.I. toggle states for this ship's parts.
	/// This should only be modified by the PartUIToggle component.
	/// </summary>
	public PartStateDictionary<(PartSaveData Part, ID<PartToggleGuiRules> ComponentID), int> PartUIToggleStates { get; } = new PartStateDictionary<(PartSaveData, ID<PartToggleGuiRules>), int>();

	/// <summary>
	/// Gets a modifiable collection of part U.I. color values for this ship's parts.
	/// This should only be modified by the PartUIColor component.
	/// </summary>
	public PartStateDictionary<(PartSaveData Part, ID<PartColorGuiRules> ComponentID), Color> PartUIColorValues { get; } = new PartStateDictionary<(PartSaveData, ID<PartColorGuiRules>), Color>();

	/// <summary>
	/// Gets a modifiable collection of CrewSource role IDs.
	/// This should only be modified by the CrewSource component.
	/// </summary>
	public Dictionary<PartSaveData, int> CrewSourceRoles { get; } = new Dictionary<PartSaveData, int>();

	/// <summary>
	/// Gets a modifiable collection of target parts of CrewSources that those crew will prioritize.
	/// </summary>
	public ReversibleMultiDictionary<PartSaveData, PartSaveData> CrewSourceTargets { get; } = new ReversibleMultiDictionary<PartSaveData, PartSaveData>();

	/// <summary>
	/// Gets a modifiable collection of target parts of resource storages that those storages will prioritize.
	/// </summary>
	public ReversibleMultiDictionary<PartSaveData, PartSaveData> ResourceSupplierTargets { get; } = new ReversibleMultiDictionary<PartSaveData, PartSaveData>();

	/// <summary>
	/// Gets a modifiable collection of preferred cell types for flex resource grids.
	/// </summary>
	public Dictionary<IntVector2, ID<ResourceRules>> FlexResourceGridTypes { get; } = new Dictionary<IntVector2, ID<ResourceRules>>();

	/// <summary>
	/// Gets a modifiable collection of resource consumption on/off toggle states.
	/// </summary>
	public Dictionary<(PartSaveData Part, ID<PartComponentRules> ComponendID), bool> ResourceConsumptionToggles { get; } = new Dictionary<(PartSaveData, ID<PartComponentRules>), bool>();

	/// <summary>
	/// Gets a modifiable collection of resource supply on/off toggle states.
	/// </summary>
	public Dictionary<(PartSaveData Part, ID<PartComponentRules> ComponendID), bool> ResourceSupplyToggles { get; } = new Dictionary<(PartSaveData, ID<PartComponentRules>), bool>();

	/// <summary>
	/// Gets a modifiable collection of part weapon components and their own-ship targets that should be saved in the ship's design.
	/// </summary>
	public ReversibleDictionary<(PartSaveData Part, ID<PartComponentRules> ComponentID), PartSaveData> WeaponSelfTargets { get; } = new ReversibleDictionary<(PartSaveData, ID<PartComponentRules>), PartSaveData>();

	/// <summary>
	/// Gets a modifiable collection of weapon control bindings.
	/// </summary>
	public Dictionary<(PartSaveData Part, ID<PartComponentRules> ComponentID), int?> WeaponDirectControlBindings { get; } = new Dictionary<(PartSaveData, ID<PartComponentRules>), int?>();

	/// <summary>
	/// Gets the custom coverage values keyed by the weapon component that owns each coverage.
	/// </summary>
	public Dictionary<(PartSaveData Part, ID<PartComponentRules> ComponentID), MPValue<WeaponCoverage>> CustomWeaponCoverages { get; } = new Dictionary<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>>();

	/// <summary>
	/// Gets or sets the order in which this ship will be placed into formations.
	/// </summary>
	[Serialize(Optional = true)]
	public int FormationOrder { get; set; } = 3;

	/// <summary>
	/// Gets or sets a modifiable collection of all resource types that have been banned for collecting/salvaging.
	/// This is NOT deterministic!
	/// </summary>
	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public HashSet<ID<ResourceRules>>? BannedResourceTypes { get; set; }

	/// <summary>
	/// Gets or sets a modifiable collection of limits for each resource type.
	/// </summary>
	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public Dictionary<ID<ResourceRules>, MPValue<int>>? ResourceLimits { get; set; }

	/// <summary>
	/// Gets or sets a modifiable collection of the desired amount for each resource type.
	/// </summary>
	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public Dictionary<ID<ResourceRules>, MPValue<int>>? ResourceDesires { get; set; }

	/// <summary>
	/// Gets or sets whether the whole ship/asteroid should be salvaged (true) or just the parts that provide desired resources (false).
	/// </summary>
	[Serialize(Optional = true)]
	public bool StripSalvage { get; set; }

	/// <summary>
	/// Gets or sets the condition under which this ship will help other ships with construction.
	/// </summary>
	[Serialize(Optional = true)]
	public MPValue<ConstructionAssistMode> ConstructionAssistance { get; set; } = new MPValue<ConstructionAssistMode>(ConstructionAssistMode.Owned);

	/// <summary>
	/// Gets or sets whether this ship has any unsaved design changes.
	/// </summary>
	public bool HasUnsavedChanges
	{
		get;
		set
		{
			field = value;
		}
	}

	/// <summary>
	/// Gets whether there are any unapplied blueprint part states.
	/// </summary>
	public bool HasUnappliedBlueprintStates
	{
		get
		{
			if (!PartUIToggleStates.HasBlueprintStates((KeyValuePair<(PartSaveData Part, ID<PartToggleGuiRules> ComponentID), int> kvp) => Ship.BlueprintParts.GetExactPart(kvp.Key.Part) != null))
			{
				return PartUIColorValues.HasBlueprintStates((KeyValuePair<(PartSaveData Part, ID<PartColorGuiRules> ComponentID), Color> kvp) => Ship.BlueprintParts.GetExactPart(kvp.Key.Part) != null);
			}
			return true;
		}
	}

	/// <summary>
	/// Invoked when the ship's player index has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<int>>? PlayerIndexChanged;

	/// <summary>
	/// Creates the ShipMetadata component.
	/// </summary>
	public ShipMetadata(Ship ship, string shipName, int playerIndex)
		: base(ship)
	{
		if (shipName == null)
		{
			throw new ArgumentNullException("shipName");
		}
		p_shipName = shipName;
		PlayerIndex = playerIndex;
		RoofBaseColor = ship.Rules.Roofs.DefaultBaseColor;
		if (ship.Rules.Roofs.DefaultRoofTexture != null)
		{
			RoofBaseTexture = ship.Rules.Roofs.DefaultRoofTexture;
		}
		for (int layer = 0; layer < RoofDecalColors.Length; layer++)
		{
			RoofDecalColors[layer] = ((layer < ship.Rules.Roofs.DefaultDecalsColors.Length) ? ship.Rules.Roofs.DefaultDecalsColors[layer] : Color.White);
		}
	}

	/// <summary>
	/// Reads the current state of this ship component from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		reader.ReflectiveRead(this);
		RoofBaseTexture = Ship.Rules.Roofs.ReadRoofTexture(reader, "RoofBaseTexture");
		for (int layer = 0; layer < RoofDecalColors.Length; layer++)
		{
			string name = $"RoofDecalColor{layer + 1}";
			if (reader.TryReadFromPath<Color>(name, out var roofDecalColor))
			{
				RoofDecalColors[layer] = roofDecalColor;
			}
			else if (layer < Ship.Rules.Roofs.DefaultDecalsColors.Length)
			{
				RoofDecalColors[layer] = Ship.Rules.Roofs.DefaultDecalsColors[layer];
			}
			else
			{
				RoofDecalColors[layer] = Color.White;
			}
		}
		Dictionary<MetadataPlayerKey, HashSet<int>> controlGroupsByPlayer = reader.ReadOptionalFromPath<Dictionary<MetadataPlayerKey, HashSet<int>>>("ControlGroupsByPlayer", null);
		if (controlGroupsByPlayer == null)
		{
			HashSet<int> controlGroups = reader.ReadOptionalFromPath<HashSet<int>>("ControlGroups", null);
			if (controlGroups != null)
			{
				controlGroupsByPlayer = new Dictionary<MetadataPlayerKey, HashSet<int>>();
				controlGroupsByPlayer[default] = new HashSet<int>(controlGroups);
			}
		}
		if (controlGroupsByPlayer != null)
		{
			ControlGroupsByPlayer.AddRange(controlGroupsByPlayer);
		}
		Dictionary<int, HashSet<PartSaveData>> partControlGroups = reader.ReadOptionalFromPath<Dictionary<int, HashSet<PartSaveData>>>("PartControlGroups", null);
		int value;
		if (partControlGroups != null)
		{
			foreach (KeyValuePair<int, HashSet<PartSaveData>> item in partControlGroups)
			{
				item.Deconstruct(out value, out var value2);
				int group = value;
				HashSet<PartSaveData> parts = value2;
				foreach (PartSaveData tempPsd in parts)
				{
					PartSaveData psd = tempPsd;
					if (Ship.Rules.TryUpgradePartSaveData(ref psd, parts))
					{
						if (!PartControlGroups.TryGetValue(group, out HashSet<PartSaveData> partsInGroup))
						{
							PartControlGroups.Add(group, partsInGroup = new HashSet<PartSaveData>());
						}
						partsInGroup.Add(psd);
					}
				}
			}
		}
		PartStateDictionary<(PartSaveData, ID<PartToggleGuiRules>), int> partUIToggleStates = reader.ReadOptionalFromPath<PartStateDictionary<(PartSaveData, ID<PartToggleGuiRules>), int>>("PartUIToggleStates", null);
		if (partUIToggleStates != null)
		{
			foreach (var (tuple3, tuple4) in partUIToggleStates)
			{
				PartSaveData tempPsd2 = tuple3.Item1;
				ID<PartToggleGuiRules> id = tuple3.Item2;
				int? state = tuple4.Item1;
				int? blueprintState = tuple4.Item2;
				PartSaveData psd2 = tempPsd2;
				if (Ship.Rules.TryUpgradePartSaveData(ref psd2, id, partUIToggleStates))
				{
					PartUIToggleStates.Set((psd2, id), state);
					PartUIToggleStates.Set((psd2, id), blueprintState, blueprintMode: true);
				}
			}
		}
		PartStateDictionary<(PartSaveData, ID<PartColorGuiRules>), Color> partUIColorValues = reader.ReadOptionalFromPath<PartStateDictionary<(PartSaveData, ID<PartColorGuiRules>), Color>>("PartUIColorValues", null);
		if (partUIColorValues != null)
		{
			foreach (var (tuple7, tuple8) in partUIColorValues)
			{
				PartSaveData tempPsd3 = tuple7.Item1;
				ID<PartColorGuiRules> id2 = tuple7.Item2;
				Color? value3 = tuple8.Item1;
				Color? blueprintValue = tuple8.Item2;
				PartSaveData psd3 = tempPsd3;
				if (Ship.Rules.TryUpgradePartSaveData(ref psd3, id2, partUIColorValues))
				{
					PartUIColorValues.Set((psd3, id2), value3);
					PartUIColorValues.Set((psd3, id2), blueprintValue, blueprintMode: true);
				}
			}
		}
		Dictionary<PartSaveData, int> crewSourceRoles = reader.ReadOptionalFromPath<Dictionary<PartSaveData, int>>("CrewSourceRoles", null);
		PartSaveData key;
		if (crewSourceRoles != null)
		{
			foreach (KeyValuePair<PartSaveData, int> item2 in crewSourceRoles)
			{
				item2.Deconstruct(out key, out value);
				PartSaveData tempPsd4 = key;
				int roleID = value;
				if (Ship.Roles.GetRoleByID(roleID) != null)
				{
					PartSaveData psd4 = tempPsd4;
					if (Ship.Rules.TryUpgradePartSaveData(ref psd4, crewSourceRoles.Keys))
					{
						CrewSourceRoles.Add(psd4, roleID);
					}
				}
			}
		}
		Dictionary<PartSaveData, List<PartSaveData>> crewSourceTargets = reader.ReadOptionalFromPath<Dictionary<PartSaveData, List<PartSaveData>>>("CrewSourceTargets", null);
		List<PartSaveData> value4;
		if (crewSourceTargets != null)
		{
			foreach (KeyValuePair<PartSaveData, List<PartSaveData>> item3 in crewSourceTargets)
			{
				item3.Deconstruct(out key, out value4);
				PartSaveData tempSourcePsd = key;
				List<PartSaveData> targetPsds = value4;
				PartSaveData sourcePsd = tempSourcePsd;
				if (!Ship.Rules.TryUpgradePartSaveData(ref sourcePsd, crewSourceTargets.Keys))
				{
					continue;
				}
				foreach (PartSaveData tempTargetPsd in targetPsds)
				{
					PartSaveData targetPsd = tempTargetPsd;
					if (Ship.Rules.TryUpgradePartSaveData(ref targetPsd, targetPsds))
					{
						CrewSourceTargets.Add(sourcePsd, targetPsd);
					}
				}
			}
		}
		Dictionary<PartSaveData, List<PartSaveData>> resourceSupplierTargets = reader.ReadOptionalFromPath<Dictionary<PartSaveData, List<PartSaveData>>>("ResourceSupplierTargets", null);
		if (resourceSupplierTargets != null)
		{
			foreach (KeyValuePair<PartSaveData, List<PartSaveData>> item4 in resourceSupplierTargets)
			{
				item4.Deconstruct(out key, out value4);
				PartSaveData tempSupplierPsd = key;
				List<PartSaveData> targetPsds2 = value4;
				PartSaveData supplierPsd = tempSupplierPsd;
				if (!Ship.Rules.TryUpgradePartSaveData(ref supplierPsd, resourceSupplierTargets.Keys))
				{
					continue;
				}
				foreach (PartSaveData tempTargetPsd2 in targetPsds2)
				{
					PartSaveData targetPsd2 = tempTargetPsd2;
					if (Ship.Rules.TryUpgradePartSaveData(ref targetPsd2, targetPsds2))
					{
						ResourceSupplierTargets.Add(supplierPsd, targetPsd2);
					}
				}
			}
		}
		Dictionary<IntVector2, ID<ResourceRules>> newFlexGridTypes = reader.ReadOptionalFromPath<Dictionary<IntVector2, ID<ResourceRules>>>("NewFlexResourceGridTypes", null);
		IntVector2 key2;
		ID<ResourceRules> value5;
		if (newFlexGridTypes != null)
		{
			foreach (KeyValuePair<IntVector2, ID<ResourceRules>> item5 in newFlexGridTypes)
			{
				item5.Deconstruct(out key2, out value5);
				IntVector2 shipCell = key2;
				ID<ResourceRules> resourceType = value5;
				if (GameApp.Rules.TryGetResourceRules(resourceType, out ResourceRules rr) && rr.IsStackable)
				{
					FlexResourceGridTypes.Add(shipCell, resourceType);
				}
			}
		}
		else
		{
			Dictionary<PartSaveData, Dictionary<IntVector2, ID<ResourceRules>>> flexGridTypes = reader.ReadOptionalFromPath<Dictionary<PartSaveData, Dictionary<IntVector2, ID<ResourceRules>>>>("FlexResourceGridTypes", null);
			if (flexGridTypes != null)
			{
				foreach (KeyValuePair<PartSaveData, Dictionary<IntVector2, ID<ResourceRules>>> item6 in flexGridTypes)
				{
					item6.Deconstruct(out key, out var value6);
					PartSaveData tempPsd5 = key;
					Dictionary<IntVector2, ID<ResourceRules>> dict = value6;
					PartSaveData psd5 = tempPsd5;
					if (!Ship.Rules.TryUpgradePartSaveData(ref psd5, flexGridTypes.Keys))
					{
						continue;
					}
					foreach (KeyValuePair<IntVector2, ID<ResourceRules>> item7 in dict)
					{
						item7.Deconstruct(out key2, out value5);
						IntVector2 shipCell2 = key2;
						ID<ResourceRules> resourceType2 = value5;
						if (GameApp.Rules.TryGetResourceRules(resourceType2, out ResourceRules rr2) && rr2.IsStackable)
						{
							FlexResourceGridTypes[shipCell2] = resourceType2;
						}
					}
				}
			}
		}
		Dictionary<(PartSaveData, ID<PartComponentRules>), bool> consumptionToggles = reader.ReadOptionalFromPath<Dictionary<(PartSaveData, ID<PartComponentRules>), bool>>("ResourceConsumptionToggles", null);
		(PartSaveData, ID<PartComponentRules>) key3;
		bool value7;
		if (consumptionToggles != null)
		{
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), bool> item8 in consumptionToggles)
			{
				item8.Deconstruct(out key3, out value7);
				(PartSaveData, ID<PartComponentRules>) tuple9 = key3;
				PartSaveData tempPsd6 = tuple9.Item1;
				ID<PartComponentRules> componentID = tuple9.Item2;
				bool on = value7;
				PartSaveData psd6 = tempPsd6;
				if (Ship.Rules.TryUpgradePartSaveData(ref psd6, componentID, consumptionToggles.Keys))
				{
					ResourceConsumptionToggles.Add((psd6, componentID), on);
				}
			}
		}
		Dictionary<(PartSaveData, ID<PartComponentRules>), bool> supplyToggles = reader.ReadOptionalFromPath<Dictionary<(PartSaveData, ID<PartComponentRules>), bool>>("ResourceSupplyToggles", null);
		if (supplyToggles != null)
		{
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), bool> item9 in supplyToggles)
			{
				item9.Deconstruct(out key3, out value7);
				(PartSaveData, ID<PartComponentRules>) tuple10 = key3;
				PartSaveData tempPsd7 = tuple10.Item1;
				ID<PartComponentRules> componentID2 = tuple10.Item2;
				bool on2 = value7;
				PartSaveData psd7 = tempPsd7;
				if (Ship.Rules.TryUpgradePartSaveData(ref psd7, componentID2, supplyToggles.Keys))
				{
					ResourceSupplyToggles.Add((psd7, componentID2), on2);
				}
			}
		}
		ReversibleDictionary<(PartSaveData, ID<PartComponentRules>), PartSaveData> weaponSelfTargets = reader.ReadOptionalFromPath<ReversibleDictionary<(PartSaveData, ID<PartComponentRules>), PartSaveData>>("WeaponSelfTargets", null);
		if (weaponSelfTargets != null)
		{
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), PartSaveData> item10 in weaponSelfTargets)
			{
				item10.Deconstruct(out key3, out key);
				(PartSaveData, ID<PartComponentRules>) tuple11 = key3;
				PartSaveData tempPsd8 = tuple11.Item1;
				ID<PartComponentRules> id3 = tuple11.Item2;
				PartSaveData tempTargetPsd3 = key;
				PartSaveData weaponPsd = tempPsd8;
				if (Ship.Rules.TryUpgradePartSaveData(ref weaponPsd, id3, weaponSelfTargets.Keys))
				{
					PartSaveData targetPsd3 = tempTargetPsd3;
					if (Ship.Rules.TryUpgradePartSaveData(ref targetPsd3, null))
					{
						WeaponSelfTargets.Add((weaponPsd, id3), targetPsd3);
					}
				}
			}
		}
		Dictionary<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>> customWeaponCoverages = reader.ReadOptionalFromPath<Dictionary<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>>>("CustomWeaponCoverages", null);
		if (customWeaponCoverages != null)
		{
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>> item11 in customWeaponCoverages)
			{
				item11.Deconstruct(out key3, out var value8);
				(PartSaveData, ID<PartComponentRules>) tuple12 = key3;
				PartSaveData tempPsd9 = tuple12.Item1;
				ID<PartComponentRules> id4 = tuple12.Item2;
				MPValue<WeaponCoverage> coverage = value8;
				PartSaveData psd8 = tempPsd9;
				if (coverage.Confirmed != default(WeaponCoverage) && Ship.Rules.TryUpgradePartSaveData(ref psd8, id4, customWeaponCoverages.Keys))
				{
					CustomWeaponCoverages.Add((psd8, id4), coverage);
				}
			}
		}
		Dictionary<(PartSaveData, ID<PartComponentRules>), Vector2> weaponShipRelativeTargets = reader.ReadOptionalFromPath<Dictionary<(PartSaveData, ID<PartComponentRules>), Vector2>>("WeaponShipRelativeTargets", null);
		if (weaponShipRelativeTargets != null)
		{
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), Vector2> item12 in weaponShipRelativeTargets)
			{
				item12.Deconstruct(out key3, out var value9);
				(PartSaveData, ID<PartComponentRules>) tuple13 = key3;
				PartSaveData tempPsd10 = tuple13.Item1;
				ID<PartComponentRules> id5 = tuple13.Item2;
				Vector2 shipLoc = value9;
				PartSaveData psd9 = tempPsd10;
				if (Ship.Rules.TryUpgradePartSaveData(ref psd9, id5, weaponShipRelativeTargets.Keys))
				{
					MigrateWeaponShipRelativeTarget(psd9, id5, shipLoc);
				}
			}
		}
		Dictionary<(PartSaveData, ID<PartComponentRules>), int?> directControlBindings = reader.ReadOptionalFromPath<Dictionary<(PartSaveData, ID<PartComponentRules>), int?>>("WeaponDirectControlBindings", null);
		if (directControlBindings != null)
		{
			foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), int?> item13 in directControlBindings)
			{
				item13.Deconstruct(out key3, out var value10);
				(PartSaveData, ID<PartComponentRules>) tuple14 = key3;
				PartSaveData tempPsd11 = tuple14.Item1;
				ID<PartComponentRules> id6 = tuple14.Item2;
				int? binding = value10;
				PartSaveData psd10 = tempPsd11;
				if (Ship.Rules.TryUpgradePartSaveData(ref psd10, id6, directControlBindings.Keys))
				{
					WeaponDirectControlBindings.Add((psd10, id6), binding);
				}
			}
		}
		ShipRoofRules srr = Ship.Rules.Roofs;
		RoofBaseColor = RoofBaseColor.Clamp(srr.BaseColorSRange, srr.BaseColorVRange, srr.BaseTextureARange);
		for (int i = 0; i < RoofDecalColors.Length; i++)
		{
			float a = ((RoofDecalColors[i].A > 0f) ? 1 : 0);
			RoofDecalColors[i] = RoofDecalColors[i].Clamp(srr.DecalsSRange, srr.DecalsVRange, a);
		}
	}

	/// <summary>
	/// Writes the current state of this ship component to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.ReflectiveWrite(this);
		writer.WriteToPath("RoofBaseTexture", RoofBaseTexture?.CreateParams.FilePath.FilenameWithoutExtension ?? "", typeof(string));
		for (int layer = 0; layer < RoofDecalColors.Length; layer++)
		{
			writer.WriteToPath($"RoofDecalColor{layer + 1}", RoofDecalColors[layer]);
		}
		writer.WriteToPath("ControlGroupsByPlayer", ControlGroupsByPlayer);
		Dictionary<int, HashSet<PartSaveData>> partControlGroups = new Dictionary<int, HashSet<PartSaveData>>();
		int value;
		foreach (KeyValuePair<int, HashSet<PartSaveData>> partControlGroup in PartControlGroups)
		{
			partControlGroup.Deconstruct(out value, out var value2);
			int group = value;
			HashSet<PartSaveData> parts = value2;
			foreach (PartSaveData psd in parts)
			{
				if (Ship.Parts.GetExactPart(psd) != null || Ship.BlueprintParts.GetExactPart(psd) != null || Ship.DestroyedParts.GetExactPart(psd) != null)
				{
					if (!partControlGroups.TryGetValue(group, out var partsInGroup))
					{
						partControlGroups.Add(group, partsInGroup = new HashSet<PartSaveData>());
					}
					partsInGroup.Add(psd);
				}
			}
		}
		writer.WriteToPath("PartControlGroups", partControlGroups);
		PartStateDictionary<(PartSaveData, ID<PartToggleGuiRules>), int> partUIToggleStates = new PartStateDictionary<(PartSaveData, ID<PartToggleGuiRules>), int>();
		foreach (var (tuple3, tuple4) in PartUIToggleStates)
		{
			var (psd2, id) = tuple3;
			var (state, blueprintState) = tuple4;
			if (Ship.Parts.GetExactPart(psd2) != null || Ship.BlueprintParts.GetExactPart(psd2) != null || Ship.DestroyedParts.GetExactPart(psd2) != null)
			{
				partUIToggleStates.Set((psd2, id), state);
				partUIToggleStates.Set((psd2, id), blueprintState, blueprintMode: true);
			}
		}
		writer.WriteToPath("PartUIToggleStates", partUIToggleStates);
		PartStateDictionary<(PartSaveData, ID<PartColorGuiRules>), Color> partUIColorValues = new PartStateDictionary<(PartSaveData, ID<PartColorGuiRules>), Color>();
		foreach (var (tuple9, tuple10) in PartUIColorValues)
		{
			var (psd3, id2) = tuple9;
			var (value3, blueprintValue) = tuple10;
			if (Ship.Parts.GetExactPart(psd3) != null || Ship.BlueprintParts.GetExactPart(psd3) != null || Ship.DestroyedParts.GetExactPart(psd3) != null)
			{
				partUIColorValues.Set((psd3, id2), value3);
				partUIColorValues.Set((psd3, id2), blueprintValue, blueprintMode: true);
			}
		}
		writer.WriteToPath("PartUIColorValues", partUIColorValues);
		Dictionary<PartSaveData, int> crewSourceRoles = new Dictionary<PartSaveData, int>();
		PartSaveData key;
		foreach (KeyValuePair<PartSaveData, int> crewSourceRole in CrewSourceRoles)
		{
			crewSourceRole.Deconstruct(out key, out value);
			PartSaveData psd4 = key;
			int roleID = value;
			if (Ship.Roles.GetRoleByID(roleID) != null && (Ship.Parts.GetExactPart(psd4) != null || Ship.BlueprintParts.GetExactPart(psd4) != null || Ship.DestroyedParts.GetExactPart(psd4) != null))
			{
				crewSourceRoles.Add(psd4, roleID);
			}
		}
		writer.WriteToPath("CrewSourceRoles", crewSourceRoles);
		Dictionary<PartSaveData, List<PartSaveData>> crewSourceTargets = new Dictionary<PartSaveData, List<PartSaveData>>();
		PartSaveData key2;
		foreach (KeyValuePair<PartSaveData, PartSaveData> crewSourceTarget in CrewSourceTargets)
		{
			crewSourceTarget.Deconstruct(out key, out key2);
			PartSaveData sourcePsd = key;
			PartSaveData targetPsd = key2;
			if ((Ship.Parts.GetExactPart(sourcePsd) != null || Ship.BlueprintParts.GetExactPart(sourcePsd) != null || Ship.DestroyedParts.GetExactPart(sourcePsd) != null) && (Ship.Parts.GetExactPart(targetPsd) != null || Ship.BlueprintParts.GetExactPart(targetPsd) != null || Ship.DestroyedParts.GetExactPart(targetPsd) != null))
			{
				if (!crewSourceTargets.TryGetValue(sourcePsd, out var list))
				{
					crewSourceTargets.Add(sourcePsd, list = new List<PartSaveData>());
				}
				list.Add(targetPsd);
			}
		}
		writer.WriteToPath("CrewSourceTargets", crewSourceTargets);
		Dictionary<PartSaveData, List<PartSaveData>> resourceSupplierTargets = new Dictionary<PartSaveData, List<PartSaveData>>();
		foreach (KeyValuePair<PartSaveData, PartSaveData> resourceSupplierTarget in ResourceSupplierTargets)
		{
			resourceSupplierTarget.Deconstruct(out key2, out key);
			PartSaveData supplierPsd = key2;
			PartSaveData targetPsd2 = key;
			if ((Ship.Parts.GetExactPart(supplierPsd) != null || Ship.BlueprintParts.GetExactPart(supplierPsd) != null || Ship.DestroyedParts.GetExactPart(supplierPsd) != null) && (Ship.Parts.GetExactPart(targetPsd2) != null || Ship.BlueprintParts.GetExactPart(targetPsd2) != null || Ship.DestroyedParts.GetExactPart(targetPsd2) != null))
			{
				if (!resourceSupplierTargets.TryGetValue(supplierPsd, out var list2))
				{
					resourceSupplierTargets.Add(supplierPsd, list2 = new List<PartSaveData>());
				}
				list2.Add(targetPsd2);
			}
		}
		writer.WriteToPath("ResourceSupplierTargets", resourceSupplierTargets);
		writer.WriteToPath("NewFlexResourceGridTypes", FlexResourceGridTypes);
		Dictionary<(PartSaveData, ID<PartComponentRules>), bool> consumptionToggles = new Dictionary<(PartSaveData, ID<PartComponentRules>), bool>();
		(PartSaveData, ID<PartComponentRules>) key3;
		bool value4;
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), bool> resourceConsumptionToggle in ResourceConsumptionToggles)
		{
			resourceConsumptionToggle.Deconstruct(out key3, out value4);
			(PartSaveData, ID<PartComponentRules>) tuple13 = key3;
			PartSaveData psd5 = tuple13.Item1;
			ID<PartComponentRules> id3 = tuple13.Item2;
			bool on = value4;
			if (Ship.Parts.GetExactPart(psd5) != null || Ship.BlueprintParts.GetExactPart(psd5) != null || Ship.DestroyedParts.GetExactPart(psd5) != null)
			{
				consumptionToggles.Add((psd5, id3), on);
			}
		}
		writer.WriteToPath("ResourceConsumptionToggles", consumptionToggles);
		Dictionary<(PartSaveData, ID<PartComponentRules>), bool> supplyToggles = new Dictionary<(PartSaveData, ID<PartComponentRules>), bool>();
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), bool> resourceSupplyToggle in ResourceSupplyToggles)
		{
			resourceSupplyToggle.Deconstruct(out key3, out value4);
			(PartSaveData, ID<PartComponentRules>) tuple14 = key3;
			PartSaveData psd6 = tuple14.Item1;
			ID<PartComponentRules> id4 = tuple14.Item2;
			bool on2 = value4;
			if (Ship.Parts.GetExactPart(psd6) != null || Ship.BlueprintParts.GetExactPart(psd6) != null || Ship.DestroyedParts.GetExactPart(psd6) != null)
			{
				supplyToggles.Add((psd6, id4), on2);
			}
		}
		writer.WriteToPath("ResourceSupplyToggles", supplyToggles);
		ReversibleDictionary<(PartSaveData, ID<PartComponentRules>), PartSaveData> weaponSelfTargets = new ReversibleDictionary<(PartSaveData, ID<PartComponentRules>), PartSaveData>();
		(PartSaveData, ID<PartComponentRules>) key4;
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), PartSaveData> weaponSelfTarget in WeaponSelfTargets)
		{
			weaponSelfTarget.Deconstruct(out key4, out key);
			(PartSaveData, ID<PartComponentRules>) tuple15 = key4;
			PartSaveData psd7 = tuple15.Item1;
			ID<PartComponentRules> id5 = tuple15.Item2;
			PartSaveData targetPsd3 = key;
			if ((Ship.Parts.GetExactPart(psd7) != null || Ship.BlueprintParts.GetExactPart(psd7) != null || Ship.DestroyedParts.GetExactPart(psd7) != null) && (Ship.Parts.GetExactPart(targetPsd3) != null || Ship.BlueprintParts.GetExactPart(targetPsd3) != null || Ship.DestroyedParts.GetExactPart(targetPsd3) != null))
			{
				weaponSelfTargets.Add((psd7, id5), targetPsd3);
			}
		}
		writer.WriteToPath("WeaponSelfTargets", weaponSelfTargets);
		Dictionary<(PartSaveData, ID<PartComponentRules>), int?> directControlBindings = new Dictionary<(PartSaveData, ID<PartComponentRules>), int?>();
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), int?> weaponDirectControlBinding in WeaponDirectControlBindings)
		{
			weaponDirectControlBinding.Deconstruct(out key4, out var value5);
			(PartSaveData, ID<PartComponentRules>) tuple16 = key4;
			PartSaveData psd8 = tuple16.Item1;
			ID<PartComponentRules> id6 = tuple16.Item2;
			int? binding = value5;
			if (Ship.Parts.GetExactPart(psd8) != null || Ship.BlueprintParts.GetExactPart(psd8) != null || Ship.DestroyedParts.GetExactPart(psd8) != null)
			{
				directControlBindings.Add((psd8, id6), binding);
			}
		}
		writer.WriteToPath("WeaponDirectControlBindings", directControlBindings);
		Dictionary<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>> customWeaponCoverages = new Dictionary<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>>();
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>> customWeaponCoverage in CustomWeaponCoverages)
		{
			customWeaponCoverage.Deconstruct(out key4, out var value6);
			(PartSaveData, ID<PartComponentRules>) tuple17 = key4;
			PartSaveData psd9 = tuple17.Item1;
			ID<PartComponentRules> id7 = tuple17.Item2;
			MPValue<WeaponCoverage> coverage = value6;
			if (coverage.Confirmed != default(WeaponCoverage) && (Ship.Parts.GetExactPart(psd9) != null || Ship.BlueprintParts.GetExactPart(psd9) != null || Ship.DestroyedParts.GetExactPart(psd9) != null))
			{
				customWeaponCoverages.Add((psd9, id7), coverage);
			}
		}
		writer.WriteToPath("CustomWeaponCoverages", customWeaponCoverages);
	}

	/// <summary>
	/// Copies aesthetics metadata from another ship.
	/// </summary>
	public void CopyAestheticsFrom(ShipMetadata other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		RoofBaseTexture = other.RoofBaseTexture;
		RoofBaseColor = other.RoofBaseColor;
		for (int layer = 0; layer < RoofDecalColors.Length; layer++)
		{
			RoofDecalColors[layer] = other.RoofDecalColors[layer];
		}
		PaintMirrorEnabled = other.PaintMirrorEnabled;
		PaintMirrorAxis = other.PaintMirrorAxis;
		PaintCenterlineX = other.PaintCenterlineX;
		PaintCenterlineY = other.PaintCenterlineY;
		PaintCenterlineNESW = other.PaintCenterlineNESW;
		PaintCenterlineNWSE = other.PaintCenterlineNWSE;
	}

	/// <summary>
	/// Copies the part-specific metadata from another ship.
	/// </summary>
	public void CopyPartMetadataFrom(ShipMetadata other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		BuildMirrorEnabled = other.BuildMirrorEnabled;
		BuildMirrorAxis = other.BuildMirrorAxis;
		BuildCenterlineX = other.BuildCenterlineX;
		BuildCenterlineY = other.BuildCenterlineY;
		BuildCenterlineNESW = other.BuildCenterlineNESW;
		BuildCenterlineNWSE = other.BuildCenterlineNWSE;
		foreach (var (group, parts) in other.PartControlGroups)
		{
			foreach (PartSaveData psd in parts)
			{
				if (!PartControlGroups.TryGetValue(group, out HashSet<PartSaveData> partsInGroup))
				{
					PartControlGroups.Add(group, partsInGroup = new HashSet<PartSaveData>());
				}
				partsInGroup.Add(psd);
			}
		}
		foreach (KeyValuePair<(PartSaveData, ID<PartToggleGuiRules>), (int?, int?)> kvp in other.PartUIToggleStates)
		{
			PartUIToggleStates.Set(kvp.Key, kvp.Value.Item1);
			PartUIToggleStates.Set(kvp.Key, kvp.Value.Item2, blueprintMode: true);
		}
		foreach (KeyValuePair<(PartSaveData, ID<PartColorGuiRules>), (Color?, Color?)> kvp2 in other.PartUIColorValues)
		{
			PartUIColorValues.Set(kvp2.Key, kvp2.Value.Item1);
			PartUIColorValues.Set(kvp2.Key, kvp2.Value.Item2, blueprintMode: true);
		}
		foreach (KeyValuePair<PartSaveData, int> kvp3 in other.CrewSourceRoles)
		{
			CrewSourceRoles.Add(kvp3.Key, kvp3.Value);
		}
		foreach (KeyValuePair<PartSaveData, PartSaveData> kvp4 in other.CrewSourceTargets)
		{
			CrewSourceTargets.Add(kvp4.Key, kvp4.Value);
		}
		foreach (KeyValuePair<PartSaveData, PartSaveData> kvp5 in other.ResourceSupplierTargets)
		{
			ResourceSupplierTargets.Add(kvp5.Key, kvp5.Value);
		}
		foreach (KeyValuePair<IntVector2, ID<ResourceRules>> kvp6 in other.FlexResourceGridTypes)
		{
			FlexResourceGridTypes.Add(kvp6.Key, kvp6.Value);
		}
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), bool> kvp7 in other.ResourceConsumptionToggles)
		{
			ResourceConsumptionToggles.Add(kvp7.Key, kvp7.Value);
		}
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), bool> kvp8 in other.ResourceSupplyToggles)
		{
			ResourceSupplyToggles.Add(kvp8.Key, kvp8.Value);
		}
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), PartSaveData> kvp9 in other.WeaponSelfTargets)
		{
			WeaponSelfTargets.Add(kvp9.Key, kvp9.Value);
		}
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), int?> kvp10 in other.WeaponDirectControlBindings)
		{
			WeaponDirectControlBindings.Add(kvp10.Key, kvp10.Value);
		}
		foreach (KeyValuePair<(PartSaveData, ID<PartComponentRules>), MPValue<WeaponCoverage>> kvp11 in other.CustomWeaponCoverages)
		{
			if (kvp11.Value.Confirmed != default(WeaponCoverage))
			{
				CustomWeaponCoverages.Add(kvp11.Key, new MPValue<WeaponCoverage>(kvp11.Value.Confirmed));
			}
		}
		FormationOrder = other.FormationOrder;
		FlightDirection = other.FlightDirection;
		DefaultAttackRadius = new MPValue<float?>(other.DefaultAttackRadius.Confirmed);
		DefaultAttackRotation = new MPValue<Direction?>(other.DefaultAttackRotation.Confirmed);
		DefaultAttackFollowAngle = new MPValue<Direction?>(other.DefaultAttackFollowAngle.Confirmed);
		if (other.BannedResourceTypes != null)
		{
			BannedResourceTypes = new HashSet<ID<ResourceRules>>(other.BannedResourceTypes);
		}
		else
		{
			BannedResourceTypes = null;
		}
		if (other.ResourceLimits != null)
		{
			ResourceLimits = new Dictionary<ID<ResourceRules>, MPValue<int>>(other.ResourceLimits);
		}
		else
		{
			ResourceLimits = null;
		}
		if (other.ResourceDesires != null)
		{
			ResourceDesires = new Dictionary<ID<ResourceRules>, MPValue<int>>(other.ResourceDesires);
		}
		else
		{
			ResourceDesires = null;
		}
	}

	/// <summary>
	/// Removes any part metadata that doesn't have any matching parts.
	/// </summary>
	public void CullPartMetadata()
	{
		PartControlGroups.RemoveAll((KeyValuePair<int, HashSet<PartSaveData>> kvp) =>
		{
			kvp.Value.RemoveWhere((PartSaveData psd) => Ship.Parts.GetExactPart(psd) == null && Ship.BlueprintParts.GetExactPart(psd) == null && Ship.DestroyedParts.GetExactPart(psd) == null);
			return kvp.Value.Count == 0;
		});
		PartUIToggleStates.RemoveAll((KeyValuePair<(PartSaveData Part, ID<PartToggleGuiRules> ComponentID), int> kvp) =>
		{
			PartSaveData item = kvp.Key.Part;
			return Ship.Parts.GetExactPart(item) == null && Ship.BlueprintParts.GetExactPart(item) == null && Ship.DestroyedParts.GetExactPart(item) == null;
		});
		CrewSourceRoles.RemoveAll((KeyValuePair<PartSaveData, int> kvp) =>
		{
			int value = kvp.Value;
			if (Ship.Roles.GetRoleByID(value) == null)
			{
				return true;
			}
			PartSaveData key = kvp.Key;
			return Ship.Parts.GetExactPart(key) == null && Ship.BlueprintParts.GetExactPart(key) == null && Ship.DestroyedParts.GetExactPart(key) == null;
		});
		CrewSourceTargets.RemoveAll((KeyValuePair<PartSaveData, PartSaveData> kvp) =>
		{
			PartSaveData key = kvp.Key;
			PartSaveData value = kvp.Value;
			return (Ship.Parts.GetExactPart(key) == null && Ship.BlueprintParts.GetExactPart(key) == null && Ship.DestroyedParts.GetExactPart(key) == null) || (Ship.Parts.GetExactPart(value) == null && Ship.BlueprintParts.GetExactPart(value) == null && Ship.DestroyedParts.GetExactPart(value) == null);
		});
		ResourceSupplierTargets.RemoveAll((KeyValuePair<PartSaveData, PartSaveData> kvp) =>
		{
			PartSaveData key = kvp.Key;
			PartSaveData value = kvp.Value;
			return (Ship.Parts.GetExactPart(key) == null && Ship.BlueprintParts.GetExactPart(key) == null && Ship.DestroyedParts.GetExactPart(key) == null) || (Ship.Parts.GetExactPart(value) == null && Ship.BlueprintParts.GetExactPart(value) == null && Ship.DestroyedParts.GetExactPart(value) == null);
		});
		ResourceConsumptionToggles.RemoveAll((KeyValuePair<(PartSaveData Part, ID<PartComponentRules> ComponendID), bool> kvp) =>
		{
			PartSaveData item = kvp.Key.Part;
			return Ship.Parts.GetExactPart(item) == null && Ship.BlueprintParts.GetExactPart(item) == null && Ship.DestroyedParts.GetExactPart(item) == null;
		});
		ResourceSupplyToggles.RemoveAll((KeyValuePair<(PartSaveData Part, ID<PartComponentRules> ComponendID), bool> kvp) =>
		{
			PartSaveData item = kvp.Key.Part;
			return Ship.Parts.GetExactPart(item) == null && Ship.BlueprintParts.GetExactPart(item) == null && Ship.DestroyedParts.GetExactPart(item) == null;
		});
		WeaponSelfTargets.RemoveAll((KeyValuePair<(PartSaveData Part, ID<PartComponentRules> ComponentID), PartSaveData> kvp) =>
		{
			PartSaveData item = kvp.Key.Part;
			if (Ship.Parts.GetExactPart(item) == null && Ship.BlueprintParts.GetExactPart(item) == null && Ship.DestroyedParts.GetExactPart(item) == null)
			{
				return true;
			}
			PartSaveData value = kvp.Value;
			return (Ship.Parts.GetExactPart(value) == null && Ship.BlueprintParts.GetExactPart(value) == null && Ship.DestroyedParts.GetExactPart(value) == null) ? true : false;
		});
		WeaponDirectControlBindings.RemoveAll((KeyValuePair<(PartSaveData Part, ID<PartComponentRules> ComponentID), int?> kvp) =>
		{
			PartSaveData item = kvp.Key.Part;
			return Ship.Parts.GetExactPart(item) == null && Ship.BlueprintParts.GetExactPart(item) == null && Ship.DestroyedParts.GetExactPart(item) == null;
		});
		CustomWeaponCoverages.RemoveAll((KeyValuePair<(PartSaveData Part, ID<PartComponentRules> ComponentID), MPValue<WeaponCoverage>> kvp) =>
		{
			PartSaveData item = kvp.Key.Part;
			return Ship.Parts.GetExactPart(item) == null && Ship.BlueprintParts.GetExactPart(item) == null && Ship.DestroyedParts.GetExactPart(item) == null;
		});
	}

	/// <summary>
	/// Migrates a legacy ship-relative weapon target into custom coverage metadata.
	/// </summary>
	public void MigrateWeaponShipRelativeTarget(PartSaveData psd, ID<PartComponentRules> componentID, Vector2 shipLoc)
	{
		if (!Ship.Rules.PartsByID.TryGetValue(psd.ID, out PartRules partRules))
		{
			return;
		}
		WeaponRules sourceWeaponRules = _GetWeaponRules(componentID);
		if (sourceWeaponRules == null)
		{
			return;
		}
		ID<PartComponentRules> coverageWeaponID = sourceWeaponRules.MatchWeaponCoverage ?? sourceWeaponRules.ID;
		if (!((sourceWeaponRules.MatchWeaponCoverage.HasValue ? _GetWeaponRules(coverageWeaponID) : sourceWeaponRules) is TurretWeaponRules { CanEditCustomCoverage: not false, AllowCustomCoverageArcEditing: not false } coverageWeaponRules))
		{
			return;
		}
		(PartSaveData, ID<PartComponentRules>) coverageKey = (psd, coverageWeaponID);
		if (!CustomWeaponCoverages.TryGetValue(coverageKey, out var existingCoverage) || !(existingCoverage.Confirmed != default(WeaponCoverage)))
		{
			Vector2 origin = partRules.GetShipRelativePoint(coverageWeaponRules.GetTotalLocation(partRules), PartSaveData.GetPartLocation(Ship.Rules, psd), psd.Rotation, psd.FlipX);
			if (!(origin.DistanceTo(in shipLoc) <= 0f))
			{
				Direction baseShipDirection = PartRules.GetShipRelativeDirection(coverageWeaponRules.GetTotalRotation(partRules), psd.Rotation, psd.FlipX);
				Angle physicalWidth = coverageWeaponRules.ValidArc?.GetValue<IConditionalValueSource<float>>(ValueModificationData.Default) ?? coverageWeaponRules.FiringArc.GetValue<IConditionalValueSource<float>>(ValueModificationData.Default);
				Arc baseRelativePhysicalArc = new Arc((Direction)((0f - (float)physicalWidth) / 2f), physicalWidth);
				Direction targetDirection = Direction.Zero + baseShipDirection.AngleTo(origin.DirectionTo(in shipLoc));
				CustomWeaponCoverages[coverageKey] = new MPValue<WeaponCoverage>(new WeaponCoverage(null, new Arc(baseRelativePhysicalArc.ClampDirection(targetDirection), Angle.Zero)));
			}
		}
		WeaponRules? _GetWeaponRules(ID<PartComponentRules> id)
		{
			foreach (PartComponentRules componentRules in partRules.GetComponentsRecursive())
			{
				if (componentRules.ID == id)
				{
					return componentRules as WeaponRules;
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Returns the current PaintScheme for this ship.
	/// </summary>
	public PaintScheme GetPaintScheme()
	{
		return new PaintScheme(RoofBaseColor, (RoofBaseTexture != null) ? new ID<RoofTexture>(RoofBaseTexture.CreateParams.FilePath.FilenameWithoutExtension) : default(ID<RoofTexture>), RoofDecalColors);
	}

	/// <summary>
	/// Sets the corresponding members of this ShipMetadata to the members in the specified PaintScheme.
	/// </summary>
	public void SetPaintScheme(PaintScheme ps, bool setRoofBaseColor = true, bool setRoofBaseTexture = true, bool setRoofDecalColors = true)
	{
		if (ps == null)
		{
			throw new ArgumentNullException("ps");
		}
		if (setRoofBaseColor)
		{
			RoofBaseColor = ps.RoofBaseColor;
		}
		if (setRoofBaseTexture)
		{
			RoofBaseTexture = Ship.Rules.Roofs.GetRoofTexture(ps.RoofBaseTexture);
		}
		if (setRoofDecalColors)
		{
			for (int layer = 0; layer < Mathx.Min(RoofDecalColors.Length, ps.RoofDecalColors.Length); layer++)
			{
				RoofDecalColors[layer] = ps.RoofDecalColors[layer];
			}
		}
	}

	/// <summary>
	/// Returns the preferred resource type of the specified part's flex resource grid cell.
	/// </summary>
	public ID<ResourceRules>? GetFlexResourceGridType(IntVector2 shipCell)
	{
		if (FlexResourceGridTypes.TryGetValue(shipCell, out ID<ResourceRules> ret))
		{
			return ret;
		}
		return null;
	}

	/// <summary>
	/// Sets the preferred resource type of the specified part's flex resource grid cell.
	/// </summary>
	public void SetFlexResourceGridType(IntVector2 shipCell, ID<ResourceRules>? resourceType)
	{
		if (resourceType.HasValue)
		{
			ID<ResourceRules> rt = resourceType.GetValueOrDefault();
			FlexResourceGridTypes[shipCell] = rt;
		}
		else
		{
			FlexResourceGridTypes.Remove(shipCell);
		}
	}

	/// <summary>
	/// Outputs all of the parts matching the specified condition that are in the specified control group.
	/// </summary>
	public void GetPartsInControlGroup(int group, ICollection<Part> found, Predicate<Part>? condition = null)
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (!PartControlGroups.TryGetValue(group, out HashSet<PartSaveData> parts))
		{
			return;
		}
		foreach (PartSaveData psd in parts)
		{
			Part part = Ship.Parts.GetExactPart(psd);
			if (part != null && (condition == null || condition(part)))
			{
				found.Add(part);
			}
		}
	}

	/// <summary>
	/// Sets the specified part's control groups to exactly match the specified groups.
	/// If 'groups' is null, the part will be removed from any existing control groups.
	/// </summary>
	public void SetPartControlGroups(PartSaveData part, HashSet<int>? groups)
	{
		foreach (var (group, parts) in PartControlGroups)
		{
			if (groups == null || !groups.Contains(group))
			{
				parts.Remove(part);
			}
		}
		if (groups == null)
		{
			return;
		}
		foreach (int group2 in groups)
		{
			if (!PartControlGroups.TryGetValue(group2, out HashSet<PartSaveData> parts2))
			{
				PartControlGroups.Add(group2, parts2 = new HashSet<PartSaveData>());
			}
			parts2.Add(part);
		}
	}

	/// <summary>
	/// Adds the specified control group to this ship for all players who can command it.
	/// If no players are specified, then the control group will be added for the default player.
	/// </summary>
	public void AddControlGroupForCommandablePlayers(int group, List<MPPlayerInit>? players, GameModeManager gameMode)
	{
		if (gameMode == null)
		{
			throw new ArgumentNullException("gameMode");
		}
		if (players != null)
		{
			foreach (MPPlayerInit init in players)
			{
				if (!init.IsObserver && init.IsHuman)
				{
					int playerIndex = gameMode.Game.GetPlayerState(init.PlayerID, deterministic: false).Index;
					if (Ship.Commands.IsCommandableBy(playerIndex))
					{
						_AddGroup(gameMode.GetMetadataPlayerKey(init.PlayerID));
					}
				}
			}
			return;
		}
		_AddGroup(default);
		void _AddGroup(MetadataPlayerKey playerKey)
		{
			if (!ControlGroupsByPlayer.TryGetValue(playerKey, out HashSet<int> controlGroups))
			{
				ControlGroupsByPlayer.Add(playerKey, controlGroups = new HashSet<int>());
			}
			controlGroups.Add(group);
		}
	}

	/// <summary>
	/// Returns whether mirror mode is enabled for the specified mirror class.
	/// </summary>
	public bool GetMirrorEnabled(MirrorClass mirrorClass)
	{
		return mirrorClass switch
		{
			MirrorClass.Build => BuildMirrorEnabled, 
			MirrorClass.Paint => PaintMirrorEnabled, 
			_ => throw new ArgumentOutOfRangeException("mirrorClass", mirrorClass, null), 
		};
	}

	/// <summary>
	/// Returns the mirror axis for the specified mirror class.
	/// </summary>
	public MirrorAxis GetMirrorAxis(MirrorClass mirrorClass)
	{
		return mirrorClass switch
		{
			MirrorClass.Build => BuildMirrorAxis, 
			MirrorClass.Paint => PaintMirrorAxis, 
			_ => throw new ArgumentOutOfRangeException("mirrorClass", mirrorClass, null), 
		};
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for X mirroring in build mode.
	/// </summary>
	public Range<int> GetBuildCenterlineX()
	{
		return BuildCenterlineX ?? Ship.BlueprintParts.BoundingRect?.XRange ?? Ship.Rules.MaxBorders.XRange;
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for Y mirroring in build mode.
	/// </summary>
	public Range<int> GetBuildCenterlineY()
	{
		return BuildCenterlineY ?? Ship.BlueprintParts.BoundingRect?.YRange ?? Ship.Rules.MaxBorders.YRange;
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for diagonal NE/SW mirroring in build mode.
	/// </summary>
	public Range<int> GetBuildCenterlineNESW()
	{
		return BuildCenterlineNESW ?? Ship.BlueprintParts.DiagonalBounds?.XRange ?? Ship.Rules.MaxDiagonalBorders.XRange;
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for diagonal NW/SE mirroring in build mode.
	/// </summary>
	public Range<int> GetBuildCenterlineNWSE()
	{
		return BuildCenterlineNWSE ?? Ship.BlueprintParts.DiagonalBounds?.YRange ?? Ship.Rules.MaxDiagonalBorders.YRange;
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for X mirroring in paint mode.
	/// </summary>
	public Range<int> GetPaintCenterlineX()
	{
		return PaintCenterlineX ?? Ship.Parts.BoundingRect?.XRange ?? Ship.Rules.MaxBorders.XRange;
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for Y mirroring in paint mode.
	/// </summary>
	public Range<int> GetPaintCenterlineY()
	{
		return PaintCenterlineY ?? Ship.Parts.BoundingRect?.YRange ?? Ship.Rules.MaxBorders.YRange;
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for diagonal NE/SW mirroring in paint mode.
	/// </summary>
	public Range<int> GetPaintCenterlineNESW()
	{
		return PaintCenterlineNESW ?? Ship.Parts.DiagonalBounds?.XRange ?? Ship.Rules.MaxDiagonalBorders.XRange;
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for diagonal NW/SE mirroring in paint mode.
	/// </summary>
	public Range<int> GetPaintCenterlineNWSE()
	{
		return PaintCenterlineNWSE ?? Ship.Parts.DiagonalBounds?.YRange ?? Ship.Rules.MaxDiagonalBorders.YRange;
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for X mirroring for the specified mirror class.
	/// </summary>
	public Range<int> GetCenterlineX(MirrorClass mirrorClass)
	{
		return mirrorClass switch
		{
			MirrorClass.Build => GetBuildCenterlineX(), 
			MirrorClass.Paint => GetPaintCenterlineX(), 
			_ => throw new ArgumentOutOfRangeException("mirrorClass", mirrorClass, null), 
		};
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for Y mirroring for the specified mirror class.
	/// </summary>
	public Range<int> GetCenterlineY(MirrorClass mirrorClass)
	{
		return mirrorClass switch
		{
			MirrorClass.Build => GetBuildCenterlineY(), 
			MirrorClass.Paint => GetPaintCenterlineY(), 
			_ => throw new ArgumentOutOfRangeException("mirrorClass", mirrorClass, null), 
		};
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for diagonal NE/SW mirroring for the specified mirror class.
	/// </summary>
	public Range<int> GetCenterlineNESW(MirrorClass mirrorClass)
	{
		return mirrorClass switch
		{
			MirrorClass.Build => GetBuildCenterlineNESW(), 
			MirrorClass.Paint => GetPaintCenterlineNESW(), 
			_ => throw new ArgumentOutOfRangeException("mirrorClass", mirrorClass, null), 
		};
	}

	/// <summary>
	/// Returns a Range object, the average of which is the centerline to use for diagonal NW/SE mirroring for the specified mirror class.
	/// </summary>
	public Range<int> GetCenterlineNWSE(MirrorClass mirrorClass)
	{
		return mirrorClass switch
		{
			MirrorClass.Build => GetBuildCenterlineNWSE(), 
			MirrorClass.Paint => GetPaintCenterlineNWSE(), 
			_ => throw new ArgumentOutOfRangeException("mirrorClass", mirrorClass, null), 
		};
	}

	/// <summary>
	/// Returns whether the specified resource type has been banned for collection and salvaging.
	/// This is NOT deterministic!
	/// </summary>
	public bool IsResourceTypeBanned(ID<ResourceRules> resourceType)
	{
		return BannedResourceTypes?.Contains(resourceType) ?? false;
	}

	/// <summary>
	/// Returns whether the specified part as a chance of producing any resource types that are not banned.
	/// </summary>
	public bool PartProducesUnbannedResourceType(Part part)
	{
		(ID<ResourceRules>, int)[] resources = part.Rules.Resources;
		for (int i = 0; i < resources.Length; i++)
		{
			ID<ResourceRules> type = resources[i].Item1;
			if (!IsResourceTypeBanned(type))
			{
				return true;
			}
		}
		foreach (Door door in part.GetDoors())
		{
			(ID<ResourceRules>, int)[] resources2 = door.Rules.Resources;
			for (int j = 0; j < resources2.Length; j++)
			{
				ID<ResourceRules> type2 = resources2[j].Item1;
				if (!IsResourceTypeBanned(type2))
				{
					return true;
				}
			}
		}
		ResourceRules[] resources3 = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources3)
		{
			if (rr.IsStackable && !IsResourceTypeBanned(rr.ID) && BaseResourceStorage.GetAllSimpleStoragesOfTypeOnPart(rr.ID, part).Any((ISimpleResourceStorage s) => s.HasResources))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the resource limit for the specified type of resource.
	/// If there is no limit, int.MaxValue will be returned.
	/// </summary>
	public int GetResourceLimit(ID<ResourceRules> resourceType, MPValueType valueType)
	{
		if (ResourceLimits != null && ResourceLimits.TryGetValue(resourceType, out var limit))
		{
			return limit.GetValue(valueType);
		}
		return int.MaxValue;
	}

	/// <summary>
	/// Returns whether the specified type of resource has been artificially limited by the player.
	/// </summary>
	public bool HasResourceLimit(ID<ResourceRules> resourceType, MPValueType valueType)
	{
		return GetResourceLimit(resourceType, valueType) < int.MaxValue;
	}

	/// <summary>
	/// Sets the limit for the specified type of resource.
	/// Use int.MaxValue for no limit.
	/// </summary>
	public void SetResourceLimit(ID<ResourceRules> resourceType, int limit, bool confirmed)
	{
		if (limit != int.MaxValue)
		{
			if (ResourceLimits == null)
			{
				Dictionary<ID<ResourceRules>, MPValue<int>> dictionary = (ResourceLimits = new Dictionary<ID<ResourceRules>, MPValue<int>>());
			}
			if (confirmed)
			{
				ResourceLimits[resourceType] = new MPValue<int>(limit);
				return;
			}
			int existingConfirmed = (ResourceLimits.TryGetValue(resourceType, out var existing) ? existing.Confirmed : int.MaxValue);
			ResourceLimits[resourceType] = new MPValue<int>(limit, existingConfirmed);
		}
		else
		{
			if (ResourceLimits == null)
			{
				return;
			}
			if (confirmed)
			{
				ResourceLimits.Remove(resourceType);
			}
			else
			{
				int existingConfirmed2 = (ResourceLimits.TryGetValue(resourceType, out var existing2) ? existing2.Confirmed : int.MaxValue);
				if (existingConfirmed2 != int.MaxValue)
				{
					ResourceLimits[resourceType] = new MPValue<int>(int.MaxValue, existingConfirmed2);
				}
				else
				{
					ResourceLimits.Remove(resourceType);
				}
			}
			if (ResourceLimits.Count == 0)
			{
				ResourceLimits = null;
			}
		}
	}

	/// <summary>
	/// Returns the desired amount for the specified type of resource.
	/// If there is no desire, 0 will be returned.
	/// </summary>
	public int GetResourceDesire(ID<ResourceRules> resourceType, MPValueType valueType)
	{
		if (ResourceDesires != null && ResourceDesires.TryGetValue(resourceType, out var desire))
		{
			return desire.GetValue(valueType);
		}
		return 0;
	}

	/// <summary>
	/// Returns whether the specified type of resource has been artificially desired by the player.
	/// </summary>
	public bool HasResourceDesire(ID<ResourceRules> resourceType, MPValueType valueType)
	{
		return GetResourceDesire(resourceType, valueType) > 0;
	}

	/// <summary>
	/// Sets the desire for the specified type of resource.
	/// Use 0 for no desire.
	/// </summary>
	public void SetResourceDesire(ID<ResourceRules> resourceType, int desire, bool confirmed)
	{
		if (desire != 0)
		{
			if (ResourceDesires == null)
			{
				Dictionary<ID<ResourceRules>, MPValue<int>> dictionary = (ResourceDesires = new Dictionary<ID<ResourceRules>, MPValue<int>>());
			}
			if (confirmed)
			{
				ResourceDesires[resourceType] = new MPValue<int>(desire);
				return;
			}
			int existingConfirmed = (ResourceDesires.TryGetValue(resourceType, out var existing) ? existing.Confirmed : 0);
			ResourceDesires[resourceType] = new MPValue<int>(desire, existingConfirmed);
		}
		else
		{
			if (ResourceDesires == null)
			{
				return;
			}
			if (confirmed)
			{
				ResourceDesires.Remove(resourceType);
			}
			else
			{
				int existingConfirmed2 = (ResourceDesires.TryGetValue(resourceType, out var existing2) ? existing2.Confirmed : 0);
				if (existingConfirmed2 != 0)
				{
					ResourceDesires[resourceType] = new MPValue<int>(0, existingConfirmed2);
				}
				else
				{
					ResourceDesires.Remove(resourceType);
				}
			}
			if (ResourceDesires.Count == 0)
			{
				ResourceDesires = null;
			}
		}
	}

	/// <summary>
	/// Returns the resource types which this ship should automatically collect when salvaging.
	/// This is NOT deterministic!
	/// </summary>
	public HashSet<ID<ResourceRules>>? GetAutoCollectResourceTypes()
	{
		HashSet<ID<ResourceRules>> ret = null;
		if (Settings.AutoCollectNuggets)
		{
			if (ret == null)
			{
				ret = new HashSet<ID<ResourceRules>>();
			}
			ResourceRules[] resources = GameApp.Rules.Resources;
			foreach (ResourceRules rr in resources)
			{
				if (rr.IsStackable && !IsResourceTypeBanned(rr.ID))
				{
					ret.Add(rr.ID);
				}
			}
		}
		return ret;
	}

	/// <summary>
	/// Returns whether the specified supplier is targeting the specified part.
	/// </summary>
	public bool IsSupplierTargetingPart(Part supplier, Part target)
	{
		return ResourceSupplierTargets.Contains(new PartSaveData(supplier), new PartSaveData(target));
	}

	/// <summary>
	/// Copies all blueprint states to the physical states and then clears the blueprint states.
	/// </summary>
	public void ApplyAllBlueprintStates()
	{
		PartUIToggleStates.ApplyAllBlueprintStates(((PartSaveData Part, ID<PartToggleGuiRules> ComponentID) key, int mode) =>
		{
			Part exactPart = Ship.Parts.GetExactPart(key.Part);
			if (exactPart != null)
			{
				PartUIToggle onPart = PartUIToggle.GetOnPart(exactPart, key.ComponentID);
				if (onPart != null)
				{
					onPart.Mode = mode;
				}
			}
		});
		PartUIColorValues.ApplyAllBlueprintStates(((PartSaveData Part, ID<PartColorGuiRules> ComponentID) key, Color value) =>
		{
			Part exactPart = Ship.Parts.GetExactPart(key.Part);
			if (exactPart != null)
			{
				PartUIColor onPart = PartUIColor.GetOnPart(exactPart, key.ComponentID);
				if (onPart != null)
				{
					onPart.Color = value;
				}
			}
		});
	}

	/// <summary>
	/// Returns whether the specified ship name is a valid ship name.
	/// </summary>
	public static bool IsValidShipName(string shipName)
	{
		if (shipName == null)
		{
			throw new ArgumentNullException("shipName");
		}
		return shipName.All((char c) => CharFilters.FileName(c) != '\0');
	}
}
