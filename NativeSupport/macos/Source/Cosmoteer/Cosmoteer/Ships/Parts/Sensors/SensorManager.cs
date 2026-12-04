using System;
using System.Collections;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Sensors;

/// <summary>
/// Manages all of the ship's sensors.
/// </summary>
internal class SensorManager : SimpleShipComponent, Sensor.ISensorManagerMembers, IReadOnlyCollection<Sensor>, IEnumerable<Sensor>, IEnumerable
{
	private readonly HashSet<Sensor> _sensors = new HashSet<Sensor>();

	private float? _sightRadius;

	private float? _radarRadius;

	/// <summary>
	/// Gets the number of Sensor components currently operational on the ship.
	/// </summary>
	public int Count => _sensors.Count;

	/// <summary>
	/// Gets the sight radius of the ship.
	/// </summary>
	public float SightRadius
	{
		get
		{
			if (!_sightRadius.HasValue)
			{
				float factor = Ship.Nebulas.SightRangeFactor;
				float shipRadius = Ship.WorldBoundingRadius;
				float r = shipRadius + Ship.Rules.BaseSightRadius * factor;
				foreach (Sensor s in _sensors)
				{
					r = Mathx.Max(r, shipRadius + s.Rules.SightRadius.GetValue(s.Part, 1f) * factor);
				}
				_sightRadius = r;
			}
			return _sightRadius.Value;
		}
	}

	/// <summary>
	/// Gets the radar (blip) radius of the ship.
	/// </summary>
	public float RadarRadius
	{
		get
		{
			if (!_radarRadius.HasValue)
			{
				float factor = Ship.Nebulas.RadarRangeFactor;
				float shipRadius = Ship.WorldBoundingRadius;
				float r = shipRadius + Ship.Rules.BaseRadarRadius * factor;
				foreach (Sensor s in _sensors)
				{
					r = Mathx.Max(r, shipRadius + s.Rules.RadarRadius.GetValue(s.Part, 1f) * factor);
				}
				_radarRadius = r;
			}
			return _radarRadius.Value;
		}
	}

	/// <summary>
	/// Gets the comms radius of the ship.
	/// </summary>
	public float CommsRadius => Mathx.Max(SightRadius, Ship.WorldBoundingRadius + Ship.Rules.MinCommsRadius);

	/// <summary>
	/// Gets the world-relative circle indicating the area that this ship can see.
	/// </summary>
	public Circle WorldSightCircle => new Circle(Ship.WorldCenter, SightRadius);

	/// <summary>
	/// Gets the deterministic world-relative circle indicating the area that this ship can see.
	/// </summary>
	public Circle DetWorldSightCircle => new Circle(Ship.DetWorldCenter, SightRadius);

	/// <summary>
	/// Gets the world-relative circle indicating the area that this ship can detect objects.
	/// </summary>
	public Circle WorldRadarCircle => new Circle(Ship.WorldCenter, RadarRadius);

	/// <summary>
	/// Gets the deterministic world-relative circle indicating the area that this ship can detect objects.
	/// </summary>
	public Circle DetWorldRadarCircle => new Circle(Ship.DetWorldCenter, RadarRadius);

	/// <summary>
	/// Gets the world-relative circle in which this ship can hail other ships.
	/// </summary>
	public Circle WorldCommsCircle => new Circle(Ship.WorldCenter, CommsRadius);

	/// <summary>
	/// Gets the deterministic world-relative circle in which this ship can hail other ships.
	/// </summary>
	public Circle DetWorldCommsCircle => new Circle(Ship.DetWorldCenter, CommsRadius);

	/// <summary>
	/// Creates the SensorManager for the specified ship.
	/// </summary>
	public SensorManager(Ship ship)
		: base(ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		ship.Parts.BoundingCircleChanged += OnPartsBoundingCircleChanged;
	}

	/// <summary>
	/// Generates the integrity hash for the ship's sensors.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_sensors.Count.GetIntegrityHash(iHash);
		SightRadius.GetIntegrityHash(iHash);
		RadarRadius.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the currently-operational Sensors on the ship.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the currently-operational Sensors on the ship.
	/// </summary>
	public IEnumerator<Sensor> GetEnumerator()
	{
		foreach (Sensor sensor in _sensors)
		{
			yield return sensor;
		}
	}

	/// <summary>
	/// Should be called *ONLY BY* a Sensor when it becomes operational.
	/// </summary>
	void Sensor.ISensorManagerMembers.AddSensor(Sensor s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		_sensors.Add(s);
		ClearCaches();
	}

	/// <summary>
	/// Should be called *ONLY BY* a Sensor when it becomes non-operational.
	/// </summary>
	void Sensor.ISensorManagerMembers.RemoveSensor(Sensor s)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		_sensors.Remove(s);
		ClearCaches();
	}

	/// <summary>
	/// Clears the sight radius cache, forcing it to be recalculated.
	/// </summary>
	public void ClearCaches()
	{
		_sightRadius = null;
		_radarRadius = null;
		if (Sim != null)
		{
			SimRoot sim = Sim;
			int team = Ship.Metadata.Team;
			sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				sim.Ships.InvalidateTeamSightAndRadarCircles(team);
			});
		}
	}

	/// <summary>
	/// Called when the ship's parts have changed.
	/// </summary>
	private void OnPartsBoundingCircleChanged(object? sender, EventArgs e)
	{
		ClearCaches();
	}
}
