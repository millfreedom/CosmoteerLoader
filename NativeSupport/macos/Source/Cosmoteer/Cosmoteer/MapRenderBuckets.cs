using System;
using System.Reflection;

namespace Cosmoteer;

/// <summary>
/// Contains render bucket constants for the galaxy map.
/// </summary>
internal static class MapRenderBuckets
{
	public const int Background = 0;

	public const int Nodes = 2;

	public const int FactionBorders = 3;

	/// <summary>
	/// Returns the name of the specified bucket.
	/// </summary>
	public static string GetBucketName(int bucket)
	{
		FieldInfo[] fields = typeof(MapRenderBuckets).GetFields(BindingFlags.Static | BindingFlags.Public);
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
