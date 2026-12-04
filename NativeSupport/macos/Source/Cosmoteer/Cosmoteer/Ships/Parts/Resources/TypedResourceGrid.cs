using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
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
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Holds a grid of resource stacks of a single type.
/// </summary>
internal class TypedResourceGrid : BaseResourceStorage, IEnumerable<TypedResourceGrid.ResourceTile>, IEnumerable, ICompositeResourceStorageContainer, IManagedResourceComponent, ITypedResourceComponent, IPartComponent<Part>
{
	/// <summary>
	/// Represents a single stack of resources in the grid.
	/// </summary>
	public class ResourceTile : IResourceSource, IResourceSink, IResourceTileMembers, IGameObjectToolTip, ISpatialResourceStorage, ISpatialResourceStorageContainer, ISimpleResourceStorage, ITypedResourceComponent
	{
		private readonly int _rot;

		private readonly bool _isDisabled;

		private ManagedShipQuad? _quad;

		private bool _isRegistered;

		/// <summary>
		/// Gets the TypedResourceGrid that contains this tile.
		/// </summary>
		public TypedResourceGrid Grid { get; }

		/// <summary>
		/// Gets or sets the amount of resources in the stack.
		/// </summary>
		public int Resources
		{
			get;
			set
			{
				value = Mathx.Clamp(value, 0, MaxResources);
				if (value == field)
				{
					return;
				}
				int delta = value - field;
				Grid._total += delta;
				Grid.Ship?.Resources.UpdateStoredResourceTotal(Grid.ResourceType, delta);
				field = value;
				if (Grid.SourcesRegistered())
				{
					Grid.UpdateGenerationTile();
					if (value > 0 || ((IResourceSource)this).IsGeneratingResources)
					{
						((IResourceTileMembers)this).RegisterSource();
					}
					else
					{
						((IResourceTileMembers)this).UnregisterSource();
					}
				}
				UpdateSprite();
				Grid.OnResourcesChanged();
				ResourcesChanged?.Invoke(this, EventArgs.Empty);
			}
		}

		/// <summary>
		/// Gets whether this tile has any resources in it.
		/// </summary>
		public bool HasResources => Resources > 0;

		/// <summary>
		/// Gets the maximum amount of resources that can be stored in this tile.
		/// </summary>
		public int MaxResources
		{
			get
			{
				if (!_isDisabled)
				{
					return Grid.ResourceTypeRules.MaxStackSize;
				}
				return 0;
			}
		}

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

		bool ISimpleResourceStorage.IsDrainable => ((ISimpleResourceStorage)Grid).IsDrainable;

		float ISimpleResourceStorage.DrainResistance => ((ISimpleResourceStorage)Grid).DrainResistance;

		ID<ResourceRules> ISimpleResourceStorage.ResourceType => Grid.ResourceType;

		ID<ResourceRules>? ITypedResourceComponent.PreferredResourceType
		{
			get
			{
				if (MaxResources <= 0)
				{
					return null;
				}
				return Grid.ResourceType;
			}
		}

		Rect? ISpatialResourceStorageContainer.UIRect => Rect;

		/// <summary>
		/// Gets the type of resource supplied by this source.
		/// This is expected to not change during the lifetime of this source.
		/// </summary>
		ID<ResourceRules> IResourceSource.ResourceType => Grid.ResourceType;

		/// <summary>
		/// Gets the priority at which resources are supplied by this source.
		/// Resources can only be supplied from this source to a resource sink of greater priority.
		/// </summary>
		int IResourceSource.SortPriority => ((IResourceSource)Grid).SortPriority;

		/// <summary>
		/// Gets the maximum amount of resources that can be picked up from this storage.
		/// </summary>
		int IResourceSource.MaxPickUp => ((IResourceSource)Grid).MaxPickUp;

		/// <summary>
		/// Gets the rate at which resources can be picked up by crew, in number of resources per second.
		/// </summary>
		float? IResourceSource.PickUpRate => ((IResourceSource)Grid).PickUpRate;

		/// <summary>
		/// Gets whether this resource source is currently allowed to supply resources.
		/// This may be true even if there are no resources in stock.
		/// </summary>
		bool IResourceSource.SuppliesResources => ((IResourceSource)Grid).SuppliesResources;

