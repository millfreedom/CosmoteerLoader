using System.Diagnostics.CodeAnalysis;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// Exposes members that override the behavior of ship indicators.
/// </summary>
internal interface ISpecialShipIndicator
{
	/// <summary>
	/// Gets whether the indicator should be visible or not, or null to use the default behavior.
	/// </summary>
	bool? IsVisible => null;

	/// <summary>
	/// Gets whether the indicator should be shown when off-screen, or null to use the default behavior.
	/// </summary>
	bool? AllowOffScreen => null;

	/// <summary>
	/// Gets the color to use for the indicator, or null to use the default color.
	/// </summary>
	Color? IndicatorColor => null;

	/// <summary>
	/// Gets the name to use for the indicator, or null to use the default name.
	/// </summary>
	string? PlainIndicatorName => null;

	/// <summary>
	/// gets the XML-safe name to use for the indicator, or null to use the default name.
	/// </summary>
	string? XmlIndicatorName
	{
		get
		{
			string str = PlainIndicatorName;
			if (str == null)
			{
				return null;
			}
			return StringTools.EscapeForXml(str);
		}
	}

	/// <summary>
	/// Gets whether the default dot icon should be displayed, or null to use the default behavior.
	/// </summary>
	bool? ShowDefaultIcon => null;

	/// <summary>
	/// Gets whether the ship "ghost" should be displayed instead of the dot, or null to use the default behavior.
	/// </summary>
	bool? ShowGhost => null;

	/// <summary>
	/// Gets whether the pulse should be displayed around the indicator, or null to use the default behavior.
	/// </summary>
	bool? ShowPulse => null;

	/// <summary>
	/// Gets whether the DrawSpecialIndicator() method should be called.
	/// </summary>
	bool HasSpecialIndicator => false;

	/// <summary>
	/// Gets whether the ship should be counted when calculating the minimap boundaries, or null to use the default behavior.
	/// </summary>
	bool? IncludeInMinimapBounds => null;

	/// <summary>
	/// Gets the number used to sort the draw order of this indicator with other indicators.
	/// </summary>
	int? Sort => null;

	/// <summary>
	/// Gets the value to use as the ship's radius for the purposes of calculating whether to display the indicator, or null to use its actual radius.
	/// </summary>
	float? ShipRadius => null;

	/// <summary>
	/// Gets the rotation of the indicator's icon.
	/// </summary>
	Direction IconRotation => Direction.Zero;

	/// <summary>
	/// Outputs the normal, highlighted, and pressed icon sprites for the indicator,
	/// or returns false to use the default icons.
	/// </summary>
	bool TryGetIcons([MaybeNullWhen(false)] out ISprite normal, [MaybeNullWhen(false)] out ISprite highlighted, [MaybeNullWhen(false)] out ISprite pressed)
	{
		normal = null;
		highlighted = null;
		pressed = null;
		return false;
	}

	/// <summary>
	/// Gets whether this indicator is a point to which a player can ftl jump to
	/// </summary>
	bool IsUsableFtlPointFor(int playerIndex)
	{
		return false;
	}

	/// <summary>
	/// Renders any special graphics needed for the indicator.
	/// </summary>
	void DrawSpecialIndicator(IntRect pixelRect, Rect uiScreenRect, Color colorScale, float fadeAlpha)
	{
	}
}
