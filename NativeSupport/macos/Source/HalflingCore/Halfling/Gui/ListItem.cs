using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A SelectableButton that shows a visual highlight in its background when selected.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ListItem : SelectableButton
{
	/// <summary>
	/// If creating a new ListItem via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static ListItem Default
	{
		get
		{
			if (field == null)
			{
				field = new ListItem(null);
				field.CopySettingsFrom(Button.Default);
				field.Height = 28f;
				field.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				field.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				field.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				field.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.StateNormalTextRenderer.HAlignment = HAlignment.Left;
				field.StateNormalTextRenderer.OversizeMode = OversizeMode.None;
				field.StateNormalTextRenderer.Padding = new Borders(3f);
				field.StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
				field.StateHighlightedTextRenderer.OversizeMode = OversizeMode.None;
				field.StateHighlightedTextRenderer.Padding = new Borders(3f);
				field.StatePressedTextRenderer.HAlignment = HAlignment.Left;
				field.StatePressedTextRenderer.OversizeMode = OversizeMode.None;
				field.StatePressedTextRenderer.Padding = new Borders(3f);
				field.StateDisabledTextRenderer.HAlignment = HAlignment.Left;
				field.StateDisabledTextRenderer.OversizeMode = OversizeMode.None;
				field.StateDisabledTextRenderer.Padding = new Borders(3f);
				field.SelectedNineSlice.CopySettingsFrom(field.StateNormalNineSlice);
				field.SelectedNineSlice.CopyBordersFrom(new Sprite((Texture?)null, new Color(1f, 1f, 0f, 1f), Vector2.Zero, Rect.Zero));
				field.SelectedNineSlice.CenterSprite.CopyFrom(new Sprite((Texture?)null, new Color(1f, 1f, 0f, 0.5f), Vector2.Zero, Rect.Zero));
				field.SelectedNineSlice.Flags = NineSliceFlags.Center;
				field.SelectedTextRenderer.CopySettingsFrom(field.StateNormalTextRenderer);
				field.SelectionController.EnableDeselect = false;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for the nine-slice overlay shown when this widget is selected.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice SelectedNineSlice { get; }

	/// <summary>
	/// Gets the settings for the text shown when this widget is selected.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetTextRenderer SelectedTextRenderer { get; }

	/// <summary>
	/// Creates a new ListItem.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ListItem.</param>
	public ListItem(ListItem? copySettingsFrom)
		: base(null)
	{
		SelectedNineSlice = new WidgetNineSlice(this);
		Components.Insert(Components.IndexOf(StateNormalTextRenderer), SelectedNineSlice);
		SelectedTextRenderer = new WidgetTextRenderer(StateNormalNineSlice);
		Components.Add(SelectedTextRenderer);
		ComponentToggles[SelectedNineSlice] = new SelectionStateToggle(SelectionController, onWhenSelected: true);
		ComponentToggles[StateNormalNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), ComponentToggles[StateNormalNineSlice]);
		ComponentToggles[StateHighlightedNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), ComponentToggles[StateHighlightedNineSlice]);
		ComponentToggles[StatePressedNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), ComponentToggles[StatePressedNineSlice]);
		ComponentToggles[SelectedTextRenderer] = new SelectionStateToggle(SelectionController, onWhenSelected: true);
		ComponentToggles[StateNormalTextRenderer] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), ComponentToggles[StateNormalTextRenderer]);
		ComponentToggles[StateHighlightedTextRenderer] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), ComponentToggles[StateHighlightedTextRenderer]);
		ComponentToggles[StatePressedTextRenderer] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), ComponentToggles[StatePressedTextRenderer]);
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalNineSlice, StateHighlightedNineSlice, StatePressedNineSlice, StateDisabledNineSlice, SelectedNineSlice), new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalTextRenderer, StateHighlightedTextRenderer, StatePressedTextRenderer, StateDisabledTextRenderer, SelectedTextRenderer));
		TextChanged += delegate
		{
			SelectedTextRenderer.Text = Text;
		};
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ListItem, copying settings from ListItem.Default.
	/// </summary>
	public ListItem()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified ListItem.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ListItem other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			SelectedNineSlice.CopySettingsFrom(other.SelectedNineSlice);
			SelectedTextRenderer.CopySettingsFrom(other.SelectedTextRenderer);
		});
	}
}
