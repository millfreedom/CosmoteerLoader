using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Crew;

/// <summary>
/// Manages all of the crew in a game simulation.
/// </summary>
internal class SimCrewManager : SimComponent, SpaceCrew.ISimCrewManagerMembers
{
	/// <summary>
	/// Contains member of CrewSoul that should only be called by SimCrewManager.
	/// </summary>
	public interface ICrewSoulMembers
	{
		/// <summary>
		/// Gets or sets the ObjectID that uniquely identifies this crew within the game simulation.
		/// </summary>
		ObjectID UniqueID { get; set; }

		/// <summary>
		/// Called synchronously to update this crew's job.
		/// </summary>
		void UpdateJob(Rand rand);

		/// <summary>
		/// Called when this crew is registered with the game simulation.
		/// </summary>
		void OnRegistered(SimRoot sim);

		/// <summary>
		/// Called when this crew is unregistered from the game simulation.
		/// </summary>
		void OnUnregistered(SimRoot sim);
	}

	/// <summary>
	/// Contains members of SpaceCrew that should only be called by SimCrewManager.
	/// </summary>
	public interface ISpaceCrewMembers
	{
		/// <summary>
		/// Tracks the "time" (as tracked by the SimCrewManager, *not* the GameRoot.Clock) at which this crew will next update.
		/// </summary>
		double NextUpdateAt { get; set; }

		/// <summary>
		/// Renders this SpaceCrew to the screen in world space.
		/// This method assumes that the crew atlas material has already been set.
		/// </summary>
		void Draw();

		/// <summary>
		/// Updates the jet media effects of this SpaceCrew.
		/// Will only be called while being rendered.
		/// </summary>
		void UpdateJets();

		/// <summary>
		/// Called asynchronously to update this crew's destination and path.
		/// </summary>
		void UpdateDestinationAsync();

		/// <summary>
		/// Called synchronously to update this SpaceCrew every tick.
		/// </summary>
		void Update();

		/// <summary>
		/// Called asynchronously to update this SpaceCrew every tick.
		/// </summary>
		void UpdateAsync();
	}

	private readonly Dictionary<ObjectID, CrewSoul> _soulsByID = new Dictionary<ObjectID, CrewSoul>();

	private readonly List<CrewSoul> _allSouls = new List<CrewSoul>();

	private readonly List<SpaceCrew> _inSpace = new List<SpaceCrew>();

	private readonly List<SpaceCrew> _renderQueue = new List<SpaceCrew>();

	private readonly GeoTree<SpaceCrew, Circle> _crewTree = new GeoTree<SpaceCrew, Circle>
	{
		BoundsInflate = 10f
	};

	private readonly Dictionary<SpaceCrew, int> _crewTreeKeys = new Dictionary<SpaceCrew, int>();

	private int _nextCrewToUpdate;

	private int _nextSourceRefresh;

	/// <summary>
	/// Holds the crew that currenty have indicators.
	/// </summary>
	public HashSet<CrewSoul> LocalPlayerCrewWithWarningIndicator = new HashSet<CrewSoul>();

	/// <summary>
	/// Returns the rules for the crew.
	/// </summary>
	public CrewRules Rules => GameApp.Rules.Crew;

	/// <summary>
	/// Gets the crew with the specified ID, or null if there is no such crew.
	/// </summary>
	public CrewSoul? this[ObjectID id]
	{
		get
		{
			_soulsByID.TryGetValue(id, out CrewSoul c);
			return c;
		}
	}

	/// <summary>
	/// Gets all of the crew currently floating in space (not on a ship).
	/// </summary>
	public IReadOnlyList<SpaceCrew> InSpace => _inSpace;

	/// <summary>
	/// Returns the crew-relative clock time.
	/// </summary>
	public double CrewTime { get; private set; }

	/// <summary>
	/// Returns the crew-relative clock time interpolated between fixed-update ticks.
	/// This is NOT deterministic!
	/// </summary>
	public double InterpolatedCrewTime => CrewTime + (double)(Sim.FixedUpdater.TValue * (float)Sim.FixedUpdater.Interval * (float)Rules.CrewUpdatesPerSecond);

