using System;
using Halfling.Events;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Serialization;

namespace Halfling.Gui.Components.ToolTips;

/// <summary>
/// Contains settings and logic for displaying tool tips on mouse over.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetToolTips : WidgetComponent, IToolTipSource
{
	private readonly SimpleTextProvider _toolTipTextProvider = new SimpleTextProvider("", null);

	private ITextProvider? p_textProvider;

	private ITextProvider? p_inputDisabledTextProvider;

	/// <summary>
	/// Gets or sets the text displayed on mouse-over when the widget's input is enabled.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public string? Text
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshProvidedText();
			}
		}
	}

	/// <summary>
	/// Gets or sets an ITextProvider object that, if not null, will keep this WidgetToolTip's Text property updated to match the ITextProvider.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ITextProvider? TextProvider
	{
		get
		{
			return p_textProvider;
		}
		set
		{
			if (value != p_textProvider)
			{
				if (p_textProvider != null)
				{
					WeakEventHandler.Unsubscribe<ITextProvider, ValueChangedEventArgs<string>>(p_textProvider, "TextChanged", OnProvidedTextChanged);
				}
				p_textProvider = value;
				if (p_textProvider != null)
				{
					WeakEventHandler.Subscribe<ITextProvider, ValueChangedEventArgs<string>>(p_textProvider, "TextChanged", OnProvidedTextChanged);
					Text = p_textProvider.Text;
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the text displayed on mouse-over when the widget's input is disabled.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public string? InputDisabledText
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshProvidedText();
			}
		}
	}

	/// <summary>
	/// Gets or sets an ITextProvider object that, if not null, will keep this WidgetToolTip's InputDisabledText property updated to match the ITextProvider.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ITextProvider? InputDisabledTextProvider
	{
		get
		{
			return p_inputDisabledTextProvider;
		}
		set
		{
			if (value != p_inputDisabledTextProvider)
			{
				if (p_inputDisabledTextProvider != null)
				{
					WeakEventHandler.Unsubscribe<ITextProvider, ValueChangedEventArgs<string>>(p_inputDisabledTextProvider, "TextChanged", OnProvidedInputDisabledTextChanged);
				}
				p_inputDisabledTextProvider = value;
				if (p_inputDisabledTextProvider != null)
				{
					WeakEventHandler.Subscribe<ITextProvider, ValueChangedEventArgs<string>>(p_inputDisabledTextProvider, "TextChanged", OnProvidedInputDisabledTextChanged);
					InputDisabledText = p_inputDisabledTextProvider.Text;
				}
			}
		}
	}

	/// <summary>
	/// Gets the ITextProvider object that provides the text to display on the tool tip.
	/// </summary>
	ITextProvider IToolTipSource.TextProvider => _toolTipTextProvider;

	/// <summary>
	/// Gets the IRectProvider object that provides the screen rect of the source object.
	/// </summary>
	IRectProvider IToolTipSource.RectProvider => RectProvider ?? Widget;

	/// <summary>
	/// Gets or sets the IRectProvider that will be used to determine tooltip placement.
	/// If null, the attached widget will be used.
	/// </summary>
	public IRectProvider? RectProvider { get; set; }

	/// <summary>
	/// The boundary edges of the source rect that the tooltip should not cross, regardless of size.
	/// Only the flagged edges adjacent to the <see cref="P:Halfling.Gui.Components.ToolTips.WidgetToolTipDisplayController.ToolTipCorner" /> are used as constraints.
	/// </summary>
	public Edges BoundingEdges { get; set; } = Edges.Bottom;

	/// <summary>
	/// The source to use for tooltips instead of this <see cref="T:Halfling.Gui.Components.ToolTips.WidgetToolTips" />, if any.
	/// </summary>
	public IToolTipSource? ToolTipSourceOverride
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			IToolTipDisplay display = Widget?.GetToolTipDisplay();
			if (display != null)
			{
				if (value == null)
				{
					display.ClearToolTipSource(field);
					field = null;
					RefreshProvidedText();
					return;
				}
				if (IsActive && Widget.IsMouseOver)
				{
					display.SetToolTipSource(value);
				}
			}
			field = value;
			RefreshProvidedText();
		}
	}

	/// <summary>
	/// Invoked when the tool tip provided by this object is about to be displayed.
	/// </summary>
	public event EventHandler<EventArgs>? AboutToBeDisplayed;

	/// <summary>
	/// Copies settings from the specified WidgetToolTips.
	/// </summary>
	public void CopySettingsFrom(WidgetToolTips other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		Text = other.Text;
		TextProvider = other.TextProvider;
		InputDisabledText = other.InputDisabledText;
		InputDisabledTextProvider = other.InputDisabledTextProvider;
	}

	/// <summary>
	/// Should be called when this tool tip source is about to have its tooltip displayed.
	/// </summary>
	void IToolTipSource.OnAboutToBeDisplayed()
	{
		AboutToBeDisplayed?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(Widget widget)
	{
		widget.InputActivated += OnInputActivatedOrDeactivated;
		widget.InputDeactivated += OnInputActivatedOrDeactivated;
	}

	/// <summary>
	/// Called when this WidgetComponent has been detached from a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDetached(Widget widget)
	{
		widget.InputActivated -= OnInputActivatedOrDeactivated;
		widget.InputDeactivated -= OnInputActivatedOrDeactivated;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		if (Widget.IsMouseOver)
		{
			bool childReacted = false;
			OnMouseEntered(ref childReacted);
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Widget.GetToolTipDisplay()?.ClearToolTipSource(ToolTipSourceOverride ?? this);
	}

	/// <summary>
	/// Called when the attached widget's input has been enabled or disabled.
	/// </summary>
	private void OnInputActivatedOrDeactivated(object? sender, EventArgs e)
	{
		RefreshProvidedText();
	}

	/// <summary>
	/// Called when the mouse enters the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseEntered(ref bool childReacted)
	{
		if (IsActive && !string.IsNullOrEmpty(_toolTipTextProvider.Text))
		{
			Widget.GetToolTipDisplay()?.SetToolTipSource(ToolTipSourceOverride ?? this);
		}
		return false;
	}

	/// <summary>
	/// Called when the mouse leaves the boundaries of the widget.
	/// </summary>
	protected internal override void OnMouseLeft()
	{
		if (IsActive && !string.IsNullOrEmpty(_toolTipTextProvider.Text))
		{
			Widget.GetToolTipDisplay()?.ClearToolTipSource(ToolTipSourceOverride ?? this);
		}
	}

	/// <summary>
	/// Refreshes the text provided by this WidgetToolTips object.
	/// </summary>
	private void RefreshProvidedText()
	{
		string toolTipText;
		if (Widget == null)
		{
			toolTipText = null;
		}
		else
		{
			toolTipText = (Widget.IsInputActive ? Text : InputDisabledText);
		}
		if (IsActive && Widget.IsMouseOver)
		{
			IToolTipDisplay toolTipDisplay = Widget.GetToolTipDisplay();
			if (toolTipDisplay != null)
			{
				if (toolTipText != null || ToolTipSourceOverride?.TextProvider.Text != null)
				{
					toolTipDisplay.SetToolTipSource(ToolTipSourceOverride ?? this);
				}
				else
				{
					toolTipDisplay.ClearToolTipSource(ToolTipSourceOverride ?? this);
				}
			}
		}
		_toolTipTextProvider.Text = toolTipText ?? "";
	}

	/// <summary>
	/// Called when the text of the TextProvider property has changed.
	/// </summary>
	private void OnProvidedTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		Text = e.NewValue;
	}

	/// <summary>
	/// Called when the text of the InputDisabledTextProvider property has changed.
	/// </summary>
	private void OnProvidedInputDisabledTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		InputDisabledText = e.NewValue;
	}
}
