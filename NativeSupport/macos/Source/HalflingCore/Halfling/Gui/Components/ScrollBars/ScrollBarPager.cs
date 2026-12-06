using System;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui.Components.ScrollBars;

/// <summary>
/// A Button on a ScrollBar that allows the user to scroll a single page at a time.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ScrollBarPager : Button
{
	/// <summary>
	/// Gets the settings for the object that controls this ScrollBarPager's ScreenRect.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	public WidgetSimpleRectController RectController { get; }

	/// <summary>
	/// Creates a new ScrollBarPager.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ScrollBarPager.</param>
	/// <param name="rectProvider">The IRectProvider that provides the rect defining the location of this ScrollBarPager.</param>
	public ScrollBarPager(ScrollBarPager? copySettingsFrom, IRectProvider rectProvider)
		: base(null)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		RectController = new WidgetSimpleRectController(rectProvider);
		RectController.ForceOverride = false;
		Components.Add(RectController);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Copies settings from the specified ScrollBarPager.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ScrollBarPager other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			RectController.CopySettingsFrom(other.RectController);
		});
	}
}
