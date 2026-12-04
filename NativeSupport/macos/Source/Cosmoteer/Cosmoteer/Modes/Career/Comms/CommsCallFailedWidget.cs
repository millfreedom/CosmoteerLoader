using System;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.Comms;

/// <summary>
/// The widget that is displayed when an NPC ship rejects a call/hail from a player ship.
/// </summary>
internal class CommsCallFailedWidget : LayoutBox
{
	private Time _activatedTime;

	/// <summary>
	/// Gets the CommsGuiRules.
	/// </summary>
	public CommsGuiRules Rules => GameApp.Rules.CareerMode.Gui.Comms;

	/// <summary>
	/// Creates a CommsCallFailedWidget that represents a rejected call to the specified ship.
	/// </summary>
	public CommsCallFailedWidget(Ship callee)
	{
		if (callee == null)
		{
			throw new ArgumentNullException("callee");
		}
		NineSlice.Flags = NineSliceFlags.None;
		InputBlockMode = InputBlockMode.Never;
		AnchorRect = new Rect(0.5f, 0.2f, 0f, 0f);
		Top = -25f;
		Bottom = 25f;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.Anchor = new Vector2(0.5f, 0.5f);
		Image img = new Image(Rules.HailingFailedIcon)
		{
			Width = 50f,
			DockMode = DockMode.Left
		};
		DockedChildren.Add(img);
		Label lbl = new Label();
		lbl.AnchorRect = AnchorPresets.LeftStretch;
		lbl.Text = Strings.FormatText("CommsBox/HailingFailedFmt", callee.Metadata.XmlShipName);
		lbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		lbl.TextRenderer.HAlignment = HAlignment.Left;
		lbl.TextRenderer.VAlignment = VAlignment.Center;
		lbl.TextRenderer.XmlFormatting = true;
		lbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AddChild(lbl);
		Activated += OnActivated;
		this.BeforeDrawWhileActive(OnBeforeDraw);
	}

	/// <summary>
	/// Called when this widget is activated.
	/// </summary>
	private void OnActivated(object? sender, EventArgs e)
	{
		_activatedTime = App.Clock.Time;
	}

	/// <summary>
	/// Called to make this widget pulse.
	/// </summary>
	private void OnBeforeDraw(object? sender, EventArgs e)
	{
		Color c = Color.White;
		c.A = Mathx.Lerp(1f, 0f, Mathx.InverseLerp(1.5f, 2.5f, App.Clock.Time - _activatedTime));
		RenderSettings.ColorScale = c;
		if (c.A <= 0f)
		{
			this.Unparent();
		}
	}
}
