using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Career;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Cosmoteer.Modes.Creative.Gui;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Special;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Geometry.Containers2D;
using Halfling.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// A doodads that displays an icon to represent of a point of interest.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "POI")]
internal class POIDoodad : Doodad, ITransformableSimObject, ISelectableSimObject, IDeletableSimObject, IConfigurableSimObject
{
	/// <summary>
	/// Provides information for the UI indicator displayed for the point of interest.
	/// </summary>
	public class POIIndicatorSource : ObjectIndicatorSource
	{
		/// <summary>
		/// Gets the POIDoodad indicated by this indicator source.
		/// </summary>
		public POIDoodad Doodad { get; }

		/// <summary>
		/// Gets the size of the indicator in UI units.
		/// </summary>
		public override float UISize => Doodad.Rules.HudIcon.Size.X;

		/// <summary>
		/// Gets the color of the indicator.
		/// </summary>
		public override Color Color => Doodad.Rules.OverrideHudIconColor ?? Settings.GetCurrentNeutralColor();

		/// <summary>
		/// Gets a number used to sort the indicators. Higher numbered indicators will appear on top of lower-numbered indicators.
		/// </summary>
		public override int Sort => -10000 + Doodad.Rules.IndicatorSort;

		/// <summary>
		/// Gets the ID used to tie-break indicator sorting when their main Sort values are equal.
		/// </summary>
		public override ObjectID SortTiebreaker => Doodad.UniqueID;

		/// <summary>
		/// Gets whether the indicator should have the default icon.
		/// </summary>
		public override bool HasDefaultIcon => true;

		/// <summary>
		/// Gets whether the indicator's icon should be rendered using the DrawCustomIcon() method.
		/// </summary>
		public override bool HasCustomIcon
		{
			get
			{
				Mission mission;
				return Doodad.GetMissionAssociation(out mission) != MissionAssociation.None;
			}
		}

		/// <summary>
		/// Gets the command context provided by the indicator, or null if it doesn't provide a command context.
		/// </summary>
		public override CommandContext CommandContext => new CommandContext.DoodadContext(Doodad);

		/// <summary>
		/// Creates a POIIndicatorSource.
		/// </summary>
		public POIIndicatorSource(POIDoodad doodad)
		{
			if (doodad == null)
			{
				throw new ArgumentNullException("doodad");
			}
			Doodad = doodad;
		}

		/// <summary>
		/// Returns whether the indicator should be displayed, or null if ShouldShowB() should be called to determine whether the indicator should be displayed.
		/// </summary>
		/// <param name="allowOffScreen">True if the indicator can be shown for off-screen objects.</param>
		/// <param name="isPingable">Whether the indicated object is currently valid to be pinged. A ping will be issued when this changes from false to true.</param>
		public override bool? ShouldShowA(out bool allowOffScreen, out bool isPingable)
		{
			allowOffScreen = false;
			isPingable = false;
			if (!Doodad.IsExplored && Doodad.IsUndiscovered)
			{
				return false;
			}
			POIDoodadRules.Parameters? parameters = Doodad.Parameters;
			if (parameters != null && parameters.ShowOnlyInFog)
			{
				return !Sim.Ships.LocalPlayerSightCirclesContains(Doodad.WorldLocation, deterministic: false);
			}
			return true;
		}

		/// <summary>
		/// Outputs the normal, highlighted, and pressed icon sprites for the indicator.
		/// </summary>
		public override void GetIcons(out ISprite normal, out ISprite highlighted, out ISprite pressed)
		{
			if (Doodad.IsUndiscovered && Doodad.Rules.UndiscoveredHudIcon != null)
			{
				normal = Doodad.Rules.UndiscoveredHudIcon;
				highlighted = Doodad.Rules.UndiscoveredHudIcon;
				pressed = Doodad.Rules.UndiscoveredHudIcon;
			}
			else
			{
				normal = Doodad.Rules.HudIcon;
				highlighted = Doodad.Rules.HudIcon;
				pressed = Doodad.Rules.HudIcon;
			}
		}

