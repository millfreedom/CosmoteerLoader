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
/// The widget that is displayed while the player is calling/hailing an NPC ship.
/// </summary>
internal class CommsCallWidget : LayoutBox
{
	private Time _activatedTime;

	private bool _aiHailing;

	/// <summary>
	/// Gets the CommsGuiRules.
	/// </summary>
	public CommsGuiRules Rules => GameApp.Rules.CareerMode.Gui.Comms;

	/// <summary>
	/// Creates a CommsCallWidget that represents a call to the specified ship.
	/// </summary>
	public CommsCallWidget(Ship callee, Ship? caller = null)
	{
		if (callee == null)
		{
			throw new ArgumentNullException("callee");
		}
		_aiHailing = caller != null && !caller.IsHumanPlayerShip;
		NineSlice.Flags = NineSliceFlags.None;
		InputBlockMode = InputBlockMode.Never;
		AnchorRect = new Rect(0.5f, 0.2f, 0f, 0f);
		Top = -25f;
		Bottom = 25f;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.Anchor = new Vector2(0.5f, 0.5f);
		Image img = (_aiHailing ? new Image(Rules.HailingIcon) : new Image(Rules.HailingIcon));
		img.Width = 50f;
		img.DockMode = DockMode.Left;
		DockedChildren.Add(img);
		Label lbl = new Label
		{
			AnchorRect = AnchorPresets.LeftStretch
		};
		if (_aiHailing)
		{
			if (callee.IsLocalPlayerShip)
			{
				lbl.Text = Strings.FormatText("CommsBox/AIHailingFmt", caller.Metadata.XmlShipName);
			}
			else
			{
				lbl.Text = Strings.FormatText("CommsBox/AIHailingAllyFmt", caller.Metadata.XmlShipName);
			}
		}
		else
		{
			lbl.Text = Strings.FormatText("CommsBox/HailingFmt", callee.Metadata.XmlShipName);
		}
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
		float from = (_aiHailing ? 1f : 0.7f);
		float to = (_aiHailing ? 0.7f : 1f);
		c.A = Mathx.Lerp(from, to, Mathx.Wave(App.Clock.Time - _activatedTime, 0.5f));
		RenderSettings.ColorScale = c;
	}
}
