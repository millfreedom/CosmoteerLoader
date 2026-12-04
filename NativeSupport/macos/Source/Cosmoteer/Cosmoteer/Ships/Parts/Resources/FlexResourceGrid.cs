using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Pathing;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Performance;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// A part sub-component that stores a grid of resource stacks that each can be any type.
/// </summary>
internal class FlexResourceGrid : BaseResourceConsumer, IEnumerable<FlexResourceGrid.ResourceTile>, IEnumerable, IManagedResourceComponent, ITypedResourceComponent, IPartComponent<Part>, ISpatialResourceStorageContainer, ICompositeResourceStorageContainer
{
	/// <summary>
	/// Represents a single stack of resources in the grid.
	/// </summary>
	public class ResourceTile : IResourceTileMembers, IResourceSource, IResourceSink, IGameObjectToolTip, ISpatialResourceStorage, ISpatialResourceStorageContainer, ISimpleResourceStorage, ITypedResourceComponent
	{
		private readonly int _rot;

		private ManagedShipQuad? _quad;

		private bool _isSourceRegistered;

		private bool _isSinkRegistered;

		private MPValue<(ID<ResourceRules> Type, int Quantity)> _anticipatedDelivery;

		private bool _sticky;

		/// <summary>
		/// Gets the FlexResourceGrid that contains this tile.
		/// </summary>
		public FlexResourceGrid Grid { get; }

		/// <summary>
		/// Gets the number of resources stored in this stack.
		/// </summary>
		public int Resources { get; private set; }

		/// <summary>
		/// Gets whether this tile has any resources in it.
		/// </summary>
		[MemberNotNullWhen(true, new string[] { "ResourceType", "ResourceTypeRules" })]
		public bool HasResources
		{
			[MemberNotNullWhen(true, new string[] { "ResourceType", "ResourceTypeRules" })]
			get
			{
				return Resources > 0;
			}
		}

		/// <summary>
		/// Gets the type of resources stored in this stack, or null if it is not storing any resources.
		/// </summary>
		public ID<ResourceRules>? ResourceType
		{
			get;
			private set
			{
				if (value != field)
				{
					UpdateCapacityTotal(-1);
					field = value;
					UpdateCapacityTotal(1);
				}
			}
		}

		/// <summary>
		/// Gets the rules for the type of resources stored in this stack, or null if it is not storing any resources.
		/// </summary>
		public ResourceRules? ResourceTypeRules
		{
			get
			{
				ID<ResourceRules>? resourceType = ResourceType;
				if (resourceType.HasValue)
				{
					ID<ResourceRules> t = resourceType.GetValueOrDefault();
					return t.GetResourceRules();
				}
				return null;
			}
		}

		/// <summary>
		/// Gets or sets the type of resource that is preferred to be stored in this tile.
		/// </summary>
		public MPValue<ID<ResourceRules>?> PreferredResourceType
		{
			get;
			set
			{
				field.Displayed = value.Displayed;
				if (value.Confirmed != field.Confirmed)
				{
					UpdateCapacityTotal(-1);
					field.Confirmed = value.Confirmed;
					UpdateCapacityTotal(1);
					_sticky = false;
				}
			}
		}

		ID<ResourceRules>? ITypedResourceComponent.PreferredResourceType => PreferredResourceType.Displayed;

		/// <summary>
		/// Gets the grid-relative cell coordinate of this resource tile.
		/// </summary>
		public IntVector2 GridCell { get; }

		/// <summary>
		/// Gets the ship-relative cell coordinate of this resource tile.
		/// </summary>
		public IntVector2 ShipCell { get; private set; }

		/// <summary>
		/// Gets the ship-relative center of this resource tile.
		/// </summary>
		public Vector2 Center { get; private set; }

		/// <summary>
		/// Gets the ship-relative rect occupied by this resource tile.
		/// </summary>
		public Rect Rect { get; private set; }

		Rect? ISpatialResourceStorageContainer.UIRect => Rect;

		ID<ResourceRules> ISimpleResourceStorage.ResourceType => ResourceType ?? ResourceRules.Stackable;

		/// <summary>
		/// Gets or sets the amount of resources in this storage.
		/// </summary>
		int ISimpleResourceStorage.Resources
		{
			get
			{
				return Resources;
			}
			set
			{
				SetResources(value, ResourceType.GetValueOrDefault());
			}
		}

		/// <summary>
		/// Gets the maximum amount of resources that this storage can hold.
		/// </summary>
		int ISimpleResourceStorage.MaxResources => ResourceTypeRules?.MaxStackSize ?? 0;

		/// <summary>
		/// Gets whether this storage can be drained by resource drain effects.
		/// </summary>
		bool ISimpleResourceStorage.IsDrainable => Grid.Rules.IsDrainable;

		float ISimpleResourceStorage.DrainResistance => Grid.Rules.DrainResistance.GetValue(Grid.Part, 1f);

		/// <summary>
		/// Gets the type of resource supplied by this source.
		/// This is expected to not change during the lifetime of this source.
		/// </summary>
		ID<ResourceRules> IResourceSource.ResourceType => ResourceType.GetValueOrDefault();

		/// <summary>
		/// Gets whether this resource source is currently allowed to supply resources.
		/// This may be true even if there are no resources in stock.
		/// </summary>
		public bool SuppliesResources => Grid.IsOperational;

		/// <summary>
		/// Gets the priority at which resources are supplied by this source.
		/// Resources can only be supplied from this source to a resource sink of greater priority.
		/// </summary>
		int IResourceSource.SortPriority => GetSortPriority(externalDelivery: false, MPValueType.Confirmed);

		/// <summary>
		/// Gets the SimRoot that contains this source, or null if it is not in a simulation.
		/// </summary>
		SimRoot? IResourceSource.Sim => Grid.Sim;

