using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Game;
using Cosmoteer.Ships.Commands;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation;

/// <summary>
/// The base class for components that allow the attached object to be displayed as a UI indicator or on the minimap.
/// </summary>
internal abstract class ObjectIndicatorSource : SceneComponent
{
	private static readonly ConditionalWeakTable<SceneRoot, List<ObjectIndicatorSource>> s_sources = new ConditionalWeakTable<SceneRoot, List<ObjectIndicatorSource>>();

	private static readonly IReadOnlyList<ObjectIndicatorSource> s_emptyList = new List<ObjectIndicatorSource>();

	/// <summary>
	/// Gets the SimRoot that contains this ObjectIndicatorSource.
	/// </summary>
	public SimRoot? Sim => RootNode as SimRoot;

	/// <summary>
	/// Gets the GameRoot that contains this ObjectIndicatorSource.
	/// </summary>
	public GameRoot? Game => Sim?.Game;

	/// <summary>
	/// Gets the world-relative location at which the indicator should be displayed.
	/// </summary>
	public virtual Vector2 WorldLocation => Node.WorldLocation;

	/// <summary>
	/// Gets the world-relative radius of the indicated object. Used for calculating distances to the edge of that radius.
	/// </summary>
	public virtual float WorldRadius => 0f;

	/// <summary>
	/// Gets the size of the indicator in UI units.
	/// </summary>
	public virtual float UISize => 38f;

	/// <summary>
	/// Returns whether this indicator represents an enemy of the player, which may be used for some features such as determining which sound to play when pinged.
	/// </summary>
	public virtual bool IsEnemy => false;

	/// <summary>
	/// Returns whether this indicator suppresses auto slow when the player has it in sight, and approaches another enemy
	/// </summary>
	public virtual bool SuppressFutureAutoSlow => IsEnemy;

	/// <summary>
	/// Gets the color of the indicator.
	/// </summary>
	public virtual Color Color => Color.White;

	/// <summary>
	/// Gets the color of the indicator's off-screen arrow.
	/// </summary>
	public virtual Color ArrowColor => Color;

	/// <summary>
	/// Gets the rotation of the icon.
	/// </summary>
	public virtual Direction IconRotation => Direction.Zero;

	/// <summary>
	/// Gets the color of any text displayed on the indicator.
	/// </summary>
	public virtual Color TextColor => Color;

	/// <summary>
	/// Gets whether the indicator should have the default icon.
	/// </summary>
	public virtual bool HasDefaultIcon => !HasCustomIcon;

	/// <summary>
	/// Gets whether the indicator's icon should be rendered using the DrawCustomIcon() method.
	/// </summary>
	public virtual bool HasCustomIcon => false;

	/// <summary>
	/// Gets a number used to sort the indicators. Higher numbered indicators will appear on top of lower-numbered indicators.
	/// </summary>
	public virtual int Sort => 0;

	/// <summary>
	/// Gets the ID used to tie-break indicator sorting when their main Sort values are equal.
	/// </summary>
	public virtual ObjectID SortTiebreaker => default;

	/// <summary>
	/// Gets whether the distance should be displayed when off-screen.
	/// </summary>
	public virtual bool ShowDistance => true;

	/// <summary>
	/// Gets whether a pulse should be shown for the indicator.
	/// </summary>
	public virtual bool ShowPulse => false;

	/// <summary>
	/// Gets whether the indicated object should be shown on the minimap.
	/// </summary>
	public virtual bool ShowOnMinimap => false;

	/// <summary>
	/// Gets the radius around the indicator's location that should be kept within view on the minimap,
	/// or null if it should not be kept within view.
	/// </summary>
	public virtual float? MinimapRadius => 0f;

	/// <summary>
	/// Gets the sprite to use when displaying the object on the minimap.
	/// </summary>
	public virtual ISprite MinimapSprite
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Gets the color of the minimap sprite.
	/// </summary>
	public virtual Color MinimapSpriteColor => Color;

	/// <summary>
	/// Gets the rotation of the minimap sprite.
	/// </summary>
	public virtual Direction MinimapSpriteRot => Sim.Camera.WorldRotation;

	/// <summary>
	/// Gets the command context provided by the indicator, or null if it doesn't provide a command context.
	/// </summary>
	public virtual CommandContext? CommandContext => null;

	/// <summary>
	/// Gets or sets whether this indicator was previously pingable.
	/// Should only be set by GameGui.
	/// </summary>
	public bool WasPingable { get; set; }

	/// <summary>
	/// Gets whether this indicator can be interacted with
	/// </summary>
	public virtual bool AllowInteractions => true;

	/// <summary>
	/// Returns whether the indicator should be displayed, or null if ShouldShowB() should be called to determine whether the indicator should be displayed.
	/// </summary>
	/// <param name="allowOffScreen">True if the indicator can be shown for off-screen objects.</param>
	/// <param name="isPingable">Whether the indicated object is currently valid to be pinged. A ping will be issued when this changes from false to true.</param>
	public virtual bool? ShouldShowA(out bool allowOffScreen, out bool isPingable)
	{
		allowOffScreen = true;
		isPingable = false;
		return true;
	}

	/// <summary>
	/// Returns whether the indicator should be displayed. This will only be called if ShouldShowA() returns null.
	/// </summary>
	/// <param name="isCenterOnScreen">True if the center of the indicator is on the screen.</param>
	public virtual bool ShouldShowB(bool isCenterOnScreen)
	{
		throw new NotSupportedException("Must be overridden in derived class.");
	}

	/// <summary>
	/// Outputs the normal, highlighted, and pressed icon sprites for the indicator.
	/// </summary>
	public abstract void GetIcons(out ISprite normal, out ISprite highlighted, out ISprite pressed);

	/// <summary>
	/// Can be overridden to render a custom icon. The HasCustomIcon property should also be overridden.
	/// </summary>
	public virtual void DrawCustomIcon(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale, InputState inputState, bool isOffscreen)
	{
		throw new NotSupportedException("DrawCustomIcon() is not implemented.");
	}

	/// <summary>
	/// Returns the text to display when hovering the mouse cursor over the indicator.
	/// </summary>
	public virtual string? GetMouseoverText()
	{
		return null;
	}

	/// <summary>
	/// Returns the text to display when NOT hovering the mouse cursor over the indicator.
	/// </summary>
	public virtual string? GetNonMouseoverText()
	{
		return null;
	}

	/// <summary>
	/// Will be called when the indicator is left-clicked.
	/// </summary>
	public virtual void OnClicked()
	{
	}

	/// <summary>
	/// Will be called when the indicator is focused.
	/// </summary>
	public virtual void OnFocusClicked()
	{
	}

	/// <summary>
	/// Returns all of the ObjectIndicatorSource components existing in the specified scene.
	/// </summary>
	public static IReadOnlyList<ObjectIndicatorSource> GetAllInScene(SceneRoot scene)
	{
		if (scene == null)
		{
			throw new ArgumentNullException("scene");
		}
		if (s_sources.TryGetValue(scene, out List<ObjectIndicatorSource> list))
		{
			return list;
		}
		return s_emptyList;
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated()
	{
		List<ObjectIndicatorSource> list = s_sources.GetValue(RootNode, (SceneRoot _) => new List<ObjectIndicatorSource>());
		list.Add(this);
		OnComponentActivated2();
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentActivated2()
	{
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentDeactivated()
	{
		OnComponentDeactivated2();
		if (!s_sources.TryGetValue(RootNode, out List<ObjectIndicatorSource> list) || !list.Remove(this))
		{
			throw new InvalidOperationException("Was not associated with a scene.");
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnComponentDeactivated2()
	{
	}
}
