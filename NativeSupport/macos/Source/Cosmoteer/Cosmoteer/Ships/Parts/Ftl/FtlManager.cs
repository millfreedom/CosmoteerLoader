using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Ships.Commands;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Ftl;

/// <summary>
/// Manages all of the operational FTL drives on a single ship.
/// </summary>
internal class FtlManager : PermanentShipComponent, IEnumerable<FtlDrive>, IEnumerable, FtlDrive.IFtlManagerMembers
{
	private readonly HashSet<FtlDrive> _ftlDrives = new HashSet<FtlDrive>();

	private float? _cachedJumpCostFactor;

	/// <summary>
	/// Gets whether the ship currently has any FTL drives.
	/// </summary>
	public bool HasFtlDrives => _ftlDrives.Count > 0;

	/// <summary>
	/// Gets whether the ship is currently ready to perform an FTL jump.
	/// </summary>
	public bool IsReadyToJump
	{
		get
		{
			if (HasFtlDrives && Ship.Commands.CanExecuteCommands)
			{
				return _ftlDrives.All((FtlDrive drive) => drive.IsReadyToJump);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this ship is preparing to perform an FTL jump.
	/// </summary>
	public bool IsPreparingToJump
	{
		get
		{
			if (!IsPreparingToLocalJump)
			{
				return IsPreparingToGateJump;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ship is preparing to perform an FTL local-jump.
	/// </summary>
	public bool IsPreparingToLocalJump
	{
		get
		{
			if (Ship.Commands.CurConfirmedCommand is FtlLocalJumpCommand fljc)
			{
				return fljc.IsValid();
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this ship is preparing to perform an FTL gate-jump.
	/// </summary>
	public bool IsPreparingToGateJump
	{
		get
		{
			if (Ship.Commands.CurConfirmedCommand is FtlGateJumpCommand { PreparingToJump: not false } fgjc)
			{
				return fgjc.IsValid();
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the progress towards being ready for an FTL jump as a number between 0 and 1.
	/// </summary>
	public float FtlReadinessProgress
	{
		get
		{
			float numerator = 0f;
			float denominator = 0f;
			foreach (FtlDrive drive in _ftlDrives)
			{
				numerator += drive.ReadinessNumerator;
				denominator += drive.ReadinessDenominator;
			}
			return numerator / denominator;
		}
	}

	/// <summary>
	/// Creates a new FTL manager component.
	/// </summary>
	public FtlManager(Ship ship)
		: base(ship)
	{
		FixedUpdateBucket = -8;
		RefreshFixedUpdatingEnabled();
		ship.Parts.PartsChanged += delegate
		{
			_cachedJumpCostFactor = null;
		};
		ship.Metadata.PlayerIndexChanged += delegate
		{
			RefreshFixedUpdatingEnabled();
		};
		ship.Components.Add(this);
	}

	/// <summary>
	/// Returns the total fuel stored in all of the ship's FTL drives.
	/// </summary>
	public int GetTotalFuel()
	{
		int total = 0;
		foreach (FtlDrive drive in _ftlDrives)
		{
			total += drive.Fuel;
		}
		return total;
	}

	/// <summary>
	/// Returns the FTL fuel cost to jump this ship to the specified node.
	/// </summary>
	public int GetTotalFtlMapJumpFuelCost(IList<MapNode> jumpPath)
	{
		if (jumpPath == null)
		{
			throw new ArgumentNullException("jumpPath");
		}
		if (!HasFtlDrives)
		{
			throw new InvalidOperationException("This ship has no FTL drives.");
		}
		int total = 0;
		for (int i = 0; i < jumpPath.Count - 1; i++)
		{
			float dist = jumpPath[i].Location.DistanceTo(jumpPath[i + 1].Location);
			total += GetFtlMapJumpFuelCost(dist);
		}
		return total;
	}

	/// <summary>
	/// Returns the FTL fuel cost to jump this ship the specified distance on the galaxy map.
	/// </summary>
	public int GetFtlMapJumpFuelCost(float mapDistance)
	{
		float valueOrDefault = _cachedJumpCostFactor.GetValueOrDefault();
		if (!_cachedJumpCostFactor.HasValue)
		{
			valueOrDefault = CalculateJumpCostFactor();
			_cachedJumpCostFactor = valueOrDefault;
		}
		float expDist = Mathx.Pow(mapDistance, Ship.Rules.MapJumpDistanceExponent);
		float distCost = Ship.Rules.MapJumpFuelCostPerMass + expDist * Ship.Rules.MapJumpFuelCostPerMassDistance;
		return (int)Mathx.Ceiling(_cachedJumpCostFactor.Value * distCost);
	}

	/// <summary>
	/// Returns the FTL fuel cost to jump this ship to the specified destination.
	/// </summary>
	public int GetFtlLocalJumpFuelCost(Ship dest, out float dist)
	{
		if (!HasFtlDrives)
		{
			throw new InvalidOperationException("This ship has no FTL drives.");
		}
		dist = Ship.DetWorldCenter.DistanceTo(dest.DetWorldCenter);
		return GetFtlLocalJumpFuelCost(dist);
	}

	/// <summary>
	/// Returns the FTL fuel cost to jump this ship to the specified destination.
	/// </summary>
	public int GetFtlLocalJumpFuelCost(Vector2 dest, out float dist)
	{
		if (!HasFtlDrives)
		{
			throw new InvalidOperationException("This ship has no FTL drives.");
		}
		dist = Ship.DetWorldCenter.DistanceTo(in dest);
		return GetFtlLocalJumpFuelCost(dist);
	}

	/// <summary>
	/// Returns the FTL fuel cost to jump this ship the specified distance across the sim map.
	/// </summary>
	public int GetFtlLocalJumpFuelCost(float distance)
	{
		float valueOrDefault = _cachedJumpCostFactor.GetValueOrDefault();
		if (!_cachedJumpCostFactor.HasValue)
		{
			valueOrDefault = CalculateJumpCostFactor();
			_cachedJumpCostFactor = valueOrDefault;
		}
		float expDist = Mathx.Pow(distance, Ship.Rules.LocalJumpDistanceExponent);
		float distCost = Ship.Rules.LocalJumpFuelCostPerMass + expDist * Ship.Rules.LocalJumpFuelCostPerMassDistance;
		return (int)Mathx.Ceiling(_cachedJumpCostFactor.Value * distCost);
	}

	/// <summary>
	/// Calculates the jump efficiency of this ship.
	/// </summary>
	public float CalculateJumpCostFactor()
	{
		if (!HasFtlDrives)
		{
			throw new InvalidOperationException("The ship has no FTL drives.");
		}
		float totalMass = 0f;
		float totalEfficiency = 0f;
		foreach (Part part in Ship.Parts)
		{
			foreach (IntVector2 item in part.PhysicalRect)
			{
				Vector2 cellCenter = (Vector2)item + Vector2.Half;
				float totalCellEfficiency = 0f;
				foreach (FtlDrive drive in _ftlDrives)
				{
					float dist = cellCenter.DistanceTo(drive.ShipLocation);
					totalCellEfficiency += drive.Rules.GetJumpEfficiency(dist);
				}
				totalMass += part.Rules.Density;
				totalEfficiency += Mathx.Min(totalCellEfficiency, 1f) * part.Rules.Density;
			}
		}
		return totalMass / totalEfficiency * totalMass;
	}

	/// <summary>
	/// Subtracts the specified amount of fuel from that stored in all of the ship's FTL drives.
	/// </summary>
	public void SubtractFuel(int fuel)
	{
		int total = GetTotalFuel();
		foreach (FtlDrive drive in _ftlDrives)
		{
			float proportion = ((total > 0) ? ((float)drive.Fuel / (float)total) : 0f);
			int amountThisDrive = Mathx.Min((int)Mathx.Ceiling((float)fuel * proportion), Mathx.Min(drive.Fuel, fuel));
			total -= drive.Fuel;
			drive.Fuel -= amountThisDrive;
			fuel -= amountThisDrive;
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the FTL drives on this ship.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the FTL drives on this ship.
	/// </summary>
	public IEnumerator<FtlDrive> GetEnumerator()
	{
		return _ftlDrives.GetEnumerator();
	}

	/// <summary>
	/// Should be called ONLY BY AN FTL DRIVE when it becomes operational.
	/// </summary>
	void FtlDrive.IFtlManagerMembers.OnFtlDriveOperational(FtlDrive drive)
	{
		if (drive == null)
		{
			throw new ArgumentNullException("drive");
		}
		if (drive.Ship != Ship)
		{
			throw new InvalidOperationException("The specified FTL drive does not belong to this manager's ship.");
		}
		if (!_ftlDrives.Add(drive))
		{
			throw new InvalidOperationException("The specified FTL drive is already managed by this manager.");
		}
		_cachedJumpCostFactor = null;
	}

	/// <summary>
	/// Should be called  ONLY BY AN FTL DRIVE when it becomes non-operational.
	/// </summary>
	void FtlDrive.IFtlManagerMembers.OnFtlDriveNonOperational(FtlDrive drive)
	{
		if (drive == null)
		{
			throw new ArgumentNullException("drive");
		}
		if (!_ftlDrives.Remove(drive))
		{
			throw new InvalidOperationException("The specified FTL drive is not managed by this manager.");
		}
		_cachedJumpCostFactor = null;
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		bool preparing = IsPreparingToJump && _HasSufficientFuel();
		foreach (FtlDrive drive in _ftlDrives)
		{
			drive.IsToggleOn = preparing;
		}
		bool _HasSufficientFuel()
		{
			if (!HasFtlDrives)
			{
				return false;
			}
			Command curConfirmedCommand = Ship.Commands.CurConfirmedCommand;
			if (curConfirmedCommand is FtlGateJumpCommand)
			{
				if (!Ship.IsHumanPlayerShip)
				{
					return true;
				}
				if (Game.DestinationMapNode.Confirmed == null)
				{
					return false;
				}
				using TempList<MapNode> path = TempList<MapNode>.Alloc();
				Game.Map.Nodes.FindPathTo(Game.DestinationMapNode.Confirmed, path, requireJumpable: true);
				int cost = GetTotalFtlMapJumpFuelCost(path);
				return cost <= GetTotalFuel();
			}
			if (curConfirmedCommand is FtlLocalJumpCommand cmd)
			{
				if (cmd.IsDoingJump)
				{
					return true;
				}
				Vector2? jumpDestination = cmd.GetJumpDestination();
				if (!jumpDestination.HasValue)
				{
					return false;
				}
				Vector2 dest = jumpDestination.GetValueOrDefault();
				int cost2 = GetFtlLocalJumpFuelCost(dest, out var _);
				return cost2 <= GetTotalFuel();
			}
			return false;
		}
	}

	/// <summary>
	/// Refreshes whether fixed updating is enabled or disabled.
	/// </summary>
	private void RefreshFixedUpdatingEnabled()
	{
		bool enable = !Ship.IsJunk;
		if (enable == FixedUpdatingEnabled)
		{
			return;
		}
		FixedUpdatingEnabled = enable;
		if (enable)
		{
			return;
		}
		foreach (FtlDrive drive in _ftlDrives)
		{
			drive.IsToggleOn = false;
		}
	}
}
