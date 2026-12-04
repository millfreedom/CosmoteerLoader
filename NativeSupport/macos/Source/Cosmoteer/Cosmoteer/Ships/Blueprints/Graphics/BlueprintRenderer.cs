using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui.Build;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Timing;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// Renders the blueprints for a single ship to the screen.
/// </summary>
internal class BlueprintRenderer : SimpleShipComponent, IDisposable
{
	private const float BOUNDS_EXTEND = 3f;

	private static readonly Quad s_baseProhibitedQuad;

	private static readonly Quad s_baseDeletedTileQuad;

	private static readonly Quad s_baseDeletedHDoorQuad;

	private static readonly Quad s_baseDeletedVDoorQuad;

	private readonly HashSet<IGeometryRefreshable> _geometryRefreshes = new HashSet<IGeometryRefreshable>();

	private readonly PrimitiveManager<Quad> _prohibitedQuads = new PrimitiveManager<Quad>(App.Graphics, PerformanceMode.Static);

	private readonly MultiDictionary<IntVector2, ManagedPrimitive<Quad>> _prohibitedMPs = new MultiDictionary<IntVector2, ManagedPrimitive<Quad>>(allowDuplicateValues: true);

	private readonly PrimitiveManager<Quad> _deletedTileQuads = new PrimitiveManager<Quad>(App.Graphics, PerformanceMode.Static);

	private readonly Dictionary<IntVector2, ManagedPrimitive<Quad>> _deletedTileMPs = new Dictionary<IntVector2, ManagedPrimitive<Quad>>();

	private readonly Dictionary<DoorLocation, ManagedPrimitive<Quad>> _deletedDoorMPs = new Dictionary<DoorLocation, ManagedPrimitive<Quad>>();

	private readonly HashSet<IntRect> _deletedTileRefreshes = new HashSet<IntRect>();

	private readonly HashSet<DoorLocation> _deletedDoorRefreshes = new HashSet<DoorLocation>();

	private readonly HashSet<ICustomBlueprintRenderer> _customBlueprints = new HashSet<ICustomBlueprintRenderer>();

	private readonly ExternalBlueprintWallsManager _externalWalls;

	private BlueprintGraphicsMode? _mode;

	/// <summary>
	/// Gets the quad manager used to manage the lower part quads.
	/// </summary>
	public AtlasQuadManager PartQuads1 { get; }

	/// <summary>
	/// Gets the quad manager used to manage the upper part quads.
	/// </summary>
	public AtlasQuadManager PartQuads2 { get; }

	/// <summary>
	/// Gets the quad manager used to manage the invalid lower part quads.
	/// </summary>
	public AtlasQuadManager InvalidPartQuads1 { get; }

	/// <summary>
	/// Gets the quad manager used to manage the invalid upper part quads.
	/// </summary>
	public AtlasQuadManager InvalidPartQuads2 { get; }

	/// <summary>
	/// Gets the quad manager used to manage the external wall quads.
	/// </summary>
	public AtlasQuadManager ExternalWallQuads { get; }

	/// <summary>
	/// Gets the quad manager used to manager the door quads.
	/// </summary>
	public AtlasQuadManager DoorQuads { get; }

	/// <summary>
	/// Gets the quad manager used to manager the invalid door quads.
	/// </summary>
	public AtlasQuadManager InvalidDoorQuads { get; }

	/// <summary>
	/// Gets the rules governing this BlueprintRenderer.
	/// </summary>
	public ShipBlueprintRules Rules => Ship.Rules.Blueprints;

