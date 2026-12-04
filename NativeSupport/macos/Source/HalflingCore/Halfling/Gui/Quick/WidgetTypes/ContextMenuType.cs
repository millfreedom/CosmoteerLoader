namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode ContextMenu widget.
/// </summary>
public class ContextMenuType : IQuickWidgetType<ContextMenu>
{
	public static readonly ContextMenuType Instance = new ContextMenuType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode ContextMenu widget.
	/// </summary>
	public static ContextMenu DefaultContextMenu
	{
		get
		{
			if (field == null)
			{
				field = new ContextMenu(ContextMenu.Default);
			}
			return field;
		}
		set;
	}

	private ContextMenuType()
	{
	}

	/// <summary>
	/// Creates and returns a new quick-mode ContextMenu widget.
	/// </summary>
	public ContextMenu Create()
	{
		return new ContextMenu(DefaultContextMenu);
	}
}
