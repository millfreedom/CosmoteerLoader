using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// The base class for settings groups.
/// </summary>
internal abstract class SettingsTab
{
	/// <summary>
	/// Gets whether any of the modified settings require the game to be restarted.
	/// </summary>
	public virtual bool RequiresRestart => false;

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public abstract bool HasChanges();

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public abstract void ApplySettings();

	/// <summary>
	/// Reverts an already-applied settings.
	/// </summary>
	public virtual void RevertSettings()
	{
	}

	/// <summary>
	/// Creates the GUI for this settings group.
	/// </summary>
	public abstract void CreateSettingsGui(ScrollBox page);

	/// <summary>
	/// Creates a named category whose children can be toggled on and off.
	/// </summary>
	/// <param name="box">The box into which children of the category should be placed.</param>
	protected static Widget CreateToggledCategory(ITextProvider name, bool expanded, out LayoutBox box, out ToggleButton btn)
	{
		LayoutBox wrapBox = new LayoutBox();
		wrapBox.NineSlice.Flags = NineSliceFlags.None;
		wrapBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		wrapBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		wrapBox.Children.WidgetPadding = new Vector2(10f, 10f);
		btn = new ToggleButton(ToggleButton.Style.Expander);
		btn.TextProvider = name;
		btn.IsSelected = expanded;
		wrapBox.AddChild(btn);
		box = new LayoutBox(WidgetRules.Instance.CategoryBox);
		box.NineSlice.Flags = NineSliceFlags.None;
		box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		box.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		box.Children.WidgetPadding = new Vector2(10f, 10f);
		wrapBox.AddChild(box);
		btn.ComponentToggles[box] = new SelectionStateToggle(btn.SelectionController, onWhenSelected: true);
		return wrapBox;
	}

	/// <summary>
	/// Creates a category box that displays the specified category name.
	/// </summary>
	protected static LayoutBox CreateCategoryBox(LayoutBox<Widget, Widget> parent, ITextProvider name, bool expanded = true)
	{
		LayoutBox box = new LayoutBox();
		box.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		box.Children.BorderPadding = new Borders(10f);
		box.Children.WidgetPadding = new Vector2(10f, 10f);
		box.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		parent.AddChild(box);
		box.AddChild(CreateToggledCategory(name, expanded, out LayoutBox ret, out ToggleButton btn));
		btn.StateNormalTextRenderer.FontSize = 20;
		btn.StateHighlightedTextRenderer.FontSize = 20;
		btn.StatePressedTextRenderer.FontSize = 20;
		btn.StateDisabledTextRenderer.FontSize = 20;
		return ret;
	}
}