	/// <summary>
	/// Initializes the BlueprintRenderer class.
	/// </summary>
	static BlueprintRenderer()
	{
		BuildGuiRules rules = GameApp.Rules.Game.GameGui.Build;
		s_baseProhibitedQuad = new Quad(Rect.CenteredOn(in Vector2.Half, rules.ProhibitedZoneSprite.Size), rules.ProhibitedZoneSprite);
		s_baseDeletedTileQuad = new Quad(Rect.CenteredOn(in Vector2.Half, rules.DeletedTileSprite.Size), rules.DeletedTileSprite);
		s_baseDeletedHDoorQuad = new Quad(Rect.CenteredOn(in Vector2.Zero, in rules.DeletedHorizontalDoorSpriteSize), rules.DeletedTileSprite);
		s_baseDeletedVDoorQuad = new Quad(Rect.CenteredOn(in Vector2.Zero, in rules.DeletedVerticalDoorSpriteSize), rules.DeletedTileSprite);
	}

	/// <summary>
	/// Creates a new BlueprintRenderer component.
	/// </summary>
	public BlueprintRenderer(Ship ship)
		: base(ship)
	{
		PartQuads1 = new AtlasQuadManager(ship, PerformanceMode.Static);
		PartQuads2 = new AtlasQuadManager(ship, PerformanceMode.Static);
		InvalidPartQuads1 = new AtlasQuadManager(ship, PerformanceMode.Static);
		InvalidPartQuads2 = new AtlasQuadManager(ship, PerformanceMode.Static);
		ExternalWallQuads = new AtlasQuadManager(ship, PerformanceMode.Static);
		DoorQuads = new AtlasQuadManager(ship, PerformanceMode.Static);
		InvalidDoorQuads = new AtlasQuadManager(ship, PerformanceMode.Static);
		_externalWalls = new ExternalBlueprintWallsManager(ship);
		foreach (var (cat, cell) in ship.BlueprintParts.GetProhibitedCells())
		{
			AddProhibitedCell(cat, cell);
		}
		foreach (BlueprintPart bp in ship.BlueprintParts)
		{
			IntRect fullRect = bp.Rect;
			IntRect physicalRect = bp.PhysicalRect;
			if (!(fullRect != physicalRect))
			{
				continue;
			}
			foreach (IntVector2 cell2 in fullRect.Where((IntVector2 c) => !physicalRect.Contains(in c)))
			{
				AddProhibitedCell(default, cell2);
			}
		}
		foreach (Part part in ship.Parts)
		{
			_deletedTileRefreshes.Add(part.Rect);
		}
		foreach (Door door in ship.Doors)
		{
			_deletedDoorRefreshes.Add(door.Location);
		}
		ship.BlueprintParts.ProhibitedCellAdded += AddProhibitedCell;
		ship.BlueprintParts.ProhibitedCellRemoved += RemoveProhibitedCell;
		ship.BlueprintParts.PartAdded += (BlueprintPart p) =>
		{
			_deletedTileRefreshes.Add(p.Rect);
		};
		ship.BlueprintParts.PartRemoved += (BlueprintPart p) =>
		{
			_deletedTileRefreshes.Add(p.Rect);
		};
		ship.Parts.PartAdded += (Part p) =>
		{
			_deletedTileRefreshes.Add(p.Rect);
		};
		ship.Parts.PartRemoved += (Part p) =>
		{
			_deletedTileRefreshes.Add(p.Rect);
		};
		ship.BlueprintDoors.DoorAdded += (BlueprintDoor d) =>
		{
			_deletedDoorRefreshes.Add(d.Location);
		};
		ship.BlueprintDoors.DoorRemoved += (BlueprintDoor d) =>
		{
			_deletedDoorRefreshes.Add(d.Location);
		};
		ship.Doors.DoorAdded += (Door d) =>
		{
			_deletedDoorRefreshes.Add(d.Location);
		};
		ship.Doors.DoorRemoved += (Door d) =>
		{
			_deletedDoorRefreshes.Add(d.Location);
		};
	}

	/// <summary>
	/// Releases the video memory allocated by this blueprint renderer component.
	/// </summary>
	public void Dispose()
	{
		_prohibitedQuads.Dispose();
		_deletedTileQuads.Dispose();
		PartQuads1.Dispose();
		PartQuads2.Dispose();
		InvalidPartQuads1.Dispose();
		InvalidPartQuads2.Dispose();
		ExternalWallQuads.Dispose();
		DoorQuads.Dispose();
		InvalidDoorQuads.Dispose();
	}

