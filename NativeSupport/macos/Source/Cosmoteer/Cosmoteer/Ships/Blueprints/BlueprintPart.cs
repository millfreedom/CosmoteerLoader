using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Repairs;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.Performance;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// A single part in the ship's blueprints.
/// </summary>
internal class BlueprintPart : CommonBasePart, BlueprintPartsManager.IBlueprintPartMethods, IBuffReceiver
{
	/// <summary>
	/// Contains methods for BlueprintPartComponent that should only be called by BlueprintPart.
	/// </summary>
	public interface IBlueprintPartComponentMethods
	{
		/// <summary>
		/// Called when this component is added to a blueprint part.
		/// </summary>
		void OnAddedToPart(BlueprintPart part);

		/// <summary>
		/// Called when this component is removed from its blueprint part.
		/// </summary>
		void OnRemovedFromPart(BlueprintPart part);

		/// <summary>
		/// Called when this component's blueprint part is about to be added to a ship.
		/// </summary>
		void OnPartAttaching(Ship ship);

		/// <summary>
		/// Called when this component's blueprint part has been added to a ship.
		/// </summary>
		void OnPartAttached();

		/// <summary>
		/// Called when this component's blueprint part is about to be detached from its ship.
		/// </summary>
		void OnPartDetaching();

		/// <summary>
		/// Called when this component's blueprint part has been detached from its ship.
		/// </summary>
		void OnPartDetached(Ship ship);
	}

	private readonly List<BlueprintPartComponent> _components = new List<BlueprintPartComponent>();

	private readonly Dictionary<ID<PartComponentRules>, BlueprintPartComponent> _componentsByID = new Dictionary<ID<PartComponentRules>, BlueprintPartComponent>();

	private Dictionary<BuffType, float>? _buffs;

	private static readonly SparseEventKey E_IS_VALID_CHANGED = new SparseEventKey();

	private static readonly SparseEventKey E_BUFF_ADDED = new SparseEventKey();

	private static readonly SparseEventKey E_BUFF_UPDATED = new SparseEventKey();

	private static readonly SparseEventKey E_BUFF_REMOVED = new SparseEventKey();

	private static readonly SparseEventKey E_BUFF_PROVIDER_ADDED = new SparseEventKey();

	private static readonly SparseEventKey E_BUFF_PROVIDER_REMOVED = new SparseEventKey();

	/// <summary>
	/// Gets all of the sub-components of this blueprint part.
	/// </summary>
	public IEnumerable<BlueprintPartComponent> Components => _components;

	/// <summary>
	/// Gets whether this blueprint part is currently valid.
	/// </summary>
	public bool IsValid => InvalidReasons == InvalidReasons.None;

	/// <summary>
	/// Gets the reasons, if any, why this blueprint part is invalid.
	/// </summary>
	public InvalidReasons InvalidReasons
	{
		get;
		private set
		{
			if (value != field)
			{
				bool wasValid = IsValid;
				field = value;
				if (IsValid != wasValid)
				{
					_events.Get<EventHandler<EventArgs>>(E_IS_VALID_CHANGED)?.Invoke(this, EventArgs.Empty);
				}
			}
		}
	}

	/// <summary>
	/// Gets the physical part matching this blueprint part, or null if there is no matching physical part.
	/// </summary>
	public Part? MatchingPhysicalPart => Ship?.Parts.GetMatchingPart(this);

	/// <summary>
	/// Gets the destroyed part matching this blueprint part, or null if there is no matching destroyed part.
	/// </summary>
	public DestroyedPart? MatchingDestroyedPart => Ship?.DestroyedParts.GetMatchingPart(this);

	/// <summary>
	/// Gets a collection of the current buffs applied to this part with their values.
	/// </summary>
	public IReadOnlyDictionary<BuffType, float>? Buffs => _buffs;

	/// <summary>
	/// Gets the ship-relative rectangle that will determine which buff providers
	/// will be able to buff this buff receiver. This value is assumed to not change
	/// for as long as this buff receiver is added to the BuffManager.
	/// </summary>
	IntRect IBuffReceiver.Rect => PhysicalRect;

	/// <summary>
	/// Gets the PartInfo for the part receiving the buff.
	/// </summary>
	PartInfo IBuffReceiver.PartInfo => this;

	IReadOnlyDictionary<ID<BuffType>, float>? IBuffReceiver.MinBuffValues => Rules.MinBuffValues;

	IReadOnlyDictionary<ID<BuffType>, float>? IBuffReceiver.MaxBuffValues => Rules.MaxBuffValues;

