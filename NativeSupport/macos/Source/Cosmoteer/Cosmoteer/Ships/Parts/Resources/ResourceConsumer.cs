using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// A part sub-component that consumes resources on behalf of another storage component.
/// </summary>
internal class ResourceConsumer : BaseResourceConsumer
{
	private static readonly ConditionalWeakTable<Ship, List<ResourceConsumer>> s_shipConsumers = new ConditionalWeakTable<Ship, List<ResourceConsumer>>();

	private bool _sinksRegistered;

	private IResourceConsumerTarget? _storage;

	/// <summary>
	/// Gets the rules for this resource consumer.
	/// </summary>
	public new ResourceConsumerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<ResourceConsumerRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the type of resource consumed.
	/// </summary>
	public override ID<ResourceRules> ResourceType => Rules.ResourceType;

	/// <summary>
	/// Gets the storage component into which resources are placed when delivered by crew.
	/// </summary>
	public IResourceConsumerTarget Storage => _storage ?? throw new InvalidOperationException("ResourceConsumer isn't linked to a storage.");

	/// <summary>
	/// Gets or sets whether automatic resource consumption is currently enabled.
	/// </summary>
	[Serialize(Optional = true)]
	public MPValue<bool> IsConsumptionEnabled
	{
		get;
		set
		{
			field.Displayed = value.Displayed;
			if (value.Confirmed != field.Confirmed)
			{
				field.Confirmed = value.Confirmed;
				UpdateSinkRegistration();
			}
		}
	} = new MPValue<bool>(value: true);

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Creates a new resource consumer part component.
	/// </summary>
	public ResourceConsumer(ResourceConsumerRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Gets the priority with which crews of the specified role should deliver to this consumer,
	/// or null if they should not deliver to this consumer.
	/// </summary>
	public int? GetBaseRolePriority(Role? role, ID<ResourceRules> resourceType)
	{
		if (role == null || !role.Priorities.TryGetValue(Rules.PriorityKey, out var p))
		{
			p = Rules.DefaultPriority;
		}
		if (p > 0)
		{
			if (IsOperational)
			{
				return p;
			}
			if (Rules.DisableWhenDeconstructing)
			{
				Ship? ship = Ship;
				if (ship != null && ship.OptionalConstructionManager?.IsDeconstructionQueued(Part, includeUnderlying: false) == true)
				{
					return null;
				}
			}
			return p - 1000;
		}
		return null;
	}

	/// <summary>
	/// Returns all of the ResourceConsumer components on the specified ship.
	/// </summary>
	public static IEnumerable<ResourceConsumer> GetAllOnShip(Ship ship)
	{
		if (s_shipConsumers.TryGetValue(ship, out List<ResourceConsumer> list))
		{
			return list;
		}
		return Enumerable.Empty<ResourceConsumer>();
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		_storage = part.GetComponent<IResourceConsumerTarget>(Rules.Storage);
		_storage.Consumer = this;
		_storage.ResourcesChanged += OnStorageResourcesChanged;
		_storage.MaxResourcesChanged += OnStorageMaxResourcesChanged;
		OnAddedToPart4(part);
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected virtual void OnAddedToPart4(Part part)
	{
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		_storage.ResourcesChanged -= OnStorageResourcesChanged;
		_storage.MaxResourcesChanged -= OnStorageMaxResourcesChanged;
		_storage.Consumer = null;
		_storage = null;
		OnRemovedFromPart4(part);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected virtual void OnRemovedFromPart4(Part part)
	{
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached2()
	{
		List<ResourceConsumer> list = s_shipConsumers.GetValue(Ship, (Ship _) => new List<ResourceConsumer>());
		list.Add(this);
		if (Rules.HasConsumptionToggle)
		{
			(PartSaveData, ID<PartComponentRules>) key = (new PartSaveData(Part), Rules.ID);
			if (Ship.Metadata.ResourceConsumptionToggles.TryGetValue(key, out var on))
			{
				IsConsumptionEnabled = new MPValue<bool>(on);
			}
			else
			{
				Ship.Metadata.ResourceConsumptionToggles[key] = IsConsumptionEnabled.Confirmed;
			}
		}
		if (Rules.AllowNonOperationalMinPriorityDelivery)
		{
			UpdateSinkRegistration();
		}
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching2()
	{
		if (Rules.AllowNonOperationalMinPriorityDelivery)
		{
			UnregisterSinks();
		}
		if (!s_shipConsumers.TryGetValue(Ship, out List<ResourceConsumer> list) || !list.Remove(this))
		{
			throw new Exception("Was not associated with the ship.");
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		if (!Rules.AllowNonOperationalMinPriorityDelivery)
		{
			UpdateSinkRegistration();
		}
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		if (!Rules.AllowNonOperationalMinPriorityDelivery)
		{
			UnregisterSinks();
		}
	}

	/// <summary>
	/// Called when the storage's current resources has changed.
	/// </summary>
	private void OnStorageResourcesChanged(object? sender, EventArgs e)
	{
		UpdateSinkRegistration();
	}

	/// <summary>
	/// Called when the storage's current maximum resources has changed.
	/// </summary>
	private void OnStorageMaxResourcesChanged(object? sender, EventArgs e)
	{
		UpdateSinkRegistration();
	}

	/// <summary>
	/// Registers or unregisters this resource consumer as a resource sink with the current ship as appropriate.
	/// </summary>
	private void UpdateSinkRegistration()
	{
		bool register = Ship != null && IsConsumptionEnabled.Confirmed && (Rules.AllowNonOperationalMinPriorityDelivery || IsOperational) && Storage.RemainingCapacity >= Rules.ResupplyThreshold;
		if (register != _sinksRegistered)
		{
			if (register)
			{
				RegisterSinksImpl();
				_sinksRegistered = true;
			}
			else
			{
				UnregisterSinksImpl();
				_sinksRegistered = false;
			}
		}
	}

	/// <summary>
	/// Unregisters this resource consumer as a resource sink from the current ship, if it is registered.
	/// </summary>
	private void UnregisterSinks()
	{
		if (_sinksRegistered)
		{
			UnregisterSinksImpl();
			_sinksRegistered = false;
		}
	}

	/// <summary>
	/// Returns whether this resource consumer's resource sink(s) are currently registered.
	/// </summary>
	protected bool SinksRegistered()
	{
		return _sinksRegistered;
	}

	/// <summary>
	/// Registers this resource consumer's IResourceSink implementation(s).
	/// If not overridden, simply registers the ResourceConsumer object itself.
	/// </summary>
	protected virtual void RegisterSinksImpl()
	{
		Ship.Resources.RegisterSink(Storage);
	}

	/// <summary>
	/// Unregisters this resource consumer's IResourceSink implementation(s).
	/// If not overridden, simply unregisters the ResourceConsumer object itself.
	/// </summary>
	protected virtual void UnregisterSinksImpl()
	{
		Ship.Resources.UnregisterSink(Storage);
	}
}