	/// <summary>
	/// Draws the blueprints of the ship at the specified location and rotation.
	/// </summary>
	public void DrawBlueprintsAt(Vector2 location, Direction rotation, BlueprintGraphicsMode mode, bool valid, bool drawSpecialBlueprints, bool drawAtCenter)
	{
		if (Ship.BlueprintParts.Count == 0)
		{
			return;
		}
		RefreshGeometry(mode);
		Vector2 centerOffset = (drawAtCenter ? Ship.BlueprintParts.LocalCenter : Vector2.Zero);
		using (App.Graphics.PushTransformMultiply(Matrix.Translation(in location) * Matrix.Scaling(Ship.Scale) * Matrix.RotationZ(rotation) * Matrix.Translation(-centerOffset)))
		{
			App.Graphics.SetFloat(ShaderConstantIDs.FlickerTime, Settings.DontFlickerBlueprints ? ((Time)0f) : App.Clock.Time);
			App.Graphics.SetFloat(ShaderConstantIDs.FluctuationTime, Settings.DontFlashRedprints ? ((Time)0f) : App.Clock.Time);
			if (drawSpecialBlueprints)
			{
				foreach (ICustomBlueprintRenderer cbr in _customBlueprints)
				{
					cbr.DrawCustomBlueprint(Color.White);
				}
			}
			App.Graphics.SetToMaterial(valid ? Rules.Material : Rules.InvalidMaterial);
			PartQuads1.DrawForEachTexture(Rules.AtlasTextures);
			PartQuads2.DrawForEachTexture(Rules.AtlasTextures);
			ExternalWallQuads.DrawForEachTexture(Rules.AtlasTextures);
			if (InvalidPartQuads1.Count > 0 || InvalidPartQuads2.Count > 0 || InvalidDoorQuads.Count > 0)
			{
				App.Graphics.SetToMaterial(Rules.InvalidMaterial);
				InvalidPartQuads1.DrawForEachTexture(Rules.AtlasTextures);
				InvalidPartQuads2.DrawForEachTexture(Rules.AtlasTextures);
				InvalidDoorQuads.DrawForEachTexture(Rules.AtlasTextures);
			}
			App.Graphics.SetToMaterial(valid ? Rules.Material : Rules.InvalidMaterial);
			DoorQuads.DrawForEachTexture(Rules.AtlasTextures);
		}
	}

	/// <summary>
	/// Draws this ship's blueprint's prohibited zones at their current location.
	/// </summary>
	public void DrawProhibitedZones(float opacity)
	{
		using (App.Graphics.PushTransformMultiply(Ship.WorldTransform))
		{
			App.Graphics.SetToMaterial(Game.Rules.GameGui.Build.ProhibitedZoneSprite);
			GraphicsManager graphics = App.Graphics;
			graphics.Color *= new Color(1f, 1f, 1f, opacity);
			_prohibitedQuads.Draw(App.Graphics);
		}
	}