	/// <summary>
	/// Gets the HomelessJob to which homeless crew are assigned.
	/// </summary>
	public HomelessJob HomelessJob { get; }

	/// <summary>
	/// Gets the RefillO2Job to which crew are assigned when they are low on O2.
	/// </summary>
	public RefillO2Job RefillO2Job { get; }

	/// <summary>
	/// Invoked when a SpaceCrew is about to be added to the game.
	/// </summary>
	public event EventHandler<SpaceCrew>? AddingSpaceCrew;

	/// <summary>
	/// Invoked when a SpaceCrew is added to the game.
	/// </summary>
	public event EventHandler<SpaceCrew>? AddedSpaceCrew;

	/// <summary>
	/// Invoked when a SpaceCrew is about to be removed from the game.
	/// </summary>
	public event EventHandler<SpaceCrew>? RemovingSpaceCrew;

	/// <summary>
	/// Invoked when a SpaceCrew is removed from the game.
	/// </summary>
	public event EventHandler<SpaceCrew>? RemovedSpaceCrew;

	/// <summary>
	/// Invoked when a <see cref="T:Cosmoteer.Crew.CrewSoul" /> is killed.
	/// </summary>
	public event EventHandler<CrewDeathArgs>? CrewKilled;

	/// <summary>
	/// Creates a new SimCrewManager for the specified SimRoot.
	/// </summary>
	public SimCrewManager(SimRoot sim)
		: base(sim)
	{
		FixedUpdateBucket = -12;
		RenderBucket = 3171;
		RenderLayer = 6;
		HomelessJob = new HomelessJob(sim);
		RefillO2Job = new RefillO2Job(sim);
		sim.Components.Add(this);
		sim.Components.Add(new CustomFixedUpdateProxy(15, UpdateCrewTree));
	}

	/// <summary>
	/// Generates the integrity hash for all the ships in the game.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_soulsByID.Count.GetIntegrityHash(iHash);
		CrewTime.GetIntegrityHash(iHash);
		_nextCrewToUpdate.GetIntegrityHash(iHash);
		_nextSourceRefresh.GetIntegrityHash(iHash);
		_inSpace.Count.GetIntegrityHash(iHash);
		for (int i = 0; i < _inSpace.Count; i++)
		{
			_inSpace[i].GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Writes the current state of the game's ships to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		List<CrewSoul> onShip = new List<CrewSoul>(_inSpace.Select((SpaceCrew c) => c.Soul));
		onShip.Sort((CrewSoul c1, CrewSoul c2) => c1.UniqueID.CompareTo(c2.UniqueID));
		writer.WriteToPath("InSpace", onShip);
		HomelessJob.WriteTo(writer.GetWriterForPath("HomelessJob"));
		RefillO2Job.WriteTo(writer.GetWriterForPath("RefillO2Job"));
	}