		/// <summary>
		/// Gets the ship that owns this source, or null if it is not owned by a source.
		/// </summary>
		Ship? IResourceSource.Ship => Grid.Ship;

		/// <summary>
		/// Gets the part that owns this source, or null if it is not owned by a source.
		/// </summary>
		Part? IResourceSource.Part => Grid.Part;

		/// <summary>
		/// Gets the rectangular tile area from which resources can be picked up, or null if there is no such area.
		/// </summary>
		IntRect? IResourceSource.TileRect => new IntRect(ShipCell, in IntVector2.One);

		/// <summary>
		/// Gets the ContiguousPathSets of which this source is a member, or null if it is not possible to ever belong to a path set.
		/// </summary>
		IEnumerable<ContiguousPathSet> IResourceSource.ContiguousPathSets
		{
			get
			{
				if (Grid.Part.ContiguousPathSets == null)
				{
					yield break;
				}
				foreach (var (set, r) in Grid.Part.ContiguousPathSets)
				{
					if (r.Contains(ShipCell))
					{
						yield return set;
					}
				}
			}
		}

		/// <summary>
		/// Gets whether crew can pickup resources from this source from the outside of its ship.
		/// </summary>
		bool IResourceSource.AllowExternalPickup => Grid.Rules.AllowExternalPickupAndDelivery;

		/// <summary>
		/// Gets the type of resource consumed by this sink.
		/// </summary>
		ID<ResourceRules> IResourceSink.ResourceType => ResourceType ?? GetRequestedDeliveryType(MPValueType.Confirmed) ?? PreferredResourceType.Confirmed ?? ResourceRules.Stackable;

		/// <summary>
		/// Gets the SimRoot that contains this sink, or null if it is not in a simulation.
		/// </summary>
		SimRoot? IResourceSink.Sim => Grid.Sim;

		/// <summary>
		/// Gets the ship that owns this sink, or null if it is not owned by a sink.
		/// </summary>
		Ship? IResourceSink.Ship => Grid.Ship;

		/// <summary>
		/// Gets the part that owns this sink, or null if it is not owned by a sink.
		/// </summary>
		Part? IResourceSink.Part => Grid.Part;

		/// <summary>
		/// Gets the rectangular tile area to which resources can be delivered, or null if there is no such area.
		/// </summary>
		IntRect? IResourceSink.TileRect => new IntRect(ShipCell, in IntVector2.One);

		/// <summary>
		/// Gets whether crew can deliver resources to this sink from the outside of its ship.
		/// </summary>
		bool IResourceSink.AllowExternalDelivery => Grid.Rules.AllowExternalPickupAndDelivery;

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
		RotRect IGameObjectToolTip.WorldRect => Grid.Ship.TransformShapeToWorld((RotRect)Rect);

		/// <summary>
		/// Gets whether this game object should display a tool-tip.
		/// </summary>
		bool IGameObjectToolTip.IsValid
		{
			get
			{
				if (Grid.Game != null)
				{
					return ResourceType.HasValue;
				}
				return false;
			}
		}

		/// <summary>
		/// Invoked when the amount of resources in this tile has changed.
		/// </summary>
		public event EventHandler<EventArgs>? ResourcesChanged;

		/// <summary>
		/// Creates a new ResourceTile.
		/// </summary>
		public ResourceTile(FlexResourceGrid frg, IntVector2 gridCell)
		{
			Grid = frg;
			GridCell = gridCell;
			_rot = (frg.Rules.RandomSpriteRotation ? App.Rand.Int32(0, 3) : 0);
		}

		/// <summary>
		/// Sets the quantity and type of resources in this tile.
		/// </summary>
		public void SetResources(int quantity, ID<ResourceRules> type)
		{
			if (quantity <= 0)
			{
				ClearResources();
				return;
			}
			if (HasResources)
			{
				ID<ResourceRules> value = type;
				ID<ResourceRules>? resourceType = ResourceType;
				if (value != resourceType)
				{
					ClearResources();
				}
			}
			ResourceRules rr = type.GetResourceRules();
			quantity = Mathx.Clamp(quantity, 0, rr.MaxStackSize);
			if (quantity == Resources)
			{
				ID<ResourceRules> value = type;
				ID<ResourceRules>? resourceType = ResourceType;
				if (!(value != resourceType))
				{
					return;
				}
			}
			Grid.UpdateTotalQuantity(type, quantity - Resources);
			Resources = quantity;
			ResourceType = type;
			if (Grid.IsOperational)
			{
				RegisterSource();
				if (Resources < rr.MaxStackSize)
				{
					RegisterSink();
				}
				else
				{
					UnregisterSink();
				}
			}
			UpdateSprite();
			ResourcesChanged?.Invoke(this, EventArgs.Empty);
		}

		/// <summary>
		/// Removes all resources from this tile, allowing it to again hold resources of any quantity.
		/// </summary>
		public void ClearResources()
		{
			if (HasResources)
			{
				if (Grid.IsOperational)
				{
					UnregisterSource();
				}
				Grid.UpdateTotalQuantity(ResourceType.Value, -Resources);
				Resources = 0;
				ResourceType = null;
				_sticky = false;
				if (Grid.IsOperational)
				{
					RegisterSink();
				}
				UpdateSprite();
				ResourcesChanged?.Invoke(this, EventArgs.Empty);
			}
		}

		/// <summary>
		/// Returns the net number of resources currently anticipated to be delivered to (positive) or removed from (negative) this tile.
		/// </summary>
		public int GetAnticipatedDelta(MPValueType valueType)
		{
			return Grid.Ship.Resources.GetAnticipatedDelivery(this, valueType) - Grid.Ship.Resources.GetAnticipatedPickUp(this, valueType);
		}

