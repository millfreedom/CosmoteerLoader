using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A line that separates items within a menu category.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class MenuSeparator : StaticWidget
{
	/// <summary>
	/// If creating a new MenuSeparator via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static MenuSeparator Default
	{
		get
		{
			if (field == null)
			{
				field = new MenuSeparator(null);
				field.CopySettingsFrom(StaticWidget.Default);
				field.Height = 1f;
				field.NineSlice.CenterSprite.CopyFrom(new Sprite((Texture?)null, new Color(0.6f, 0.6f, 0.6f, 0.8f), Vector2.Zero, Rect.Zero));
				field.NineSlice.Flags = NineSliceFlags.Center;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Creates a new MenuSeparator.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified MenuSeparator.</param>
	public MenuSeparator(MenuSeparator? copySettingsFrom)
		: base(null)
	{
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new MenuSeparator, copying settings from MenuSeparator.Default.
	/// </summary>
	public MenuSeparator()
		: this(Default)
	{
	}
}
