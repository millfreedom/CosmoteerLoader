using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Holds resources which can be used by other sub-components.
/// </summary>
internal class ResourceStorage : BaseResourceStorage
{
	private Time _readyDelayedSince = Time.MinValue;

	/// <summary>
	/// Gets the rules for this resource storage.
	/// </summary>
	public new ResourceStorageRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<ResourceStorageRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets the amount of resources that are currently stored in this part.
	/// The value will be clamped between 0 and its maximum resources.
	/// This value may only be modified by the ship's owner.
	/// </summary>
	[Serialize(Optional = true)]
	public override int Resources
	{
		get;
		set
		{
			value = Mathx.Clamp(value, 0, Rules.MaxResources);
			if (value != field)
			{
				int oldResources = field;
				field = value;
				if (field > oldResources)
				{
					_readyDelayedSince = Sim?.LogicalTime ?? Time.MinValue;
				}
				OnResourcesChanged();
				Ship?.Resources.UpdateStoredResourceTotal(ResourceType, value - oldResources);
			}
		}
	}

	/// <summary>
	/// Gets the maximum amount of resources that this storage can hold.
	/// </summary>
	public override int MaxResources => Rules.MaxResources;

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Gets the amount of resources that are currently ready to use.
	/// </summary>
	public override int ResourcesReadyToUse
	{
		get
		{
			if (!(Sim.LogicalTime >= _readyDelayedSince + Rules.DelayBeforeReadyToUse))
			{
				return 0;
			}
			return Resources;
		}
	}

	/// <summary>
	/// Invoked when the maximum amount of storable resources in this component has changed.
	/// </summary>
	public override event EventHandler<EventArgs>? MaxResourcesChanged
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Creates a new resource storage part component.
	/// </summary>
	public ResourceStorage(ResourceStorageRules rules)
		: base(rules)
	{
		Resources = rules.StartingResources;
	}

	/// <summary>
	/// Generates the integrity hash for this PartComponent.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		Resources.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Adds the specified amount of resource to this resource storage.
	/// Specify a negative number to remove resource.
	/// </summary>
	public override void AddResources(int amount)
	{
		Resources += amount;
	}

	/// <summary>
	/// Initializes the resources to its initial maximum capacity.
	/// </summary>
	public void InitializeToMax()
	{
		int maxResources = Rules.InitToMaxResources ?? Rules.MaxResources;
		Resources = (Rules.IgnoreResourcesForInitToMax ? maxResources : Mathx.Max(maxResources, Resources));
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached2()
	{
		Ship.Resources.UpdateStoredResourceTotal(ResourceType, Resources);
		Ship.Resources.UpdateExplicitCapacityTotal(ResourceType, MaxResources);
		Ship.Resources.UpdateImplicitCapacityTotal(ResourceType, MaxResources);
		if (Rules.DrainOnFtlJump)
		{
			Ship.BeforeFtlJump += OnBeforeFtlJump;
		}
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching2()
	{
		Ship.Resources.UpdateStoredResourceTotal(ResourceType, -Resources);
		Ship.Resources.UpdateExplicitCapacityTotal(ResourceType, -MaxResources);
		Ship.Resources.UpdateImplicitCapacityTotal(ResourceType, -MaxResources);
		if (Rules.DrainOnFtlJump)
		{
			Ship.BeforeFtlJump -= OnBeforeFtlJump;
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		part.Destroying += OnDestroying;
		if (Rules.DoResourceResponseEffects)
		{
			part.PartHit += OnPartHit;
			part.StatusInfoPopulated += OnStatusChanged;
			part.StatusInfoValueChanged += OnStatusChanged;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		part.Destroying -= OnDestroying;
		if (Rules.DoResourceResponseEffects)
		{
			part.PartHit -= OnPartHit;
			part.StatusInfoPopulated -= OnStatusChanged;
			part.StatusInfoValueChanged -= OnStatusChanged;
		}
		if (Rules.DropResourcesWhenRemoved && Resources > 0 && Ship != null && Sim != null)
		{
			RotRect worldRect = Ship.DetTransformShapeToWorld((Rect)part.Rect);
			Halfling.Geometry.Vector2 vel = Ship.Physics.Body?.GetLinearVelocityFromWorldPoint(worldRect.Center) ?? default(System.Numerics.Vector2);
			Sim.Nuggets.DropNuggets(ResourceType, Resources, worldRect, NuggetDropSource.Storage, 1f, destroyed: false, Ship.IsHumanPlayerShip, Ship, vel);
		}
	}

	/// <summary>
	/// Called when this part to which this storage is attached is destroyed.
	/// </summary>
	private void OnDestroying(object? sender, EventArgs e)
	{
		bool destroyed;
		if (HasResources)
		{
			int remainingResources = Resources;
			destroyed = !Part.Flags.HasFlag(PartFlags.Salvaged);
			if (Rules.DropResourcesWhenDestroyed)
			{
				remainingResources -= _DropResources();
			}
			TryDoResourceDeathEffects(destroyed, remainingResources);
		}
		int _DropResources()
		{
			RotRect worldRect = Ship.DetTransformShapeToWorld((Rect)Part.Rect);
			Halfling.Geometry.Vector2 vel = Ship.Physics.Body.GetLinearVelocityFromWorldPoint(worldRect.Center);
			bool isPlayer = (Part.Flags & PartFlags.BuiltByPlayer) != 0 || (Game?.Mode.IsHumanPlayerIndex(Ship.Metadata.PlayerIndex) ?? false);
			return Sim.Nuggets.DropNuggets(ResourceType, Resources, worldRect, NuggetDropSource.Storage, Part.SalvageFraction, destroyed, isPlayer, Ship, vel);
		}
	}

	private void OnPartHit(object? sender, PartHitArgs args)
	{
		TryDoResourceHitResponseEffects(args);
	}

	private void OnStatusChanged(object? sender, StatusLocationEventArgs args)
	{
		TryDoResourceStatusResponseEffects(args);
	}

	/// <summary>
	/// Called right before the ship makes an FTL jump.
	/// </summary>
	private void OnBeforeFtlJump(object? sender, EventArgs e)
	{
		Resources = 0;
	}
}
