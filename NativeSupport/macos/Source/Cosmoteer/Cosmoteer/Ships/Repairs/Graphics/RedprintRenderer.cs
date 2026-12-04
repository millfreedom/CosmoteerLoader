using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Timing;

namespace Cosmoteer.Ships.Repairs.Graphics;

/// <summary>
/// Renders the repairable "redprints" for a single ship to the screen.
/// </summary>
internal class RedprintRenderer : SimpleShipComponent, IDisposable
{
	private readonly HashSet<IGeometryRefreshable> _geometryRefreshes = new HashSet<IGeometryRefreshable>();

	private readonly HashSet<Part> _damagedParts = new HashSet<Part>();

	private readonly HashSet<Part> _softRepairableParts = new HashSet<Part>();

	private readonly Dictionary<Part, ManagedShipQuad> _repairableQuads = new Dictionary<Part, ManagedShipQuad>();

	private readonly Dictionary<Part, ManagedShipQuad> _repairingPartQuads = new Dictionary<Part, ManagedShipQuad>();

	private readonly ExternalRedprintWallsManager _externalWalls;

	private bool _hasDoneInitialRefresh;

	/// <summary>
	/// Gets the quad manager used to manage the part quads.
	/// </summary>
	public AtlasQuadManager PartQuads { get; }

	/// <summary>
	/// Gets the quad manager used to manage the external wall quads.
	/// </summary>
	public AtlasQuadManager ExternalWallQuads { get; }

	/// <summary>
	/// Gets the quad manager used to manager the door quads.
	/// </summary>
	public AtlasQuadManager DoorQuads { get; }

	/// <summary>
	/// Gets the quad manager used to manage the indicator quads.
	/// </summary>
	public AtlasQuadManager IndicatorQuads { get; }

	/// <summary>
	/// Gets the rules governing this RedprintRenderer.
	/// </summary>
	public ShipRedprintRules Rules => Ship.Rules.Redprints;

	/// <summary>
	/// Creates the RedprintRenderer.
	/// </summary>
	public RedprintRenderer(Ship ship)
		: base(ship)
	{
		PartQuads = new AtlasQuadManager(ship, PerformanceMode.Static);
		ExternalWallQuads = new AtlasQuadManager(ship, PerformanceMode.Static);
		DoorQuads = new AtlasQuadManager(ship, PerformanceMode.Static);
		IndicatorQuads = new AtlasQuadManager(ship, PerformanceMode.Static);
		_externalWalls = new ExternalRedprintWallsManager(ship);
		foreach (Part part in ship.Parts.RepairableParts.DamagedRepairableParts)
		{
			OnDamagedPartAdded(part);
		}
		foreach (Part part2 in ship.Parts.RepairableParts.SoftRepairableParts)
		{
			OnSoftRepairablePartAdded(part2);
		}
		ConstructionManager cm = ship.OptionalConstructionManager;
		if (cm != null)
		{
			foreach (QueuedPartRepair qpr in cm.QueuedPartRepairs)
			{
				OnPartRepairQueued(qpr);
			}
		}
		ship.Parts.RepairableParts.DamagedPartAdded += OnDamagedPartAdded;
		ship.Parts.RepairableParts.DamagedPartRemoved += OnDamagedPartRemoved;
		ship.Parts.RepairableParts.SoftRepairablePartAdded += OnSoftRepairablePartAdded;
		ship.Parts.RepairableParts.SoftRepairablePartRemoved += OnSoftRepairablePartRemoved;
	}

	/// <summary>
	/// Releases the video memory allocated by this redprint renderer component.
	/// </summary>
	public void Dispose()
	{
		PartQuads.Dispose();
		ExternalWallQuads.Dispose();
		DoorQuads.Dispose();
		IndicatorQuads.Dispose();
	}

	/// <summary>
	/// Draws the ghost of the redprints at the specified location and rotation.
	/// </summary>
	public void DrawRedprintsGhost(Vector2 location, Direction rotation, Color color, float scale = 1f, Vector2? customCenterOffset = null)
	{
		RefreshGeometry();
		Vector2 centerOffset = customCenterOffset ?? Ship.BlueprintParts.LocalCenter;
		using (App.Graphics.PushTransformMultiply(Matrix.Translation(in location) * Matrix.RotationZ(rotation) * Matrix.Scaling(Ship.Scale * scale) * Matrix.Translation(-centerOffset)))
		{
			App.Graphics.SetFloat(ShaderConstantIDs.FluctuationTime, Settings.DontFlashRedprints ? ((Time)0f) : App.Clock.Time);
			App.Graphics.SetToMaterial(Rules.Material);
			App.Graphics.Color = color;
			PartQuads.DrawForEachTexture(Rules.AtlasTextures);
			ExternalWallQuads.DrawForEachTexture(Rules.AtlasTextures);
			DoorQuads.DrawForEachTexture(Rules.AtlasTextures);
		}
	}

