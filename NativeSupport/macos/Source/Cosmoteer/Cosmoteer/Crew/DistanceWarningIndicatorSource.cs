using System;
using Cosmoteer.Game;
using Cosmoteer.Gui;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Crew;

/// <summary>
/// Displays a warning indicator over crew that are far from their home ship and at risk of getting disconnected from it.
/// </summary>
internal class DistanceWarningIndicatorSource : ObjectIndicatorSource
{
	private readonly CrewSoul _soul;

	/// <summary>
	/// Gets the world-relative location at which the indicator should be displayed.
	/// </summary>
	public override Vector2 WorldLocation => _soul.Form.WorldVisualLocation;

	/// <summary>
	/// Gets the world-relative radius of the indicated object. Used for calculating distances to the edge of that radius.
	/// </summary>
	public override float WorldRadius => _soul.Rules.Radius;

	/// <summary>
	/// Gets the size of the indicator in UI units.
	/// </summary>
	public override float UISize => _soul.Rules.DistanceWarningSprite.Size.X;

	/// <summary>
	/// Gets the color of the indicator's off-screen arrow.
	/// </summary>
	public override Color ArrowColor => WidgetRules.Instance.BadTextColor;

	/// <summary>
	/// Gets a number used to sort the indicators. Higher numbered indicators will appear on top of lower-numbered indicators.
	/// </summary>
	public override int Sort => -2;

	/// <summary>
	/// Gets the ID used to tie-break indicator sorting when their main Sort values are equal.
	/// </summary>
	public override ObjectID SortTiebreaker => _soul.UniqueID;

	/// <summary>
	/// Gets whether the distance should be displayed when off-screen.
	/// </summary>
	public override bool ShowDistance => false;

	/// <summary>
	/// Gets whether this indicator can be interacted with
	/// </summary>
	public override bool AllowInteractions => false;

	/// <summary>
	/// Creates a new DistanceWarningIndicatorSource for the specified CrewSoul.
	/// </summary>
	public DistanceWarningIndicatorSource(CrewSoul soul)
	{
		if (soul == null)
		{
			throw new ArgumentNullException("soul");
		}
		_soul = soul;
	}

	/// <summary>
	/// Returns whether the indicator should be displayed, or null if ShouldShowB() should be called to determine whether the indicator should be displayed.
	/// </summary>
	/// <param name="allowOffScreen">True if the indicator can be shown for off-screen objects.</param>
	/// <param name="isPingable">Whether the indicated object is currently valid to be pinged. A ping will be issued when this changes from false to true.</param>
	public override bool? ShouldShowA(out bool allowOffScreen, out bool isPingable)
	{
		allowOffScreen = true;
		isPingable = false;
		return _soul.IsLocalPlayerCrew;
	}

	/// <summary>
	/// Outputs the normal, highlighted, and pressed icon sprites for the indicator.
	/// </summary>
	public override void GetIcons(out ISprite normal, out ISprite highlighted, out ISprite pressed)
	{
		normal = _soul.Rules.DistanceWarningSprite;
		highlighted = _soul.Rules.DistanceWarningSprite;
		pressed = _soul.Rules.DistanceWarningSprite;
	}

	/// <summary>
	/// Will be called when the indicator is left-clicked.
	/// </summary>
	public override void OnClicked()
	{
		if (_soul.HomeShip == null || !Sim.PlayerInput.SelectShip(_soul.HomeShip))
		{
			OnFocusClicked();
		}
	}

	/// <summary>
	/// Will be called when the indicator is focused.
	/// </summary>
	public override void OnFocusClicked()
	{
		Sim.Camera.ViewController.FocusOn(_soul, append: false, playSound: true, cancelOnArrival: false, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
	}
}