		/// <summary>
		/// Can be overridden to render a custom icon. The HasCustomIcon property should also be overridden.
		/// </summary>
		public override void DrawCustomIcon(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale, InputState inputState, bool isOffscreen)
		{
			bool tracked = Doodad.GetMissionAssociation(out Mission _) == MissionAssociation.Tracked;
			ISprite sprite = (tracked ? GameApp.Rules.CareerMode.Gui.Missions.TrackedMissionPOIIcon : GameApp.Rules.CareerMode.Gui.Missions.UntrackedMissionPOIIcon);
			Vector2 offset = (tracked ? GameApp.Rules.CareerMode.Gui.Missions.TrackedMissionPOIIconOffset : GameApp.Rules.CareerMode.Gui.Missions.UntrackedMissionPOIIconOffset);
			App.Graphics.SetToMaterial(sprite);
			Rect r = Rect.CenteredOn(uiScreenRect.Center + offset, sprite.Size);
			App.Graphics.Draw<Quad>(new Quad(r, sprite.VertexColor * colorScale, sprite.UVRect));
		}

		/// <summary>
		/// Returns the text to display when hovering the mouse cursor over the indicator.
		/// </summary>
		public override string? GetMouseoverText()
		{
			string text = ((!Doodad.IsUndiscovered) ? (Doodad.XmlSafeCustomName ?? Doodad.Rules.DescriptionKey?.Text) : (Doodad.Rules.UndiscoveredDescriptionKey?.Text ?? Doodad.XmlSafeCustomName ?? Doodad.Rules.DescriptionKey?.Text));
			Doodad.GetMissionAssociation(out Mission mission);
			if (mission != null)
			{
				text += $"\n<gray>{mission.Name}</gray>";
			}
			return text;
		}

		/// <summary>
		/// Will be called when the indicator is left-clicked.
		/// </summary>
		public override void OnClicked()
		{
			Doodad.FocusCamera();
		}

		/// <summary>
		/// Will be called when the indicator is focused.
		/// </summary>
		public override void OnFocusClicked()
		{
			Doodad.FocusCamera();
		}
	}

	private static readonly ConditionalWeakTable<SimRoot, GeoTree<POIDoodad, Circle>> s_undiscovered = new ConditionalWeakTable<SimRoot, GeoTree<POIDoodad, Circle>>();

	private POIDoodadConfigWindow? _configWindow;

	/// <summary>
	/// Gets the rules for this POI doodad.
	/// </summary>
	public new POIDoodadRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<POIDoodadRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the ObjectIndicatorSource for this doodad, or null if it doesn't have an indicator.
	/// </summary>
	public POIIndicatorSource? IndicatorSource { get; private set; }

	/// <summary>
	/// Gets the parameters for this doodad.
	/// </summary>
	[Serialize]
	public POIDoodadRules.Parameters? Parameters { get; init; }

	/// <summary>
	/// Gets or sets the custom name that will be shown for this POI doodad.
	/// </summary>
	[Serialize(Optional = true)]
	public string? CustomName { get; set; }

	/// <summary>
	/// Gets the CustomName but with XML-unsafe characters escaped.
	/// </summary>
	public string? XmlSafeCustomName
	{
		get
		{
			if (CustomName == null)
			{
				return null;
			}
			return StringTools.EscapeForXml(CustomName);
		}
	}

	/// <summary>
	/// Gets the ID of the landmark ship that, when discovered, will cause this POI doodad to be automatically removed.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? AutoRemoveWhenLandmarkDiscovered { get; private set; }

	/// <summary>
	/// Gets the ship that, when destroyed, will cause this POI doodad to be automatically removed.
	/// </summary>
	[Serialize(Optional = true)]
	public List<ObjectiveTargetShip>? AutoRemoveWhenShipsDestroyed { get; private set; }

