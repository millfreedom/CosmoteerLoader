using System;
using System.Reflection;

namespace Cosmoteer;

/// <summary>
/// Contains render bucket constants.
/// </summary>
internal static class RenderBuckets
{
	public const int Background = -1070;

	public const int CullNebulas = -1068;

	public const int NebulasLow = -1067;

	public const int BeginResScale1 = -1065;

	public const int CullPlanets = -1061;

	public const int PlanetsLower = -1060;

	public const int EndResScale1 = -1055;

	public const int PlanetOverlays = -1050;

	public const int Grid = -1040;

	public const int MapAnnotations = -1030;

	public const int Underlays = -1020;

	public const int NuggetDots = -1017;

	public const int CaptureBackground = -1008;

	public const int BeginFogOverlays = -1007;

	public const int ExplorationSectors = -1006;

	public const int FogOverlays = -1005;

	public const int EndFogOverlays = -1004;

	public const int BeginResScale2 = -1003;

	public const int CullShips = -1002;

	public const int ShipsLowest = -1001;

	public const int EffectsLowerMin = -1000;

	public const int EffectsLowerMax = -1;

	public const int ShipsLow = 0;

	public const int EffectsInteriorSurfaceMin = 1;

	public const int EffectsInteriorSurfaceMax = 97;

	public const int ShipsMiddle = 98;

	public const int ShipsCrew = 99;

	public const int EffectsMiddleMin = 100;

	public const int EffectsMiddleMax = 1099;

	public const int ShipsHigh = 1150;

	public const int EffectsSurfaceMin = 2000;

	public const int EffectsSurfaceMax = 2999;

	public const int Blueprints = 3100;

	public const int Nuggets = 3160;

	public const int CullSpaceCrew = 3170;

	public const int SpaceCrew = 3171;

	public const int ShipsHighest = 3180;

	public const int ShipsIndicators = 3999;

	public const int EffectsUpperMin = 4000;

	public const int EffectsUpperMax = 4999;

	public const int RenderLightBuffer = 5010;

	public const int EndResScale2 = 5020;

	public const int Shroud = 5030;

	public const int NebulasMiddle = 5035;

	public const int NebulasHigh = 5040;

	public const int PlanetsUpper = 5045;

	public const int Overlays = 5050;

	/// <summary>
	/// Returns the name of the specified bucket.
	/// </summary>
	public static string GetBucketName(int bucket)
	{
		FieldInfo[] fields = typeof(RenderBuckets).GetFields(BindingFlags.Static | BindingFlags.Public);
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
