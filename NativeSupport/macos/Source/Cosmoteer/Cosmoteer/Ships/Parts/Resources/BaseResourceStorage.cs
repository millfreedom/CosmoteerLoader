using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Quick;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// The base class for part sub-components that hold resources which can be used by other sub-components.
/// </summary>
internal abstract class BaseResourceStorage : PartComponent, IPartComponentToggle, IComponentToggleProvider, IPartComponentTrigger, IPartComponentValue, IComponentValueProvider, IResourceSource, IGameObjectToolTip, IResourceConsumerTarget, IResourceStorage, ISimpleResourceStorage, ITypedResourceComponent, IAnticipatedResourceSource, IResourceSink, IManagedResourceComponent, IPartComponent<Part>, ISpatialResourceStorage, ISpatialResourceStorageContainer, IToggledResourceSupplier
{
	private class RemainingCapacityValueProvider(BaseResourceStorage storage) : IComponentValueProvider, IDebugGuiProvider
	{
		private readonly BaseResourceStorage _storage = storage;

		public float Value => _storage.RemainingCapacity;

		public event EventHandler<EventArgs>? ValueChanged
		{
			add
			{
				_storage.ResourcesChanged += value;
				_storage.MaxResourcesChanged += value;
			}
			remove
			{
				_storage.ResourcesChanged -= value;
				_storage.MaxResourcesChanged -= value;
			}
		}

		public void DoDebugGui(QuickGui gui, string? prefix = null)
		{
			prefix = PartDebugger.DecoratePrefix(prefix);
			string valueID = BaseResourceStorageRules.RemainingCapacityID.ToString();
			string label = $"{prefix}\"{valueID}\" => <cyan>{Value:0.00#}</cyan> @ {PartDebugger.GetComponentLabelText(_storage, includeInlineInfo: false)}";
			PartDebugger.Expandable(gui, label, _storage.Rules.ID.ToString() + valueID + prefix, () =>
			{
				DoInnerDebugGui(gui);
			});
		}

		private void DoInnerDebugGui(QuickGui gui)
		{
			gui.Label($"<white>Value ID:</white> {BaseResourceStorageRules.RemainingCapacityID}");
			gui.Label($"<white>Value:</white> {Value:0.00#}");
			PartDebugger.DoExpandableComponentGui(gui, _storage, "Source");
		}
	}

	private readonly struct CrewResourcesReceivedTriggerProvider(BaseResourceStorage storage) : IComponentTriggerProvider
	{
		private readonly BaseResourceStorage _storage = storage;

		public event EventHandler<TriggerEventArgs>? Triggered
		{
			add
			{
				_storage.CrewResourcesReceived += value;
			}
			remove
			{
				_storage.CrewResourcesReceived -= value;
			}
		}
	}

	private static readonly ConcurrentDictionary<ID<ResourceRules>, ConditionalWeakTable<Part, List<BaseResourceStorage>>> s_partResourceStorages = new ConcurrentDictionary<ID<ResourceRules>, ConditionalWeakTable<Part, List<BaseResourceStorage>>>();

	private static readonly ConditionalWeakTable<Ship, List<BaseResourceStorage>> s_shipSuppliers = new ConditionalWeakTable<Ship, List<BaseResourceStorage>>();

	private IPartComponentToggle? _suppliesResourcesToggle;

	private IPartComponentToggle? _expectedResourceGenerationToggle;

	private IResourceStorage[]? _anticipateMoreResourceFrom;

	private List<IAnticipatedResourceSource>? _anticipatedResourceSources;

	private bool _storageRegistered;

	private bool _sourcesRegistered;

	/// <summary>
	/// Gets the rules for this base resource storage.
	/// </summary>
	public new BaseResourceStorageRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BaseResourceStorageRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the type of resource stored by this storage.
	/// </summary>
	public ID<ResourceRules> ResourceType => Rules.ResourceType;

	/// <summary>
	/// Gets the rules for the type of resource that this resource storage holds.
	/// </summary>
	public ResourceRules ResourceTypeRules => ResourceType.GetResourceRules();

	/// <summary>
	/// Gets or sets the amount of resources in this storage.
	/// </summary>
	public abstract int Resources { get; set; }

	/// <summary>
	/// Gets whether this storage has any resources in it.
	/// </summary>
	public bool HasResources => Resources > 0;

	/// <summary>
	/// Gets the maximum amount of resources that this storage can hold.
	/// </summary>
	public abstract int MaxResources { get; }

	/// <summary>
	/// Gets the current remaining resource capacity of this storage.
	/// </summary>
	public int RemainingCapacity => MaxResources - Resources;

	/// <summary>
	/// Gets the amount of resources currently anticipated to be stored in the near future.
	/// </summary>
	public virtual int AnticipatedResources
	{
		get
		{
			int total = Resources + Ship.Resources.GetAnticipatedDelivery(this, MPValueType.Confirmed);
			if (_anticipatedResourceSources != null)
			{
				for (int i = 0; i < _anticipatedResourceSources.Count; i++)
				{
					total += _anticipatedResourceSources[i].GetAnticipatedResourcesFor(this);
				}
			}
			return total;
		}
	}

