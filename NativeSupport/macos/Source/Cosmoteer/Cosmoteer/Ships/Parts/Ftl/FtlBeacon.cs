using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Ftl;

/// <summary>
/// A part component that increases the sight radius of its ship.
/// </summary>
internal class FtlBeacon : OperationalPartComponent
{
	private static readonly ConditionalWeakTable<Ship, List<FtlBeacon>> s_shipFtlBeacons = new ConditionalWeakTable<Ship, List<FtlBeacon>>();

	/// <summary>
	/// Creates a new ftlBeacon component.
	/// </summary>
	public FtlBeacon(FtlBeaconRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Returns all of the FtlBeacon components attached to the specified ship.
	/// </summary>
	public static IEnumerable<FtlBeacon> GetAllOnShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipFtlBeacons.TryGetValue(ship, out List<FtlBeacon> ftlBeacons))
		{
			return ftlBeacons;
		}
		return Enumerable.Empty<FtlBeacon>();
	}

	/// <summary>
	/// Returns whether there are any FtlBeacon on the specified ship.
	/// </summary>
	public static bool HasOnShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipFtlBeacons.TryGetValue(ship, out List<FtlBeacon> list))
		{
			return list.Count > 0;
		}
		return false;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		List<FtlBeacon> ftlBeacons = s_shipFtlBeacons.GetValue(Ship, (Ship _) => new List<FtlBeacon>());
		ftlBeacons.Add(this);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		if (!s_shipFtlBeacons.TryGetValue(Ship, out List<FtlBeacon> ftlBeacons) || !ftlBeacons.Remove(this))
		{
			throw new InvalidOperationException("Wasn't associated with a ship.");
		}
	}
}