		bool ISpatialResourceStorageContainer.TryGetStorageAt(Vector2 shipPoint, [NotNullWhen(true)] out ISpatialResourceStorage? storage)
		{
			storage = this;
			return Rect.Contains(in shipPoint);
		}

		/// <summary>
		/// Adds the specified amount of resources to this resource storage.
		/// Specify a negative number to remove resource.
		/// </summary>
		void ISimpleResourceStorage.AddResources(int amount)
		{
			SetResources(Resources + amount, ResourceType.Value);
		}

		/// <summary>
		/// Should be called when the FlexResourceGrid's part is attached to a ship.
		/// </summary>
		void IResourceTileMembers.OnPartAttached()
		{
			Part part = Grid.Part;
			ShipCell = part.Rules.GetShipRelativeCell(GridCell + Grid.Rules.GridRect.Location, part.Location, part.Rotation, part.FlipX);
			Rect = GetRect(Grid, GridCell);
			Center = Rect.Center;
			UpdateCapacityTotal(1);
			if (Grid.Ship.Metadata.FlexResourceGridTypes.TryGetValue(ShipCell, out ID<ResourceRules> rt))
			{
				PreferredResourceType = new MPValue<ID<ResourceRules>?>(rt);
			}
			else
			{
				Grid.Ship.Metadata.SetFlexResourceGridType(ShipCell, PreferredResourceType.Confirmed);
			}
			_quad = new ManagedShipQuad(Grid.Ship.Renderer.GetLayerQuads(Grid.Rules.Layer), null, 0, flipU: false, Center, Vector2.Zero, (Direction)((float)Grid.ShipAngle + (float)_rot * ((float)Math.PI / 2f)), Grid.Ship.WorldUniformScale, Color.White, Grid.Ship.Rules.RenderLayers[Grid.Rules.Layer].Inflate, 1f, part.Sim?.Clock);
			UpdateSprite();
		}

		/// <summary>
		/// Should be called when the FlexResourceGrid's part is about to be detached from a ship.
		/// </summary>
		void IResourceTileMembers.OnPartDetaching()
		{
			UpdateCapacityTotal(-1);
			_quad.Sprite = null;
			_quad = null;
		}

		/// <summary>
		/// Should be called when the FlexResourceGrid becomes operational.
		/// </summary>
		void IResourceTileMembers.OnOperational()
		{
			if (HasResources)
			{
				RegisterSource();
			}
			ResourceRules rr = ResourceTypeRules;
			if (rr == null || Resources < rr.MaxStackSize)
			{
				RegisterSink();
			}
		}

		/// <summary>
		/// Should be called when the FlexResourceGrid becomes non-operational.
		/// </summary>
		void IResourceTileMembers.OnNonOperational()
		{
			UnregisterSource();
			UnregisterSink();
		}

		/// <summary>
		/// Should be called when the part is about to be destroyed.
		/// </summary>
		void IResourceTileMembers.OnDestroying()
		{
			if (!HasResources)
			{
				return;
			}
			int notDropped = Resources;
			bool destroyed = (Grid.Part.Flags & PartFlags.Salvaged) == 0;
			RotRect worldRect = Grid.Ship.DetTransformShapeToWorld(Rect);
			Vector2 vel = Grid.Ship.Physics.Body.GetLinearVelocityFromWorldPoint(worldRect.Center);
			bool isPlayer = (Grid.Part.Flags & PartFlags.BuiltByPlayer) != 0 || (Grid.Game?.Mode.IsHumanPlayerIndex(Grid.Ship.Metadata.PlayerIndex) ?? false);
			notDropped -= Grid.Sim.Nuggets.DropNuggets(ResourceType.Value, Resources, worldRect, NuggetDropSource.Storage, Grid.Part.SalvageFraction, destroyed, isPlayer, Grid.Ship, vel);
			if (destroyed && Grid.Rules.DoResourceDeathEffects)
			{
				ResourceRules rr = ResourceTypeRules;
				if (rr.DeathHitEffects != null || rr.DeathMediaEffects != null)
				{
					float effectScale = (float)notDropped / (float)rr.MaxStackSize;
					Vector2 locOffset = (Vector2)ShipCell + Vector2.Half - Grid.ShipLocation;
					Grid.DoHitEffects(rr.DeathHitEffects, effectScale, locOffset);
					Grid.PlayOneShotMediaEffects(rr.DeathMediaEffects, effectScale, anchored: false, parentToShip: false, locOffset);
				}
			}
		}

		void IResourceTileMembers.OnPartHit(PartHitArgs args)
		{
			ResourceRules resourceRules = ResourceTypeRules;
			ResourceRules.HitResponseRules response;
			if (Grid.Part?.Ship != null && HasResources)
			{
				response = resourceRules?.HitResponse;
				if (response != null && _ShouldRespond())
				{
					DoResponseEffects(response, resourceRules.MaxStackSize);
				}
			}
			bool _ShouldRespond()
			{
				if (response.CanRespondTo(ShipCell, args, out var chance))
				{
					return Grid.Ship.Rand.Single() < chance;
				}
				return false;
			}
		}

		void IResourceTileMembers.OnStatusChanged(StatusLocationEventArgs args)
		{
			ResourceRules resourceRules = ResourceTypeRules;
			if (Grid.Part?.Ship != null && HasResources)
			{
				ResourceRules.StatusResponseRules response = resourceRules?.StatusResponse;
				if (response != null && response.CanRespondTo(args))
				{
					DoResponseEffects(response, resourceRules.MaxStackSize);
				}
			}
		}

		private void DoResponseEffects(ResourceRules.BaseResponseRules response, int resourceEffectScaleDenominator)
		{
			Vector2 locOffset = (Vector2)ShipCell + Vector2.Half - Grid.ShipLocation;
			float effectScale = (float)Resources / (float)resourceEffectScaleDenominator;
			if (response.HitEffects != null)
			{
				Grid.DoHitEffects(response.HitEffects, effectScale, locOffset);
			}
			if (response.MediaEffects != null)
			{
				Grid.PlayOneShotMediaEffects(response.MediaEffects, effectScale, anchored: false, parentToShip: false, locOffset);
			}
			if (response.RemoveOnResponse)
			{
				ClearResources();
			}
		}