	/// <summary>
	/// Gets the amount of resources that is currently ready to use.
	/// </summary>
	public virtual int ResourcesReadyToUse => Resources;

	/// <summary>
	/// Gets or sets whether automatic resource supply is currently enabled.
	/// </summary>
	[Serialize(Optional = true)]
	public MPValue<bool> IsAutomaticSupplyEnabled
	{
		get;
		set
		{
			field.Displayed = value.Displayed;
			if (value.Confirmed != field.Confirmed)
			{
				field.Confirmed = value.Confirmed;
				UpdateSourceRegistration();
			}
		}
	} = new MPValue<bool>(value: true);

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsToggleOn
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	public bool IsToggleOnAnticipated => AnticipatedResources >= MinUsefulResources;

	/// <summary>
	/// Gets the minimum amount of resources that is at all useful.
	/// </summary>
	public int MinUsefulResources
	{
		get
		{
			if (!IsToggleOn)
			{
				return Rules.ToggleOnResources;
			}
			return Rules.ToggleOffResources + 1;
		}
	}

	/// <summary>
	/// Gets the current factor.
	/// </summary>
	public virtual float Value => Mathx.Lerp(Rules.ProvidedValueRange, (MaxResources == 0) ? 0f : ((float)Resources / (float)MaxResources)) + (float)Resources * Rules.ProvidedValuePerResource;

	/// <summary>
	/// Gets the ship-relative UI tile rect for this storage.
	/// </summary>
	public virtual Rect? UITileRect
	{
		get
		{
			Rect? uITileRect = Rules.UITileRect;
			if (uITileRect.HasValue)
			{
				Rect r = uITileRect.GetValueOrDefault();
				return Part.Rules.GetShipRelativeRect(r, Part.Location, Part.Rotation, Part.FlipX);
			}
			return null;
		}
	}

	ID<ResourceRules>? ITypedResourceComponent.ResourceType => ResourceType;

	ID<ResourceRules>? ITypedResourceComponent.PreferredResourceType => ResourceType;

	Rect? ISpatialResourceStorageContainer.UIRect => UITileRect;

	bool IToggledResourceSupplier.IsToggleable => Rules.HasSupplyToggle;

	Vector2? IToggledResourceSupplier.SupplyToggleButtonOffset => Rules.SupplyToggleButtonOffset;

	bool? IManagedResourceComponent.IsAutomaticSupplyEnabled => IsAutomaticSupplyEnabled.Displayed;

	bool IManagedResourceComponent.IsManualResourceSupplier
	{
		get
		{
			if (!Rules.UITileRect.HasValue)
			{
				return Rules.SuppliesResources;
			}
			return true;
		}
	}

	ResourceTypeFlexibility IManagedResourceComponent.ResourceFlexibility => ResourceTypeFlexibility.None;

	bool IManagedResourceComponent.AlwaysShowPreferredType => true;

	public virtual bool IsWrapperStorage => false;

	/// <summary>
	/// Gets whether this storage is an "intermediate" storage that can both consume and supply resources.
	/// </summary>
	bool IResourceStorage.IsIntermediateStorage => Rules.IsIntermediateStorage;

	/// <summary>
	/// Gets whether this storage can be drained by resource drain effects.
	/// </summary>
	bool ISimpleResourceStorage.IsDrainable => Rules.IsDrainable;

	float ISimpleResourceStorage.DrainResistance => Rules.DrainResistance.GetValue(Part, 1f);

	/// <summary>
	/// Gets the ResourceConsumer that is consuming resources on behalf of this storage, if any.
	/// </summary>
	public ResourceConsumer? Consumer { get; private set; }

	/// <summary>
	/// Gets or sets the ResourceConsumer that is consuming resources on behalf of this storage.
	/// </summary>
	ResourceConsumer? IResourceConsumerTarget.Consumer
	{
		get
		{
			return Consumer;
		}
		set
		{
			Consumer = value;
		}
	}

	/// <summary>
	/// Gets the maximum amount of resources that can be picked up from this storage.
	/// </summary>
	int IResourceSource.MaxPickUp => Rules.MaxResourcesPickUp ?? ResourceTypeRules.MaxPerNugget;

	/// <summary>
	/// Gets the minimum amount of resources that can be scheduled for pick-up by a single crew.
	/// </summary>
	int IResourceSource.MinPickUp => Rules.MinResourcesPickUp;

	/// <summary>
	/// Gets the rate at which resources can be picked up by crew, in number of resources per second.
	/// </summary>
	float? IResourceSource.PickUpRate => Rules.PickUpRate;

