using System;
using Halfling.Gui.Components.Scene;
using Halfling.Scene2D;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A widget that wraps a Halfling.Scene2D.SceneViewport such that the scene will be displayed within the widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class SceneViewportWidget : StaticWidget
{
	/// <summary>
	/// If creating a new SceneViewportWidget via the default constructor then its settings will be copied from here.
	/// </summary>
	public new static SceneViewportWidget Default
	{
		get
		{
			if (field == null)
			{
				field = new SceneViewportWidget(null, null);
				field.CopySettingsFrom(StaticWidget.Default);
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for how the scene viewport will be displayed.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetSceneViewportController ViewportController { get; }

	/// <summary>
	/// Gets or sets the Halfling.Scene2D.SceneViewport which will be used to render the scene and handle user input.
	/// The Region of the specified viewport will be set and managed by this widget.
	/// If null, then no scene will be displayed.
	/// </summary>
	public SceneViewport? Viewport
	{
		get
		{
			return ViewportController.Viewport;
		}
		set
		{
			ViewportController.Viewport = value;
		}
	}

	/// <summary>
	/// Creates a new SceneViewportWidget that displays the specified Halfling.Scene2D.SceneViewport.
	/// </summary>
	/// <param name="viewport">The Halfling.Scene2D.SceneViewport which will be used to render the scene and handle user input. If null, then no scene will be displayed.</param>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified SceneViewportWidget.</param>
	public SceneViewportWidget(SceneViewport? viewport, SceneViewportWidget? copySettingsFrom)
		: base(null)
	{
		ViewportController = new WidgetSceneViewportController(viewport, NineSlice);
		Components.Add(ViewportController);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new SceneViewportWidget that displays the specified Halfling.Scene2D.SceneViewport, copying settings from SceneViewportWidget.Default.
	/// </summary>
	/// <param name="viewport">The Halfling.Scene2D.SceneViewport which will be used to render the scene and handle user input. If null, then no scene will be displayed.</param>
	public SceneViewportWidget(SceneViewport viewport)
		: this(viewport, Default)
	{
	}

	/// <summary>
	/// Creates a new SceneViewportWidget without an initial viewport set.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified SceneViewportWidget.</param>
	public SceneViewportWidget(SceneViewportWidget copySettingsFrom)
		: this(null, copySettingsFrom)
	{
	}

	/// <summary>
	/// Creates a new SceneViewportWidget without an initial viewport set, copying settings from SceneViewportWidget.Default.
	/// </summary>
	public SceneViewportWidget()
		: this(null, Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified SceneViewportWidget.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(SceneViewportWidget other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			ViewportController.CopySettingsFrom(other.ViewportController);
		});
	}
}