	/// <summary>
	/// Draws this ship's blueprints at their current location.
	/// </summary>
	public void DrawBlueprints(BlueprintGraphicsMode mode, float opacity)
	{
		RefreshGeometry(mode);
		using (App.Graphics.PushTransformMultiply(Ship.WorldTransform))
		{
			App.Graphics.SetFloat(ShaderConstantIDs.FlickerTime, Settings.DontFlickerBlueprints ? ((Time)0f) : App.Clock.Time);
			App.Graphics.SetFloat(ShaderConstantIDs.FluctuationTime, Settings.DontFlashRedprints ? ((Time)0f) : App.Clock.Time);
			Direction cameraRot = (Sim.Rendering.IsRenderingMiniview ? Game.Gui.Miniview.CameraRotation : Sim.Camera.Rotation);
			App.Graphics.SetMatrix(ShaderConstantIDs.InvShipRotMatrix, Matrix.RotationZ(0f - (float)Ship.Rotation + cameraRot));
			Color colorScale = new Color(1f, 1f, 1f, opacity);
			if (mode == BlueprintGraphicsMode.Delta && _deletedTileQuads.Count > 0)
			{
				App.Graphics.SetToMaterial(Game.Rules.GameGui.Build.DeletedTileSprite);
				GraphicsManager graphics = App.Graphics;
				graphics.Color *= new Color(1f, 1f, 1f, opacity);
				_deletedTileQuads.Draw(App.Graphics);
			}
			foreach (ICustomBlueprintRenderer cbr in _customBlueprints)
			{
				cbr.DrawCustomBlueprint(colorScale);
			}
			App.Graphics.SetToMaterial(Rules.Material);
			GraphicsManager graphics2 = App.Graphics;
			graphics2.Color *= colorScale;
			PartQuads1.DrawForEachTexture(Rules.AtlasTextures);
			PartQuads2.DrawForEachTexture(Rules.AtlasTextures);
			ExternalWallQuads.DrawForEachTexture(Rules.AtlasTextures);
			if (InvalidPartQuads1.Count > 0 || InvalidPartQuads2.Count > 0 || InvalidDoorQuads.Count > 0)
			{
				App.Graphics.SetToMaterial(Settings.ShowInvalidBlueprints ? Rules.InvalidMaterial : Rules.Material);
				GraphicsManager graphics3 = App.Graphics;
				graphics3.Color *= colorScale;
				InvalidPartQuads1.DrawForEachTexture(Rules.AtlasTextures);
				InvalidPartQuads2.DrawForEachTexture(Rules.AtlasTextures);
				InvalidDoorQuads.DrawForEachTexture(Rules.AtlasTextures);
			}
			App.Graphics.SetToMaterial(Rules.Material);
			GraphicsManager graphics4 = App.Graphics;
			graphics4.Color *= colorScale;
			DoorQuads.DrawForEachTexture(Rules.AtlasTextures);
		}
	}

	/// <summary>
	/// Flashes the specified part, indicating that it is invalid.
	/// </summary>
	/// <param name="flashProhibitedZone">If true, the specified part's invalid zone will also be flashed.</param>
	public static async Task FlashInvalidPart(CommonBasePart part, int count, Time interval, bool flashProhibitedZone, bool blueprintMode)
	{
		for (int i = 0; i < count; i++)
		{
			if (part.Game == null)
			{
				break;
			}
			await part.Sim.Overlays.UntilAfterDrawOverlays();
			float startTime = App.Clock.Time;
			while (App.Clock.Time < startTime + interval)
			{
				if (part.Game == null)
				{
					return;
				}
				using (App.Graphics.PushTransformMultiply(part.Ship.WorldTransform))
				{
					if (flashProhibitedZone)
					{
						App.Graphics.SetToMaterial(GameApp.Rules.Game.GameGui.Build.ProhibitedZoneSprite);
						foreach (ID<ProhibitCategory> cat in part.Rules.ShipRules.Blueprints.DrawProhibitedZoneCategories)
						{
							foreach (IntVector2 prohibitedCell in part.GetProhibitedCells(cat))
							{
								Rect r = new Rect((Vector2)prohibitedCell, in Vector2.One);
								App.Graphics.Draw<Quad>(new Quad(r, GameApp.Rules.Game.GameGui.Build.ProhibitedZoneSprite));
							}
						}
						IntRect fullRect = part.Rect;
						IntRect physicalRect = part.PhysicalRect;
						if (fullRect != physicalRect)
						{
							foreach (IntVector2 item in fullRect.Where((IntVector2 c) => !physicalRect.Contains(in c)))
							{
								Rect r2 = new Rect((Vector2)item, in Vector2.One);
								App.Graphics.Draw<Quad>(new Quad(r2, GameApp.Rules.Game.GameGui.Build.ProhibitedZoneSprite));
							}
						}
					}
					part.Rules.DrawBlueprint(part.Rect.TopLeft, (Direction)((float)Math.PI / 2f * (float)part.Rotation), part.Rotation, part.FlipX, valid: false, isAtCursor: false, _GetPartAt, _GetToggleMode, part.Ship);
				}
				await part.Sim.Overlays.UntilAfterDrawOverlays();
			}
			await App.Clock.UntilElapsed(interval);
		}
		PartInfo? _GetPartAt(IntVector2 loc, PartRectType prt)
		{
			BlueprintPart bp = part.Ship.BlueprintParts[loc + part.Location, prt];
			if (bp != null)
			{
				return bp;
			}
			return null;
		}
		int? _GetToggleMode(ID<PartToggleGuiRules> id)
		{
			(PartSaveData, ID<PartToggleGuiRules>) key = (new PartSaveData(part), id);
			return part.Ship.Metadata.PartUIToggleStates.Get(key, blueprintMode);
		}
	}

