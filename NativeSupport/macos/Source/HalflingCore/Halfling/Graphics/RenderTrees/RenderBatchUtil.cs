using Halfling.Geometry;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// Contains various utility methods for render batches.
/// </summary>
public static class RenderBatchUtil
{
	/// <summary>
	/// Returns whether the specified bounds needs to be clipped by the specified clipper.
	/// </summary>
	public static bool NeedsClip(Rect? leafBounds, Rect? clipper)
	{
		if (clipper.HasValue)
		{
			if (leafBounds.HasValue)
			{
				return !clipper.Value.Contains(leafBounds.Value);
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether a leaf node with the specified bounds and clipper is compatible with our current clipper.
	/// </summary>
	public static bool AreClippersCompatible(Rect? ourClipper, Rect? leafBounds, Rect? theirClipper)
	{
		bool clippedByUs = NeedsClip(leafBounds, ourClipper);
		bool clippedByThem = NeedsClip(leafBounds, theirClipper);
		if (!clippedByUs && !clippedByThem)
		{
			return true;
		}
		if (clippedByUs != clippedByThem)
		{
			return false;
		}
		return ourClipper.Value.Equals(theirClipper.Value);
	}

	/// <summary>
	/// Transforms the specified quad with the specified render settings.
	/// </summary>
	public static void TransformQuad(ref Quad quad, ref RenderTreeRoot.InternalRenderSettings renderSettings)
	{
		quad.V1.Location = renderSettings.Transform.TransformPoint(in quad.V1.Location);
		quad.V2.Location = renderSettings.Transform.TransformPoint(in quad.V2.Location);
		quad.V3.Location = renderSettings.Transform.TransformPoint(in quad.V3.Location);
		quad.V4.Location = renderSettings.Transform.TransformPoint(in quad.V4.Location);
		quad.V1.Color *= renderSettings.ColorScale;
		quad.V2.Color *= renderSettings.ColorScale;
		quad.V3.Color *= renderSettings.ColorScale;
		quad.V4.Color *= renderSettings.ColorScale;
	}
}