	/// <summary>
	/// Invoked when the IsValid property has changed.
	/// </summary>
	public event EventHandler<EventArgs>? IsValidChanged
	{
		add
		{
			_events.Add(E_IS_VALID_CHANGED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_IS_VALID_CHANGED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a buff is added to this part.
	/// </summary>
	public event Action<BuffType, float>? BuffAdded
	{
		add
		{
			_events.Add(E_BUFF_ADDED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BUFF_ADDED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when the value of a buff applied to this part has been updated.
	/// </summary>
	public event Action<BuffType, float>? BuffUpdated
	{
		add
		{
			_events.Add(E_BUFF_UPDATED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BUFF_UPDATED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a buff applied to this part has been removed.
	/// </summary>
	public event Action<BuffType, float>? BuffRemoved
	{
		add
		{
			_events.Add(E_BUFF_REMOVED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BUFF_REMOVED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a new buff provider is buffing this part.
	/// </summary>
	public event Action<BuffType, IBuffProvider>? BuffProviderAdded
	{
		add
		{
			_events.Add(E_BUFF_PROVIDER_ADDED, value, (Action<BuffType, IBuffProvider>? cur, Action<BuffType, IBuffProvider> h) => (Action<BuffType, IBuffProvider>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BUFF_PROVIDER_ADDED, value, (Action<BuffType, IBuffProvider>? cur, Action<BuffType, IBuffProvider> h) => (Action<BuffType, IBuffProvider>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a buff provider is no longer buffing this part.
	/// </summary>
	public event Action<BuffType, IBuffProvider>? BuffProviderRemoved
	{
		add
		{
			_events.Add(E_BUFF_PROVIDER_REMOVED, value, (Action<BuffType, IBuffProvider>? cur, Action<BuffType, IBuffProvider> h) => (Action<BuffType, IBuffProvider>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BUFF_PROVIDER_REMOVED, value, (Action<BuffType, IBuffProvider>? cur, Action<BuffType, IBuffProvider> h) => (Action<BuffType, IBuffProvider>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Creates a new blueprint part.
	/// </summary>
	public BlueprintPart(PartRules rules, IntVector2 loc, int rot, bool flipX, bool isDoingTempValidityCheckUpdate)
		: base(rules, loc, rot, flipX)
	{
		using TempList<BlueprintPartComponent> components = TempList<BlueprintPartComponent>.Alloc();
		foreach (PartComponentRules pcr in rules.BlueprintComponents)
		{
			if ((!isDoingTempValidityCheckUpdate || pcr.IncludeInLightweightBlueprintUpdates) && (!pcr.OnlyWithRotation.HasValue || pcr.OnlyWithRotation == rot) && (!pcr.OnlyWithFlip.HasValue || pcr.OnlyWithFlip == flipX))
			{
				components.Add(pcr.CreateBlueprintComponent());
			}
		}
		if (components.Count > 0)
		{
			AddComponents(components);
		}
	}

	/// <summary>
	/// Adds the specified blueprint component to this part.
	/// </summary>
	/// <remarks>
	/// When adding multiple components that may need to reference each other, use the AddComponents() method.
	/// </remarks>
	public void AddComponent(BlueprintPartComponent component)
	{
		if (component == null)
		{
			throw new ArgumentNullException("component");
		}
		_components.Add(component);
		_componentsByID.Add(component.Rules.ID, component);
		((IBlueprintPartComponentMethods)component).OnAddedToPart(this);
		if (Ship != null)
		{
			((IBlueprintPartComponentMethods)component).OnPartAttaching(Ship);
			((IBlueprintPartComponentMethods)component).OnPartAttached();
		}
	}

	/// <summary>
	/// Adds the specified blueprint components to this part.
	/// </summary>
	/// <remarks>
	/// The components' OnAddedToPart() methods will be called after all components are registered
	/// so that each component can lookup the other components without worrying about order.
	/// </remarks>
	public void AddComponents(IList<BlueprintPartComponent> components)
	{
		if (components == null)
		{
			throw new ArgumentNullException("components");
		}
		for (int i = 0; i < components.Count; i++)
		{
			BlueprintPartComponent bpc = components[i];
			_components.Add(bpc);
			_componentsByID.Add(bpc.Rules.ID, bpc);
		}
		for (int j = 0; j < components.Count; j++)
		{
			IBlueprintPartComponentMethods bpcm = components[j];
			bpcm.OnAddedToPart(this);
			if (Ship != null)
			{
				bpcm.OnPartAttaching(Ship);
				bpcm.OnPartAttached();
			}
		}
	}

	/// <summary>
	/// Removes the specified blueprint component from this part.
	/// </summary>
	public void RemoveComponent(BlueprintPartComponent component)
	{
		if (component == null)
		{
			throw new ArgumentNullException("component");
		}
		_components.Remove(component);
		_componentsByID.Remove(component.Rules.ID);
		if (Ship != null)
		{
			((IBlueprintPartComponentMethods)component).OnPartDetaching();
			((IBlueprintPartComponentMethods)component).OnPartDetached(Ship);
		}
		((IBlueprintPartComponentMethods)component).OnRemovedFromPart(this);
	}

	/// <summary>
	/// Returns the blueprint component of the specified type that matches the specified ID.
	/// </summary>
	public T GetComponent<T>(ID<PartComponentRules> id) where T : class
	{
		if (_componentsByID.TryGetValue(id, out BlueprintPartComponent pc))
		{
			if (!(pc is T ret))
			{
				throw new InvalidOperationException($"Component '{id}' in part '{Rules.ID}' is not of type '{typeof(T)}'.");
			}
			return ret;
		}
		throw new InvalidOperationException($"No component named '{id}' in part '{Rules.ID}'.");
	}

	public bool TryGetComponent<T>(ID<PartComponentRules> id, [NotNullWhen(true)] out T? component) where T : class
	{
		if (!_componentsByID.TryGetValue(id, out BlueprintPartComponent baseComponent) || !(baseComponent is T ret))
		{
			component = null;
			return false;
		}
		component = ret;
		return true;
	}

	/// <summary>
	/// Returns the existing blueprint doors that border this blueprint part.
	/// </summary>
	public IEnumerable<BlueprintDoor> GetBlueprintDoors()
	{
		foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(Rect))
		{
			BlueprintDoor bd = Ship.BlueprintDoors[doorLoc];
			if (bd != null)
			{
				yield return bd;
			}
		}
	}

	/// <summary>
	/// Fills the specified providers list with any providers that are buffing this part.
	/// </summary>
	/// <returns>The total value of the buff being applied to this part, or null if it is not buffed.</returns>
	public float? GetBuffProviders(BuffType buffType, IList<IBuffProvider> providers)
	{
		return Ship.BlueprintParts.GetBuffManager(buffType).GetBuffProviders(this, providers);
	}

	/// <summary>
	/// Should be called when the PartUIToggleStates for this part have been changed.
	/// </summary>
	public void OnPartUIToggleStatesChanged()
	{
		foreach (BlueprintPartComponent component in _components)
		{
			component.OnPartUIToggleStatesChanged();
		}
	}

	/// <summary>
	/// Refreshes the visibility of this BlueprintPart's graphics.
	/// </summary>
	public void RefreshVisibility(BlueprintGraphicsMode mode, bool refreshDoors)
	{
		foreach (BaseBlueprintPartGraphicsComponent c in Components.OfType<BaseBlueprintPartGraphicsComponent>())
		{
			c.RefreshVisibility(mode);
		}
		if (!refreshDoors)
		{
			return;
		}
		foreach (BlueprintDoor bd in GetBlueprintDoors())
		{
			bd.RefreshVisibility(mode);
		}
	}

	/// <summary>
	/// Should be called ONLY BY THE BLUEPRINT PARTS MANAGER to update the IsValid and InvalidReasons properties.
	/// Assumes that the ship's blueprint contiguity has already been updated.
	/// </summary>
	void BlueprintPartsManager.IBlueprintPartMethods.UpdateValidity(Ship ship)
	{
		InvalidReasons reasons = InvalidReasons.None;
		if (!ship.BlueprintContiguity.IsPartContiguous(this))
		{
			reasons |= InvalidReasons.NotContiguous;
		}
		if (Rules.ProhibitedBy.Count > 0)
		{
			foreach (ID<ProhibitCategory> cat in Rules.ProhibitedBy)
			{
				if (ship.BlueprintParts.IsProhibitedAt(cat, PhysicalRect))
				{
					reasons |= InvalidReasons.ProhibitedZones;
					break;
				}
			}
		}
		if (!ship.Rules.MaxBorders.Contains(Rect))
		{
			reasons |= InvalidReasons.MaxBordersExceeded;
		}
		if (!ship.BlueprintParts.HasPartsInCategories(Rules.RequiresCategories))
		{
			reasons |= InvalidReasons.RequiredCategoriesNotMet;
		}
		if (ship.BlueprintParts.CategorySlotsRemaining(Rules.TypeCategories) < 0)
		{
			reasons |= InvalidReasons.CategorySlotsExceeded;
		}
		if (!Rules.IsBuildable && MatchingPhysicalPart == null)
		{
			reasons |= InvalidReasons.PartNotBuildable;
		}
		GameRoot? game = ship.Game;
		if (game != null && game.Mode.IsPartLocked(Rules, _HasExistingPart(), _HasDestroyedPart(), out ITextProvider _, ship.Metadata.PlayerIndex))
		{
			reasons |= InvalidReasons.PartLocked;
		}
		InvalidReasons = reasons;
		bool _HasDestroyedPart()
		{
			return ship.DestroyedParts.GetExactPart(Rules, Location, Rotation, FlipX) != null;
		}
		bool _HasExistingPart()
		{
			return ship.Parts.GetExactPart(Rules, Location, Rotation, FlipX) != null;
		}
	}

	/// <summary>
	/// Should be called ONLY BY THE BLUEPRINT PARTS MANAGER to remove all InvalidReasons.
	/// </summary>
	void BlueprintPartsManager.IBlueprintPartMethods.ClearInvalidReasons()
	{
		InvalidReasons = InvalidReasons.None;
	}

	/// <summary>
	/// Will be called when this buff receiver receives a new buff that it didn't already have.
	/// </summary>
	/// <param name="buffType">The type of buff received.</param>
	/// <param name="buffValue">The value of the buff received.</param>
	void IBuffReceiver.OnBuffAdded(BuffType buffType, float buffValue)
	{
		if (_buffs == null)
		{
			_buffs = new Dictionary<BuffType, float>();
		}
		_buffs.Add(buffType, buffValue);
		_events.Get<Action<BuffType, float>>(E_BUFF_ADDED)?.Invoke(buffType, buffValue);
	}

	/// <summary>
	/// Will be called when the value of a buff that this buff receiver already had has been changed.
	/// </summary>
	void IBuffReceiver.OnBuffUpdated(BuffType buffType, float buffValue)
	{
		_buffs[buffType] = buffValue;
		_events.Get<Action<BuffType, float>>(E_BUFF_UPDATED)?.Invoke(buffType, buffValue);
	}

	/// <summary>
	/// Will be called when a buff that this receiver had has been removed.
	/// </summary>
	void IBuffReceiver.OnBuffRemoved(BuffType buffType)
	{
		float value = _buffs[buffType];
		_buffs.Remove(buffType);
		_events.Get<Action<BuffType, float>>(E_BUFF_REMOVED)?.Invoke(buffType, value);
	}

	/// <summary>
	/// Will be called when a new buff provider is buffing this receiver.
	/// </summary>
	void IBuffReceiver.OnBuffProviderAdded(BuffType buffType, IBuffProvider provider)
	{
		_events.Get<Action<BuffType, IBuffProvider>>(E_BUFF_PROVIDER_ADDED)?.Invoke(buffType, provider);
	}

	/// <summary>
	/// Will be called when a buff provider is no longer buffing this receiver.
	/// </summary>
	void IBuffReceiver.OnBuffProviderRemoved(BuffType buffType, IBuffProvider provider)
	{
		_events.Get<Action<BuffType, IBuffProvider>>(E_BUFF_PROVIDER_REMOVED)?.Invoke(buffType, provider);
	}

	/// <summary>
	/// Called when this part is about to be attached to the specified ship.
	/// </summary>
	protected sealed override void OnAttaching(Ship ship, out bool processComponentModifications)
	{
		processComponentModifications = false;
		if (Rules.ReceivableBuffs != null)
		{
			foreach (BuffType buffType in Rules.ReceivableBuffs)
			{
				ship.BlueprintParts.GetBuffManager(buffType).AddBuffReceiver(this);
			}
		}
		foreach (BlueprintPartComponent bpc in _components)
		{
			((IBlueprintPartComponentMethods)bpc).OnPartAttaching(ship);
		}
	}

	/// <summary>
	/// Called when this part has been attached to a ship.
	/// </summary>
	protected sealed override void OnAttached(bool processComponentModifications)
	{
		foreach (BlueprintPartComponent bpc in _components)
		{
			((IBlueprintPartComponentMethods)bpc).OnPartAttached();
		}
	}

	/// <summary>
	/// Called when this part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnDetaching(out bool processComponentModifications)
	{
		processComponentModifications = false;
		if (Rules.ReceivableBuffs != null)
		{
			foreach (BuffType buffType in Rules.ReceivableBuffs)
			{
				Ship.BlueprintParts.GetBuffManager(buffType).RemoveBuffReceiver(this);
			}
		}
		foreach (BlueprintPartComponent bpc in _components)
		{
			((IBlueprintPartComponentMethods)bpc).OnPartDetaching();
		}
	}

	/// <summary>
	/// Called when this part has been detached from the specified ship.
	/// </summary>
	protected sealed override void OnDetached(Ship ship, bool processComponentModifications)
	{
		foreach (BlueprintPartComponent bpc in _components)
		{
			((IBlueprintPartComponentMethods)bpc).OnPartDetached(ship);
		}
	}

	/// <summary>
	/// Returns whether the ship has a door at the specified cell and travel direction.
	/// </summary>
	protected override bool ShipHasDoorAt(IntVector2 cell, TravelDirection dir)
	{
		return Ship.BlueprintDoors.HasDoorAt(cell, dir);
	}
}
