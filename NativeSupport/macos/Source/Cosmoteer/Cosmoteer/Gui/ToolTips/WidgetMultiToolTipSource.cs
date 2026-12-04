using Halfling.Events;
using Halfling.Gui;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.ToolTips;

namespace Cosmoteer.Gui.ToolTips;

/// <summary>
/// Extends an existing <see cref="T:Halfling.Gui.Components.ToolTips.IToolTipSource" /> with a text provider for a secondary tooltip.
/// </summary>
internal class WidgetMultiToolTipSource : IMultiToolTipSource, IToolTipSource
{
	private readonly SimpleTextProvider _secondaryTextProvider = new SimpleTextProvider("", null);

	private ITextProvider? p_secondaryTextProvider;

	/// <summary>
	/// The base object to source the <see cref="P:Cosmoteer.Gui.ToolTips.WidgetMultiToolTipSource.TextProvider" />, <see cref="P:Cosmoteer.Gui.ToolTips.WidgetMultiToolTipSource.RectProvider" />, and <see cref="P:Cosmoteer.Gui.ToolTips.WidgetMultiToolTipSource.BoundingEdges" /> from.
	/// </summary>
	public IToolTipSource BaseToolTipSource { get; set; }

	public ITextProvider? SecondaryTextProvider
	{
		get
		{
			return p_secondaryTextProvider;
		}
		set
		{
			if (p_secondaryTextProvider != value)
			{
				if (p_secondaryTextProvider != null)
				{
					WeakEventHandler.Unsubscribe<ITextProvider, ValueChangedEventArgs<string>>(p_secondaryTextProvider, "TextChanged", OnSecondaryTextChanged);
				}
				p_secondaryTextProvider = value;
				if (p_secondaryTextProvider != null)
				{
					WeakEventHandler.Subscribe<ITextProvider, ValueChangedEventArgs<string>>(p_secondaryTextProvider, "TextChanged", OnSecondaryTextChanged);
				}
				UpdateSecondaryText();
			}
		}
	}

	public string? SecondaryTextOverride
	{
		get;
		set
		{
			field = value;
			UpdateSecondaryText();
		}
	}

	public ITextProvider TextProvider => BaseToolTipSource.TextProvider;

	ITextProvider IMultiToolTipSource.SecondaryTextProvider => _secondaryTextProvider;

	public IRectProvider RectProvider => BaseToolTipSource.RectProvider;

	public Edges BoundingEdges => BaseToolTipSource.BoundingEdges;

	public WidgetMultiToolTipSource(IToolTipSource baseToolTipSource)
	{
		BaseToolTipSource = baseToolTipSource;
	}

	void IToolTipSource.OnAboutToBeDisplayed()
	{
		BaseToolTipSource.OnAboutToBeDisplayed();
	}

	private void OnSecondaryTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		UpdateSecondaryText();
	}

	private void UpdateSecondaryText()
	{
		_secondaryTextProvider.Text = SecondaryTextOverride ?? SecondaryTextProvider?.Text ?? string.Empty;
	}
}
