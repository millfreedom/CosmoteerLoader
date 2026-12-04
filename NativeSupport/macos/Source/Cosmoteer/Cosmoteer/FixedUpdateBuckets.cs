using System;
using System.Reflection;

namespace Cosmoteer;

/// <summary>
/// Contains fixed update bucket constants.
/// </summary>
internal static class FixedUpdateBuckets
{
	public const int PreFixedUpdate1 = -10000;

	public const int PreFixedUpdate2 = -9999;

	public const int DirectControlToggles = -28;

	public const int TradeRoutes = -27;

	public const int Timers = -26;

	public const int ConvertResourcesEarly = -25;

	public const int ConvertResources = -24;

	public const int RailgunProjectiles = -23;

	public const int Oscillators = -22;

	public const int SpinDownFTL = -21;

	public const int UpdateFixtures1 = -20;

	public const int ShipAI = -19;

	public const int PathContiguity = -18;

	public const int Resources = -17;

	public const int Construction = -16;

	public const int Jobs = -15;

	public const int CrewPreUpdate = -14;

	public const int ShipCrew = -13;

	public const int SpaceCrew = -12;

	public const int Commands = -11;

	public const int SetThrusterActivations = -10;

	public const int Thrusters = -9;

	public const int Ftl = -8;

	public const int FireWeaponsDelayed = -7;

	public const int FireWeaponsAsyncStep = -6;

	public const int FireWeaponsSyncStep = -5;

	public const int EmitBeams = -4;

	public const int BulletTargetSearch = -3;

	public const int BulletAcceleration = -2;

	public const int BulletHoming = -1;

	public const int Physics = 0;

	public const int Shields = 1;

	public const int TargetableBullets = 2;

	public const int BulletHits = 3;

	public const int BulletPhysics = 4;

	public const int BulletDeath = 5;

	public const int Statuses = 6;

	public const int PlanetProximityDamage = 7;

	public const int Nebulas = 8;

	public const int SplitShips = 9;

	public const int UpdateFixtures2 = 10;

	public const int CullShips = 11;

	public const int Nuggets = 12;

	public const int Stasis = 13;

	public const int UpdateShipsTree = 14;

	public const int UpdateCrewTree = 15;

	public const int AimWeapons = 16;

	public const int AdjustFanArcs = 17;

	public const int MatchTransforms = 18;

	public const int CapturePoints = 19;

	public const int Landmarks = 20;

	public const int ExplorationSectors = 21;

	public const int CheckDistanceThreshold = 22;

	public const int Wanted = 23;

	public const int Effects = 100;

	public const int PostFixedUpdate1 = 9999;

	public const int PostFixedUpdate2 = 10000;

	/// <summary>
	/// Returns whether the specified bucket can have an effect on gameplay.
	/// </summary>
	public static bool IsGameplayBucket(int bucket)
	{
		if (bucket == 100)
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns the name of the specified bucket.
	/// </summary>
	public static string GetBucketName(int bucket)
	{
		FieldInfo[] fields = typeof(FixedUpdateBuckets).GetFields(BindingFlags.Static | BindingFlags.Public);
		foreach (FieldInfo fi in fields)
		{
			if (fi.IsLiteral && !fi.IsInitOnly && (int)fi.GetRawConstantValue() == bucket)
			{
				return fi.Name;
			}
		}
		throw new InvalidOperationException($"Bucket {bucket} does not exist.");
	}
}
