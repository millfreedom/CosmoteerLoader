using System;
using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Manages the state and rendering of the unexplored sectors.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ExplorationManager : CareerSimComponent, IGenericContentDeserializable
{
	/// <summary>
	/// Implements IGameObjectTooltip to show a tooltip over unexplored areas.
	/// </summary>
	private class ToolTipSource : IGameObjectToolTip
	{
		private readonly SimRoot _sim;

		/// <summary>
		/// Gets the text to display on the tool-tip, or null to not display a tool-tip.
		/// </summary>
		public ITextProvider? ToolTipText => Strings.KeyString("CareerMode/UnexploredSpace");

		/// <summary>
		/// Gets the world-relative rectangle next to which the tool-tip should be displayed.
		/// </summary>
		public RotRect WorldRect => new RotRect(_sim.WorldMouseLoc, in Vector2.Zero, Direction.Zero);

		/// <summary>
		/// Gets whether this game object should display a tool-tip.
		/// </summary>
		public bool IsValid => true;

		/// <summary>
		/// Creates a ToolTipSource.
		/// </summary>
		public ToolTipSource(SimRoot sim)
		{
			_sim = sim;
		}
	}

	/// <summary>
	/// Stores the path and render geometry for a single ship's breadcrumb trail.
	/// </summary>
	private class BreadcrumbTrail : IGenericSerializable, IDisposable
	{
		private readonly List<Vector2> _trail;

		private readonly GraphicsArray<Seg> _segs = App.Graphics.CreateGraphicsArray<Seg>(Rules.BreadcrumbPoints - 1, PerformanceMode.Dynamic);

		/// <summary>
		/// Gets the ExplorationRules.
		/// </summary>
		public static ExplorationRules Rules => GameApp.Rules.CareerMode.Exploration;

		/// <summary>
		/// Gets the number of breadcrumb trail points.
		/// </summary>
		public int Count => _trail.Count;

		/// <summary>
		/// Gets the breadcrumb trail point at the specified index.
		/// </summary>
		public Vector2 this[int i] => _trail[i];

		/// <summary>
		/// Creates a new empty BreadcrumbTrail object.
		/// </summary>
		public BreadcrumbTrail()
		{
			_trail = new List<Vector2>(Rules.BreadcrumbPoints);
		}

		/// <summary>
		/// Reads a BreadcrumbTrail from the specified reader.
		/// </summary>
		[GenericConstructor]
		public BreadcrumbTrail(GenericSerialReader reader)
		{
			_trail = reader.Read<List<Vector2>>();
			RebuildSegs();
		}

		/// <summary>
		/// Disposes the graphics memory allocated by this BreadcrumbTrail.
		/// </summary>
		public void Dispose()
		{
			_segs.Dispose();
		}

		/// <summary>
		/// Adds the specified point to the breadcrumb trail.
		/// </summary>
		public void AddPoint(Vector2 point)
		{
			while (_trail.Count >= Rules.BreadcrumbPoints)
			{
				_trail.RemoveAt(0);
			}
			_trail.Add(point);
			RebuildSegs();
		}

		/// <summary>
		/// Draws the breadcrumb trail to the screen.
		/// This assumes that a material has already been set.
		/// </summary>
		public void Draw()
		{
			int segCount = _trail.Count - 1;
			if (segCount > 0)
			{
				App.Graphics.Draw(_segs, 0, segCount);
			}
		}

		/// <summary>
		/// Writes this object to the specified GenericSerialWriter.
		/// </summary>
		void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
		{
			writer.Write(_trail);
		}

		/// <summary>
		/// Rebuilds the array of segs to render.
		/// </summary>
		private unsafe void RebuildSegs()
		{
			if (_trail.Count >= 2)
			{
				Seg* segs = _segs.GetUnsafeTempPointer(readOnly: false);
				Vector2 p1 = _trail[0];
				Color c1 = Rules.BreadcrumbTrailEndColor;
				Color cDelta = (Rules.BreadcrumbTrailBeginColor - c1) / (_trail.Count - 1);
				for (int i = 1; i < _trail.Count; i++)
				{
					Vector2 p2 = _trail[i];
					Color c2 = c1 + cDelta;
					ref Seg seg = ref segs[i - 1];
					seg = new Seg(p1, p2);
					seg.V1.Color = c1;
					seg.V2.Color = c2;
					p1 = p2;
					c1 = c2;
				}
			}
		}
	}

	private readonly float _sectorSize;

	private readonly int _minSector;

	private readonly int _maxSector;

	[Serialize]
	private Fast2DArray<bool> _exploredSectors;

	private readonly Texture _unexploredTex;

	[Serialize(Optional = true, ReadContentOnly = true)]
	private readonly Dictionary<ObjectID, BreadcrumbTrail> _breadcrumbTrails = new Dictionary<ObjectID, BreadcrumbTrail>();

	private ToolTipSource _toolTip1;

	private ToolTipSource _toolTip2;

	private IntVector2 _toolTipMouseLoc;

	/// <summary>
	/// Gets the ExplorationRules.
	/// </summary>
	public new ExplorationRules Rules => base.Rules.Exploration;

	/// <summary>
	/// Creates the ExplorationManager for the specified simulation.
	/// </summary>
	public ExplorationManager(SimRoot sim)
		: base(sim)
	{
		FixedUpdateBucket = 21;
		RenderBucket = -1006;
		InputBucket = 3;
		float radius = Rules.UnexploredRadius;
		_sectorSize = Rules.SectorSize;
		_minSector = (int)Mathx.Floor((0f - radius) / _sectorSize);
		_maxSector = (int)Mathx.Floor(radius / _sectorSize);
		int size = _maxSector - _minSector + 1;
		_exploredSectors = new Fast2DArray<bool>(size, size);
		_unexploredTex = App.Graphics.Textures.Create(new IntVector2(size, size) * Rules.UnexploredTextureSizeFactor, 1);
		if (SerialState.CurrentOperation == null)
		{
			Circle c = new Circle(in Vector2.Zero, radius);
			for (int x = _minSector; x <= _maxSector; x++)
			{
				int i = x - _minSector;
				for (int y = _minSector; y <= _maxSector; y++)
				{
					int j = y - _minSector;
					bool explored = !c.IntersectsWith(new Rect((float)x * _sectorSize, (float)y * _sectorSize, _sectorSize, _sectorSize));
					_exploredSectors[i, j] = explored;
					byte a = (byte)((!explored) ? byte.MaxValue : 0);
					SetUnexploredTexColor(i, j, new IntColor(byte.MaxValue, byte.MaxValue, byte.MaxValue, a));
				}
			}
		}
		_toolTip1 = new ToolTipSource(sim);
		_toolTip2 = new ToolTipSource(sim);
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this ExplorationManager.
	/// </summary>
	public void Dispose()
	{
		_unexploredTex.Dispose();
		foreach (BreadcrumbTrail trail in _breadcrumbTrails.Values)
		{
			trail.Dispose();
		}
	}

	/// <summary>
	/// Returns the integrity hash for the exploration state.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		for (int i = 0; i < _exploredSectors.Width; i++)
		{
			for (int j = 0; j < _exploredSectors.Height; j++)
			{
				_exploredSectors[i, j].GetIntegrityHash(iHash);
			}
		}
	}

	/// <summary>
	/// Returns whether the specified world-relative point is in explored space.
	/// </summary>
	public bool IsExplored(Vector2 worldPoint)
	{
		if (GameMode.DisableExploration.Confirmed)
		{
			return true;
		}
		int x = (int)Mathx.Floor(worldPoint.X / _sectorSize);
		if (x < _minSector || x > _maxSector)
		{
			return true;
		}
		int y = (int)Mathx.Floor(worldPoint.Y / _sectorSize);
		if (y < _minSector || y > _maxSector)
		{
			return true;
		}
		int i = x - _minSector;
		int j = y - _minSector;
		return _exploredSectors[i, j];
	}

	/// <summary>
	/// Returns whether any part of the specified world-relative shape is in explored space.
	/// </summary>
	public bool IsExplored<TShape>(TShape worldShape) where TShape : IBounded2DShape
	{
		if (GameMode.DisableExploration.Confirmed)
		{
			return true;
		}
		Rect bounds = worldShape.BoundingRect;
		int minX = Mathx.Clamp((int)Mathx.Floor(bounds.Left / _sectorSize), _minSector, _maxSector);
		int maxX = Mathx.Clamp((int)Mathx.Floor(bounds.Right / _sectorSize), _minSector, _maxSector);
		int minY = Mathx.Clamp((int)Mathx.Floor(bounds.Top / _sectorSize), _minSector, _maxSector);
		int maxY = Mathx.Clamp((int)Mathx.Floor(bounds.Bottom / _sectorSize), _minSector, _maxSector);
		for (int x = minX; x <= maxX; x++)
		{
			int i = x - _minSector;
			for (int y = minY; y <= maxY; y++)
			{
				int j = y - _minSector;
				if (_exploredSectors[i, j])
				{
					Rect r = new Rect((float)x * _sectorSize, (float)y * _sectorSize, _sectorSize, _sectorSize);
					if (worldShape.IntersectsWith(in r))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether any part of the specified world-relative shape is in unexplored space.
	/// </summary>
	public bool IsUnexplored<TShape>(TShape worldShape) where TShape : IBounded2DShape
	{
		if (GameMode.DisableExploration.Confirmed)
		{
			return false;
		}
		Rect bounds = worldShape.BoundingRect;
		int minX = Mathx.Clamp((int)Mathx.Floor(bounds.Left / _sectorSize), _minSector, _maxSector);
		int maxX = Mathx.Clamp((int)Mathx.Floor(bounds.Right / _sectorSize), _minSector, _maxSector);
		int minY = Mathx.Clamp((int)Mathx.Floor(bounds.Top / _sectorSize), _minSector, _maxSector);
		int maxY = Mathx.Clamp((int)Mathx.Floor(bounds.Bottom / _sectorSize), _minSector, _maxSector);
		for (int x = minX; x <= maxX; x++)
		{
			int i = x - _minSector;
			for (int y = minY; y <= maxY; y++)
			{
				int j = y - _minSector;
				if (!_exploredSectors[i, j])
				{
					Rect r = new Rect((float)x * _sectorSize, (float)y * _sectorSize, _sectorSize, _sectorSize);
					if (worldShape.IntersectsWith(in r))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Outputs the texture and world-to-UV transformation matrix for the "unexplored areas", if any.
	/// </summary>
	public void GetUnexploredTexture(out Texture? tex, out Matrix worldToUVTransform)
	{
		if (GameMode.DisableExploration.Confirmed)
		{
			tex = null;
			worldToUVTransform = Matrix.Identity;
		}
		else
		{
			tex = _unexploredTex;
			worldToUVTransform = Matrix.Translation(0.5f, 0.5f) * Matrix.Scaling(1f / (_sectorSize * (float)_unexploredTex.ActualSize.X / (float)Rules.UnexploredTextureSizeFactor), 1f / (_sectorSize * (float)_unexploredTex.ActualSize.Y / (float)Rules.UnexploredTextureSizeFactor)) * Matrix.Translation((0f - _sectorSize) / 2f, (0f - _sectorSize) / 2f);
		}
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		reader.ReflectiveRead(this);
		int size = _maxSector - _minSector + 1;
		if (_exploredSectors.Width != size || _exploredSectors.Height != size)
		{
			_exploredSectors = new Fast2DArray<bool>(size, size);
		}
		for (int i = 0; i < _exploredSectors.Width; i++)
		{
			for (int j = 0; j < _exploredSectors.Height; j++)
			{
				byte a = (byte)((!_exploredSectors[i, j]) ? byte.MaxValue : 0);
				SetUnexploredTexColor(i, j, new IntColor(byte.MaxValue, byte.MaxValue, byte.MaxValue, a));
			}
		}
	}

	/// <summary>
	/// Draws the nebulas onto the minimap.
	/// </summary>
	public void DrawOnMinimap(Color colorScale, RotRect viewRect)
	{
		Draw(colorScale, viewRect);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		UpdateExploredSectors();
		UpdateBreadcrumbTrails();
	}

	/// <summary>
	/// Updates the sectors that have been explored by the player.
	/// </summary>
	private void UpdateExploredSectors()
	{
		foreach (SightCircle sc in Sim.Ships.GetRadarCirclesForTeam(0, deterministic: true))
		{
			Rect bounds = sc.Circle.BoundingRect;
			int minX = Mathx.Clamp((int)Mathx.Floor(bounds.Left / _sectorSize), _minSector, _maxSector);
			int maxX = Mathx.Clamp((int)Mathx.Floor(bounds.Right / _sectorSize), _minSector, _maxSector);
			int minY = Mathx.Clamp((int)Mathx.Floor(bounds.Top / _sectorSize), _minSector, _maxSector);
			int maxY = Mathx.Clamp((int)Mathx.Floor(bounds.Bottom / _sectorSize), _minSector, _maxSector);
			for (int x = minX; x <= maxX; x++)
			{
				int i = x - _minSector;
				for (int y = minY; y <= maxY; y++)
				{
					int j = y - _minSector;
					if (!_exploredSectors[i, j])
					{
						Rect r = new Rect((float)x * _sectorSize, (float)y * _sectorSize, _sectorSize, _sectorSize);
						if (sc.Circle.IntersectsWith(in r))
						{
							_exploredSectors[i, j] = true;
							IntColor c = _unexploredTex[i * Rules.UnexploredTextureSizeFactor, j * Rules.UnexploredTextureSizeFactor];
							c.A = 0;
							SetUnexploredTexColor(i, j, c, 0.5);
						}
					}
				}
			}
		}
	}

	/// <summary>
	/// Updates the player's ships' breadcrumb trails.
	/// </summary>
	private void UpdateBreadcrumbTrails()
	{
		TempList<ObjectID> toRemove = null;
		foreach (var (id, trail) in _breadcrumbTrails)
		{
			if (Sim.IsObjectIDAvailable(id))
			{
				trail.Dispose();
				if (toRemove == null)
				{
					toRemove = TempList<ObjectID>.Alloc();
				}
				toRemove.Add(id);
			}
		}
		if (toRemove != null)
		{
			foreach (ObjectID id2 in toRemove)
			{
				_breadcrumbTrails.Remove(id2);
			}
			toRemove.Dispose();
		}
		foreach (Ship ship in Sim.Ships.LocalPlayerSignificantShips)
		{
			if (!_breadcrumbTrails.TryGetValue(ship.UniqueID, out BreadcrumbTrail trail2))
			{
				_breadcrumbTrails.Add(ship.UniqueID, trail2 = new BreadcrumbTrail());
			}
			Vector2 shipLoc = ship.DetWorldCenter;
			if (trail2.Count != 0)
			{
				BreadcrumbTrail breadcrumbTrail2 = trail2;
				if (!(shipLoc.DistanceSquaredTo(breadcrumbTrail2[breadcrumbTrail2.Count - 1]) > Rules.BreadcrumbPointDistance.Squared()))
				{
					continue;
				}
			}
			trail2.AddPoint(shipLoc);
		}
	}

	/// <summary>
	/// Smoothly transitions the color of the unexplored texture at the specified coordinate to the specified color.
	/// </summary>
	private async void SetUnexploredTexColor(int i, int j, IntColor endColor, Time lerpDuration)
	{
		IntColor startColor = _unexploredTex[i * Rules.UnexploredTextureSizeFactor, j * Rules.UnexploredTextureSizeFactor];
		Time startTime = App.Clock.Time;
		Time endTime = startTime + lerpDuration;
		while (App.Clock.Time < endTime)
		{
			float t = Mathx.InverseLerp(startTime, endTime, App.Clock.Time);
			SetUnexploredTexColor(i, j, IntColor.Lerp(startColor, endColor, t));
			await Sim.UntilDraw();
		}
		SetUnexploredTexColor(i, j, endColor);
	}

	/// <summary>
	/// Sets the color of the unexplored texture at the specified coordinate to the specified color.
	/// </summary>
	private void SetUnexploredTexColor(int i, int j, IntColor color)
	{
		i *= Rules.UnexploredTextureSizeFactor;
		j *= Rules.UnexploredTextureSizeFactor;
		for (int y = 0; y < Rules.UnexploredTextureSizeFactor; y++)
		{
			for (int x = 0; x < Rules.UnexploredTextureSizeFactor; x++)
			{
				_unexploredTex[i + x, j + y] = color;
			}
		}
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport? viewport, SceneCamera? camera, SceneRoot? root, RotRect viewRect)
	{
		Draw(Color.White, viewRect);
	}

	/// <summary>
	/// Draws the unexplored areas to the screen.
	/// </summary>
	private void Draw(Color colorScale, RotRect viewRect)
	{
		DrawUnexplored(colorScale, viewRect);
		DrawBreadcrumbs(colorScale);
	}

	/// <summary>
	/// Draws the unexplored areas to the screen.
	/// </summary>
	private void DrawUnexplored(Color colorScale, RotRect viewRect)
	{
		if (!GameMode.DisableExploration.Confirmed && IsUnexplored(viewRect))
		{
			App.Graphics.SetToMaterial(Rules.UnexploredMaterial);
			App.Graphics.Texture = _unexploredTex;
			Rect r = new Rect((float)_minSector * _sectorSize, (float)_minSector * _sectorSize, (float)_exploredSectors.Width * _sectorSize, (float)_exploredSectors.Height * _sectorSize);
			App.Graphics.Draw<Quad>(new Quad(r, colorScale));
		}
	}

	/// <summary>
	/// Draws the ship breadcrumb trails to the screen.
	/// </summary>
	private void DrawBreadcrumbs(Color colorScale)
	{
		if (!Settings.ShowBreadcrumbTrails)
		{
			return;
		}
		App.Graphics.SetToMaterial(Rules.BreadcrumbMaterial);
		App.Graphics.Color = colorScale;
		foreach (Ship ship in Sim.Ships.LocalPlayerSignificantShips)
		{
			if (ship.IsSelected && _breadcrumbTrails.TryGetValue(ship.UniqueID, out BreadcrumbTrail trail))
			{
				trail.Draw();
			}
		}
	}

	/// <summary>
	/// Handles user input. By overriding this method, this component will be automatically inserted into the
	/// SceneRoot's Inputables collection.
	/// </summary>
	protected override void Input(Vector2 worldMouseLoc, SceneViewport viewport, SceneRoot root)
	{
		if (Game != null && !Game.Gui.Reacted && !IsExplored(worldMouseLoc))
		{
			if ((IntVector2)App.Mouse.Location != _toolTipMouseLoc)
			{
				ToolTipSource toolTip = _toolTip2;
				ToolTipSource toolTip2 = _toolTip1;
				_toolTip1 = toolTip;
				_toolTip2 = toolTip2;
				_toolTipMouseLoc = App.Mouse.Location;
			}
			Game.Gui.SetGameObjectForToolTip(_toolTip1);
		}
	}
}