	/// <summary>
	/// Gets or sets whether this point of interest has been discovered by the player.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsUndiscovered
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (!IsActive)
			{
				return;
			}
			if (field)
			{
				AddToUndiscovered();
				Undiscovered?.Invoke(this, EventArgs.Empty);
				return;
			}
			RemoveFromUndiscovered();
			Discovered?.Invoke(this, EventArgs.Empty);
			Game?.EventHub.OnPOIDiscovered(this);
			POIDoodadRules.Parameters? parameters = Parameters;
			if (parameters != null && parameters.AutoRemoveWhenDiscovered)
			{
				Sim?.Doodads.Remove(this, dispose: true);
			}
		}
	}

	/// <summary>
	/// Gets whether this doodad is currently in explored space.
	/// </summary>
	public bool IsExplored
	{
		get
		{
			if (!IsUndiscovered)
			{
				return true;
			}
			POIDoodadRules.Parameters? parameters = Parameters;
			if (parameters == null || !parameters.HideIfUnexplored)
			{
				return true;
			}
			if (!(Sim.Mode is CareerSimModeManager { Exploration: var exploration }))
			{
				return true;
			}
			return exploration.IsExplored(new Circle(Location, WorldUniformScale));
		}
	}

	/// <summary>
	/// Gets the world-relative selection rectangle that should be rendered when this object is selected.
	/// </summary>
	RotRect ISelectableSimObject.SelectionRect => new RotRect(Location, new Vector2(0.01f), Direction.Zero);

	/// <summary>
	/// Gets the world-relative center of this object.
	/// </summary>
	Vector2 ITransformableSimObject.WorldCenter => WorldLocation;

	/// <summary>
	/// Gets the world-relative scale of this object.
	/// </summary>
	float ITransformableSimObject.WorldScale => WorldUniformScale;

	/// <summary>
	/// Gets the minimum world-relative scale of this object.
	/// </summary>
	float ITransformableSimObject.MinWorldScale => 1f;

	/// <summary>
	/// Gets whether this object can be scaled.
	/// </summary>
	bool ITransformableSimObject.CanScale => false;

	/// <summary>
	/// Gets whether this object can be rotated.
	/// </summary>
	bool ITransformableSimObject.CanRotate => false;

	/// <summary>
	/// Invoked when this point of interest has been discovered by the player.
	/// </summary>
	public event EventHandler<EventArgs>? Discovered;

	/// <summary>
	/// Invoked when this point of interest has been un-discovered by the player.
	/// </summary>
	public event EventHandler<EventArgs>? Undiscovered;

	/// <summary>
	/// Creates a new POIDoodad.
	/// </summary>
	public POIDoodad(POIDoodadRules rules, Vector2 loc, POIDoodadRules.Parameters? parameters, ObjectID id = default(ObjectID), ObjectID? autoRemoveWhenLandmarkDiscovered = null, List<ObjectiveTargetShip>? autoRemoveWhenShipsDestroyed = null, HashSet<ID<SimObjectSpawner>>? spawnTags = null)
		: base(rules, id, spawnTags)
	{
		Parameters = parameters;
		Location = loc;
		AutoRemoveWhenLandmarkDiscovered = autoRemoveWhenLandmarkDiscovered;
		AutoRemoveWhenShipsDestroyed = autoRemoveWhenShipsDestroyed;
		IsUndiscovered = parameters?.Undiscovered ?? rules.DefaultToUndiscovered;
		CreateComponents();
	}

	/// <summary>
	/// Reads a POIDoodad from the specified reader.
	/// </summary>
	[GenericConstructor]
	public POIDoodad(GenericSerialReader reader)
		: base(reader)
	{
		Location = reader.ReadFromPath<Vector2>("Location");
		CreateComponents();
	}

	/// <summary>
	/// Creates any needed components.
	/// </summary>
	private void CreateComponents()
	{
		if (Rules.HudIcon != null)
		{
			NodeComponents components = Components;
			POIIndicatorSource item = (IndicatorSource = new POIIndicatorSource(this));
			components.Add(item);
		}
		Activated += OnActivated;
		Deactivated += OnDeactivated;
	}

	/// <summary>
	/// Generates the integrity hash for this Ship.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		Location.GetIntegrityHash(iHash);
		Rotation.GetIntegrityHash(iHash);
		Scale.GetIntegrityHash(iHash);
		AutoRemoveWhenLandmarkDiscovered.GetValueOrDefault().GetIntegrityHash(iHash);
		if (AutoRemoveWhenShipsDestroyed != null)
		{
			AutoRemoveWhenShipsDestroyed.Count.GetIntegrityHash(iHash);
			for (int i = 0; i < AutoRemoveWhenShipsDestroyed.Count; i++)
			{
				AutoRemoveWhenShipsDestroyed[i].GetIntegrityHash(iHash);
			}
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
		IsUndiscovered.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether and how this point of interest is associated with a current mission.
	/// </summary>
	public MissionAssociation GetMissionAssociation(out Mission? mission)
	{
		if (Game?.Mode is CareerGameModeManager mode)
		{
			return mode.Missions.GetMissionAssociation(this, out mission);
		}
		mission = null;
		return MissionAssociation.None;
	}

	/// <summary>
	/// Writes this doodad to the specified writer.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		writer.WriteToPath("Location", Location);
	}

	/// <summary>
	/// Returns whether this object intersects with the specified world-relative RotRect.
	/// </summary>
	bool ISelectableSimObject.IntersectsWith(RotRect rr)
	{
		return rr.Contains(Location);
	}

	/// <summary>
	/// Causes this object to remove itself from the game simulation.
	/// </summary>
	void IDeletableSimObject.DeleteSelf()
	{
		Sim.Doodads.Remove(this, dispose: true);
	}

	/// <summary>
	/// Attempts to set this object's local center, rotation, and scale. Use GetLocalTransform() to convert world coordinates to local coordinates.
	/// </summary>
	/// <returns>Whether the transform was successful.</returns>
	bool ITransformableSimObject.SetLocalTransform(Vector2 localCenter, Direction localRot, float localScale)
	{
		Location = localCenter;
		return true;
	}

	/// <summary>
	/// Draws a movement ghost at the specified location and rotation.
	/// </summary>
	void ITransformableSimObject.DrawGhost(Vector2 worldCenter, Direction worldRot, float worldScale, Color color)
	{
		if (Rules.HudIcon != null)
		{
			App.Graphics.SetToMaterial(Rules.HudIcon);
			Rect r = Rect.CenteredOn(in worldCenter, Sim.Viewport.TransformScreenOffsetToWorld(Game.Gui.TransformToPixels(Rules.HudIcon.Size)));
			Color c = Rules.HudIcon.Color * Settings.GetCurrentNeutralColor();
			c.A *= 0.5f;
			App.Graphics.Draw<Quad>(new Quad(r, c, Rules.HudIcon.UVRect));
		}
	}

	/// <summary>
	/// Shows a window that allows the player to further configure this object.
	/// </summary>
	void IConfigurableSimObject.ShowConfigWindow()
	{
		if (_configWindow != null)
		{
			Game.Gui.FloatingWindows.Children.RaiseToFront(_configWindow);
			return;
		}
		POIDoodadConfigWindow w = new POIDoodadConfigWindow(Game, this);
		Game.Gui.FloatingWindows.AddChild(w);
		w.ScreenRect = Rect.CenteredOn(Game.Gui.FloatingWindows.ScreenRect.Center, w.ScreenRect.Size);
		w.SelfActive = true;
		w.SelfDeactivated += delegate
		{
			_configWindow = null;
		};
		w.SelfRenderingDeactivated += delegate
		{
			w.Unparent();
		};
		_configWindow = w;
	}

	/// <summary>
	/// Marks all undiscovered POI whose discovery areas intersect the specified circle as discovered.
	/// </summary>
	public static void MarkAllDiscovered(SimRoot sim, I2DShape area)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (!s_undiscovered.TryGetValue(sim, out GeoTree<POIDoodad, Circle> tree))
		{
			return;
		}
		using TempList<Geo<POIDoodad, Circle>> found = TempList<Geo<POIDoodad, Circle>>.Alloc();
		tree.FindIntersectsWith(area, found);
		foreach (Geo<POIDoodad, Circle> item in found)
		{
			item.Object.IsUndiscovered = false;
		}
	}

	/// <summary>
	/// Called when this Doodad has been activated.
	/// </summary>
	private void OnActivated(object? sender, EventArgs e)
	{
		if (AutoRemoveWhenLandmarkDiscovered.HasValue && Game != null)
		{
			WeakEventHandler.Subscribe<EventHub, Landmark>(Game.EventHub, "LandmarkDiscovered", OnLandmarkDiscovered);
		}
		if (AutoRemoveWhenShipsDestroyed != null)
		{
			foreach (ObjectiveTargetShip ots in AutoRemoveWhenShipsDestroyed)
			{
				ots.Killed += OnAutoRemoveShipKilled;
				if (!ots.IsAlive)
				{
					OnAutoRemoveShipKilled(null, null);
				}
			}
		}
		if (IsUndiscovered)
		{
			AddToUndiscovered();
		}
	}

	/// <summary>
	/// Called when this Doodad has been deactivated.
	/// </summary>
	private void OnDeactivated(object? sender, EventArgs e)
	{
		Ship shipUnderPOI = Sim.Ships.DetFindUnderPoint(WorldLocation, approximate: true);
		if (shipUnderPOI != null)
		{
			MoveCommand.ReplaceMoveCommandsWith(UniqueID, shipUnderPOI);
		}
		if (AutoRemoveWhenLandmarkDiscovered.HasValue && Game != null)
		{
			WeakEventHandler.Unsubscribe<EventHub, Landmark>(Game.EventHub, "LandmarkDiscovered", OnLandmarkDiscovered);
		}
		if (AutoRemoveWhenShipsDestroyed != null)
		{
			foreach (ObjectiveTargetShip ots in AutoRemoveWhenShipsDestroyed)
			{
				ots.Killed -= OnAutoRemoveShipKilled;
			}
		}
		if (IsUndiscovered)
		{
			RemoveFromUndiscovered();
		}
	}

	/// <summary>
	/// Called when a landmark is discovered by the player.
	/// </summary>
	private void OnLandmarkDiscovered(object? sender, Landmark landmark)
	{
		if (landmark.Sim == Sim)
		{
			ObjectID uniqueID = landmark.Ship.UniqueID;
			ObjectID? autoRemoveWhenLandmarkDiscovered = AutoRemoveWhenLandmarkDiscovered;
			if (uniqueID == autoRemoveWhenLandmarkDiscovered)
			{
				IsUndiscovered = false;
				Sim?.Doodads.Remove(this, dispose: true);
			}
		}
	}

	/// <summary>
	/// Called when the auto-remove ship is destroyed.
	/// </summary>
	private void OnAutoRemoveShipKilled(object? sender, EventArgs? e)
	{
		if (AutoRemoveWhenShipsDestroyed.All((ObjectiveTargetShip ots) => !ots.IsAlive))
		{
			IsUndiscovered = false;
			Sim?.Doodads.Remove(this, dispose: true);
		}
	}

	/// <summary>
	/// Called when this POI should be added to the list of undiscovered POIs.
	/// </summary>
	private void AddToUndiscovered()
	{
		GeoTree<POIDoodad, Circle> tree = s_undiscovered.GetValue(Sim, (SimRoot s) => new GeoTree<POIDoodad, Circle>());
		tree.Add(this, GetDiscoveryArea());
	}

	/// <summary>
	/// Called when this POI should be removed from the list of undiscovered POIs.
	/// </summary>
	private void RemoveFromUndiscovered()
	{
		if (!s_undiscovered.TryGetValue(Sim, out GeoTree<POIDoodad, Circle> tree))
		{
			throw new Exception("Attempted to remove an undiscovered POIDoodad but the SimRoot had no tree.");
		}
		tree.RemoveObject(this);
	}

	/// <summary>
	/// Returns the circle which must intersect with the player's sight to be discovered.
	/// </summary>
	protected virtual Circle GetDiscoveryArea()
	{
		return new Circle(WorldLocation, 0f);
	}
}
