using System.Runtime.CompilerServices;
using Cosmoteer.Data;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Contains effects-related extension methods.
/// </summary>
internal static class Extensions
{
	/// <summary>
	/// Returns the render bucket corresponding to this effect bucket ID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int ToRenderBucket(this ID<MediaEffectBucketsRules> bucketID)
	{
		return GameApp.Rules.EffectBuckets.GetBucket(bucketID);
	}
}
