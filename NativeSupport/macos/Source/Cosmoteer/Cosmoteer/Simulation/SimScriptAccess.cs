using System;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Modes.Career;
using Cosmoteer.Resources;
using Cosmoteer.Scripting;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;

namespace Cosmoteer.Simulation;

/// <summary>
/// Exposes readonly game data to game scripts.
/// </summary>
[ScriptAccessible]
public class SimScriptAccess
{
	private readonly SimRoot _sim;

	public ShipScriptAccess? SelectedShip => _sim.PlayerInput.GetSingleSelectedShip()?.ScriptAccess;

	public int PlayerSignificantShipCount => Enumerable.Count(_sim.Ships.LocalPlayerShips, (Ship s) => s.IsSignificant);

	public double ClockTime => _sim.Clock.Time;

	public double LogicalTime => _sim.LogicalTime;

	public bool HasSelectedParts => _sim.PlayerInput.SelectedParts.Count > 0;

	public bool EnemyInSight => _sim.Ships.Any((Ship s) => s.IsSignificant && s.IsEnemiesWithLocalPlayer && s.IsWithinSightOfLocalPlayer);

	public bool EnemyDetected => _sim.Ships.Any((Ship s) => s.IsSignificant && s.IsEnemiesWithLocalPlayer && s.IsWithinRadarOfLocalPlayer);

	public bool JunkInSight => _sim.Ships.Any((Ship s) => s.IsJunk && s.IsWithinSightOfLocalPlayer);

	public bool NuggetsInSight => _sim.Nuggets.Any((Nugget n) => n.IsWithinSightOfLocalPlayer);

	public bool StationInSight => SpaceStation.GetStations(_sim, onlyOperating: true).Any((MetaSpaceStation ss) => ss.PhysicalShip?.IsWithinSightOfLocalPlayer ?? false);

	public bool IsWanted => (_sim.Mode as CareerSimModeManager)?.Wanted.IsLocalPlayerWanted ?? false;

	/// <summary>
	/// Creates a new SimScriptAccess for the specified simulation.
	/// </summary>
	internal SimScriptAccess(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		_sim = sim;
	}

	public bool HasShipClassInSight(string shipClassID)
	{
		ID<ShipRules> rulesID = new ID<ShipRules>(shipClassID);
		return _sim.Ships.Any((Ship s) => s.Rules.ID == rulesID && s.IsWithinSightOfLocalPlayer);
	}

	public bool HasShipClassWithCustomIconInSight(string shipClassID)
	{
		ID<ShipRules> rulesID = new ID<ShipRules>(shipClassID);
		return _sim.Ships.Any((Ship s) => s.Rules.ID == rulesID && s.SpecialShipIndicator != null && s.IsWithinSightOfLocalPlayer);
	}

	public bool HasShipWithLabelInSight(string label)
	{
		return _sim.Ships.Any((Ship s) => s.HasLabel(label) && s.IsWithinSightOfLocalPlayer);
	}
}