	/// <summary>
	/// Flashes the specified door, indicating that it is invalid.
	/// </summary>
	public static async Task FlashInvalidDoor(CommonBaseDoor door, int count, Time interval)
	{
		for (int i = 0; i < count; i++)
		{
			if (door.Ship == null)
			{
				break;
			}
			await door.Sim.Overlays.UntilAfterDrawOverlays();
			float startTime = App.Clock.Time;
			while (App.Clock.Time < startTime + interval)
			{
				if (door.Ship == null)
				{
					return;
				}
				using (App.Graphics.PushTransformMultiply(door.Ship.WorldTransform))
				{
					door.Rules.DrawBlueprint(door.Location.Center, 0f, door.Location.Orientation, Color.White, valid: false);
				}
				await door.Sim.Overlays.UntilAfterDrawOverlays();
			}
			await App.Clock.UntilElapsed(interval);
		}
	}

	/// <summary>
	/// Marks the specified cell as prohibited, drawing a prohibited underlay beneath it.
	/// </summary>
	public void AddProhibitedCell(ID<ProhibitCategory> category, IntVector2 cell)
	{
		if (!(category != default(ID<ProhibitCategory>)) || Rules.DrawProhibitedZoneCategories.Contains(category))
		{
			if (_prohibitedMPs.ContainsKey(cell))
			{
				ManagedPrimitive<Quad> mp = _prohibitedMPs[cell].First();
				_prohibitedMPs.Add(cell, mp);
				return;
			}
			Quad quad = s_baseProhibitedQuad;
			quad.OffsetPosition((Vector2)cell);
			ManagedPrimitive<Quad> mp2 = _prohibitedQuads.CreatePrimitive(quad);
			_prohibitedMPs.Add(cell, mp2);
		}
	}

	/// <summary>
	/// Unmarks the specified cell as prohibited.
	/// </summary>
	public void RemoveProhibitedCell(ID<ProhibitCategory> category, IntVector2 cell)
	{
		if (!(category != default(ID<ProhibitCategory>)) || Rules.DrawProhibitedZoneCategories.Contains(category))
		{
			ManagedPrimitive<Quad> mp = _prohibitedMPs[cell].First();
			_prohibitedMPs[cell].Remove(mp);
			if (!_prohibitedMPs.ContainsKey(cell))
			{
				_prohibitedMPs.Remove(cell);
				mp.Dispose();
			}
		}
	}

	/// <summary>
	/// Adds the specified custom blueprint renderer to be called when rendering the base blueprints.
	/// </summary>
	public void AddCustomBlueprintRenderer(ICustomBlueprintRenderer cbr)
	{
		if (cbr == null)
		{
			throw new ArgumentNullException("cbr");
		}
		_customBlueprints.Add(cbr);
	}

	/// <summary>
	/// Removes the specified custom blueprint renderer so that it is no longer called when rendering the base blueprints.
	/// </summary>
	public void RemoveCustomBlueprintRenderer(ICustomBlueprintRenderer cbr)
	{
		if (cbr == null)
		{
			throw new ArgumentNullException("cbr");
		}
		_customBlueprints.Remove(cbr);
	}

