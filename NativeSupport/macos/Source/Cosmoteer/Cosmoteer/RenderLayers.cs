namespace Cosmoteer;

/// <summary>
/// Contains render layer constants.
/// </summary>
internal static class RenderLayers
{
	public const int Ships = 1;

	public const uint ShipsMask = 2u;

	public const int Grid = 2;

	public const uint GridMask = 4u;

	public const int Background = 3;

	public const uint BackgroundMask = 8u;

	public const int Underlays = 4;

	public const uint UnderlaysMask = 16u;

	public const int Overlays = 5;

	public const uint OverlaysMask = 32u;

	public const int SpaceCrew = 6;

	public const uint SpaceCrewMask = 64u;

	public const int Nuggets = 7;

	public const uint NuggetsMask = 128u;

	public const int Effects = 8;

	public const uint EffectsMask = 256u;

	public const int NuggetDots = 9;

	public const uint NuggetDotsMask = 512u;
}