		/// <summary>
		/// Adds or subtracts the current capacity of this tile from the ship's resource manager.
		/// </summary>
		private void UpdateCapacityTotal(int sign)
		{
			if (Grid.Ship != null)
			{
				ID<ResourceRules>? implicitType = ResourceType ?? GetRequestedDeliveryType(MPValueType.Confirmed) ?? PreferredResourceType.Confirmed;
				if (implicitType.HasValue)
				{
					ID<ResourceRules> cp = implicitType.GetValueOrDefault();
					Grid.Ship.Resources.UpdateImplicitCapacityTotal(cp, cp.GetResourceRules().MaxStackSize * sign);
				}
				else
				{
					Grid.Ship.Resources.UpdateImplicitCapacityTotal(null, sign);
				}
				ID<ResourceRules>? confirmed = PreferredResourceType.Confirmed;
				if (confirmed.HasValue)
				{
					ID<ResourceRules> cp2 = confirmed.GetValueOrDefault();
					Grid.Ship.Resources.UpdateExplicitCapacityTotal(cp2, cp2.GetResourceRules().MaxStackSize * sign);
				}
				else
				{
					Grid.Ship.Resources.UpdateExplicitCapacityTotal(null, sign);
				}
			}
		}

		/// <summary>
		/// Returns the destination to which crew should go to pick up resources from this source.
		/// </summary>
		Destination IResourceSource.GetPickUpDestination()
		{
			return GetDestination();
		}

		/// <summary>
		/// Returns the location from which to start searching outward for crew.
		/// </summary>
		Destination IResourceSource.GetCrewSearchOrigin()
		{
			return new Destination(Grid.Part, (Vector2)ShipCell + Vector2.Half);
		}

		/// <summary>
		/// Attempts to give resources to the specified crew.
		/// </summary>
		/// <returns>The amount of resources that were given.</returns>
		int IResourceSource.GiveResources(CrewSoul crew, float dt, int maxToGive, bool playSound)
		{
			if (HasResources)
			{
				if (playSound)
				{
					Grid.PlayOneShotMediaEffects(ResourceTypeRules.StackPickupMediaEffects);
				}
				ID<ResourceRules> type = ResourceType.Value;
				ResourceRules rr = ResourceTypeRules;
				int curResources = crew.CarriedResource.QuantityOfType(type);
				int carryCapacity = rr.MaxPerNugget - curResources;
				int resourcesToGive = Mathx.Min(carryCapacity, Mathx.Min(Resources, maxToGive));
				SetResources(Resources - resourcesToGive, type);
				crew.CarriedResource = crew.CarriedResource.AddOrReplace(resourcesToGive, type);
				return resourcesToGive;
			}
			return 0;
		}

		/// <summary>
		/// Attempts to remove the specified number of resources from this source.
		/// </summary>
		/// <returns>The actual number of resources removed.</returns>
		int IResourceSource.SubtractResources(int amount)
		{
			amount = Mathx.Min(Resources, amount);
			SetResources(Resources - amount, ResourceType.GetValueOrDefault());
			return amount;
		}

		/// <summary>
		/// Returns whether this source is within sight of any of the specified team's ships.
		/// </summary>
		bool IResourceSource.IsWithinSightOfTeam(int team)
		{
			return Grid.Part.IsWithinSightOfTeam(team);
		}

		/// <summary>
		/// Returns whether this source is targeting any sinks.
		/// </summary>
		bool IResourceSource.HasTargets(ID<ResourceRules> resourceType)
		{
			ID<ResourceRules>? confirmed = PreferredResourceType.Confirmed;
			if (confirmed.HasValue)
			{
				ID<ResourceRules> preferredType = confirmed.GetValueOrDefault();
				confirmed = ResourceType;
				if (confirmed.HasValue)
				{
					ID<ResourceRules> storedType = confirmed.GetValueOrDefault();
					if (preferredType != storedType)
					{
						return false;
					}
				}
			}
			return BaseResourceConsumer.DoesSupplierHaveTarget(Grid.Part, resourceType);
		}

		/// <summary>
		/// Increases or decreases the number and type of resources that are anticipated to be delivered to this sink.
		/// </summary>
		void IResourceSink.UpdateAnticipatedDelivery(ID<ResourceRules> resourceType, MPValue<int> delta)
		{
			UpdateCapacityTotal(-1);
			_Update(ref _anticipatedDelivery.Displayed, delta.Displayed);
			_Update(ref _anticipatedDelivery.Confirmed, delta.Confirmed);
			UpdateCapacityTotal(1);
			void _Update(ref (ID<ResourceRules> Type, int Quantity) cur, int d)
			{
				if (d != 0)
				{
					if (cur.Quantity > 0)
					{
						cur.Quantity += d;
						if (cur.Quantity <= 0)
						{
							cur.Type = default;
						}
					}
					else
					{
						cur.Type = resourceType;
						cur.Quantity = d;
					}
				}
			}
		}

		/// <summary>
		/// Gets either the displayed or confirmed resource type of this sink.
		/// </summary>
		ID<ResourceRules> IResourceSink.GetResourceType(MPValueType valueType)
		{
			return ResourceType ?? GetRequestedDeliveryType(valueType) ?? PreferredResourceType.GetValue(valueType).GetValueOrDefault();
		}

		/// <summary>
		/// Gets either the displayed or confirmed type of resource that can be manually given to this sink by the player.
		/// </summary>
		ID<ResourceRules>? IResourceSink.GetManualReceivableResourceType(MPValueType valueType)
		{
			return ResourceType ?? GetRequestedDeliveryType(valueType).GetValueOrDefault();
		}