	/// <summary>
	/// Captures a screenshot of the blueprints into the specified render target.
	/// </summary>
	public void CaptureScreenShot(RenderTarget rt)
	{
		if (rt == null)
		{
			throw new ArgumentNullException("rt");
		}
		if (Ship.BlueprintParts.Count == 0)
		{
			return;
		}
		RefreshGeometry(BlueprintGraphicsMode.Full);
		int targetWidth = rt.SourceSize.X;
		int targetHeight = rt.SourceSize.Y;
		Rect rect = ((Rect)(Ship.BlueprintParts.BoundingRect ?? IntRect.Zero)).Inflate(3f, 3f);
		float viewScale = Mathx.Min((float)targetWidth / rect.Width, (float)targetHeight / rect.Height) / Ship.UniformScale;
		using (App.Graphics.BeginDraw())
		{
			IntRect? oldViewport = App.Graphics.Viewport;
			App.Graphics.Viewport = new IntRect(0, 0, targetWidth, targetHeight);
			using (App.Graphics.PushTransform())
			{
				using (App.Graphics.PushClipper())
				{
					using (App.Graphics.PushRenderTarget(rt))
					{
						App.Graphics.Transform = Matrix.Scaling(2f / (float)targetWidth * viewScale, -2f / (float)targetHeight * viewScale);
						App.Graphics.Clipper = null;
						App.Graphics.Clear(Color.Zero, 1f, 0);
						DrawBlueprintsAt(Vector2.Zero, Direction.Zero, BlueprintGraphicsMode.Full, valid: true, drawSpecialBlueprints: false, drawAtCenter: true);
					}
				}
			}
			App.Graphics.Viewport = oldViewport;
		}
	}

	/// <summary>
	/// Captures a full-size screenshot of this ship's blueprints and returns it as a texture.
	/// </summary>
	public Texture CaptureFullSizeScreenShot()
	{
		Rect rect = ((Rect)(Ship.BlueprintParts.BoundingRect ?? IntRect.Zero)).Inflate(3f, 3f);
		rect.Location *= Ship.Scale;
		rect.Size *= Ship.Scale;
		IntVector2 imageSize = (IntVector2)ILSpyHelper_AsRefReadOnly(rect.Size) * 64;
		imageSize.X = Mathx.Min(imageSize.X, App.Graphics.Capabilities.MaxTextureSize.X);
		imageSize.Y = Mathx.Min(imageSize.Y, App.Graphics.Capabilities.MaxTextureSize.Y);
		RenderTarget rt = App.Graphics.CreateRenderTarget(imageSize);
		CaptureScreenShot(rt);
		return rt;
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Registers the specified object as one needing its render geometry refreshed before this ship renders itself.
	/// Once the object is refreshed, it will need to be re-registered.
	/// </summary>
	/// <returns>True if the object was not already registered to be refreshed.</returns>
	public bool RegisterGeometryRefresh(IGeometryRefreshable toRefresh)
	{
		return _geometryRefreshes.Add(toRefresh);
	}

	/// <summary>
	/// Unregisters the specified object so that its geometry will no longer be refreshed.
	/// </summary>
	/// <returns>True if the object was indeed registered to be refreshed.</returns>
	public bool UnregisterGeometryRefresh(IGeometryRefreshable toRefresh)
	{
		return _geometryRefreshes.Remove(toRefresh);
	}

	/// <summary>
	/// Refreshes the geometry of all objects needing a refresh.
	/// </summary>
	private void RefreshGeometry(BlueprintGraphicsMode mode)
	{
		if (mode != _mode)
		{
			foreach (BlueprintPart bp in Ship.BlueprintParts)
			{
				bp.RefreshVisibility(mode, refreshDoors: false);
			}
			foreach (BlueprintDoor bd in Ship.BlueprintDoors)
			{
				bd.RefreshVisibility(mode);
			}
			_externalWalls.RefreshVisibility(mode);
			_mode = mode;
		}
		foreach (IntRect r in _deletedTileRefreshes)
		{
			RefreshDeletedTiles(r);
			foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(r))
			{
				_deletedDoorRefreshes.Add(doorLoc);
			}
		}
		_deletedTileRefreshes.Clear();
		foreach (DoorLocation dl in _deletedDoorRefreshes)
		{
			RefreshDeletedDoorLoc(dl);
		}
		_deletedDoorRefreshes.Clear();
		foreach (IGeometryRefreshable toRefresh in _geometryRefreshes)
		{
			toRefresh.RefreshGeometry(Ship);
		}
		_geometryRefreshes.Clear();
	}

