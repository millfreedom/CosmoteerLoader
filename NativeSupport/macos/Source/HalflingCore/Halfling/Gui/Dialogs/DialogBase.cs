using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Graphics;
using Halfling.Serialization;

namespace Halfling.Gui.Dialogs;

/// <summary>
/// The base class for modal dialogs.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public abstract class DialogBase : GuiRoot
{
	/// <summary>
	/// Gets or sets the global color scale applied to all DialogBase backgrounds.
	/// </summary>
	public static Color GlobalBackgroundColorScale = Color.White;

	/// <summary>
	/// Gets or sets the color of the background behind the dialog.
	/// An alpha value of 0 will prevent the background from being rendered.
	/// An alpha value of 1 will prevent the parent state from being rendered.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Color BackgroundColor { get; set; } = new Color(0f, 0f, 0f, 0.5f);

	/// <summary>
	/// Gets or sets whether the parent state's Update method should be called every frame.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public bool UpdateParent { get; set; }

	/// <summary>
	/// Initializes a new DialogBase.
	/// </summary>
	protected DialogBase()
	{
		AutoClear = false;
		RootWidget.SelfActive = false;
		RootWidget.Components.Insert(0, new WidgetDelegatedRenderer(DrawTranslucentOverlay, ScaledBoundsProvider));
	}

	/// <summary>
	/// Copies settings from the specified DialogBase.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(DialogBase other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		RootWidget.CopySettingsFrom(other.RootWidget);
		BackgroundColor = other.BackgroundColor;
		UpdateParent = other.UpdateParent;
	}

	/// <summary>
	/// Called soon after this state is pushed onto the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PushedDelayed()
	{
		base.PushedDelayed();
		RootWidget.SelfActive = true;
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PoppedDelayed()
	{
		base.PoppedDelayed();
		RootWidget.SelfActive = false;
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		base.Update(updateParent);
		if (UpdateParent)
		{
			updateParent();
		}
	}

	/// <summary>
	/// Called when the application should draw itself to the screen.
	/// </summary>
	/// <param name="drawParent">Invoke this delegate to call the parent state's Draw method.</param>
	protected override void Draw(Action drawParent)
	{
		if (BackgroundColor.A * GlobalBackgroundColorScale.A < 1f)
		{
			drawParent();
		}
		base.Draw(drawParent);
	}

	/// <summary>
	/// Draws a translucent overlay over the entire screen.
	/// </summary>
	private void DrawTranslucentOverlay(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		Color bgColor = BackgroundColor * GlobalBackgroundColorScale * RootWidget.RenderSettings.ColorScale;
		if (bgColor.A > 0f)
		{
			using (App.Graphics.PushTransform())
			{
				App.Graphics.Transform = Matrix.YFlip;
				App.Graphics.SetToMaterial(null);
				App.Graphics.Draw<Quad>(new Quad(Rect.FromEdges(-1f, -1f, 1f, 1f), bgColor));
			}
		}
	}

	/// <summary>
	/// Returns whether this state should be held "in limbo", meaning it has been popped by the application but continues to render, update, and handle input.
	/// This is primarily used for "animating off" states after they have been popped.
	/// </summary>
	protected override bool KeepInLimbo()
	{
		return RootWidget.IsRenderingActive;
	}
}
