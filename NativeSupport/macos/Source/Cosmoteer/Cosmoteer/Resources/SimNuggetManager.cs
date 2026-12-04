using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Resources;

/// <summary>
/// Manages all the resource nuggets in a game simulation.
/// </summary>
internal class SimNuggetManager : SimComponent, IReadOnlyCollection<Nugget>, IEnumerable<Nugget>, IEnumerable, Nugget.ISimNuggetManagerMembers
{
	/// <summary>
	/// Contains members of Nugget that should only be called by SimNuggetManager.
	/// </summary>
	public interface INuggetMembers
	{
		/// <summary>
		/// Gets or sets the index of this nugget within the master list of all nuggets.
		/// </summary>
		int Index { get; set; }

		/// <summary>
		/// Gets or sets the index of this nugget within its render batch.
		/// </summary>
		int BatchIndex { get; set; }

		/// <summary>
		/// Updates this nugget at a variable rate.
		/// Will only be called when it is in dynamic state.
		/// </summary>
		void UpdateDynamic(float t, float dt);

		/// <summary>
		/// Updates this nugget at a fixed rate.
		/// Will only be called when it is in dynamic state.
		/// </summary>
		void FixedUpdateDynamic(float dt);
	}

	/// <summary>
	/// Contains members of Nugget that should only be called by SimNuggetManager.
	/// </summary>
	public interface INuggetDotInfo
	{
		/// <summary>
		/// Gets or sets the index of this nugget within the master list of all nuggets.
		/// </summary>
		Vector2 Location { get; set; }

		/// <summary>
		/// Gets or sets the index of this nugget within its dot render batch.
		/// </summary>
		int DotBatchIndex { get; set; }

		/// <summary>
		/// Gets or sets if the nugget has been scanned by the player.
		/// </summary>
		bool IsScanned { get; set; }

		/// <summary>
		/// Gets or sets the rarity of this nugget within its dot render batch.
		/// </summary>
		ID<ResourceRarity> ResourceRarity { get; }
	}

	/// <summary>
	/// Stores a batch of nuggets to be rendered.
	/// </summary>
	private class NuggetRenderBatch : SimComponent, IDisposable
	{
		private readonly Rect _bounds;

		private readonly int? _isHiddenToSight;

		private readonly List<Nugget> _nuggets = new List<Nugget>();

		private readonly GraphicsList<CrewQuadCombined> _quads = new GraphicsList<CrewQuadCombined>(App.Graphics, PerformanceMode.Dynamic);

		/// <summary>
		/// Gets the number of nuggets in this batch.
		/// </summary>
		public int Count => _nuggets.Count;

		/// <summary>
		/// Creates a new NuggetRenderBatch.
		/// </summary>
		public NuggetRenderBatch(SimRoot sim, Rect bounds, int? isHiddenToSight)
			: base(sim)
		{
			_bounds = bounds;
			_isHiddenToSight = isHiddenToSight;
			RenderBucket = 3160;
			RenderLayer = 7;
		}

		/// <summary>
		/// Releases the unmanaged resources allocated by this batch.
		/// </summary>
		public void Dispose()
		{
			_quads.Dispose();
		}

		/// <summary>
		/// Adds the specified nugget to this batch.
		/// </summary>
		public void AddNugget(Nugget n)
		{
			((INuggetMembers)n).BatchIndex = _nuggets.Count;
			_nuggets.Add(n);
			ref CrewQuadCombined quad = ref _quads.RefAdd();
			n.InitializeQuad(Sim, out quad);
		}

		/// <summary>
		/// Removes the specified nugget from this batch.
		/// </summary>
		public void RemoveNugget(Nugget n)
		{
			int index = ((INuggetMembers)n).BatchIndex;
			int lastIndex = _nuggets.Count - 1;
			if (index < lastIndex)
			{
				_nuggets[index] = _nuggets[lastIndex];
				_nuggets.RemoveAt(lastIndex);
				_quads[index] = _quads[lastIndex];
				_quads.RemoveAt(lastIndex);
				((INuggetMembers)_nuggets[index]).BatchIndex = index;
			}
			else
			{
				_nuggets.RemoveAt(lastIndex);
				_quads.RemoveAt(lastIndex);
			}
			((INuggetMembers)n).BatchIndex = -1;
		}

		/// <summary>
		/// Returns a reference to the quad for the specified nugget.
		/// </summary>
		public ref CrewQuadCombined GetQuad(Nugget n, bool readOnly = false)
		{
			int index = ((INuggetMembers)n).BatchIndex;
			return ref _quads.GetRef(index, readOnly);
		}