	/// <summary>
	/// Gets whether this resource storage is currently allowed to supply resources.
	/// This may be true even if there are no resources in stock.
	/// </summary>
	bool IResourceSource.SuppliesResources
	{
		get
		{
			if (Rules.SuppliesResources && IsAutomaticSupplyEnabled.Confirmed)
			{
				if (_suppliesResourcesToggle != null)
				{
					return _suppliesResourcesToggle.IsToggleOn;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this resource source is currently generating an indefinite amount of additional resources.
	/// </summary>
	bool IResourceSource.IsGeneratingResources
	{
		get
		{
			if (Rules.ExpectedResourceGenerationRate.GetValue(Part, 1f) > 0f)
			{
				if (_expectedResourceGenerationToggle != null)
				{
					return _expectedResourceGenerationToggle.IsToggleOnAnticipated;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the rate at which additional resources are expected to be generated, or 0 if no more are expected in the near future.
	/// </summary>
	float IResourceSource.ExpectedResourceGenerationRate
	{
		get
		{
			float rate = Rules.ExpectedResourceGenerationRate.GetValue(Part, 1f);
			if (!(rate <= 0f))
			{
				IPartComponentToggle expectedResourceGenerationToggle = _expectedResourceGenerationToggle;
				if (expectedResourceGenerationToggle == null || expectedResourceGenerationToggle.IsToggleOnAnticipated)
				{
					return rate;
				}
			}
			return 0f;
		}
	}

	/// <summary>
	/// Gets the priority at which resources are supplied by this source.
	/// Resources can only be supplied from this source to a resource sink of greater priority.
	/// </summary>
	int IResourceSource.SortPriority => GetSortPriority(externalDelivery: false);

	/// <summary>
	/// Gets the ship-relative visual center of this source.
	/// </summary>
	Vector2 IResourceSource.Center => UITileRect?.Center ?? Part.LocalCenter;

	/// <summary>
	/// Gets whether crew can pickup resources from this source from the outside of its ship.
	/// </summary>
	bool IResourceSource.AllowExternalPickup => Rules.AllowExternalPickupAndDelivery;

	/// <summary>
	/// Gets whether this source is valid for manual player-initiated resource transfers.
	/// </summary>
	bool IResourceSource.IsValidManualResourceSource
	{
		get
		{
			if (Sim != null && HasResources)
			{
				return Rules.UITileRect.HasValue;
			}
			return false;
		}
	}

	/// <summary>
	/// If not null, overrides the pickup location when picking up from outside the ship.
	/// </summary>
	Vector2? IResourceSource.OverrideExternalPickupLocation
	{
		get
		{
			Vector2? externalPickUpLocation = Rules.ExternalPickUpLocation;
			if (externalPickUpLocation.HasValue)
			{
				Vector2 loc = externalPickUpLocation.GetValueOrDefault();
				return Part.TransformPointFromRules(loc);
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the minimum amount of remaining capacity needed before this sink is resupplied.
	/// </summary>
	int IResourceSink.ResupplyThreshold => Consumer?.Rules.ResupplyThreshold ?? 1;

	/// <summary>
	/// Gets the ship-relative visual center of this sink.
	/// </summary>
	Vector2 IResourceSink.Center => UITileRect?.Center ?? Part.LocalCenter;

	/// <summary>
	/// Gets whether crew can deliver resources to this sink from the outside of its ship.
	/// </summary>
	bool IResourceSink.AllowExternalDelivery => Rules.AllowExternalPickupAndDelivery;

	/// <summary>
	/// Gets whether crew not in the same section of the ship should be allowed to be assigned to deliver resources to this sink.
	/// </summary>
	bool IResourceSink.AllowNonContiguousCrewSearch => Consumer?.Rules.AllowNonContiguousCrewSearch ?? false;

	/// <summary>
	/// Gets whether jobs delivering to this sink should be able to override exclusive crew assignment.
	/// </summary>
	bool IResourceSink.OverrideExclusiveCrewAssignment => Consumer?.Rules.OverrideExclusiveCrewAssignment ?? false;

	/// <summary>
	/// If not null, overrides the delivery location when delivering from outside the ship.
	/// </summary>
	Vector2? IResourceSink.OverrideExternalDeliveryLocation
	{
		get
		{
			Vector2? externalDeliveryLocation = Rules.ExternalDeliveryLocation;
			if (externalDeliveryLocation.HasValue)
			{
				Vector2 loc = externalDeliveryLocation.GetValueOrDefault();
				return Part.TransformPointFromRules(loc);
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the text to display on the tool-tip.
	/// </summary>
	ITextProvider IGameObjectToolTip.ToolTipText
	{
		get
		{
			if (Resources != 1)
			{
				return ResourceTypeRules.PluralNameKey ?? ResourceTypeRules.NameKey;
			}
			return ResourceTypeRules.NameKey;
		}
	}

	/// <summary>
	/// Gets the world-relative rectangle next to which the tool-tip should be displayed.
	/// </summary>
	RotRect IGameObjectToolTip.WorldRect => Ship.TransformShapeToWorld(UITileRect.Value);

	/// <summary>
	/// Gets whether this game object should display a tool-tip.
	/// </summary>
	bool IGameObjectToolTip.IsValid => Game != null;

	/// <summary>
	/// Invoked when the amount of resources stored in this part has changed.
	/// </summary>
	public event EventHandler<EventArgs>? ResourcesChanged;

	/// <summary>
	/// Invoked when the maximum amount of storable resources in this component has changed.
	/// </summary>
	public abstract event EventHandler<EventArgs>? MaxResourcesChanged;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	public event EventHandler<EventArgs> ValueChanged
	{
		add
		{
			ResourcesChanged += value;
			MaxResourcesChanged += value;
		}
		remove
		{
			ResourcesChanged -= value;
			MaxResourcesChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when resources are delivered to the sink by crew, with the resource quantity as the value.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? CrewResourcesReceived;

	/// <summary>
	/// Initializes a new BaseResourceStorage.
	/// </summary>
	protected BaseResourceStorage(BaseResourceStorageRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Adds the specified amount of resources to this resource storage.
	/// Specify a negative number to remove resources.
	/// </summary>
	public abstract void AddResources(int amount);

	/// <summary>
	/// Adds the specified IAnticipatedResourceSource as one from which more resources should be anticipated.
	/// </summary>
	public void AddAnticipatedResourceSource(IAnticipatedResourceSource source)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (_anticipatedResourceSources == null)
		{
			_anticipatedResourceSources = new List<IAnticipatedResourceSource>();
		}
		_anticipatedResourceSources.Add(source);
		OnAnticipatedResourceSourceAdded(source);
	}

	/// <summary>
	/// Removes the specified IAnticipatedResourceSource as one from which more resources should be anticipated.
	/// </summary>
	public void RemoveAnticipatedResourceSource(IAnticipatedResourceSource source)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		_anticipatedResourceSources.Remove(source);
		OnAnticipatedResourceSourceRemoved(source);
	}

	/// <summary>
	/// Returns the amount of resources that are anticipated to be delivered by this source to the specified storage.
	/// </summary>
	public virtual int GetAnticipatedResourcesFor(IResourceStorage storage)
	{
		return AnticipatedResources;
	}

	/// <summary>
	/// Returns the net number of resources currently anticipated to be delivered to (positive) or removed from (negative) this storage.
	/// </summary>
	public int GetAnticipatedDelta(MPValueType valueType)
	{
		return Ship.Resources.GetAnticipatedDelivery(this, valueType) - Ship.Resources.GetAnticipatedPickUp(this, valueType);
	}

	/// <summary>
	/// Returns all of the jobs controlled by this PartComponent.
	/// This is *NOT* deterministic!
	/// </summary>
	public override IEnumerable<Job> GetJobs()
	{
		return ResourceTransferJob.GetTransferJobsFor((IResourceSink)this, MPValueType.Confirmed);
	}

	public virtual bool TryGetStorageAt(Vector2 shipPoint, [NotNullWhen(true)] out ISpatialResourceStorage? storage)
	{
		storage = this;
		return UITileRect?.Contains(in shipPoint) ?? true;
	}

	bool IPartComponentValue.TryGetValueProvider(ID<float> valueID, [NotNullWhen(true)] out IComponentValueProvider? valueProvider)
	{
		if (valueID == BaseResourceStorageRules.RemainingCapacityID)
		{
			valueProvider = new RemainingCapacityValueProvider(this);
			return true;
		}
		valueProvider = null;
		return false;
	}

	bool IPartComponentTrigger.TryGetNamedTriggerProvider(ID<IComponentTriggerProvider> triggerID, [NotNullWhen(true)] out IComponentTriggerProvider? triggerProvider)
	{
		return TryGetNamedTriggerProvider(triggerID, out triggerProvider);
	}

	protected virtual bool TryGetNamedTriggerProvider(ID<IComponentTriggerProvider> triggerID, [NotNullWhen(true)] out IComponentTriggerProvider? triggerProvider)
	{
		if (triggerID == BaseResourceStorageRules.CrewResourcesReceivedID)
		{
			triggerProvider = new CrewResourcesReceivedTriggerProvider(this);
			return true;
		}
		triggerProvider = null;
		return false;
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		using (gui.InlineLabelLayout($"<white>Resources:</white> {Resources}/{MaxResources} ({ResourceType})", 70f))
		{
			Resources = gui.Int32EditField(Resources);
		}
		gui.Label($"<white>Anticipated Resources:</white> {AnticipatedResources}");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_expectedResourceGenerationToggle, "ExpectedResourceGenerationToggle");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_suppliesResourcesToggle, "SuppliesResourcesToggle");
	}

	/// <summary>
	/// Attempts to give resources to the specified crew.
	/// </summary>
	/// <returns>The amount of resources that were given.</returns>
	int IResourceSource.GiveResources(CrewSoul crew, float dt, int maxToGive, bool playSound)
	{
		int amount = GiveResources(this, crew, dt, maxToGive, playSound);
		AddResources(-amount);
		return amount;
	}

	/// <summary>
	/// Attempts to remove the specified number of resources from this source.
	/// </summary>
	/// <returns>The actual number of resources removed.</returns>
	int IResourceSource.SubtractResources(int amount)
	{
		amount = Mathx.Min(amount, Resources);
		AddResources(-amount);
		return amount;
	}

	/// <summary>
	/// Returns whether this source is within sight of any of the specified team's ships.
	/// </summary>
	bool IResourceSource.IsWithinSightOfTeam(int team)
	{
		return Part.IsWithinSightOfTeam(team);
	}

	/// <summary>
	/// Returns the destination to which crew should go to pick up resources from this source.
	/// </summary>
	Destination IResourceSource.GetPickUpDestination()
	{
		if (Part == null)
		{
			return default;
		}
		Vector2? pickUpLocation = Rules.PickUpLocation;
		Vector2? vector;
		if (pickUpLocation.HasValue)
		{
			Vector2 rulesLoc = pickUpLocation.GetValueOrDefault();
			vector = Part.TransformPointFromRules(rulesLoc);
		}
		else
		{
			vector = null;
		}
		Vector2? loc = vector;
		return new Destination(Part, loc);
	}

	/// <summary>
	/// Returns the location from which to start searching outward for crew.
	/// </summary>
	Destination IResourceSource.GetCrewSearchOrigin()
	{
		return new Destination(Part);
	}

	/// <summary>
	/// Returns whether this source is targeting any sinks.
	/// </summary>
	bool IResourceSource.HasTargets(ID<ResourceRules> resourceType)
	{
		return BaseResourceConsumer.DoesSupplierHaveTarget(Part, resourceType);
	}

	/// <summary>
	/// Gets either the displayed or confirmed type of resource that can be manually given to this sink by the player.
	/// </summary>
	ID<ResourceRules>? IResourceSink.GetManualReceivableResourceType(MPValueType valueType)
	{
		ID<PartComponentRules>? allowManualReceiveToggle = Rules.AllowManualReceiveToggle;
		if (allowManualReceiveToggle.HasValue)
		{
			ID<PartComponentRules> id = allowManualReceiveToggle.GetValueOrDefault();
			IPartComponentToggle toggle = Part.GetComponent<IPartComponentToggle>(id);
			if (!toggle.IsToggleOn)
			{
				return null;
			}
		}
		return ResourceType;
	}

	/// <summary>
	/// Gets the amount of resource capacity remaining in this sink, assuming it will be storing the specified type of resource.
	/// </summary>
	int IResourceSink.GetRemainingCapacity(ID<ResourceRules> resourceType, bool allowPreferredTypeMismatch)
	{
		if (ResourceType == resourceType)
		{
			return MaxResources - Resources;
		}
		return 0;
	}

	/// <summary>
	/// Returns the destination to which crew should go to deliver resources to this sink.
	/// </summary>
	Destination IResourceSink.GetDeliveryDestination(CrewSoul? crew, Destination? pickupDest)
	{
		Vector2? deliveryLocation = Rules.DeliveryLocation;
		Vector2? vector;
		if (deliveryLocation.HasValue)
		{
			Vector2 rulesLoc = deliveryLocation.GetValueOrDefault();
			vector = Part.TransformPointFromRules(rulesLoc);
		}
		else
		{
			vector = null;
		}
		Vector2? loc = vector;
		return new Destination(Part, loc);
	}

	/// <summary>
	/// Gets the priority with which crews of the specified role should deliver to this sink,
	/// or null if they should not deliver to this sink.
	/// </summary>
	int? IResourceSink.GetBaseRolePriority(Role? role, ID<ResourceRules> resourceType)
	{
		if (Consumer != null)
		{
			return Consumer.GetBaseRolePriority(role, resourceType);
		}
		return 0;
	}

	/// <summary>
	/// Gets the priority at which resources are consumed by this sink.
	/// Resources can only be supplied to this source from a resource source of lesser priority.
	/// This is expected to not change during the lifetime of this sink.
	/// </summary>
	int IResourceSink.GetSortPriority(bool externalDelivery, MPValueType valueType)
	{
		return GetSortPriority(externalDelivery);
	}

	/// <summary>
	/// Attempts to receive the specified type and amount of resources.
	/// </summary>
	/// <returns>The amount of resources received from the crew.</returns>
	int IResourceSink.ReceiveResources(ID<ResourceRules> resourceType, int amount, bool isCrewDelivery, bool sticky, bool playSound)
	{
		int capacity = MaxResources - Resources;
		if (capacity > 0 && amount > 0)
		{
			int resourcesToReceive = Mathx.Min(capacity, amount);
			Resources += resourcesToReceive;
			if (isCrewDelivery)
			{
				CrewResourcesReceived?.Invoke(this, new TriggerEventArgs(resourcesToReceive));
			}
			if (playSound && resourcesToReceive > 0)
			{
				PlayOneShotMediaEffects(Rules.ReceiveResourceMediaEffects);
			}
			return resourcesToReceive;
		}
		return 0;
	}

	/// <summary>
	/// Returns whether this sink is being targeted by any sources that supply the specified type of resource.
	/// </summary>
	bool IResourceSink.IsTargeted(ID<ResourceRules> resourceType)
	{
		if (resourceType == ResourceType)
		{
			return Consumer?.HasTarget(resourceType) ?? false;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this sink is being targeted by the specified source.
	/// </summary>
	bool IResourceSink.IsTargetedBy(IResourceSource source)
	{
		if (Consumer == null)
		{
			return false;
		}
		Part sourcePart = source.Part;
		if (sourcePart != null)
		{
			return Consumer?.IsTargetingSupplier(sourcePart) ?? false;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this sink is targeting as a source the specified source as a sink.
	/// </summary>
	bool IResourceSink.IsReverseTargeting(IResourceSource source)
	{
		Part sourcePart = source.Part;
		if (sourcePart != null)
		{
			return BaseResourceConsumer.IsSupplierTargetingPart(Part, sourcePart);
		}
		return false;
	}

	/// <summary>
	/// Returns all of the suppliers that are currently targeting this sink.
	/// </summary>
	IEnumerable<Part> IResourceSink.GetTargeters()
	{
		return Consumer?.GetSupplierTargets() ?? Enumerable.Empty<Part>();
	}

	/// <summary>
	/// Returns all of the ResourceStorage components of the specified resource type that are attached to the specified part.
	/// </summary>
	public static IEnumerable<BaseResourceStorage> GetAllOfTypeOnPart(ID<ResourceRules> resourceType, Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partResourceStorages.TryGetValue(resourceType, out ConditionalWeakTable<Part, List<BaseResourceStorage>> typeStorages) && typeStorages.TryGetValue(part, out var partResourceStorages))
		{
			return partResourceStorages;
		}
		return Enumerable.Empty<BaseResourceStorage>();
	}

	/// <summary>
	/// Returns all of the ISimpleResourceStorage objects of the specified resource type that are attached to the specified part.
	/// </summary>
	public static IEnumerable<ISimpleResourceStorage> GetAllSimpleStoragesOfTypeOnPart(ID<ResourceRules> resourceType, Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		foreach (BaseResourceStorage item in GetAllOfTypeOnPart(resourceType, part))
		{
			yield return item;
		}
		foreach (FlexResourceGrid grid in FlexResourceGrid.GetAllOnPart(part))
		{
			for (int y = 0; y < grid.GridHeight; y++)
			{
				for (int x = 0; x < grid.GridWidth; x++)
				{
					FlexResourceGrid.ResourceTile tile = grid[x, y];
					if (tile.ResourceType == resourceType || (resourceType == ResourceRules.Stackable && (!tile.ResourceType.HasValue || tile.ResourceTypeRules.IsStackable)))
					{
						yield return tile;
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns all of the storage components on the specified ship that can supply other parts.
	/// </summary>
	public static IEnumerable<BaseResourceStorage> GetAllSuppliersOnShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipSuppliers.TryGetValue(ship, out List<BaseResourceStorage> list))
		{
			return list;
		}
		return Enumerable.Empty<BaseResourceStorage>();
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		if (Rules.SuppliesResources && Rules.SuppliesResourcesToggle.HasValue)
		{
			_suppliesResourcesToggle = part.GetComponent<IPartComponentToggle>(Rules.SuppliesResourcesToggle.Value);
			_suppliesResourcesToggle.ToggleChanged += OnSuppliesResourcesToggleChanged;
		}
		if (Rules.ExpectedResourceGenerationToggle.HasValue)
		{
			_expectedResourceGenerationToggle = part.GetComponent<IPartComponentToggle>(Rules.ExpectedResourceGenerationToggle.Value);
		}
		if (Rules.AnticipateMoreResourcesFrom != null)
		{
			_anticipateMoreResourceFrom = new IResourceStorage[Rules.AnticipateMoreResourcesFrom.Length];
			for (int i = 0; i < Rules.AnticipateMoreResourcesFrom.Length; i++)
			{
				_anticipateMoreResourceFrom[i] = part.GetComponent<IResourceStorage>(Rules.AnticipateMoreResourcesFrom[i]);
				AddAnticipatedResourceSource(_anticipateMoreResourceFrom[i]);
			}
		}
		_Associate(ResourceType);
		if (ResourceTypeRules.IsStackable)
		{
			_Associate(ResourceRules.Stackable);
		}
		OnAddedToPart2(part);
		void _Associate(ID<ResourceRules> type)
		{
			ConditionalWeakTable<Part, List<BaseResourceStorage>> typeResourceStorages = s_partResourceStorages.GetOrAdd(type, (ID<ResourceRules> _) => new ConditionalWeakTable<Part, List<BaseResourceStorage>>());
			List<BaseResourceStorage> partResourceStorages = typeResourceStorages.GetValue(part, (Part _) => new List<BaseResourceStorage>());
			partResourceStorages.Add(this);
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected virtual void OnAddedToPart2(Part part)
	{
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		_Disassociate(ResourceType);
		if (ResourceTypeRules.IsStackable)
		{
			_Disassociate(ResourceRules.Stackable);
		}
		if (_suppliesResourcesToggle != null)
		{
			_suppliesResourcesToggle.ToggleChanged -= OnSuppliesResourcesToggleChanged;
			_suppliesResourcesToggle = null;
		}
		_expectedResourceGenerationToggle = null;
		if (_anticipateMoreResourceFrom != null)
		{
			for (int i = 0; i < _anticipateMoreResourceFrom.Length; i++)
			{
				RemoveAnticipatedResourceSource(_anticipateMoreResourceFrom[i]);
			}
			_anticipateMoreResourceFrom = null;
		}
		OnRemovedFromPart2(part);
		void _Disassociate(ID<ResourceRules> type)
		{
			if (!s_partResourceStorages.TryGetValue(type, out ConditionalWeakTable<Part, List<BaseResourceStorage>> typeResourceStorages) || !typeResourceStorages.TryGetValue(part, out var partResourceStorages) || !partResourceStorages.Remove(this))
			{
				throw new InvalidOperationException("Was not associated with part.");
			}
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected virtual void OnRemovedFromPart2(Part part)
	{
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		Ship.ResourceStorages.Register(this);
		_storageRegistered = true;
		if (Rules.SuppliesResources || Rules.UITileRect.HasValue)
		{
			List<BaseResourceStorage> list = s_shipSuppliers.GetValue(Ship, (Ship _) => new List<BaseResourceStorage>());
			list.Add(this);
			if (Rules.HasSupplyToggle && Rules.SuppliesResources)
			{
				(PartSaveData, ID<PartComponentRules>) key = (new PartSaveData(Part), Rules.ID);
				if (Ship.Metadata.ResourceSupplyToggles.TryGetValue(key, out var on))
				{
					IsAutomaticSupplyEnabled = new MPValue<bool>(on);
				}
				else
				{
					Ship.Metadata.ResourceSupplyToggles[key] = IsAutomaticSupplyEnabled.Confirmed;
				}
			}
		}
		OnPartAttached2();
		UpdateSourceRegistration();
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected virtual void OnPartAttached2()
	{
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		Ship.ResourceStorages.Deregister(this);
		_storageRegistered = false;
		UnregisterSources();
		OnPartDetaching2();
		if ((Rules.SuppliesResources || Rules.UITileRect.HasValue) && (!s_shipSuppliers.TryGetValue(Ship, out List<BaseResourceStorage> list) || !list.Remove(this)))
		{
			throw new Exception("Was not associated with our ship.");
		}
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected virtual void OnPartDetaching2()
	{
	}

	/// <summary>
	/// Should be called when the amount of resources has changed.
	/// </summary>
	protected void OnResourcesChanged()
	{
		int resources = Resources;
		if (IsToggleOn && resources <= Rules.ToggleOffResources)
		{
			IsToggleOn = false;
		}
		else if (!IsToggleOn && resources >= Rules.ToggleOnResources)
		{
			IsToggleOn = true;
		}
		UpdateSourceRegistration();
		ResourcesChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the state of the supplies resources toggle has changed.
	/// </summary>
	private void OnSuppliesResourcesToggleChanged(object? sender, EventArgs e)
	{
		UpdateSourceRegistration();
	}

	/// <summary>
	/// Will be called when an anticipated resource source is added.
	/// </summary>
	protected virtual void OnAnticipatedResourceSourceAdded(IAnticipatedResourceSource source)
	{
	}

	/// <summary>
	/// Will be called when an anticipated resource source is removed.
	/// </summary>
	protected virtual void OnAnticipatedResourceSourceRemoved(IAnticipatedResourceSource source)
	{
	}

	/// <summary>
	/// Returns a list of anticipated resource sources. This may be null if there are none.
	/// </summary>
	protected IReadOnlyList<IAnticipatedResourceSource>? GetAnticipatedResourceSources()
	{
		return _anticipatedResourceSources;
	}

	/// <summary>
	/// Registers or unregisters this storage as a resource source with the current ship as appropriate.
	/// </summary>
	private void UpdateSourceRegistration()
	{
		if (!_storageRegistered)
		{
			return;
		}
		bool register = Ship != null && Rules.SuppliesResources && IsAutomaticSupplyEnabled.Confirmed && (_suppliesResourcesToggle == null || _suppliesResourcesToggle.IsToggleOn) && (HasResources || !Rules.ExpectedResourceGenerationRate.IsDefault);
		if (register != _sourcesRegistered)
		{
			if (register)
			{
				RegisterSourcesImpl();
				_sourcesRegistered = true;
			}
			else
			{
				UnregisterSourcesImpl();
				_sourcesRegistered = false;
			}
		}
	}

	/// <summary>
	/// Unregisters this storage as a resource source from the current ship, if it is registered.
	/// </summary>
	private void UnregisterSources()
	{
		if (_sourcesRegistered)
		{
			UnregisterSourcesImpl();
			_sourcesRegistered = false;
		}
	}

	/// <summary>
	/// Returns whether this storage's resource source(s) are currently registered.
	/// </summary>
	protected bool SourcesRegistered()
	{
		return _sourcesRegistered;
	}

	/// <summary>
	/// Registers this storage's IResourceSource implementation(s) with the ship's ResourceManager.
	/// If not overridden, simply registers the BaseResourceStorage object itself.
	/// </summary>
	protected virtual void RegisterSourcesImpl()
	{
		Ship.Resources.RegisterSource(this);
	}

	/// <summary>
	/// Unregisters this storage's IResourceSource implementation(s) with the ship's ResourceManager.
	/// If not overridden, simply unregisters the BaseResourceStorage object itself.
	/// </summary>
	protected virtual void UnregisterSourcesImpl()
	{
		Ship.Resources.UnregisterSource(this);
	}

	protected void TryDoResourceDeathEffects(bool destroyed, int resources, Vector2 locOffset = default(Vector2))
	{
		ResourceRules resourceRules = ResourceTypeRules;
		if (destroyed && Rules.DoResourceDeathEffects && _HasDeathEffects() && destroyed)
		{
			float effectScale = (float)resources / (float)resourceRules.MaxStackSize;
			DoHitEffects(resourceRules.DeathHitEffects, effectScale, locOffset);
			PlayOneShotMediaEffects(resourceRules.DeathMediaEffects, effectScale, anchored: false, parentToShip: false, locOffset);
		}
		bool _HasDeathEffects()
		{
			if (resourceRules.DeathHitEffects == null)
			{
				return resourceRules.DeathMediaEffects != null;
			}
			return true;
		}
	}

	protected void TryDoResourceHitResponseEffects(PartHitArgs args)
	{
		ResourceRules resourceRules = ResourceTypeRules;
		ResourceRules.HitResponseRules response;
		if (Rules.DoResourceResponseEffects && Ship != null && HasResources)
		{
			response = resourceRules.HitResponse;
			if (response != null && _ShouldRespond())
			{
				DoResourceResponseEffects(response);
			}
		}
		bool _ShouldRespond()
		{
			if (response.CanRespondTo(null, args, out var chance))
			{
				return Ship.Rand.Single() < chance;
			}
			return false;
		}
	}

	protected void TryDoResourceStatusResponseEffects(StatusLocationEventArgs args)
	{
		ResourceRules resourceRules = ResourceTypeRules;
		if (Rules.DoResourceResponseEffects && Ship != null && HasResources)
		{
			ResourceRules.StatusResponseRules response = resourceRules.StatusResponse;
			if (response != null && response.CanRespondTo(args))
			{
				DoResourceResponseEffects(response);
			}
		}
	}

	private void DoResourceResponseEffects(ResourceRules.BaseResponseRules response, Vector2 locOffset = default(Vector2))
	{
		ResourceRules resourceRules = ResourceTypeRules;
		float effectScale = (float)Resources / (float)resourceRules.MaxStackSize;
		DoHitEffects(response.HitEffects, effectScale, locOffset);
		PlayOneShotMediaEffects(response.MediaEffects, effectScale, anchored: false, parentToShip: false, locOffset);
		if (response.RemoveOnResponse)
		{
			Resources = 0;
		}
	}

	/// <summary>
	/// Gives resources from the specified source to the specified crew using the rules defined for this component.
	/// This does NOT actually subtract any resources from the source!!! The caller needs to subtract the amount returned from the source.
	/// </summary>
	protected int GiveResources(IResourceSource source, CrewSoul crew, float dt, int maxToGive, bool playSound)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		int curResources;
		int resourcesToGive;
		if (source.HasResources)
		{
			curResources = crew.CarriedResource.QuantityOfType(source.ResourceType);
			int maxPickUp = Rules.MaxResourcesPickUp ?? source.ResourceTypeRules.MaxPerNugget;
			int carryCapacity = maxPickUp - curResources;
			resourcesToGive = Mathx.Min(carryCapacity, Mathx.Min(source.Resources, maxToGive));
			if (curResources == 0)
			{
				int? initPickUp = Rules.InitPickUp;
				if (initPickUp.HasValue)
				{
					int initPickUp2 = initPickUp.GetValueOrDefault();
					resourcesToGive = ((resourcesToGive >= initPickUp2) ? initPickUp2 : 0);
					goto IL_00da;
				}
			}
			resourcesToGive = Mathx.Min(resourcesToGive, Rules.PickUpRate.HasValue ? ((int)Mathx.Ceiling(Rules.PickUpRate.Value * dt)) : int.MaxValue);
			goto IL_00da;
		}
		return 0;
		IL_00da:
		crew.CarriedResource = crew.CarriedResource.AddOrReplace(resourcesToGive, source.ResourceType);
		if (playSound && curResources == 0 && resourcesToGive > 0)
		{
			PlayOneShotMediaEffects(Rules.GiveResourceMediaEffects);
		}
		return resourcesToGive;
	}

	/// <summary>
	/// Returns the priority at which resources are consumed or supplied by this storage.
	/// </summary>
	private int GetSortPriority(bool externalDelivery)
	{
		int ret;
		if (Rules.IsIntermediateStorage)
		{
			ret = 196608;
		}
		else if (Consumer != null)
		{
			ret = 262144;
		}
		else
		{
			ret = ((!_HasUnmetDesired()) ? 65536 : (-65536));
		}
		if (externalDelivery && Rules.AllowExternalPickupAndDelivery)
		{
			ret += 655360;
		}
		return ret;
		bool _HasUnmetDesired()
		{
			if (Ship == null)
			{
				return false;
			}
			if (!Ship.Metadata.HasResourceDesire(ResourceType, MPValueType.Confirmed))
			{
				return false;
			}
			int total = Ship.Resources.GetResourceTotal(ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: true, includeAnticipatedDeliveries: true);
			int desired = Ship.Metadata.GetResourceDesire(ResourceType, MPValueType.Confirmed);
			return total < desired;
		}
	}
}