	/// <summary>
	/// Draws this ship's redprints at their current location.
	/// </summary>
	public void DrawRedprints(float opacity)
	{
		RefreshGeometry();
		using (App.Graphics.PushTransformMultiply(Ship.WorldTransform))
		{
			App.Graphics.SetFloat(ShaderConstantIDs.FluctuationTime, Settings.DontFlashRedprints ? ((Time)0f) : App.Clock.Time);
			Direction cameraRot = (Sim.Rendering.IsRenderingMiniview ? Game.Gui.Miniview.CameraRotation : Sim.Camera.Rotation);
			App.Graphics.SetMatrix(ShaderConstantIDs.InvShipRotMatrix, Matrix.RotationZ(0f - (float)Ship.Rotation + cameraRot));
			App.Graphics.SetToMaterial(Rules.Material);
			GraphicsManager graphics = App.Graphics;
			graphics.Color *= new Color(1f, 1f, 1f, opacity);
			PartQuads.DrawForEachTexture(Rules.AtlasTextures);
			ExternalWallQuads.DrawForEachTexture(Rules.AtlasTextures);
			DoorQuads.DrawForEachTexture(Rules.AtlasTextures);
			App.Graphics.SetToMaterial(Rules.IndicatorsMaterial);
			GraphicsManager graphics2 = App.Graphics;
			graphics2.Color *= new Color(1f, 1f, 1f, opacity);
			IndicatorQuads.DrawForEachTexture(Rules.IndicatorsAtlasTextures);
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
	/// Will be called when the ConstructionManager component for the ship is created.
	/// </summary>
	public void OnConstructionManagerCreated(ConstructionManager cm)
	{
		cm.PartRepairQueued += OnPartRepairQueued;
		cm.PartRepairUnqueued += OnPartRepairUnqueued;
	}

	/// <summary>
	/// Called when a physical part on the ship becomes damaged or a damaged part is added to the ship.
	/// </summary>
	private void OnDamagedPartAdded(Part part)
	{
		if (!part.Flags.HasFlag(PartFlags.SpawnedFromDestroyed))
		{
			_damagedParts.Add(part);
			if (!_repairableQuads.ContainsKey(part))
			{
				ManagedShipQuad quad = new ManagedShipQuad(IndicatorQuads, Rules.RepairIndicatorSprite, 0, flipU: false, ((Rect)part.PhysicalRect).Center, Vector2.Zero, Direction.Zero, Ship.WorldUniformScale, Color.White, 0f, 1f, App.Clock);
				_repairableQuads.Add(part, quad);
			}
		}
	}

	/// <summary>
	/// Called when a physical part on the ship becomes undamaged or a damaged part is removed from the ship.
	/// </summary>
	private void OnDamagedPartRemoved(Part part)
	{
		if (!part.Flags.HasFlag(PartFlags.SpawnedFromDestroyed) && _damagedParts.Remove(part) && !_softRepairableParts.Contains(part))
		{
			_repairableQuads.Remove(part, out ManagedShipQuad quad);
			quad.Sprite = null;
		}
	}

	private void OnSoftRepairablePartAdded(Part part)
	{
		if (!part.Flags.HasFlag(PartFlags.SpawnedFromDestroyed))
		{
			_softRepairableParts.Add(part);
			if (!_repairableQuads.ContainsKey(part))
			{
				ManagedShipQuad quad = new ManagedShipQuad(IndicatorQuads, Rules.RepairIndicatorSprite, 0, flipU: false, ((Rect)part.PhysicalRect).Center, Vector2.Zero, Direction.Zero, Ship.WorldUniformScale, Color.White, 0f, 1f, App.Clock);
				_repairableQuads.Add(part, quad);
			}
		}
	}

	private void OnSoftRepairablePartRemoved(Part part)
	{
		if (!part.Flags.HasFlag(PartFlags.SpawnedFromDestroyed) && _softRepairableParts.Remove(part) && !_damagedParts.Contains(part))
		{
			_repairableQuads.Remove(part, out ManagedShipQuad quad);
			quad.Sprite = null;
		}
	}

	/// <summary>
	/// Called when a part is queued for repair.
	/// </summary>
	private void OnPartRepairQueued(QueuedPartRepair qpr)
	{
		ManagedShipQuad quad = new ManagedShipQuad(IndicatorQuads, Rules.RepairingIndicatorSprite, 0, flipU: false, ((Rect)qpr.Part.PhysicalRect).Center, Vector2.Zero, Direction.Zero, Ship.WorldUniformScale, Color.White, 0f, 1f, App.Clock);
		_repairingPartQuads.Add(qpr.Part, quad);
	}

	/// <summary>
	/// Called when a part repair is removed from the queue.
	/// </summary>
	private void OnPartRepairUnqueued(QueuedPartRepair qpr)
	{
		ManagedShipQuad quad = _repairingPartQuads[qpr.Part];
		quad.Sprite = null;
		_repairingPartQuads.Remove(qpr.Part);
	}

	/// <summary>
	/// Refreshes the geometry of all objects needing a refresh.
	/// </summary>
	private void RefreshGeometry()
	{
		if (!_hasDoneInitialRefresh)
		{
			foreach (DestroyedPart dp in Ship.DestroyedParts)
			{
				foreach (IGeometryRefreshable gr in dp.Components.OfType<IGeometryRefreshable>())
				{
					gr.RefreshGeometry(Ship);
				}
			}
			foreach (DestroyedDoor dd in Ship.DestroyedDoors)
			{
				((IGeometryRefreshable)dd).RefreshGeometry(Ship);
			}
			((IGeometryRefreshable)_externalWalls).RefreshGeometry(Ship);
			_hasDoneInitialRefresh = true;
		}
		foreach (IGeometryRefreshable toRefresh in _geometryRefreshes)
		{
			toRefresh.RefreshGeometry(Ship);
		}
		_geometryRefreshes.Clear();
	}
}
