using System;
using System.Reflection;

namespace Cosmoteer;

/// <summary>
/// Contains update bucket constants.
/// </summary>
internal static class UpdateBuckets
{
	public const int ViewController = 1;

	public const int ShipInViewMonitor = 2;

	public const int Nuggets = 4;

	public const int TransformMatchInterpolation = 5;

	public const int RailgunProjectiles = 6;

	public const int Oscillators = 7;

	public const int EffectAnchor = 8;

	public const int ArcShieldEffects = 9;

	public const int AudioEffects = 10;

	public const int PartQuadEffects = 11;

	public const int ShipQuadEffects = 12;

	public const int ScreenShakeEffects = 13;

	public const int ConstructionColor = 14;

	public const int ParticleUpdate = 15;

	public const int ParticleEmit = 16;

	public const int BulletSprites = 17;

	public const int ScreenShakeController = 18;

	public const int CullSelectedShips = 19;

	/// <summary>
	/// Returns the name of the specified bucket.
	/// </summary>
	public static string GetBucketName(int bucket)
	{
		FieldInfo[] fields = typeof(UpdateBuckets).GetFields(BindingFlags.Static | BindingFlags.Public);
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