	/// <summary>
	/// Reads the current state of the game's ships from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		CrewSoul[] inSpace = reader.ReadFromPath<CrewSoul[]>("InSpace");
		CrewSoul[] array = inSpace;
		foreach (CrewSoul c in array)
		{
			AddSpaceCrew(c.SpaceCrew);
		}
		if (reader.TryGetReaderForPath("HomelessJob", out GenericSerialReader hReader))
		{
			HomelessJob.ReadFrom(hReader);
		}
		if (reader.TryGetReaderForPath("RefillO2Job", out GenericSerialReader rReader))
		{
			RefillO2Job.ReadFrom(rReader);
		}
	}

	/// <summary>
	/// Registers the specified crew with this SimCrewManager.
	/// </summary>
	public void RegisterCrew(CrewSoul crew)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (crew.UniqueID == default(ObjectID))
		{
			do
			{
				((ICrewSoulMembers)crew).UniqueID = ObjectID.NewRandom(Sim.Rand);
			}
			while (_soulsByID.ContainsKey(crew.UniqueID));
		}
		_soulsByID.Add(crew.UniqueID, crew);
		_allSouls.Add(crew);
		((ICrewSoulMembers)crew).OnRegistered(Sim);
	}

	/// <summary>
	/// Unregisters the specified crew from this SimCrewManager.
	/// </summary>
	public void UnregisterCrew(CrewSoul crew)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (!_soulsByID.Remove(crew.UniqueID))
		{
			throw new InvalidOperationException("Crew was not registered.");
		}
		_allSouls.Remove(crew);
		((ICrewSoulMembers)crew).OnUnregistered(Sim);
	}

	/// <summary>
	/// Adds the specified SpaceCrew to the game simulation.
	/// </summary>
	public void AddSpaceCrew(SpaceCrew crew, bool registerWithSim = true)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (crew.Sim != null)
		{
			throw new InvalidOperationException("The specified crew is already in a game simulation.");
		}
		AddingSpaceCrew?.Invoke(this, crew);
		Sim.Children.Add(crew);
		if (double.IsNaN(crew.NextUpdateAt))
		{
			((ISpaceCrewMembers)crew).NextUpdateAt = Sim.Rand.Double();
		}
		((ISpaceCrewMembers)crew).NextUpdateAt += CrewTime;
		InsertCrewIntoUpdateList(crew);
		_crewTreeKeys.Add(crew, _crewTree.AddGetKey(crew, crew.DetWorldCircle));
		if (registerWithSim)
		{
			RegisterCrew(crew.Soul);
		}
		AddedSpaceCrew?.Invoke(this, crew);
	}

	/// <summary>
	/// Removes the specified SpaceCrew from the game simulation.
	/// </summary>
	public void RemoveSpaceCrew(SpaceCrew crew, bool unregisterWithSim = true)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (crew.Sim != Sim)
		{
			throw new InvalidOperationException("The specified crew is not in the game simulation.");
		}
		RemovingSpaceCrew?.Invoke(this, crew);
		Sim.Children.Remove(crew);
		if (unregisterWithSim)
		{
			UnregisterCrew(crew.Soul);
		}
		RemoveCrewFromUpdateList(crew);
		_crewTree.Remove(_crewTreeKeys[crew]);
		_crewTreeKeys.Remove(crew);
		((ISpaceCrewMembers)crew).NextUpdateAt -= CrewTime;
		RemovedSpaceCrew?.Invoke(this, crew);
	}

	/// <summary>
	/// Outputs all of the SpaceCrew that intersect with the specified deterministic-world-relative shape.
	/// </summary>
	public void DetFindSpaceCrewIntersectingWith<TShape>(TShape detWorldShape, ICollection<SpaceCrew> found, Predicate<SpaceCrew>? condition = null) where TShape : IShapeMethods<Rect>, IShapeMethods<Circle>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		using TempList<Geo<SpaceCrew, Circle>> crew = TempList<Geo<SpaceCrew, Circle>>.Alloc();
		_crewTree.FindIntersectsWith(detWorldShape, crew);
		for (int i = 0; i < crew.Count; i++)
		{
			SpaceCrew sc = crew[i].Object;
			if (condition == null || condition(sc))
			{
				found.Add(sc);
			}
		}
	}

	/// <summary>
	/// Outputs all of the SpaceCrew that intersect with the specified visual-world-relative shape.
	/// </summary>
	public void FindSpaceCrewIntersectingWith<TShape>(TShape worldShape, ICollection<SpaceCrew> found, Predicate<SpaceCrew>? condition = null) where TShape : IShapeMethods<Circle>, IShapeMethods<Rect>
	{
		if (found == null)
		{
			throw new ArgumentNullException("found");
		}
		using TempList<Geo<IRenderableSceneObject, Rect>> objs = TempList<Geo<IRenderableSceneObject, Rect>>.Alloc();
		Sim.BoundedRenderables.FindIntersectsWith(worldShape, objs, 64u);
		for (int i = 0; i < objs.Count; i++)
		{
			if (((SceneComponent)objs[i].Object).Node is SpaceCrew sc)
			{
				scoped ref TShape reference = ref worldShape;
				TShape val = default;
				if (val == null)
				{
					val = reference;
					reference = ref val;
				}
				Circle s = sc.WorldCircle;
				if (reference.IntersectsWith(in s) && (condition == null || condition(sc)))
				{
					found.Add(sc);
				}
			}
		}
	}

	/// <summary>
	/// Returns whether there are any SpaceCrew that intersect with the specified deterministic-world-relative shape.
	/// </summary>
	public bool DetHasSpaceCrewIntersectingWith<TShape>(TShape detWorldShape, Predicate<SpaceCrew>? condition = null) where TShape : IShapeMethods<Rect>, IShapeMethods<Circle>
	{
		if (condition == null)
		{
			return _crewTree.HasIntersectsWith(detWorldShape);
		}
		return _crewTree.FindIntersectsWith(detWorldShape).Any((Geo<SpaceCrew, Circle> geo) => condition(geo.Object));
	}

	/// <summary>
	/// Counts the number of crew belonging to the specified player.
	/// </summary>
	public int CountCrewForPlayer(int playerIndex)
	{
		int count = 0;
		foreach (Ship ship in Sim.Ships.Union(FtlLocalJumpCommand.GetJumpingShips(Sim)))
		{
			if (ship.Metadata.PlayerIndex == playerIndex)
			{
				count += ship.Crew.Assigned.Count;
			}
		}
		foreach (SpaceCrew sc in _inSpace)
		{
			if (sc.Soul.HomeShip == null && sc.Soul.PlayerIndex == playerIndex)
			{
				count++;
			}
		}
		return count;
	}

	public void OnCrewKilled(CrewSoul crew, DeathCause cause)
	{
		CrewKilled?.Invoke(this, new CrewDeathArgs(crew, cause));
		_LogCrewDeath();
		void _LogCrewDeath()
		{
			Ship ship = crew.HomeShip;
			if (ship != null && ship.Commands.IsCommandableByLocalPlayer && crew.IsFavorite && Settings.LogFavoriteCrewDeaths && Game?.NetManager is IChatBoxProvider chatBoxProvider)
			{
				if (!Strings.TryGetText($"CrewBox/DeathCauses/{cause}", out string causeText))
				{
					causeText = cause.ToString();
				}
				string message = Strings.FormatText("CrewBox/CrewDeathLogFmt", FormatCrewName(crew), ship.Metadata.XmlShipName, causeText);
				chatBoxProvider.ChatBox.DisplayRawMessage(message);
			}
		}
	}

	public void OnCrewAbandoned(CrewSoul crew, Ship oldHomeShip)
	{
		_LogCrewAbandoned();
		void _LogCrewAbandoned()
		{
			if (oldHomeShip.Commands.IsCommandableByLocalPlayer && crew.IsFavorite && Settings.LogFavoriteCrewDeaths && Game?.NetManager is IChatBoxProvider chatBoxProvider)
			{
				string message = Strings.FormatText("CrewBox/CrewAbandonedLogFmt", FormatCrewName(crew), oldHomeShip.Metadata.XmlShipName);
				chatBoxProvider.ChatBox.DisplayRawMessage(message);
			}
		}
	}

	/// <summary>
	/// Queues the specified SpaceCrew to be rendered this frame.
	/// </summary>
	void SpaceCrew.ISimCrewManagerMembers.QueueRender(SpaceCrew sc)
	{
		_renderQueue.Add(sc);
	}

	private static string FormatCrewName(CrewSoul crew)
	{
		return crew.ShirtColor.Clamp(new Range<float>(0f, 1f), new Range<float>(0.5f, 1f), 1f).FormatWithXml(StringTools.EscapeForXml(crew.Name));
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		if (_renderQueue.Count == 0)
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
				_Draw(Rules.SpaceCrewNormalsAtlasMaterial);
			}
			if (Sim.Rendering.DiffuseTarget != null)
			{
				App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, null);
				App.Graphics.RenderTarget = Sim.Rendering.DiffuseTarget;
				_Draw(Rules.SpaceCrewDiffuseAtlasMaterial);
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
		_Draw(Rules.SpaceCrewAtlasMaterial);
		if (Sim.Rendering.NormalsTarget != null)
		{
			App.Graphics.SetTexture(ShaderConstantIDs.NormalsTarget, Sim.Rendering.NormalsTarget);
		}
		if (Sim.Rendering.DiffuseTarget != null)
		{
			App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, Sim.Rendering.DiffuseTarget);
		}
		for (int i = 0; i < _renderQueue.Count; i++)
		{
			((ISpaceCrewMembers)_renderQueue[i]).UpdateJets();
		}
		_renderQueue.Clear();
		void _Draw(Material mat)
		{
			App.Graphics.SetToMaterial(mat);
			for (int j = 0; j < _renderQueue.Count; j++)
			{
				((ISpaceCrewMembers)_renderQueue[j]).Draw();
			}
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		RefreshCrewSources();
		FixedUpdateSpaceCrew(fixedUpdater);
	}

	/// <summary>
	/// Refreshes the crew sources of all crew in the game.
	/// </summary>
	private void RefreshCrewSources()
	{
		if (_allSouls.Count != 0)
		{
			if (_nextSourceRefresh >= _allSouls.Count)
			{
				_nextSourceRefresh = 0;
			}
			int end = Mathx.Min(_nextSourceRefresh + Rules.SourceRefreshesPerTick, _allSouls.Count);
			while (_nextSourceRefresh < end)
			{
				_allSouls[_nextSourceRefresh++].RefreshSource();
			}
		}
	}

	/// <summary>
	/// Updates all crew currently in space.
	/// </summary>
	private void FixedUpdateSpaceCrew(FixedUpdater fixedUpdater)
	{
		if (_inSpace.Count != 0)
		{
			CrewTime += (float)fixedUpdater.Interval * (float)Rules.CrewUpdatesPerSecond;
			int updateStartIndex = _nextCrewToUpdate;
			int updateEndIndex = updateStartIndex;
			SpaceCrew c;
			while ((c = _inSpace[_nextCrewToUpdate]).NextUpdateAt <= CrewTime)
			{
				((ISpaceCrewMembers)c).NextUpdateAt = c.NextUpdateAt + 1.0;
				_nextCrewToUpdate = (_nextCrewToUpdate + 1) % _inSpace.Count;
				updateEndIndex++;
			}
			UpdateCrewJobs(updateStartIndex, updateEndIndex);
			FastParallel.For(updateStartIndex, updateEndIndex, (int start, int end, object? data) =>
			{
				((SimCrewManager)data).UpdateCrewDestinationAsync(start, end);
			}, this, copyStackData: false, null, "FixedUpdateSpaceCrew");
			for (int i = 0; i < _inSpace.Count; i++)
			{
				((ISpaceCrewMembers)_inSpace[i]).Update();
			}
			FastParallel.For(0, _inSpace.Count, (int start, int end, object? data) =>
			{
				((SimCrewManager)data).UpdateCrewAsync(start, end);
			}, this, copyStackData: false, null, "FixedUpdateSpaceCrew");
			for (int i2 = 0; i2 < _inSpace.Count; i2++)
			{
				Sim.Nebulas.RefreshCrewNebulaType(_inSpace[i2]);
			}
		}
	}

	/// <summary>
	/// Called before updating crew asynchronously to perform any initial synchronous operations.
	/// </summary>
	private void UpdateCrewJobs(int startIndex, int endIndex)
	{
		int count = _inSpace.Count;
		for (int i = startIndex; i < endIndex; i++)
		{
			SpaceCrew crew = _inSpace[i % count];
			((ICrewSoulMembers)crew.Soul).UpdateJob((Rand)Rand);
		}
	}

	/// <summary>
	/// Called asynchronously to update crew destinations on multiple threads.
	/// </summary>
	private void UpdateCrewDestinationAsync(int startIndex, int endIndex)
	{
		int count = _inSpace.Count;
		for (int i = startIndex; i < endIndex; i++)
		{
			((ISpaceCrewMembers)_inSpace[i % count]).UpdateDestinationAsync();
		}
	}

	/// <summary>
	/// Called asynchronously to update crew on multiple threads.
	/// </summary>
	private void UpdateCrewAsync(int startIndex, int endIndex)
	{
		int count = _inSpace.Count;
		for (int i = startIndex; i < endIndex; i++)
		{
			((ISpaceCrewMembers)_inSpace[i % count]).UpdateAsync();
		}
	}

	/// <summary>
	/// Inserts the specified crew into the correct location in the _crew list.
	/// </summary>
	private void InsertCrewIntoUpdateList(SpaceCrew c)
	{
		if (c == null)
		{
			throw new ArgumentNullException("c");
		}
		if (_inSpace.Count == 0)
		{
			_inSpace.Add(c);
			return;
		}
		double separatingTime = ((_nextCrewToUpdate > 0) ? _inSpace[0].NextUpdateAt : 3.4028234663852886E+38);
		if (c.NextUpdateAt < separatingTime)
		{
			int insertIndex = _inSpace.BinarySearch(_nextCrewToUpdate, _inSpace.Count - _nextCrewToUpdate, c, SpaceCrew.UpdateTimeComparer.Instance);
			if (insertIndex < 0)
			{
				insertIndex = ~insertIndex;
			}
			_inSpace.Insert(insertIndex, c);
			return;
		}
		int insertIndex2 = _inSpace.BinarySearch(0, _nextCrewToUpdate, c, SpaceCrew.UpdateTimeComparer.Instance);
		if (insertIndex2 < 0)
		{
			insertIndex2 = ~insertIndex2;
		}
		_inSpace.Insert(insertIndex2, c);
		_nextCrewToUpdate++;
	}

	/// <summary>
	/// Removes the specified crew from the _crew list.
	/// </summary>
	private void RemoveCrewFromUpdateList(SpaceCrew c)
	{
		double separatingTime = ((_nextCrewToUpdate > 0) ? _inSpace[0].NextUpdateAt : 3.4028234663852886E+38);
		if (c.NextUpdateAt < separatingTime)
		{
			int index = _inSpace.BinarySearch(_nextCrewToUpdate, _inSpace.Count - _nextCrewToUpdate, c, SpaceCrew.UpdateTimeComparer.Instance);
			_inSpace.RemoveAt(index);
			if (_nextCrewToUpdate >= _inSpace.Count)
			{
				_nextCrewToUpdate = 0;
			}
		}
		else
		{
			int index2 = _inSpace.BinarySearch(0, _nextCrewToUpdate, c, SpaceCrew.UpdateTimeComparer.Instance);
			_inSpace.RemoveAt(index2);
			_nextCrewToUpdate--;
		}
	}

	/// <summary>
	/// In DEBUG builds, verify that the _crew list is in the correct order.
	/// </summary>
	[Conditional("DEBUG")]
	private void VerifyListOrder()
	{
		double lastTime = double.MinValue;
		for (int i = 0; i < _inSpace.Count; i++)
		{
			SpaceCrew c = _inSpace[(i + _nextCrewToUpdate) % _inSpace.Count];
			if (c.NextUpdateAt < lastTime)
			{
				throw new Exception("Invalid crew list order.");
			}
			lastTime = c.NextUpdateAt;
		}
	}

	/// <summary>
	/// Called at a fixed rate to update the crew geo tree.
	/// </summary>
	private void UpdateCrewTree(FixedUpdater fixedUpdater, SceneRoot root)
	{
		for (int i = 0; i < _inSpace.Count; i++)
		{
			SpaceCrew sc = _inSpace[i];
			int key = _crewTreeKeys[sc];
			_crewTree.Move(key, sc.DetWorldCircle);
		}
	}
}
