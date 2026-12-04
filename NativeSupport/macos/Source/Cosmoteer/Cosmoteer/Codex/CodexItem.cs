using System;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Halfling;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Graphics.Text;
using Halfling.Gui;

namespace Cosmoteer.Codex;

/// <summary>
/// A list item that can be clicked to display a single codex page.
/// </summary>
internal class CodexItem : ListItem
{
	/// <summary>
	/// Gets the codex page that this button opens.
	/// </summary>
	public CodexPageRules Page { get; }

	/// <summary>
	/// Creates a new CodexItem for the specified codex page.
	/// </summary>
	public CodexItem(CodexPageRules page)
		: base(WidgetRules.Instance.CodexItem)
	{
		if (page == null)
		{
			throw new ArgumentNullException("page");
		}
		Page = page;
		TextProvider = page.TitleKey;
		StateNormalNineSlice.Flags = NineSliceFlags.Center;
		StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
		StatePressedNineSlice.Flags = NineSliceFlags.Center;
		StateDisabledNineSlice.Flags = NineSliceFlags.Center;
		StateNormalTextRenderer.Padding = new Borders(5f, 0f, 10f, 0f);
		StateNormalTextRenderer.HAlignment = HAlignment.Left;
		StateNormalTextRenderer.OversizeMode = OversizeMode.None;
		StateHighlightedTextRenderer.Padding = new Borders(5f, 0f, 10f, 0f);
		StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
		StateHighlightedTextRenderer.OversizeMode = OversizeMode.None;
		StatePressedTextRenderer.Padding = new Borders(5f, 0f, 10f, 0f);
		StatePressedTextRenderer.HAlignment = HAlignment.Left;
		StatePressedTextRenderer.OversizeMode = OversizeMode.None;
		StateDisabledTextRenderer.Padding = new Borders(5f, 0f, 10f, 0f);
		StateDisabledTextRenderer.HAlignment = HAlignment.Left;
		StateDisabledTextRenderer.OversizeMode = OversizeMode.None;
		Height = 28f;
		RenderSettings.PerformanceMode = RenderPerformanceMode.Dynamic;
		this.BeforeDrawWhileActive(OnBeforeDraw);
	}

	/// <summary>
	/// Called every frame before the UI is rendered.
	/// </summary>
	private void OnBeforeDraw(object? sender, EventArgs e)
	{
		if (!IsSelected && !Page.IsSeen)
		{
			float t = Mathx.Wave(App.Clock.Time, 1f);
			RenderSettings.ColorScale = Color.Lerp(in Color.White, new Color(2f, 0f, 0f, 2f), t);
		}
		else
		{
			RenderSettings.ColorScale = Color.White;
		}
	}
}
