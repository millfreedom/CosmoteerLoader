using System;
using System.Reflection;

namespace Cosmoteer;

/// <summary>
/// Contains input bucket constants.
/// </summary>
internal static class InputBuckets
{
	public const int ViewController = 1;

	public const int ScreenShakeController = 2;

	public const int ExplorationSectors = 3;

	/// <summary>
	/// Returns the name of the specified bucket.
	/// </summary>
	public static string GetBucketName(int bucket)
	{
		FieldInfo[] fields = typeof(InputBuckets).GetFields(BindingFlags.Static | BindingFlags.Public);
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
