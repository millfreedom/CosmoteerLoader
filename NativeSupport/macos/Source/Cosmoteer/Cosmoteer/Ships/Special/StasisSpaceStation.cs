using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// A special StasisSpawner component that allows the spawner to function as an interactive space station.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class StasisSpaceStation : StasisLandmark, IAvoidableDoodad
{
	/// <summary>
	/// Gets or sets whether this space station is currently operating and can perform station services.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsOperating { get; set; }

	/// <summary>
	/// Gets the color of the indicator.
	/// </summary>
	public override Color Color
	{
		get
		{
			if (Game.Gui.GetSelectionState() is LocalFtlJumpState && IsValidFtlDestinationForLocalPlayer())
			{
				return Game.Gui.Rules.FtlPointColor;
			}
			if (!Sim.Mode.AreEnemies(StasisSpawner.ObjectAllegiance, Game.LocalPlayerIndex))
			{
				return GameApp.Rules.Game.GameGui.ObjectIndicators.SpaceStationColor;
			}
			return Settings.GetCurrentEnemyColor();
		}
	}

	/// <summary>
	/// Gets the circular area that ships should avoid.
	/// </summary>
	Circle IAvoidableDoodad.WorldCircle => new Circle(StasisSpawner.Location, GameApp.Rules.CareerMode.AIStationAvoidanceDistance);

	/// <summary>
	/// Gets the mass of this doodad.
	/// </summary>
	float IAvoidableDoodad.Mass => float.PositiveInfinity;

	/// <summary>
	/// Gets the velocity at which this doodad is moving.
	/// </summary>
	Vector2 IAvoidableDoodad.LinearVelocity => Vector2.Zero;

	/// <summary>
	/// Creates a new StasisSpaceStation.
	/// </summary>
	public StasisSpaceStation(StasisSpawner ss, ITextProvider? name, StasisLandmarkIcons? icons, bool isFtlPoint)
		: base(ss, name, icons, isFtlPoint)
	{
	}

	/// <summary>
	/// Returns whether this doodad matches any of the specified tags.
	/// </summary>
	bool IAvoidableDoodad.MatchesTags(HashSet<ID<SimObjectSpawner>>? tags)
	{
		HashSet<ID<SimObjectSpawner>> currentTags = null;
		if (StasisSpawner is StasisShipSpawner shs)
		{
			currentTags = shs.Tags;
		}
		else if (StasisSpawner is SimStasisManager.SerializedStasisShip sss)
		{
			currentTags = sss.Tags;
		}
		if (tags != null && currentTags != null)
		{
			return tags.Overlaps(currentTags);
		}
		return false;
	}

	/// <summary>
	/// Returns the StasisSpaceStation component attached to the specified spawner, or null if there is none.
	/// </summary>
	public static StasisSpaceStation? GetStation(StasisSpawner spawner, bool onlyOperating)
	{
		if (spawner == null)
		{
			throw new ArgumentNullException("spawner");
		}
		StasisSpaceStation ret = StasisLandmark.GetLandmark(spawner) as StasisSpaceStation;
		if (onlyOperating && (ret == null || !ret.IsOperating))
		{
			return null;
		}
		return ret;
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated3()
	{
		SpaceStation.RegisterStasisStation(Sim, this);
		Sim.Doodads.AddAvoidableDoodad(this);
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentDeactivated3()
	{
		Sim.Doodads.RemoveAvoidableDoodad(this);
		SpaceStation.UnregisterStasisStation(Sim, this);
	}
}
