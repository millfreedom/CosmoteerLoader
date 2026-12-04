using System;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.ToolTips;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// Extends the base Label class to support displaying of tool tips.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ToolTipLabel : Label, IToolTipDisplay, IToolTipTextUpdater
{
	/// <summary>
	/// If creating a new ToolTipLabel via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static ToolTipLabel Default
	{
		get
		{
			if (field == null)
			{
				field = new ToolTipLabel(null);
				field.CopySettingsFrom(Label.Default);
				field.NineSlice.Flags = NineSliceFlags.All;
				field.InputBlockMode = InputBlockMode.Never;
				field.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				field.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				field.AutoSize.MaxWidth = 200f;
				field.TextRenderer.HAlignment = HAlignment.Left;
				field.TextRenderer.VAlignment = VAlignment.Top;
				field.TextRenderer.Padding = new Borders(4f);
				field.ToolTipDisplayController.ClearTextWhenSourceCleared = false;
				field.ToolTipDisplayController.ToggleWidgetActive = true;
				field.ToolTipDisplayController.AutoPosition = true;
				field.ToolTipDisplayController.AutoRaise = true;
				field.ToolTipDisplayController.SourceCorner = Corner.TopRight;
				field.ToolTipDisplayController.ToolTipCorner = Corner.TopLeft;
				field.ToolTipDisplayController.PreferredHorizontalSpace = 200f;
				field.ToolTipDisplayController.PreferredVerticalSpace = float.MaxValue;
				field.ToolTipDisplayController.Delay = 0.5f;
				field.ToolTipDisplayController.PositionOffset = new Vector2(5f, 0f);
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for how this ToolTipLabel will display tool tips.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetToolTipDisplayController ToolTipDisplayController { get; }

	/// <summary>
	/// Creates a new ToolTipLabel.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ToolTipLabel.</param>
	public ToolTipLabel(ToolTipLabel? copySettingsFrom)
		: base(null)
	{
		ToolTipDisplayController = new WidgetToolTipDisplayController(this);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ToolTipLabel, copying settings from ToolTipLabel.Default.
	/// </summary>
	public ToolTipLabel()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified ToolTipLabel.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ToolTipLabel other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			ToolTipDisplayController.CopySettingsFrom(other.ToolTipDisplayController);
		});
	}

	/// <summary>
	/// Sets the source of the tool tip text and position to the specified object.
	/// </summary>
	public void SetToolTipSource(IToolTipSource source)
	{
		ToolTipDisplayController.SetToolTipSource(source);
	}

	/// <summary>
	/// Clears the tool tip source, but only if the current source matches the specified object.
	/// </summary>
	public void ClearToolTipSource(IToolTipSource currentSource)
	{
		ToolTipDisplayController.ClearToolTipSource(currentSource);
	}

	void IToolTipTextUpdater.UpdateToolTipText(IToolTipSource source)
	{
		Text = source.TextProvider.Text;
	}

	void IToolTipTextUpdater.ClearToolTipText()
	{
		Text = "";
	}
}