		/// <summary>
		/// Gets whether this resource source is currently generating an indefinite amount of additional resources.
		/// </summary>
		bool IResourceSource.IsGeneratingResources
		{
			get
			{
				if (Grid._expectedGenerationTile == this)
				{
					return ((IResourceSource)Grid).IsGeneratingResources;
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
				if (Grid._expectedGenerationTile != this)
				{
					return 0f;
				}
				return ((IResourceSource)Grid).ExpectedResourceGenerationRate;
			}
		}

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
		ID<ResourceRules> IResourceSink.ResourceType => Grid.ResourceType;

		/// <summary>
		/// Gets the minimum amount of remaining capacity needed before this sink is resupplied.
		/// </summary>
		int IResourceSink.ResupplyThreshold => Grid.Consumer?.Rules.ResupplyThreshold ?? 1;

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
		/// Gets whether jobs delivering to this sink should be able to override exclusive crew assignment.
		/// </summary>
		bool IResourceSink.OverrideExclusiveCrewAssignment => Grid.Consumer?.Rules.OverrideExclusiveCrewAssignment ?? false;

		/// <summary>
		/// Gets the text to display on the tool-tip.
		/// </summary>
		ITextProvider IGameObjectToolTip.ToolTipText
		{
			get
			{
				if (Resources != 1)
				{
					return Grid.ResourceTypeRules.PluralNameKey ?? Grid.ResourceTypeRules.NameKey;
				}
				return Grid.ResourceTypeRules.NameKey;
			}
		}

		/// <summary>
		/// Gets the world-relative rectangle next to which the tool-tip should be displayed.
		/// </summary>
		RotRect IGameObjectToolTip.WorldRect => Grid.Ship.TransformShapeToWorld((RotRect)Rect);

		/// <summary>
		/// Gets whether this game object should display a tool-tip.
		/// </summary>
		bool IGameObjectToolTip.IsValid => Grid.Game != null;

		/// <summary>
		/// Invoked when the amount of resources in this tile has changed.
		/// </summary>
		public event EventHandler<EventArgs>? ResourcesChanged;

		/// <summary>
		/// Creates a new ResourceTile.
		/// </summary>
		public ResourceTile(TypedResourceGrid trg, IntVector2 gridCell, bool isDisabled)
		{
			Grid = trg;
			GridCell = gridCell;
			_rot = (trg.Rules.RandomSpriteRotation ? App.Rand.Int32(0, 3) : 0);
			_isDisabled = isDisabled;
		}

		/// <summary>
		/// Returns the net number of resources currently anticipated to be delivered to (positive) or removed from (negative) this tile.
		/// </summary>
		public int GetAnticipatedDelta(MPValueType valueType)
		{
			return Grid.Ship.Resources.GetAnticipatedDelivery(this, valueType) - Grid.Ship.Resources.GetAnticipatedPickUp(this, valueType);
		}

		void ISimpleResourceStorage.AddResources(int amount)
		{
			Resources += amount;
		}

		bool ISpatialResourceStorageContainer.TryGetStorageAt(Vector2 shipPoint, [NotNullWhen(true)] out ISpatialResourceStorage? storage)
		{
			storage = this;
			return Rect.Contains(in shipPoint);
		}

		/// <summary>
		/// Should be called when the TypedResourceGrid's part is attached to a ship.
		/// </summary>
		void IResourceTileMembers.OnPartAttached()
		{
			Part part = Grid.Part;
			ShipCell = part.Rules.GetShipRelativeCell(GridCell + Grid.Rules.GridRect.Location, part.Location, part.Rotation, part.FlipX);
			Rect = GetRect(Grid, GridCell);
			Center = Rect.Center;
			_quad = new ManagedShipQuad(Grid.Ship.Renderer.GetLayerQuads(Grid.Rules.Layer), null, 0, flipU: false, Center, Vector2.Zero, (Direction)((float)Grid.ShipAngle + (float)_rot * ((float)Math.PI / 2f)), Grid.Ship.WorldUniformScale, Color.White, Grid.Ship.Rules.RenderLayers[Grid.Rules.Layer].Inflate, 1f, part.Sim?.Clock);
			UpdateSprite();
		}

		/// <summary>
		/// Should be called when the TypedResourceGrid's part is about to be detached from a ship.
		/// </summary>
		void IResourceTileMembers.OnPartDetaching()
		{
			_quad.Sprite = null;
			_quad = null;
		}

		/// <summary>
		/// Registers this tile as a resource source with the ship.
		/// </summary>
		void IResourceTileMembers.RegisterSource()
		{
			if (!_isRegistered)
			{
				Grid.Ship.Resources.RegisterSource(this);
				_isRegistered = true;
			}
		}

		/// <summary>
		/// Unregisters this tile as a resource source with the ship.
		/// </summary>
		void IResourceTileMembers.UnregisterSource()
		{
			if (_isRegistered)
			{
				Grid.Ship.Resources.UnregisterSource(this);
				_isRegistered = false;
			}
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
			notDropped -= Grid.Sim.Nuggets.DropNuggets(Grid.ResourceType, Resources, worldRect, NuggetDropSource.Storage, Grid.Part.SalvageFraction, destroyed, isPlayer, Grid.Ship, vel);
			if (destroyed && Grid.Rules.DoResourceDeathEffects)
			{
				ResourceRules rr = Grid.ResourceTypeRules;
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
			ResourceRules resourceRules = Grid.ResourceTypeRules;
			ResourceRules.HitResponseRules response;
			if (Grid.Part?.Ship != null && HasResources)
			{
				response = resourceRules.HitResponse;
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
			ResourceRules resourceRules = Grid.ResourceTypeRules;
			if (Grid.Part?.Ship != null && HasResources)
			{
				ResourceRules.StatusResponseRules response = resourceRules.StatusResponse;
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
				Resources = 0;
			}
		}

		/// <summary>
		/// Returns the destination to which crew should go to pick up resources from this source.
		/// </summary>
		Destination IResourceSource.GetPickUpDestination()
		{
			return new Destination(Grid.Part, Center);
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
			if (playSound)
			{
				Grid.PlayOneShotMediaEffects(Grid.ResourceTypeRules.StackPickupMediaEffects);
			}
			int amount = Grid.GiveResources(this, crew, dt, maxToGive, playSound);
			Resources -= amount;
			return amount;
		}

		/// <summary>
		/// Attempts to remove the specified number of resources from this source.
		/// </summary>
		/// <returns>The actual number of resources removed.</returns>
		int IResourceSource.SubtractResources(int amount)
		{
			amount = Mathx.Min(Resources, amount);
			Resources -= amount;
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
			return ((IResourceSource)Grid).HasTargets(Grid.ResourceType);
		}

		/// <summary>
		/// Gets the amount of resource capacity remaining in this sink, assuming it will be storing the specified type of resource.
		/// </summary>
		int IResourceSink.GetRemainingCapacity(ID<ResourceRules> resourceType, bool allowPreferredTypeMismatch)
		{
			if (Grid.ResourceType == resourceType)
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
			return new Destination(Grid.Part, Center);
		}

		/// <summary>
		/// Gets the priority with which crews of the specified role should deliver to this sink,
		/// or null if they should not deliver to this sink.
		/// </summary>
		int? IResourceSink.GetBaseRolePriority(Role? role, ID<ResourceRules> resourceType)
		{
			return ((IResourceSink)Grid).GetBaseRolePriority(role, resourceType);
		}

		/// <summary>
		/// Gets the priority at which resources are consumed by this sink.
		/// Resources can only be supplied to this source from a resource source of lesser priority.
		/// This is expected to not change during the lifetime of this sink.
		/// </summary>
		int IResourceSink.GetSortPriority(bool externalDelivery, MPValueType valueType)
		{
			return ((IResourceSink)Grid).GetSortPriority(externalDelivery, valueType);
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
				if (playSound && resourcesToReceive > 0)
				{
					Grid.PlayOneShotMediaEffects(Grid.ResourceTypeRules.StackReceiveMediaEffects);
					Grid.PlayOneShotMediaEffects(Grid.Rules.ReceiveResourceMediaEffects);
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
			return ((IResourceSink)Grid).IsTargeted(resourceType);
		}

		/// <summary>
		/// Returns whether this sink is being targeted by the specified source.
		/// </summary>
		bool IResourceSink.IsTargetedBy(IResourceSource source)
		{
			return ((IResourceSink)Grid).IsTargetedBy(source);
		}

		/// <summary>
		/// Returns whether this sink is targeting as a source the specified source as a sink.
		/// </summary>
		bool IResourceSink.IsReverseTargeting(IResourceSource source)
		{
			return ((IResourceSink)Grid).IsReverseTargeting(source);
		}

		/// <summary>
		/// Returns all of the suppliers that are currently targeting this sink.
		/// </summary>
		IEnumerable<Part> IResourceSink.GetTargeters()
		{
			return Grid.Consumer?.GetSupplierTargets() ?? Enumerable.Empty<Part>();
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
				ResourceRules rr = Grid.ResourceTypeRules;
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
		private static Rect GetRect(TypedResourceGrid trg, IntVector2 gridLoc)
		{
			float tl = Mathx.UnclampedInverseLerp(0f, trg.Rules.GridRect.Width, gridLoc.X);
			float tr = Mathx.UnclampedInverseLerp(0f, trg.Rules.GridRect.Width, gridLoc.X + 1);
			float tt = Mathx.UnclampedInverseLerp(0f, trg.Rules.GridRect.Height, gridLoc.Y);
			float tb = Mathx.UnclampedInverseLerp(0f, trg.Rules.GridRect.Height, gridLoc.Y + 1);
			Rect rect = trg.Rules.SpriteInset.ShrinkRect(trg.Rules.GridRect);
			float l = Mathx.UnclampedLerp(rect.Left, rect.Right, tl);
			float r = Mathx.UnclampedLerp(rect.Left, rect.Right, tr);
			float t = Mathx.UnclampedLerp(rect.Top, rect.Bottom, tt);
			float b = Mathx.UnclampedLerp(rect.Top, rect.Bottom, tb);
			Rect rulesRect = Rect.FromEdges(l, t, r, b);
			Part part = trg.Part;
			return part.Rules.GetShipRelativeRect(rulesRect, part.Location, part.Rotation, part.FlipX);
		}
	}

	/// <summary>
	/// Contains members of ResourceTile that should only be called by TypedResourceGrid.
	/// </summary>
	private interface IResourceTileMembers
	{
		/// <summary>
		/// Should be called when the TypedResourceGrid's part is attached to a ship.
		/// </summary>
		void OnPartAttached();

		/// <summary>
		/// Should be called when the TypedResourceGrid's part is about to be detached from a ship.
		/// </summary>
		void OnPartDetaching();

		/// <summary>
		/// Registers this tile as a resource source with the ship.
		/// </summary>
		void RegisterSource();

		/// <summary>
		/// Unregisters this tile as a resource source with the ship.
		/// </summary>
		void UnregisterSource();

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

	private static readonly ConditionalWeakTable<Ship, List<TypedResourceGrid>> s_shipTypedResourceGrids = new ConditionalWeakTable<Ship, List<TypedResourceGrid>>();

	private readonly Fast2DArray<ResourceTile> _grid;

	private int _total;

	private ResourceTile? _expectedGenerationTile;

	private Time _readyDelayedSince = Time.MinValue;

	private Rect? _gridUIRect;

	/// <summary>
	/// Gets the rules for this resource grid.
	/// </summary>
	public new TypedResourceGridRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<TypedResourceGridRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets the amount of resources in this storage.
	/// </summary>
	public override int Resources
	{
		get
		{
			return _total;
		}
		set
		{
			AddResources(value - _total);
		}
	}

	/// <summary>
	/// Gets the amount of resources currently anticipated to be stored in the near future.
	/// </summary>
	public override int AnticipatedResources
	{
		get
		{
			int total = base.AnticipatedResources;
			for (int y = 0; y < _grid.Height; y++)
			{
				for (int x = 0; x < _grid.Width; x++)
				{
					total += _grid[x, y].GetAnticipatedDelta(MPValueType.Confirmed);
				}
			}
			return total;
		}
	}

	/// <summary>
	/// Gets the maximum amount of resources that this storage can hold.
	/// </summary>
	public override int MaxResources { get; }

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

	public override Rect? UITileRect => _gridUIRect;

	IEnumerable<ISimpleResourceStorage> ICompositeResourceStorageContainer.SubStorages => this;

	bool IManagedResourceComponent.AlwaysShowPreferredType => false;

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
	/// Creates a new resource grid component.
	/// </summary>
	public TypedResourceGrid(TypedResourceGridRules rules)
		: base(rules)
	{
		_grid = new Fast2DArray<ResourceTile>(rules.GridRect.Width, rules.GridRect.Height);
		for (int y = 0; y < rules.GridRect.Height; y++)
		{
			for (int x = 0; x < rules.GridRect.Width; x++)
			{
				IntVector2 gridCell = new IntVector2(x, y);
				ResourceTile tile = new ResourceTile(this, gridCell, rules.DisableCells?.Contains(gridCell) ?? false);
				_grid[x, y] = tile;
				MaxResources += tile.MaxResources;
			}
		}
	}

	/// <summary>
	/// Reads the state of this PartComponent from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		if (!reader.TryReadFromPath<Fast2DArray<int>>("GridResources", out var gridResources))
		{
			return;
		}
		int width = Mathx.Min(gridResources.Width, _grid.Width);
		int height = Mathx.Min(gridResources.Height, _grid.Height);
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				int amount = gridResources[x, y];
				_grid[x, y].Resources = amount;
			}
		}
	}

	/// <summary>
	/// Writes the state of this PartComponent to the specified GenericSerialWriter.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		Fast2DArray<int> gridResources = new Fast2DArray<int>(_grid.Width, _grid.Height);
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				gridResources[x, y] = _grid[x, y].Resources;
			}
		}
		writer.WriteToPath("GridResources", gridResources);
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
				_grid[x, y].Resources.GetIntegrityHash(iHash);
			}
		}
	}

	/// <summary>
	/// Adds the specified amount of resources to this resource storage.
	/// Specify a negative number to remove resources.
	/// </summary>
	public override void AddResources(int amount)
	{
		int originalAmount = amount;
		if (amount > 0)
		{
			do
			{
				ResourceTile tile = GetBestAddTile();
				if (tile == null)
				{
					break;
				}
				int capacity = tile.MaxResources - tile.Resources;
				int toAdd = Mathx.Min(amount, capacity);
				tile.Resources += toAdd;
				amount -= toAdd;
			}
			while (amount > 0);
			if (amount < originalAmount)
			{
				_readyDelayedSince = Sim?.LogicalTime ?? Time.MinValue;
			}
		}
		else
		{
			if (amount >= 0)
			{
				return;
			}
			do
			{
				ResourceTile tile2 = GetBestRemoveTile();
				if (tile2 != null)
				{
					int toRemove = Mathx.Min(-amount, tile2.Resources);
					tile2.Resources -= toRemove;
					amount += toRemove;
					continue;
				}
				break;
			}
			while (amount < 0);
		}
	}

	/// <summary>
	/// Initializes the resources to its initial maximum capacity.
	/// </summary>
	public void InitializeToMax()
	{
		Resources = Mathx.Max(Rules.InitToMaxResources ?? MaxResources, Resources);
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

	public override bool TryGetStorageAt(Vector2 shipPoint, [NotNullWhen(true)] out ISpatialResourceStorage? storage)
	{
		return (storage = GetTileUnderShipPoint(shipPoint)) != null;
	}

	/// <summary>
	/// Returns all of the TypedResourceGrid components that are attached to the specified ship.
	/// </summary>
	public static IEnumerable<TypedResourceGrid> GetAllOnShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipTypedResourceGrids.TryGetValue(ship, out List<TypedResourceGrid> list))
		{
			return list;
		}
		return Enumerable.Empty<TypedResourceGrid>();
	}

	/// <summary>
	/// Returns the best tile to which resources should be added, or null if all tiles are full.
	/// </summary>
	private ResourceTile? GetBestAddTile()
	{
		ResourceTile bestTile = null;
		int bestResources = int.MaxValue;
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ResourceTile tile = _grid[x, y];
				if (tile.Resources < bestResources && tile.Resources < tile.MaxResources)
				{
					bestTile = tile;
					bestResources = tile.Resources;
				}
			}
		}
		return bestTile;
	}

	/// <summary>
	/// Returns the best tile from which resources should be removed, or null if all tiles are empty.
	/// </summary>
	private ResourceTile? GetBestRemoveTile()
	{
		ResourceTile bestTile = null;
		int bestResources = int.MinValue;
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ResourceTile tile = _grid[x, y];
				if (tile.Resources > bestResources && tile.HasResources)
				{
					bestTile = tile;
					bestResources = tile.Resources;
				}
			}
		}
		return bestTile;
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached2()
	{
		List<TypedResourceGrid> list = s_shipTypedResourceGrids.GetValue(Ship, (Ship _) => new List<TypedResourceGrid>());
		list.Add(this);
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((IResourceTileMembers)_grid[x, y]).OnPartAttached();
			}
		}
		_gridUIRect = _GetGridUIRect();
		Ship.Resources.UpdateStoredResourceTotal(ResourceType, Resources);
		Ship.Resources.UpdateExplicitCapacityTotal(ResourceType, MaxResources);
		Ship.Resources.UpdateImplicitCapacityTotal(ResourceType, MaxResources);
		if (Rules.DrainOnFtlJump)
		{
			Ship.BeforeFtlJump += OnBeforeFtlJump;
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
			return rect.Value.Inflate(0.5f - GameApp.Rules.Game.GameGui.Resources.TypedStorageGridInset);
		}
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching2()
	{
		if (Rules.DrainOnFtlJump)
		{
			Ship.BeforeFtlJump -= OnBeforeFtlJump;
		}
		Ship.Resources.UpdateStoredResourceTotal(ResourceType, -Resources);
		Ship.Resources.UpdateExplicitCapacityTotal(ResourceType, -MaxResources);
		Ship.Resources.UpdateImplicitCapacityTotal(ResourceType, -MaxResources);
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((IResourceTileMembers)_grid[x, y]).OnPartDetaching();
			}
		}
		_gridUIRect = null;
		if (!s_shipTypedResourceGrids.TryGetValue(Ship, out List<TypedResourceGrid> list) || !list.Remove(this))
		{
			throw new InvalidOperationException("Was not associated with ship.");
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
	}

	/// <summary>
	/// Registers this storage's IResourceSource implementation(s) with the ship's ResourceManager.
	/// If not overridden, simply registers the BaseResourceStorage object itself.
	/// </summary>
	protected override void RegisterSourcesImpl()
	{
		UpdateGenerationTile();
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				ResourceTile tile = _grid[x, y];
				if (tile.HasResources || ((IResourceSource)tile).IsGeneratingResources)
				{
					((IResourceTileMembers)tile).RegisterSource();
				}
			}
		}
	}

	/// <summary>
	/// Unregisters this storage's IResourceSource implementation(s) with the ship's ResourceManager.
	/// If not overridden, simply unregisters the BaseResourceStorage object itself.
	/// </summary>
	protected override void UnregisterSourcesImpl()
	{
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				((IResourceTileMembers)_grid[x, y]).UnregisterSource();
			}
		}
		_expectedGenerationTile = null;
	}

	/// <summary>
	/// Updates the tile into which resources are expected to be generated.
	/// </summary>
	private void UpdateGenerationTile()
	{
		ResourceTile newTile = (((IResourceSource)this).IsGeneratingResources ? GetBestAddTile() : null);
		if (newTile != _expectedGenerationTile)
		{
			ResourceTile expectedGenerationTile = _expectedGenerationTile;
			if (expectedGenerationTile != null && expectedGenerationTile.Resources == 0)
			{
				((IResourceTileMembers)_expectedGenerationTile).UnregisterSource();
			}
			_expectedGenerationTile = newTile;
			((IResourceTileMembers)_expectedGenerationTile)?.RegisterSource();
		}
	}

	/// <summary>
	/// Called right before the ship makes an FTL jump.
	/// </summary>
	private void OnBeforeFtlJump(object? sender, EventArgs e)
	{
		Resources = 0;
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
	/// Calculates the total number of resources by adding together each grid tile.
	/// </summary>
	private int GetTotalResources()
	{
		int total = 0;
		for (int y = 0; y < _grid.Height; y++)
		{
			for (int x = 0; x < _grid.Width; x++)
			{
				total += _grid[x, y].Resources;
			}
		}
		return total;
	}

	/// <summary>
	/// Validates that the _total field matches the total in all the tiles.
	/// </summary>
	[Conditional("DEBUG")]
	private void ValidateTotal()
	{
		int total = GetTotalResources();
	}
}
