using System;
using Halfling.Geometry;
using Halfling.Gui.Quick.Components;

namespace Halfling.Gui.Quick;

/// <summary>
/// Extends the WindowBox class to support quick-mode declaration of the user interface within the window.
/// </summary>
public class QuickWindowBox : WindowBox
{
	/// <summary>
	/// If creating a new QuickGuiBox via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static QuickWindowBox Default
	{
		get
		{
			if (field == null)
			{
				field = new QuickWindowBox(null, null);
				field.CopySettingsFrom(WindowBox.Default);
				field.Size = new Vector2(300f, 300f);
				field.TitleLabel.Text = "Quick Window Box";
				field.Children.WidgetPadding = new Vector2(2f, 2f);
				field.Children.BorderPadding = new Borders(2f);
				field.ToolTipBox.CopySettingsFrom(Halfling.Gui.ToolTipBox.Default);
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for the component that manages the quick-mode widget declarations.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public QuickWidgetManager QuickWidgetManager { get; }

	/// <summary>
	/// Gets the ToolTipBox that will be used to show tool tips displayed by the quick-mode widgets.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public ToolTipBox ToolTipBox { get; }

	/// <summary>
	/// Creates a new QuickWindowBox.
	/// </summary>
	/// <param name="callback">The QuickGuiCallback delegate that will be called to declare the current state of the quick-mode user interface.</param>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified QuickWindowBox.</param>
	public QuickWindowBox(QuickGuiCallback? callback, QuickWindowBox? copySettingsFrom)
		: base(null)
	{
		QuickWidgetManager = new QuickWidgetManager(callback, this);
		Components.Add(QuickWidgetManager);
		ToolTipBox = new ToolTipBox(null);
		ToolTipDisplay = ToolTipBox;
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
		Activated += OnActivated;
		Deactivated += OnDeactivated;
	}

	/// <summary>
	/// Creates a new QuickWindowBox, copying settings from QuickWindowBox.Default.
	/// </summary>
	/// <param name="callback">The QuickGuiCallback delegate that will be called to declare the current state of the quick-mode user interface.</param>
	public QuickWindowBox(QuickGuiCallback? callback)
		: this(callback, Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified QuickWindowBox.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(QuickWindowBox other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			QuickWidgetManager.CopySettingsFrom(other.QuickWidgetManager);
			ToolTipBox.CopySettingsFrom(other.ToolTipBox);
		});
	}

	/// <summary>
	/// Called when this QuickWindowBox has been activated.
	/// </summary>
	private void OnActivated(object? sender, EventArgs e)
	{
		Root.AddDropTarget(ToolTipBox);
	}

	/// <summary>
	/// Called when this QuickWindowBox has been deactivated.
	/// </summary>
	private void OnDeactivated(object? sender, EventArgs e)
	{
		Root.RemoveDropTarget(ToolTipBox);
	}
}