		/// <summary>
		/// Draws this component onto the screen. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
		/// </summary>
		protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			if (!Sim.Ships.LocalPlayerSightCirclesIntersectWith(_bounds, deterministic: false, _isHiddenToSight))
			{
				return;
			}
			if (Sim.Rendering.NormalsTarget != null || Sim.Rendering.DiffuseTarget != null)
			{
				RenderTarget oldRenderTarget = App.Graphics.RenderTarget;
				if (Sim.Rendering.NormalsTarget != null)
				{
					App.Graphics.SetTexture(ShaderConstantIDs.NormalsTarget, null);
					App.Graphics.RenderTarget = Sim.Rendering.NormalsTarget;
					_Draw(GameApp.Rules.Crew.SpaceCrewNormalsAtlasMaterial);
				}
				if (Sim.Rendering.DiffuseTarget != null)
				{
					App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, null);
					App.Graphics.RenderTarget = Sim.Rendering.DiffuseTarget;
					_Draw(GameApp.Rules.Crew.SpaceCrewDiffuseAtlasMaterial);
				}
				App.Graphics.RenderTarget = oldRenderTarget;
				if (Sim.Rendering.NormalsTarget != null)
				{
					App.Graphics.SetTexture(ShaderConstantIDs.NormalsTarget, Sim.Rendering.NormalsTarget);
				}
				if (Sim.Rendering.DiffuseTarget != null)
				{
					App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, Sim.Rendering.DiffuseTarget);
				}
			}
			_Draw(GameApp.Rules.Crew.SpaceCrewAtlasMaterial);
			void _Draw(Material mat)
			{
				App.Graphics.SetToMaterial(mat);
				_quads.Draw(App.Graphics);
			}
		}

		/// <summary>
		/// Returns the world-relative bounding rect containing the renderable portions of this component.
		/// Returns null if this component should not be rendered.
		/// </summary>
		protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			return _bounds;
		}
	}

	/// <summary>
	/// Stores a batch of nuggets dots to be rendered.
	/// </summary>
	private class NuggetDotsRenderBatch : SimComponent, IDisposable
	{
		private readonly Rect _bounds;

		private readonly ID<ResourceRarity> _rarity;

		private readonly List<INuggetDotInfo> _iNuggets = new List<INuggetDotInfo>();

		private readonly GraphicsList<PivotQuad> _quads = new GraphicsList<PivotQuad>(App.Graphics, PerformanceMode.Dynamic);

		public int Count => _iNuggets.Count;

		public NuggetDotsRenderBatch(SimRoot sim, Rect bounds, ID<ResourceRarity> rarity)
			: base(sim)
		{
			_bounds = bounds;
			_rarity = rarity;
			RenderBucket = -1017 + GameApp.Rules.Nuggets.Rarities[rarity].BucketOrder;
			RenderLayer = 9;
		}

		/// <summary>
		/// Releases the unmanaged resources allocated by this batch.
		/// </summary>
		public void Dispose()
		{
			_quads.Dispose();
		}

		/// <summary>
		/// Adds the specified nugget to this batch.
		/// </summary>
		public void AddNugget(INuggetDotInfo n)
		{
			n.DotBatchIndex = _iNuggets.Count;
			_iNuggets.Add(n);
			ResourceRarityRules rarityRules = GameApp.Rules.Nuggets.Rarities[n.ResourceRarity];
			Sprite nuggetsFogDotSprite = rarityRules.FogDotSprite;
			Rect r = Rect.CenteredOn(n.Location, nuggetsFogDotSprite.Size);
			PivotQuad quad = new PivotQuad(r, r.Center, rarityRules.FogDotSprite.VertexColor, rarityRules.FogDotSprite.UVRect);
			_quads.Add(quad);
		}

		/// <summary>
		/// Removes the specified nugget from this batch.
		/// </summary>
		public void RemoveNugget(INuggetDotInfo n)
		{
			int index = n.DotBatchIndex;
			int lastIndex = _iNuggets.Count - 1;
			if (index < lastIndex)
			{
				_iNuggets[index] = _iNuggets[lastIndex];
				_iNuggets.RemoveAt(lastIndex);
				_quads[index] = _quads[lastIndex];
				_quads.RemoveAt(lastIndex);
				_iNuggets[index].DotBatchIndex = index;
			}
			else
			{
				_iNuggets.RemoveAt(lastIndex);
				_quads.RemoveAt(lastIndex);
			}
			n.DotBatchIndex = -1;
		}

		/// <summary>
		/// Returns a reference to the quad for the specified nugget.
		/// </summary>
		public ref PivotQuad GetQuad(INuggetDotInfo n, bool readOnly = false)
		{
			int index = n.DotBatchIndex;
			return ref _quads.GetRef(index, readOnly);
		}

		/// <summary>
		/// Draws this component onto the screen. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
		/// </summary>
		protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			if (Settings.NuggetsDots)
			{
				ResourceRarityRules rarityRules = GameApp.Rules.Nuggets.Rarities[_rarity];
				App.Graphics.SetToMaterial(rarityRules.FogDotSprite);
				App.Graphics.SetFloat(ShaderConstantIDs.PivotScale, Mathx.Pow(Sim.Camera.WorldUniformScale, rarityRules.FogDotSizeExponent));
				_quads.Draw(App.Graphics);
			}
		}

		/// <summary>
		/// Returns the world-relative bounding rect containing the renderable portions of this component.
		/// Returns null if this component should not be rendered.
		/// </summary>
		protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			return _bounds;
		}
	}

	private const float BATCH_CELL_SIZE = 500f;

	private const float DOTS_BATCH_CELL_SIZE = 5000f;

	private readonly SceneNode _nuggetsParent = new SceneNode("Nuggets Parent");

	private readonly List<Nugget> _nuggets = new List<Nugget>();

	private readonly List<Nugget> _dynamicNuggets = new List<Nugget>();

	private readonly Dictionary<ObjectID, Nugget> _nuggetsByID = new Dictionary<ObjectID, Nugget>();

	private readonly Dictionary<(IntVector2, int?), NuggetRenderBatch> _batches = new Dictionary<(IntVector2, int?), NuggetRenderBatch>();

	private readonly Dictionary<IntVector2, Dictionary<ID<ResourceRarity>, NuggetDotsRenderBatch>> _dotBatches = new Dictionary<IntVector2, Dictionary<ID<ResourceRarity>, NuggetDotsRenderBatch>>();

	private readonly GeoTree<Nugget, Circle> _visualNuggetTree = new GeoTree<Nugget, Circle>
	{
		BoundsInflate = 10f
	};

	private readonly Dictionary<Nugget, int> _visualNuggetTreeKeys = new Dictionary<Nugget, int>();

	private readonly GeoTree<Nugget, Vector2> _addableDotsTree = new GeoTree<Nugget, Vector2>();

	private readonly Dictionary<Nugget, int> _addableDotsTreeKeys = new Dictionary<Nugget, int>();

	private readonly Dictionary<ID<ResourceRules>, GeoTree<Nugget, Vector2>> _detNuggetTreesByType = new Dictionary<ID<ResourceRules>, GeoTree<Nugget, Vector2>>();

	private readonly Dictionary<Nugget, int> _detNuggetTreeKeys = new Dictionary<Nugget, int>();

	/// <summary>
	/// Gets the global nugget rules.
	/// </summary>
	public NuggetRules Rules => GameApp.Rules.Nuggets;

	/// <summary>
	/// For tracking if the dot feature is being used by this game mode, and if so, what team check to use for determining if dots should be rendered
	/// </summary>
	public bool IsUsingDots { get; set; }

	public int DotTeam { get; set; }

	/// <summary>
	/// Gets the number of resource nuggets in the simulation.
	/// </summary>
	public int Count => _nuggets.Count;

	/// <summary>
	/// Gets the Nugget in the game with the specified ID, or null if it doesn't exist.
	/// </summary>
	public Nugget? this[ObjectID id]
	{
		get
		{
			_nuggetsByID.TryGetValue(id, out Nugget ret);
			return ret;
		}
	}

	/// <summary>
	/// Gets the Nugget at the specified index. New nuggets are always added to the end of the list.
	/// </summary>
	public Nugget this[int i] => _nuggets[i];

	/// <summary>
	/// Invoked when a Nugget is added to the simulation.
	/// </summary>
	public event EventHandler<Nugget>? NuggetAdded;

	/// <summary>
	/// Invoked when a Nugget is removed from the simulation.
	/// </summary>
	public event EventHandler<Nugget>? NuggetRemoved;

	/// <summary>
	/// Creates a new SimNuggetManager for the specified SimRoot.
	/// </summary>
	public SimNuggetManager(SimRoot sim)
		: base(sim)
	{
		UpdateBucket = 4;
		FixedUpdateBucket = 12;
		sim.Components.Add(this);
		sim.Children.Add(_nuggetsParent);
	}

	/// <summary>
	/// Generates the integrity hash for all the resource nuggets in the game.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_nuggets.Count.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Writes the current state of the game's resource nuggets to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("Nuggets", _nuggets);
	}

	/// <summary>
	/// Reads the current state of the game's resource nuggets from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		if (!reader.TryReadFromPath<List<Nugget>>("Nuggets", out var nuggets))
		{
			return;
		}
		foreach (Nugget n in nuggets)
		{
			AddNugget(n);
		}
	}

	/// <summary>
	/// Adds the specified resource nugget to the game simulation.
	/// </summary>
	public void AddNugget(Nugget nugget)
	{
		if (nugget == null)
		{
			throw new ArgumentNullException("nugget");
		}
		if (nugget.Sim != null)
		{
			throw new InvalidOperationException("The specified nugget is already in a game simulation.");
		}
		((INuggetMembers)nugget).Index = _nuggets.Count;
		_nuggetsParent.Children.Add(nugget);
		_nuggets.Add(nugget);
		if (!nugget.IsStatic)
		{
			_dynamicNuggets.Add(nugget);
		}
		_nuggetsByID.Add(nugget.UniqueID, nugget);
		AddToRenderBatch(nugget, GetBatchCell(nugget.Location), nugget.IsHiddenToSight);
		if (IsUsingDots)
		{
			if (GameApp.Rules.Nuggets.Rarities[((INuggetDotInfo)nugget).ResourceRarity].UseFogDot)
			{
				if (((INuggetDotInfo)nugget).IsScanned)
				{
					AddToNuggetDotBatch(nugget, GetDotsBatchCell(((INuggetDotInfo)nugget).Location));
				}
				else
				{
					_addableDotsTreeKeys.Add(nugget, _addableDotsTree.AddGetKey(nugget, ((INuggetDotInfo)nugget).Location));
				}
			}
		}
		_visualNuggetTreeKeys.Add(nugget, _visualNuggetTree.AddGetKey(nugget, new Circle(nugget.Location, nugget.Rules.SelectionRadius)));
		if (!_detNuggetTreesByType.TryGetValue(nugget.ResourceType, out GeoTree<Nugget, Vector2> detTree))
		{
			_detNuggetTreesByType.Add(nugget.ResourceType, detTree = new GeoTree<Nugget, Vector2>());
		}
		_detNuggetTreeKeys.Add(nugget, detTree.AddGetKey(nugget, nugget.DetWorldLocation));
		Sim.Nebulas.RefreshNuggetHiddenInNebula(nugget);
		NuggetAdded?.Invoke(this, nugget);
	}

	/// <summary>
	/// Removes the specified resource nugget from the game simulation.
	/// </summary>
	public void RemoveNugget(Nugget nugget)
	{
		if (nugget == null)
		{
			throw new ArgumentNullException("nugget");
		}
		if (nugget.Sim != Sim)
		{
			throw new InvalidOperationException("The specified nugget is not in the game simulation.");
		}
		bool removed = _visualNuggetTreeKeys.Remove(nugget, out var visualKey);
		removed = _visualNuggetTree.Remove(visualKey);
		removed = _detNuggetTreeKeys.Remove(nugget, out var detKey);
		removed = _detNuggetTreesByType[nugget.ResourceType].Remove(detKey);
		RemoveFromRenderBatch(nugget, GetBatchCell(nugget.Location), nugget.IsHiddenToSight);
		if (IsUsingDots)
		{
			if (GameApp.Rules.Nuggets.Rarities[((INuggetDotInfo)nugget).ResourceRarity].UseFogDot)
			{
				if (((INuggetDotInfo)nugget).IsScanned)
				{
					RemoveFromNuggetDotBatch(nugget, GetDotsBatchCell(((INuggetDotInfo)nugget).Location));
				}
				else
				{
					removed = _addableDotsTreeKeys.Remove(nugget, out var detDotKey);
					removed = _addableDotsTree.Remove(detDotKey);
				}
			}
		}
		_nuggetsByID.Remove(nugget.UniqueID);
		int index = ((INuggetMembers)nugget).Index;
		if (index < _nuggets.Count - 1)
		{
			int lastIndex = _nuggets.Count - 1;
			Nugget lastNugget = _nuggets[lastIndex];
			_nuggetsParent.Children.RemoveAt(lastIndex);
			_nuggets.RemoveAt(lastIndex);
			((INuggetMembers)lastNugget).Index = index;
			_nuggetsParent.Children[index] = lastNugget;
			_nuggets[index] = lastNugget;
		}
		else
		{
			_nuggetsParent.Children.RemoveAt(index);
			_nuggets.RemoveAt(index);
		}
		((INuggetMembers)nugget).Index = -1;
		if (!nugget.IsStatic)
		{
			_dynamicNuggets.Remove(nugget);
		}
		NuggetRemoved?.Invoke(this, nugget);
	}

	/// <summary>
	/// Removes all resource nuggets from the simulation/
	/// </summary>
	public void Clear()
	{
		using TempList<Nugget> nuggets = TempList<Nugget>.Alloc(this);
		foreach (Nugget n in nuggets)
		{
			RemoveNugget(n);
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the resource nuggets in the simulation.
	/// </summary>
	public IEnumerator<Nugget> GetEnumerator()
	{
		return _nuggets.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the resource nuggets in the simulation.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return _nuggets.GetEnumerator();
	}

	/// <summary>
	/// Returns the resource nugget underneath the specified visual-world-relative point, or null if there are none.
	/// </summary>
	public void FindUnderPoint(Vector2 worldPoint, ICollection<Nugget> found, Predicate<Nugget>? condition = null)
	{
		using TempList<Geo<Nugget, Circle>> nuggets = TempList<Geo<Nugget, Circle>>.Alloc();
		_visualNuggetTree.FindContains(worldPoint, nuggets);
		for (int i = 0; i < nuggets.Count; i++)
		{
			Nugget n = nuggets[i].Object;
			if (condition == null || condition(n))
			{
				found.Add(n);
			}
		}
	}

	/// <summary>
	/// Outputs all the resource nuggets that intersect with the specified visual-world-relative shape.
	/// </summary>
	public void FindIntersectingWith<TShape>(TShape worldShape, ICollection<Nugget> found, Predicate<Nugget>? condition = null) where TShape : IShapeMethods<Rect>, IShapeMethods<Circle>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		using TempList<Geo<Nugget, Circle>> nuggets = TempList<Geo<Nugget, Circle>>.Alloc();
		_visualNuggetTree.FindIntersectsWith(worldShape, nuggets);
		for (int i = 0; i < nuggets.Count; i++)
		{
			Nugget n = nuggets[i].Object;
			if (condition == null || condition(n))
			{
				found.Add(n);
			}
		}
	}

	/// <summary>
	/// Outputs all the resource nuggets of the specified type that intersect with the specified deterministic-world-relative shape.
	/// </summary>
	public void DetFindIntersectingWith<TSearch>(ID<ResourceRules> resourceType, TSearch worldShape, ICollection<Nugget> found, Predicate<Nugget>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<Vector2>
	{
		if (worldShape == null)
		{
			throw new ArgumentNullException("worldShape");
		}
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		if (!_detNuggetTreesByType.TryGetValue(resourceType, out GeoTree<Nugget, Vector2> tree))
		{
			return;
		}
		using TempList<Geo<Nugget, Vector2>> list = TempList<Geo<Nugget, Vector2>>.Alloc();
		tree.FindIntersectsWith(worldShape, list);
		if (condition != null)
		{
			for (int i = 0; i < list.Count; i++)
			{
				Nugget n = list[i].Object;
				if (condition(n))
				{
					found.Add(n);
				}
			}
		}
		else
		{
			for (int j = 0; j < list.Count; j++)
			{
				found.Add(list[j].Object);
			}
		}
	}

	/// <summary>
	/// Outputs all the resource nuggets that have not been scanned and intersect with the specified visual-world-relative shape.
	/// </summary>
	private void DetFindAddableDotsIntersectingWith<TSearch>(TSearch worldShape, ICollection<Nugget> found, Predicate<Nugget>? condition = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<Vector2>
	{
		if (worldShape == null)
		{
			throw new ArgumentNullException("worldShape");
		}
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		using TempList<Geo<Nugget, Vector2>> list = TempList<Geo<Nugget, Vector2>>.Alloc();
		_addableDotsTree.FindIntersectsWith(worldShape, list);
		if (condition != null)
		{
			for (int i = 0; i < list.Count; i++)
			{
				Nugget n = list[i].Object;
				if (condition(n))
				{
					found.Add(n);
				}
			}
		}
		else
		{
			for (int j = 0; j < list.Count; j++)
			{
				found.Add(list[j].Object);
			}
		}
	}

	/// <summary>
	/// Sums all the resource nugget quantities of the specified type that intersect with the specified deterministic-world-relative shape.
	/// </summary>
	public int DetCountIntersectingWith<TSearch>(ID<ResourceRules> resourceType, TSearch worldShape, Func<Nugget, int>? getNuggetCount = null) where TSearch : IShapeMethods<Rect>, IShapeMethods<Vector2>
	{
		if (worldShape == null)
		{
			throw new ArgumentNullException("worldShape");
		}
		if (_detNuggetTreesByType.TryGetValue(resourceType, out GeoTree<Nugget, Vector2> tree))
		{
			if (getNuggetCount != null)
			{
				return tree.CountIntersectsWith(worldShape, uint.MaxValue, (Geo<Nugget, Vector2> geo) => getNuggetCount(geo.Object));
			}
			return tree.CountIntersectsWith(worldShape, uint.MaxValue, (Geo<Nugget, Vector2> geo) => geo.Object.Quantity);
		}
		return 0;
	}

	/// <summary>
	/// Should be called when there is a possibility of dropping resource nuggets into the game simulation.
	/// </summary>
	/// <returns>The amount of total resources dropped. (Not necessarily the actual number of nuggets.)</returns>
	public int DropNuggets(ID<ResourceRules> resourceType, int quantity, RotRect worldRect, NuggetDropSource dropSource, float salvageFraction, bool destroyed, bool isPlayer, Ship? sourceShip, Vector2 inheritVelocity)
	{
		if (quantity <= 0)
		{
			return 0;
		}
		ResourceRules rr = resourceType.GetResourceRules();
		float chance = Sim.Mode.GetNuggetDropChance(rr, dropSource, salvageFraction, isPlayer, sourceShip);
		if (dropSource == NuggetDropSource.Part && chance < 1f && salvageFraction > 0f && salvageFraction < 1f)
		{
			float expectedBeforeRepair = (float)quantity * chance;
			float chanceAfterRepair = Sim.Mode.GetNuggetDropChance(rr, dropSource, 1f, isPlayer, sourceShip);
			int repairCost = Sim.Mode.GetRepairCost(rr, quantity, 1f - salvageFraction, isPlayer);
			float expectedAfterRepair = (float)quantity * chanceAfterRepair - (float)repairCost;
			if (expectedAfterRepair > expectedBeforeRepair)
			{
				quantity -= repairCost;
				chance = chanceAfterRepair;
			}
		}
		if (chance <= 0f)
		{
			return 0;
		}
		if (chance < 1f)
		{
			if (isPlayer && !destroyed)
			{
				quantity = (int)Mathx.Ceiling((float)quantity * chance);
			}
			else
			{
				int temp = quantity;
				for (int i = 0; i < temp; i++)
				{
					if (Sim.Rand.Single() > chance)
					{
						quantity--;
					}
				}
			}
		}
		DropNuggets(resourceType, quantity, worldRect, inheritVelocity, destroyed, isPlayer);
		return quantity;
	}

	/// <summary>
	/// Should be called when there is a possibility of dropping resource nuggets into the game simulation.
	/// </summary>
	public void DropNuggets(ID<ResourceRules> resourceType, int quantity, RotRect worldRect, Vector2 inheritVelocity = default(Vector2), bool randomVelocity = false, bool belongsToPlayer = false, List<Nugget>? droppedNuggets = null)
	{
		ResourceRules rr = resourceType.GetResourceRules();
		while (quantity > 0)
		{
			int size = Sim.Rand.Int32(1, Mathx.Min(quantity, rr.MaxPerNugget));
			Vector2 loc = Sim.Rand.PointInside(worldRect);
			Direction rot = Sim.Rand.Direction();
			Vector2 vel = inheritVelocity;
			if (randomVelocity)
			{
				vel += Vector2.FromAngle(Sim.Rand.Direction()) * Sim.Rand.Single(Rules.DropLinearVelocity);
			}
			Angle angVel = (randomVelocity ? Sim.Rand.Angle(Rules.DropAngularVelocity) : Angle.Zero);
			NuggetFlags flags = (belongsToPlayer ? NuggetFlags.BelongsToPlayer : NuggetFlags.None);
			Nugget n = new Nugget(resourceType, size, loc, rot, flags, vel, angVel);
			AddNugget(n);
			droppedNuggets?.Add(n);
			quantity -= size;
		}
	}

	/// <summary>
	/// Returns the expected amount of resources that will drop when destroying the specified part.
	/// </summary>
	public int GetExpectedResourceDrop(ID<ResourceRules> resourceType, PartRules part, float salvageFraction, bool builtByPlayer, bool includeUnderlying, Ship? sourceShip, bool implicitRepair = true)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		int baseQuantity = part.ResourcesMinusUnderlying.GetCount(resourceType);
		float dropRate = Sim.Mode.GetNuggetDropChance(resourceType.GetResourceRules(), NuggetDropSource.Part, salvageFraction, builtByPlayer, sourceShip);
		int expected = (builtByPlayer ? ((int)Mathx.Ceiling((float)baseQuantity * dropRate)) : ((int)Mathx.Floor((float)baseQuantity * dropRate)));
		if (includeUnderlying)
		{
			if (part.UnderlyingPart != default(ID<PartRules>))
			{
				PartRules underlying = part.ShipRules.PartsByID[part.UnderlyingPart];
				float underlyingSalvageFraction = Mathx.Lerp(part.DestroyedPartHealthFraction, 1f, salvageFraction);
				expected += GetExpectedResourceDrop(resourceType, underlying, underlyingSalvageFraction, builtByPlayer, includeUnderlying, sourceShip, implicitRepair: false);
			}
			else if (part.UnderlyingPartPerTile != default(ID<PartRules>))
			{
				PartRules underlying2 = part.ShipRules.PartsByID[part.UnderlyingPartPerTile];
				float underlyingSalvageFraction2 = Mathx.Lerp(part.DestroyedPartHealthFraction, 1f, salvageFraction);
				int expectedPerTile = GetExpectedResourceDrop(resourceType, underlying2, underlyingSalvageFraction2, builtByPlayer, includeUnderlying, sourceShip, implicitRepair: false);
				IntVector2 size = part.GetPhysicalSize(0);
				int count = size.X * size.Y;
				expected += expectedPerTile * count;
			}
		}
		if (implicitRepair && salvageFraction < 1f && dropRate < 1f)
		{
			int totalQuantity = (includeUnderlying ? part.ResourcesByType.GetCount(resourceType) : baseQuantity);
			float dropRateAfterRepair = Sim.Mode.GetNuggetDropChance(resourceType.GetResourceRules(), NuggetDropSource.Part, 1f, builtByPlayer, sourceShip);
			int repairCost = Sim.Mode.GetRepairCost(resourceType.GetResourceRules(), totalQuantity, 1f - salvageFraction, builtByPlayer);
			int amountAfterRepair = (int)Mathx.Floor((float)totalQuantity * dropRateAfterRepair) - repairCost;
			expected = Mathx.Max(expected, amountAfterRepair);
		}
		return expected;
	}

	/// <summary>
	/// Returns the expected amount of resources that will drop when destroying the specified part.
	/// </summary>
	public int GetExpectedResourceDrop(ID<ResourceRules> resourceType, Part part, bool includeUnderlying, bool implicitRepair = true)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		PartRules rules = part.Rules;
		float salvageFraction = Mathx.Clamp01((float)(part.Health + part.SalvageDamage) / (float)part.Rules.MaxHealth);
		bool builtByPlayer = (part.Flags & PartFlags.BuiltByPlayer) != 0;
		int expected;
		int baseQuantity;
		if (part.IsUnderConstruction)
		{
			PartConstructionTracker tracker = PartConstructionTracker.GetConstructionTracker(part);
			expected = tracker.GetStoredResources(resourceType);
			baseQuantity = 0;
			implicitRepair = false;
		}
		else
		{
			baseQuantity = rules.ResourcesMinusUnderlying.GetCount(resourceType);
			float dropRate = Sim.Mode.GetNuggetDropChance(resourceType.GetResourceRules(), NuggetDropSource.Part, salvageFraction, builtByPlayer, part.Ship);
			expected = ((!builtByPlayer) ? ((int)Mathx.Floor((float)baseQuantity * dropRate)) : ((int)Mathx.Ceiling((float)baseQuantity * dropRate)));
		}
		if (includeUnderlying)
		{
			if (rules.UnderlyingPart != default(ID<PartRules>))
			{
				PartRules underlying = rules.ShipRules.PartsByID[rules.UnderlyingPart];
				float underlyingSalvageFraction = Mathx.Lerp(rules.DestroyedPartHealthFraction, 1f, salvageFraction);
				expected += GetExpectedResourceDrop(resourceType, underlying, underlyingSalvageFraction, builtByPlayer, includeUnderlying, part.Ship, implicitRepair: false);
			}
			else if (rules.UnderlyingPartPerTile != default(ID<PartRules>))
			{
				PartRules underlying2 = rules.ShipRules.PartsByID[rules.UnderlyingPartPerTile];
				float underlyingSalvageFraction2 = Mathx.Lerp(rules.DestroyedPartHealthFraction, 1f, salvageFraction);
				int expectedPerTile = GetExpectedResourceDrop(resourceType, underlying2, underlyingSalvageFraction2, builtByPlayer, includeUnderlying, part.Ship, implicitRepair: false);
				IntVector2 size = rules.GetPhysicalSize(0);
				int count = size.X * size.Y;
				expected += expectedPerTile * count;
			}
		}
		if (implicitRepair && salvageFraction < 1f)
		{
			int totalQuantity = (includeUnderlying ? rules.ResourcesByType.GetCount(resourceType) : baseQuantity);
			float dropRateAfterRepair = Sim.Mode.GetNuggetDropChance(resourceType.GetResourceRules(), NuggetDropSource.Part, 1f, builtByPlayer, part.Ship);
			int repairCost = Sim.Mode.GetRepairCost(resourceType.GetResourceRules(), totalQuantity, 1f - salvageFraction, builtByPlayer);
			int amountAfterRepair = (int)Mathx.Floor((float)totalQuantity * dropRateAfterRepair) - repairCost;
			expected = Mathx.Max(expected, amountAfterRepair);
		}
		return expected;
	}

	/// <summary>
	/// Returns the expected amount of resources that will drop when destroying the specified door.
	/// </summary>
	public int GetExpectedResourceDrop(ID<ResourceRules> resourceType, Door door)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		DoorRules rules = door.Rules;
		bool builtByPlayer = (door.Flags & DoorFlags.BuiltByPlayer) != 0;
		if (door.IsUnderConstruction)
		{
			DoorConstructionTracker tracker = DoorConstructionTracker.GetConstructionTracker(door);
			return tracker.GetStoredResources(resourceType);
		}
		int baseQuantity = rules.Resources.First(((ID<ResourceRules> Type, int Quantity) r) => r.Type == resourceType).Quantity;
		float dropRate = Sim.Mode.GetNuggetDropChance(resourceType.GetResourceRules(), NuggetDropSource.Part, 1f, builtByPlayer, door.Ship);
		return (int)Mathx.Floor((float)baseQuantity * dropRate);
	}

	/// <summary>
	/// Will be called when a nugget becomes static.
	/// </summary>
	void Nugget.ISimNuggetManagerMembers.ConvertToStatic(Nugget nugget)
	{
		bool removed = _dynamicNuggets.Remove(nugget);
	}

	/// <summary>
	/// Will be called when a nugget becomes dynamic.
	/// </summary>
	void Nugget.ISimNuggetManagerMembers.ConvertToDynamic(Nugget nugget)
	{
		_dynamicNuggets.Add(nugget);
	}

	/// <summary>
	/// Will be called when the specified nugget's quantity has changed.
	/// </summary>
	void Nugget.ISimNuggetManagerMembers.OnQuantityChanged(Nugget nugget)
	{
		NuggetRenderBatch batch = _batches[(GetBatchCell(nugget.Location), nugget.IsHiddenToSight)];
		ref CrewQuadCombined quad = ref batch.GetQuad(nugget);
		nugget.InitializeQuad(Sim, out quad);
	}

	/// <summary>
	/// Will be called when the specified nugget's visual location has changed.
	/// </summary>
	void Nugget.ISimNuggetManagerMembers.OnVisualLocationChanged(Nugget nugget, Vector2 oldLoc, Vector2 newLoc, int? oldHidden, int? newHidden)
	{
		IntVector2 oldCell = GetBatchCell(oldLoc);
		IntVector2 newCell = GetBatchCell(newLoc);
		if (oldCell != newCell || oldHidden != newHidden)
		{
			RemoveFromRenderBatch(nugget, oldCell, oldHidden);
			AddToRenderBatch(nugget, newCell, newHidden);
		}
		else
		{
			NuggetRenderBatch batch = _batches[(oldCell, oldHidden)];
			ref CrewQuadCombined quad = ref batch.GetQuad(nugget);
			Vector3 center = new Vector3(nugget.Location, nugget.Rotation);
			quad.V1.Center = center;
			quad.V2.Center = center;
			quad.V3.Center = center;
			quad.V4.Center = center;
			Vector3 lightNormal = Sim.Rendering.GetLightNormal(nugget.Location, useStandardLightHeight: true);
			lightNormal.XY = lightNormal.XY.RotateAroundOrigin(0f - (float)(Sim.Rendering.IsRenderingMiniview ? Game.Gui.Miniview.Camera.Node : Sim.Camera).WorldRotation);
			quad.V1.LightNormal = lightNormal;
			quad.V2.LightNormal = lightNormal;
			quad.V3.LightNormal = lightNormal;
			quad.V4.LightNormal = lightNormal;
		}
		if (IsUsingDots)
		{
			if (GameApp.Rules.Nuggets.Rarities[((INuggetDotInfo)nugget).ResourceRarity].UseFogDot && ((INuggetDotInfo)nugget).IsScanned)
			{
				IntVector2 oldDotsell = GetDotsBatchCell(oldLoc);
				IntVector2 newDotsCell = GetDotsBatchCell(newLoc);
				if (oldDotsell != newDotsCell)
				{
					RemoveFromNuggetDotBatch(nugget, oldDotsell);
					AddToNuggetDotBatch(nugget, newDotsCell);
				}
				else
				{
					NuggetDotsRenderBatch dotBatch = GetNuggetDotsRenderBatch(oldDotsell, ((INuggetDotInfo)nugget).ResourceRarity);
					ref PivotQuad dotQuad = ref dotBatch.GetQuad(nugget);
					Sprite nuggetsFogDotSprite = GameApp.Rules.Nuggets.Rarities[((INuggetDotInfo)nugget).ResourceRarity].FogDotSprite;
					Rect r = Rect.CenteredOn(((INuggetDotInfo)nugget).Location, nuggetsFogDotSprite.Size);
					dotQuad.UpdateFromRectAndPivot(r, r.Center);
				}
			}
		}
		int key = _visualNuggetTreeKeys[nugget];
		_visualNuggetTree.Move(key, new Circle(nugget.Location, nugget.Rules.SelectionRadius));
	}

	/// <summary>
	/// Will be called when the specified nugget's deterministic location has changed.
	/// </summary>
	void Nugget.ISimNuggetManagerMembers.OnDetLocationChanged(Nugget nugget)
	{
		int key = _detNuggetTreeKeys[nugget];
		_detNuggetTreesByType[nugget.ResourceType].Move(key, nugget.DetWorldLocation);
		if (IsUsingDots)
		{
			if (GameApp.Rules.Nuggets.Rarities[((INuggetDotInfo)nugget).ResourceRarity].UseFogDot && !((INuggetDotInfo)nugget).IsScanned)
			{
				int dotKey = _addableDotsTreeKeys[nugget];
				_addableDotsTree.Move(dotKey, nugget.DetWorldLocation);
			}
		}
	}

	/// <summary>
	/// Adds a stasis nugget which we show in the rendered dots
	/// </summary>
	public void AddStasisNugget(INuggetDotInfo dotInfo)
	{
		if (IsUsingDots && GameApp.Rules.Nuggets.Rarities[dotInfo.ResourceRarity].UseFogDot && dotInfo.IsScanned)
		{
			AddToNuggetDotBatch(dotInfo, GetDotsBatchCell(dotInfo.Location));
		}
	}

	/// <summary>
	/// Adds a stasis nugget which we show in the rendered dots
	/// </summary>
	public void RemoveStasisNugget(INuggetDotInfo dotInfo)
	{
		if (IsUsingDots && GameApp.Rules.Nuggets.Rarities[dotInfo.ResourceRarity].UseFogDot && dotInfo.IsScanned)
		{
			RemoveFromNuggetDotBatch(dotInfo, GetDotsBatchCell(dotInfo.Location));
		}
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		float t = Sim.FixedUpdater.TValue;
		float dt = Sim.Clock.DeltaTime;
		for (int i = 0; i < _dynamicNuggets.Count; i++)
		{
			((INuggetMembers)_dynamicNuggets[i]).UpdateDynamic(t, dt);
		}
		if (!IsUsingDots)
		{
			return;
		}
		HashSet<Nugget> nuggetsInRadarRange = new HashSet<Nugget>();
		foreach (SightCircle radarCircle in Sim.Ships.GetRadarCirclesForTeam(DotTeam, deterministic: true))
		{
			DetFindAddableDotsIntersectingWith(radarCircle.Circle, nuggetsInRadarRange, (Nugget nugget2) =>
			{
				int? isHiddenToSight = nugget2.IsHiddenToSight;
				return !isHiddenToSight.HasValue || isHiddenToSight.GetValueOrDefault() == radarCircle.SeesHiddenIndex || Sim.Mode.TeamSeesHiddenObjects(DotTeam);
			});
		}
		if (nuggetsInRadarRange.Count <= 0)
		{
			return;
		}
		foreach (Nugget nugget in nuggetsInRadarRange.OrderBy((Nugget n) => n.UniqueID))
		{
			INuggetDotInfo nuggetDotInfo = nugget;
			nuggetDotInfo.IsScanned = true;
			_addableDotsTreeKeys.Remove(nugget, out var detDotKey);
			_addableDotsTree.Remove(detDotKey);
			AddToNuggetDotBatch(nuggetDotInfo, GetDotsBatchCell(nuggetDotInfo.Location));
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		float dt = Sim.FixedUpdater.Interval;
		for (int i = 0; i < _dynamicNuggets.Count; i++)
		{
			Nugget n = _dynamicNuggets[i];
			((INuggetMembers)n).FixedUpdateDynamic(dt);
			Sim.Nebulas.RefreshNuggetHiddenInNebula(n);
		}
	}

	/// <summary>
	/// Adds the specified nugget to the render batch for the specified cell, creating the batch if necessary.
	/// </summary>
	private void AddToRenderBatch(Nugget n, IntVector2 cell, int? hidden)
	{
		(IntVector2, int?) key = (cell, hidden);
		if (!_batches.TryGetValue(key, out NuggetRenderBatch batch))
		{
			Rect bounds = new Rect((float)cell.X * 500f, (float)cell.Y * 500f, 500f, 500f).Inflate(2f);
			batch = new NuggetRenderBatch(Sim, bounds, hidden);
			Sim.Components.Add(batch);
			_batches.Add(key, batch);
		}
		batch.AddNugget(n);
	}

	/// <summary>
	/// Adds the specified nugget to the dot render batch, creating the batch if necessary.
	/// </summary>
	private void AddToNuggetDotBatch(INuggetDotInfo n, IntVector2 cell)
	{
		if (!_dotBatches.TryGetValue(cell, out Dictionary<ID<ResourceRarity>, NuggetDotsRenderBatch> cellBatches))
		{
			cellBatches = new Dictionary<ID<ResourceRarity>, NuggetDotsRenderBatch>();
			_dotBatches.Add(cell, cellBatches);
		}
		if (!cellBatches.TryGetValue(n.ResourceRarity, out var batch))
		{
			Rect bounds = new Rect((float)cell.X * 5000f, (float)cell.Y * 5000f, 5000f, 5000f).Inflate(2f);
			batch = new NuggetDotsRenderBatch(Sim, bounds, n.ResourceRarity);
			Sim.Components.Add(batch);
			cellBatches.Add(n.ResourceRarity, batch);
		}
		batch.AddNugget(n);
	}

	private NuggetDotsRenderBatch? GetNuggetDotsRenderBatch(IntVector2 cell, ID<ResourceRarity> rarity)
	{
		if (_dotBatches.TryGetValue(cell, out Dictionary<ID<ResourceRarity>, NuggetDotsRenderBatch> cellBatches) && cellBatches.TryGetValue(rarity, out var batch))
		{
			return batch;
		}
		return null;
	}

	/// <summary>
	/// Removes the specified nugget from the render batch for the specified cell, destroying the batch if it becomes empty.
	/// </summary>
	private void RemoveFromRenderBatch(Nugget n, IntVector2 cell, int? hidden)
	{
		(IntVector2, int?) key = (cell, hidden);
		NuggetRenderBatch batch = _batches[key];
		batch.RemoveNugget(n);
		if (batch.Count == 0)
		{
			_batches.Remove(key);
			Sim.Components.Remove(batch);
			batch.Dispose();
		}
	}

	/// <summary>
	/// Removes the specified nugget from the render batch for the specified cell, destroying the batch if it becomes empty.
	/// </summary>
	private void RemoveFromNuggetDotBatch(INuggetDotInfo n, IntVector2 cell)
	{
		NuggetDotsRenderBatch batch = GetNuggetDotsRenderBatch(cell, n.ResourceRarity);
		batch.RemoveNugget(n);
		if (batch.Count == 0)
		{
			_dotBatches[cell].Remove(n.ResourceRarity);
			if (_dotBatches[cell].Count == 0)
			{
				_dotBatches.Remove(cell);
			}
			Sim.Components.Remove(batch);
			batch.Dispose();
		}
	}

	/// <summary>
	/// Returns the batch cell coordinates for the specified location.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static IntVector2 GetBatchCell(Vector2 loc)
	{
		return new IntVector2((int)Mathx.Floor(loc.X / 500f), (int)Mathx.Floor(loc.Y / 500f));
	}

	/// <summary>
	/// Returns the batch cell coordinates for the specified location.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 GetDotsBatchCell(Vector2 loc)
	{
		return new IntVector2((int)Mathx.Floor(loc.X / 5000f), (int)Mathx.Floor(loc.Y / 5000f));
	}
}