		/// <summary>
		/// Gets either the displayed or confirmed priority at which resources are consumed by this sink.
		/// </summary>
		int IResourceSink.GetSortPriority(bool externalDelivery, MPValueType valueType)
		{
			return GetSortPriority(externalDelivery, valueType);
		}

		/// <summary>
		/// Gets the amount of resource capacity remaining in this sink, assuming it will be storing the specified type of resource.
		/// </summary>
		int IResourceSink.GetRemainingCapacity(ID<ResourceRules> resourceType, bool allowPreferredTypeMismatch)
		{
			if (!allowPreferredTypeMismatch && !ResourceType.HasValue && PreferredResourceType.Confirmed.HasValue && PreferredResourceType.Confirmed != resourceType)
			{
				return 0;
			}
			if (!ResourceType.HasValue || ResourceType == resourceType)
			{
				return resourceType.GetResourceRules().MaxStackSize - Resources;
			}
			return 0;
		}

		/// <summary>
		/// Returns the destination to which crew should go to deliver resources to this sink.
		/// </summary>
		Destination IResourceSink.GetDeliveryDestination(CrewSoul? crew, Destination? pickupDest)
		{
			return GetDestination();
		}

		/// <summary>
		/// Gets the priority with which crews of the specified role should deliver to this sink,
		/// or null if they should not deliver to this sink.
		/// </summary>
		int? IResourceSink.GetBaseRolePriority(Role? role, ID<ResourceRules> resourceType)
		{
			if (role == null || !role.Priorities.TryGetValue(Grid.Rules.PriorityKeys[resourceType], out var p))
			{
				p = resourceType.GetResourceRules().FlexGridDefaultPriority;
			}
			if (p > 0)
			{
				if (!PreferredResourceType.Confirmed.HasValue)
				{
					p *= -10000000;
					p += (Resources + _anticipatedDelivery.Confirmed.Quantity) * 10000;
				}
				if (!Grid.IsOperational)
				{
					p -= 100000000;
				}
				return p;
			}
			return null;
		}