	/// <summary>
	/// Refreshes the deleted tile sprites for the specified part.
	/// </summary>
	private void RefreshDeletedTiles(IntRect rect)
	{
		foreach (IntVector2 cell in rect)
		{
			RefreshDeletedTile(cell);
		}
	}

	/// <summary>
	/// Refreshes the presence of the "deleted tile" sprite for the specified cell.
	/// </summary>
	private void RefreshDeletedTile(IntVector2 cell)
	{
		ManagedPrimitive<Quad> mp2;
		if (ShouldHaveDeletedTileSprite(cell))
		{
			if (!_deletedTileMPs.ContainsKey(cell))
			{
				Quad quad = s_baseDeletedTileQuad;
				quad.OffsetPosition((Vector2)cell);
				ManagedPrimitive<Quad> mp = _deletedTileQuads.CreatePrimitive(quad);
				_deletedTileMPs.Add(cell, mp);
			}
		}
		else if (_deletedTileMPs.Remove(cell, out mp2))
		{
			mp2.Dispose();
		}
	}

	/// <summary>
	/// Returns whether the specified cell should have a "deleted tile" sprite on it.
	/// </summary>
	private bool ShouldHaveDeletedTileSprite(IntVector2 cell)
	{
		Part existing = Ship.Parts[cell];
		if (existing == null || existing.MatchingBlueprintPart != null)
		{
			return false;
		}
		return !Ship.BlueprintParts.HasPartAt(cell);
	}

	/// <summary>
	/// Refreshes the presence of the "deleted door" sprite for the specified cell.
	/// </summary>
	private void RefreshDeletedDoorLoc(DoorLocation doorLoc)
	{
		ManagedPrimitive<Quad> mp2;
		if (ShouldHaveDeletedDoorSprite(doorLoc))
		{
			if (!_deletedDoorMPs.ContainsKey(doorLoc))
			{
				Quad quad = doorLoc.Orientation switch
				{
					DoorOrientation.Horizontal => s_baseDeletedHDoorQuad, 
					DoorOrientation.Vertical => s_baseDeletedVDoorQuad, 
					_ => throw new ArgumentOutOfRangeException(), 
				};
				quad.OffsetPosition(doorLoc.Center);
				ManagedPrimitive<Quad> mp = _deletedTileQuads.CreatePrimitive(quad);
				_deletedDoorMPs.Add(doorLoc, mp);
			}
		}
		else if (_deletedDoorMPs.Remove(doorLoc, out mp2))
		{
			mp2.Dispose();
		}
	}

	/// <summary>
	/// Returns whether the specified door location should have a "deleted door" sprite on it.
	/// </summary>
	private bool ShouldHaveDeletedDoorSprite(DoorLocation doorLoc)
	{
		Door existing = Ship.Doors[doorLoc];
		if (existing == null || existing.MatchingBlueprintDoor != null)
		{
			return false;
		}
		Part p1 = Ship.Parts[doorLoc.Cell];
		if (p1 == null || p1.MatchingBlueprintPart != null)
		{
			Part p2 = Ship.Parts[doorLoc.OppositeCell];
			if (p2 != null)
			{
				return p2.MatchingBlueprintPart != null;
			}
			return true;
		}
		return false;
	}
}