		/// <summary>
		/// Attempts to receive the specified type and amount of resources.
		/// </summary>
		/// <returns>The amount of resources received from the crew.</returns>
		int IResourceSink.ReceiveResources(ID<ResourceRules> resourceType, int amount, bool isCrewDelivery, bool sticky, bool playSound)
		{
			int capacity = resourceType.GetResourceRules().MaxStackSize - Resources;
			if (capacity > 0 && amount > 0)
			{
				int resourcesToReceive = Mathx.Min(capacity, amount);
				SetResources(Resources + resourcesToReceive, resourceType);
				_sticky |= sticky;
				if (playSound && resourcesToReceive > 0)
				{
					Grid.PlayOneShotMediaEffects(ResourceTypeRules.StackReceiveMediaEffects);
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
			ID<ResourceRules>? preferredType = PreferredResourceType.Confirmed;
			if (!preferredType.HasValue || preferredType == (ID<ResourceRules>?)resourceType)
			{
				return Grid.HasTarget(resourceType);
			}
			return false;
		}

		/// <summary>
		/// Returns whether this sink is being targeted by the specified source.
		/// </summary>
		bool IResourceSink.IsTargetedBy(IResourceSource source)
		{
			Part sourcePart = source.Part;
			if (sourcePart != null)
			{
				return Grid.IsTargetingSupplier(sourcePart);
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
				return BaseResourceConsumer.IsSupplierTargetingPart(Grid.Part, sourcePart);
			}
			return false;
		}

		/// <summary>
		/// Returns all of the suppliers that are currently targeting this sink.
		/// </summary>
		IEnumerable<Part> IResourceSink.GetTargeters()
		{
			return Grid.GetSupplierTargets();
		}

		/// <summary>
		/// Registers this resource tile as a resource source with the ship's resource manager.
		/// </summary>
		private void RegisterSource()
		{
			if (!_isSourceRegistered)
			{
				Grid.Ship.Resources.RegisterSource(this);
				_isSourceRegistered = true;
			}
		}

		/// <summary>
		/// Unregisters this resource tile as a resource source with the ship's resource manager.
		/// </summary>
		private void UnregisterSource()
		{
			if (_isSourceRegistered)
			{
				Grid.Ship.Resources.UnregisterSource(this);
				_isSourceRegistered = false;
			}
		}

		/// <summary>
		/// Registers this resource tile as a resource sink with the ship's resource manager.
		/// </summary>
		private void RegisterSink()
		{
			if (!_isSinkRegistered)
			{
				Grid.Ship.Resources.RegisterSink(this);
				_isSinkRegistered = true;
			}
		}

		/// <summary>
		/// Unregisters this resource tile as a resource sink with the ship's resource manager.
		/// </summary>
		private void UnregisterSink()
		{
			if (_isSinkRegistered)
			{
				Grid.Ship.Resources.UnregisterSink(this);
				_isSinkRegistered = false;
			}
		}

		/// <summary>
		/// Updates the sprite for this tile based on its current resource level.
		/// </summary>
		private void UpdateSprite()
		{
			if (_quad == null)
			{
				return;
			}
			if (HasResources)
			{
				ResourceRules rr = ResourceTypeRules;
				AtlasSprite[] sprites = rr.StackSprites;
				if (sprites != null && sprites.Length > 0)
				{
					int index = Mathx.Min((Resources - 1) / rr.ResourcesPerStackSprite, sprites.Length - 1);
					_quad.Sprite = sprites[index];
				}
				else
				{
					_quad.Sprite = null;
				}
			}
			else
			{
				_quad.Sprite = null;
			}
		}

		/// <summary>
		/// Returns the ship-relative rect for this tile.
		/// </summary>
		private static Rect GetRect(FlexResourceGrid frg, IntVector2 gridLoc)
		{
			float tl = Mathx.UnclampedInverseLerp(0f, frg.Rules.GridRect.Width, gridLoc.X);
			float tr = Mathx.UnclampedInverseLerp(0f, frg.Rules.GridRect.Width, gridLoc.X + 1);
			float tt = Mathx.UnclampedInverseLerp(0f, frg.Rules.GridRect.Height, gridLoc.Y);
			float tb = Mathx.UnclampedInverseLerp(0f, frg.Rules.GridRect.Height, gridLoc.Y + 1);
			Rect rect = frg.Rules.SpriteInset.ShrinkRect(frg.Rules.GridRect);
			float l = Mathx.UnclampedLerp(rect.Left, rect.Right, tl);
			float r = Mathx.UnclampedLerp(rect.Left, rect.Right, tr);
			float t = Mathx.UnclampedLerp(rect.Top, rect.Bottom, tt);
			float b = Mathx.UnclampedLerp(rect.Top, rect.Bottom, tb);
			Rect rulesRect = Rect.FromEdges(l, t, r, b);
			Part part = frg.Part;
			return part.Rules.GetShipRelativeRect(rulesRect, part.Location, part.Rotation, part.FlipX);
		}

		/// <summary>
		/// Returns the destination to which crew should go to pick up and deliver resources.
		/// </summary>
		private Destination GetDestination()
		{
			return new Destination(Grid.Part, Center);
		}

		/// <summary>
		/// Gets the sort priority at which resources and produced and consumed by this sink.
		/// </summary>
		private int GetSortPriority(bool externalDelivery, MPValueType valueType)
		{
			ID<ResourceRules>? value = PreferredResourceType.GetValue(valueType);
			int ret;
			if (!value.HasValue)
			{
				if (ResourceType.HasValue)
				{
					ret = (_sticky ? 196608 : ((Resources + _anticipatedDelivery.Confirmed.Quantity > 0) ? (131072 + Resources + _anticipatedDelivery.Confirmed.Quantity) : 0));
				}
				else
				{
					ret = ((_anticipatedDelivery.Confirmed.Quantity > 0) ? (131072 + _anticipatedDelivery.Confirmed.Quantity) : 0);
				}
			}
			else
			{
				ID<ResourceRules> prt = value.GetValueOrDefault();
				value = ResourceType;
				if (value.HasValue)
				{
					ID<ResourceRules> rt = value.GetValueOrDefault();
					if (rt != prt)
					{
						ret = -1310720;
						goto IL_00e6;
					}
				}
				ret = 196608;
			}
			goto IL_00e6;
			IL_00e6:
			if (externalDelivery && Grid.Rules.AllowExternalPickupAndDelivery)
			{
				ret += 655360;
			}
			return ret;
		}

		/// <summary>
		/// Returns either the confirmed or displayed requested resource delivery type to this tile, or null if no delivery is requested.
		/// </summary>
		private ID<ResourceRules>? GetRequestedDeliveryType(MPValueType valueType)
		{
			(ID<ResourceRules>, int) value = _anticipatedDelivery.GetValue(valueType);
			if (value.Item2 <= 0)
			{
				return null;
			}
			return value.Item1;
		}
	}

	/// <summary>
	/// Contains members of ResourceTile that should only be called by FlexResourceGrid.
	/// </summary>
	private interface IResourceTileMembers
	{
		/// <summary>
		/// Should be called when the FlexResourceGrid's part is attached to a ship.
		/// </summary>
		void OnPartAttached();

		/// <summary>
		/// Should be called when the FlexResourceGrid's part is about to be detached from a ship.
		/// </summary>
		void OnPartDetaching();

		/// <summary>
		/// Should be called when the FlexResourceGrid becomes operational.
		/// </summary>
		void OnOperational();

		/// <summary>
		/// Should be called when the FlexResourceGrid becomes non-operational.
		/// </summary>
		void OnNonOperational();

		/// <summary>
		/// Should be called when the part is about to be destroyed.
		/// </summary>
		void OnDestroying();

		/// <summary>
		/// Should be called when the part has been hit.
		/// </summary>
		void OnPartHit(PartHitArgs args);

		/// <summary>
		/// Should be called when a status on the part has been added or changed.
		/// </summary>
		void OnStatusChanged(StatusLocationEventArgs args);
	}

	/// <summary>
	/// Contains that information of a ResourceTile that should be serialized.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class TileSerialState
	{
		[Serialize]
		public int Resources;

		[Serialize]
		public ID<ResourceRules> ResourceType;

		[Serialize(Optional = true)]
		public ID<ResourceRules>? PreferredResourceType;

		/// <summary>
		/// Creates a TileSerialState for the specified tile.
		/// </summary>
		public TileSerialState(ResourceTile tile)
		{
			Resources = tile.Resources;
			ResourceType = tile.ResourceType.GetValueOrDefault();
			PreferredResourceType = tile.PreferredResourceType.Confirmed;
		}

		/// <summary>
		/// Reads a TileSerialState from the specified reader.
		/// </summary>
		[GenericConstructor]
		protected TileSerialState(GenericSerialReader reader)
		{
			reader.ReflectiveRead(this);
			if (!GameApp.Rules.TryGetResourceRules(ResourceType, out ResourceRules rules))
			{
				Resources = 0;
				ResourceType = default;
			}
			ID<ResourceRules>? preferredResourceType = PreferredResourceType;
			if (preferredResourceType.HasValue)
			{
				ID<ResourceRules> prt = preferredResourceType.GetValueOrDefault();
				if (!GameApp.Rules.TryGetResourceRules(prt, out rules))
				{
					PreferredResourceType = null;
				}
			}
		}

		/// <summary>
		/// Applies this TileSerialState to the specified tile.
		/// </summary>
		/// <param name="tile"></param>
		public void Apply(ResourceTile tile)
		{
			tile.SetResources(Resources, ResourceType);
			tile.PreferredResourceType = new MPValue<ID<ResourceRules>?>(PreferredResourceType);
		}
	}

	private static readonly ConditionalWeakTable<Part, List<FlexResourceGrid>> s_partFlexResourceGrids = new ConditionalWeakTable<Part, List<FlexResourceGrid>>();

	private static readonly ConditionalWeakTable<Ship, List<FlexResourceGrid>> s_shipFlexResourceGrids = new ConditionalWeakTable<Ship, List<FlexResourceGrid>>();

	private readonly Fast2DArray<ResourceTile> _grid;

	private readonly Dictionary<ID<ResourceRules>, int> _totals = new Dictionary<ID<ResourceRules>, int>();

	/// <summary>
	/// Gets the rules for this FlexResourceGrid.
	/// </summary>
	public new FlexResourceGridRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<FlexResourceGridRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the type of resource consumed.
	/// </summary>
	public override ID<ResourceRules> ResourceType => ResourceRules.Stackable;

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Gets the rules-relative width of the resource grid.
	/// </summary>
	public int GridWidth => _grid.Width;

	/// <summary>
	/// Ges the rules-relative height of the resource grid.
	/// </summary>
	public int GridHeight => _grid.Height;

	/// <summary>
	/// Gets the ResourceTile object corresponding to the specified rules-relative resource grid cell.
	/// </summary>
	public ResourceTile this[int x, int y] => _grid[x, y];

	/// <summary>
	/// Gets the ResourceTile object corresponding to the specified rules-relative resource grid cell.
	/// </summary>
	public ResourceTile this[IntVector2 cell] => _grid[cell];

	public Rect? UIRect { get; private set; }

	ID<ResourceRules>? ITypedResourceComponent.ResourceType => ResourceType;

	bool IManagedResourceComponent.IsManualResourceSupplier => true;

	bool? IManagedResourceComponent.IsAutomaticSupplyEnabled => null;

	bool IManagedResourceComponent.IsWrapperStorage => false;

	IEnumerable<ISimpleResourceStorage> ICompositeResourceStorageContainer.SubStorages => this;

	ResourceTypeFlexibility IManagedResourceComponent.ResourceFlexibility => ResourceTypeFlexibility.ContainsFlexible;

	bool IManagedResourceComponent.AlwaysShowPreferredType => false;

	ID<ResourceRules>? ITypedResourceComponent.PreferredResourceType => ResourceType;

	/// <summary>
	/// Creates a new FlexResourceGrid.
	/// </summary>
	public FlexResourceGrid(FlexResourceGridRules rules)
		: base(rules)
	{
		_grid = new Fast2DArray<ResourceTile>(rules.GridRect.Width, rules.GridRect.Height);
		for (int y = 0; y < rules.GridRect.Height; y++)
		{
			for (int x = 0; x < rules.GridRect.Width; x++)
			{
				_grid[x, y] = new ResourceTile(this, new IntVector2(x, y));
			}
		}
	}

	/// <summary>
	/// Reads the state of this PartComponent from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		if (!reader.TryReadFromPath<Fast2DArray<TileSerialState>>("Grid", out var gridResources))
		{
			return;
		}
		int width = Mathx.Min(gridResources.Width, _grid.Width);
		int height = Mathx.Min(gridResources.Height, _grid.Height);
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				gridResources[x, y].Apply(_grid[x, y]);
			}
		}
	}

	/// <summary>
	/// Writes the state of this PartComponent to the specified GenericSerialWriter.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		Fast2DArray<TileSerialState> gridResources = new Fast2DArray<TileSerialState>(_grid.Width, _grid.Height);
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				gridResources[x, y] = new TileSerialState(_grid[x, y]);
			}
		}
		writer.WriteToPath("Grid", gridResources);
	}

	/// <summary>
	/// Generates the integrity hash for this PartComponent.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		_grid.Width.GetIntegrityHash(iHash);
		_grid.Height.GetIntegrityHash(iHash);
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ResourceTile tile = _grid[x, y];
				tile.Resources.GetIntegrityHash(iHash);
				ID<ResourceRules>? resourceType = tile.ResourceType;
				if (resourceType.HasValue)
				{
					resourceType.GetValueOrDefault().GetIntegrityHash(iHash);
				}
				else
				{
					0.GetIntegrityHash(iHash);
				}
			}
		}
	}

	/// <summary>
	/// Returns the total amount of the specified type of resource across all tiles of this grid.
	/// </summary>
	public int GetTotalQuantity(ID<ResourceRules> resourceType)
	{
		_totals.TryGetValue(resourceType, out var total);
		return total;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the resource tiles in this grid.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the resource tiles in this grid.
	/// </summary>
	public IEnumerator<ResourceTile> GetEnumerator()
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				yield return _grid[x, y];
			}
		}
	}

	/// <summary>
	/// Returns the resource tile matching the specified ship-relative cell, or null if there is no such tile.
	/// </summary>
	public ResourceTile? GetShipCellTile(IntVector2 shipCell)
	{
		IntVector2 gridCell = Part.Rules.GetRulesRelativeCell(shipCell, Part.Location, Part.Rotation, Part.FlipX) - Rules.GridRect.Location;
		if (gridCell.X >= 0 && gridCell.X < _grid.Width && gridCell.Y >= 0 && gridCell.Y < _grid.Height)
		{
			return _grid[gridCell];
		}
		return null;
	}

	/// <summary>
	/// Returns the tile that is underneath the specified ship-relative point, or null if there is no tile under that point.
	/// </summary>
	public ResourceTile? GetTileUnderShipPoint(Vector2 shipPoint)
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ResourceTile tile = _grid[x, y];
				if (tile.Rect.Contains(in shipPoint))
				{
					return tile;
				}
			}
		}
		return null;
	}

	/// <summary>
	/// Returns whether any of the tiles in this grid can store the specified resource type according to their preferred resource types (if any).
	/// Tiles without any preferred resource type can store all stackable resource types. What the tiles currently hold is ignored.
	/// </summary>
	public bool HasTileThatCanStore(ID<ResourceRules> resourceType)
	{
		bool isStackable = resourceType == ResourceRules.Stackable || (GameApp.Rules.TryGetResourceRules(resourceType, out ResourceRules rr) && rr.IsStackable);
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ID<ResourceRules>? preferredType = _grid[x, y].PreferredResourceType.Confirmed;
				if (preferredType == (ID<ResourceRules>?)resourceType || (!preferredType.HasValue & isStackable))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Initializes the resources to its initial maximum capacity.
	/// </summary>
	public void InitializeToMax()
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ResourceTile tile = _grid[x, y];
				ID<ResourceRules>? confirmed = tile.PreferredResourceType.Confirmed;
				if (confirmed.HasValue)
				{
					ID<ResourceRules> prt = confirmed.GetValueOrDefault();
					tile.SetResources(prt.GetResourceRules().MaxStackSize, prt);
				}
			}
		}
	}

	bool ISpatialResourceStorageContainer.TryGetStorageAt(Vector2 shipPoint, [NotNullWhen(true)] out ISpatialResourceStorage? storage)
	{
		return (storage = GetTileUnderShipPoint(shipPoint)) != null;
	}

	/// <summary>
	/// Returns all of the FlexResourceGrid components that are attached to the specified part.
	/// </summary>
	public static IEnumerable<FlexResourceGrid> GetAllOnPart(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partFlexResourceGrids.TryGetValue(part, out List<FlexResourceGrid> list))
		{
			return list;
		}
		return Enumerable.Empty<FlexResourceGrid>();
	}

	/// <summary>
	/// Returns all of the FlexResourceGrid components that are attached to the specified ship.
	/// </summary>
	public static IEnumerable<FlexResourceGrid> GetAllOnShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipFlexResourceGrids.TryGetValue(ship, out List<FlexResourceGrid> list))
		{
			return list;
		}
		return Enumerable.Empty<FlexResourceGrid>();
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		List<FlexResourceGrid> list = s_partFlexResourceGrids.GetValue(part, (Part _) => new List<FlexResourceGrid>());
		list.Add(this);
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
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		part.Destroying -= OnDestroying;
		if (Rules.DoResourceResponseEffects)
		{
			part.PartHit -= OnPartHit;
			part.StatusInfoPopulated -= OnStatusChanged;
			part.StatusInfoValueChanged -= OnStatusChanged;
		}
		if (!s_partFlexResourceGrids.TryGetValue(part, out List<FlexResourceGrid> list) || !list.Remove(this))
		{
			throw new InvalidOperationException("Was not associated with part.");
		}
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached2()
	{
		List<FlexResourceGrid> list = s_shipFlexResourceGrids.GetValue(Ship, (Ship _) => new List<FlexResourceGrid>());
		list.Add(this);
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((IResourceTileMembers)_grid[x, y]).OnPartAttached();
			}
		}
		UIRect = _GetGridUIRect();
		Ship.ResourceStorages.Register(this);
		foreach (var (resourceType, total) in _totals)
		{
			Ship.Resources.UpdateStoredResourceTotal(resourceType, total);
		}
		Rect _GetGridUIRect()
		{
			Rect? rect = null;
			for (int i = 0; i < GridHeight; i++)
			{
				for (int j = 0; j < GridWidth; j++)
				{
					Rect r = new Rect(_grid[j, i].Center, in Vector2.Zero);
					rect = ((!rect.HasValue) ? new Rect?(r) : new Rect?(Rect.BoundRects(in r, rect.GetValueOrDefault())));
				}
			}
			return rect.Value.Inflate(0.5f - GameApp.Rules.Game.GameGui.Resources.FlexStorageGridInset);
		}
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching2()
	{
		foreach (var (resourceType, total) in _totals)
		{
			Ship.Resources.UpdateStoredResourceTotal(resourceType, -total);
		}
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((IResourceTileMembers)_grid[x, y]).OnPartDetaching();
			}
		}
		UIRect = null;
		Ship.ResourceStorages.Deregister(this);
		if (!s_shipFlexResourceGrids.TryGetValue(Ship, out List<FlexResourceGrid> list) || !list.Remove(this))
		{
			throw new InvalidOperationException("Was not associated with ship.");
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((IResourceTileMembers)_grid[x, y]).OnOperational();
			}
		}
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((IResourceTileMembers)_grid[x, y]).OnNonOperational();
			}
		}
	}

	/// <summary>
	/// Called when the part is about to be destroyed.
	/// </summary>
	private void OnDestroying(object? sender, EventArgs e)
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((IResourceTileMembers)_grid[x, y]).OnDestroying();
			}
		}
	}

	private void OnPartHit(object? sender, PartHitArgs args)
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((IResourceTileMembers)_grid[x, y]).OnPartHit(args);
			}
		}
	}

	private void OnStatusChanged(object? sender, StatusLocationEventArgs args)
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((IResourceTileMembers)_grid[x, y]).OnStatusChanged(args);
			}
		}
	}

	/// <summary>
	/// Updates the total quantity of the specified type of resource.
	/// </summary>
	private void UpdateTotalQuantity(ID<ResourceRules> resourceType, int delta)
	{
		_totals.TryGetValue(resourceType, out var total);
		total += delta;
		if (total > 0)
		{
			_totals[resourceType] = total;
		}
		else
		{
			_totals.Remove(resourceType);
		}
		Ship?.Resources.UpdateStoredResourceTotal(resourceType, delta);
	}
}
