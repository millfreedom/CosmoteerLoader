using System;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.ToolTips;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A scrollable wrapper for <see cref="P:Halfling.Gui.ToolTipBox.TooltipLabel" />, allowing for unfocused scrolling via a key-bind and the scroll wheel.
/// </summary>
public class ToolTipBox : ScrollBox, IToolTipDisplay
{
	private IInputButton? p_scrollBinding;

	public new static ToolTipBox Default
	{
		get
		{
			if (field != null)
			{
				return field;
			}
			field = new ToolTipBox(null);
			field.CopySettingsFrom(ScrollBox.Default);
			field.Name = "ToolTipBox";
			field.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			field.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			field.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
			field.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
			field.VerticalScrollBar.InputBlockMode = InputBlockMode.Never;
			field.NineSlice.Flags = NineSliceFlags.All;
			field.InputBlockMode = InputBlockMode.Never;
			field.ScrollBindingLabel.AnchorRect = AnchorPresets.BottomStretch;
			field.ScrollBindingLabel.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			field.ScrollBindingLabel.AutoSize.Anchor = new Vector2(0f, 1f);
			return field;
		}
	}

	/// <summary>
	/// The label that displays the tooltip text.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public ToolTipLabel TooltipLabel { get; }

	/// <summary>
	/// The input allowing focus-less mouse wheel scrolling when held.
	/// </summary>
	public IInputButton? ScrollBinding
	{
		get
		{
			return p_scrollBinding;
		}
		set
		{
			if (p_scrollBinding != null)
			{
				WeakEventHandler.Unsubscribe<IInputButton, EventArgs>(p_scrollBinding, "Pressed", OnScrollBindingInput);
				WeakEventHandler.Unsubscribe<IInputButton, EventArgs>(p_scrollBinding, "Released", OnScrollBindingInput);
			}
			p_scrollBinding = value;
			if (p_scrollBinding != null)
			{
				WeakEventHandler.Subscribe<IInputButton, EventArgs>(p_scrollBinding, "Pressed", OnScrollBindingInput);
				WeakEventHandler.Subscribe<IInputButton, EventArgs>(p_scrollBinding, "Released", OnScrollBindingInput);
			}
			UpdateScrollBindingLabel();
		}
	}

	/// <summary>
	/// The label displayed when the tooltip can be scrolled via the <see cref="P:Halfling.Gui.ToolTipBox.ScrollBinding" />.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public Label ScrollBindingLabel { get; }

	/// <summary>
	/// The text provider used for the <see cref="P:Halfling.Gui.ToolTipBox.ScrollBindingLabel" /> text, if any.
	/// </summary>
	public ITextProvider? ScrollBindingTextProvider
	{
		get
		{
			return ScrollBindingLabel.TextProvider;
		}
		set
		{
			ScrollBindingLabel.TextProvider = value;
		}
	}

	/// <summary>
	/// Whether to process and capture mouse scroll wheel input on <see cref="P:Halfling.Gui.ToolTipBox.ScrollBinding" /> being held.
	/// </summary>
	public bool ProcessScrollInput
	{
		get;
		set
		{
			if (field == value)
			{
				return;
			}
			field = value;
			if (value)
			{
				if (IsActive)
				{
					RegisterForScrollHandling();
				}
				Activated += RegisterForScrollHandling;
				Deactivated += DeregisterForScrollHandling;
			}
			else
			{
				if (IsActive)
				{
					DeregisterForScrollHandling();
				}
				Activated -= RegisterForScrollHandling;
				Deactivated -= DeregisterForScrollHandling;
			}
		}
	}

	public ToolTipBox(ToolTipBox? copySettingsFrom)
		: base(null)
	{
		TooltipLabel = new ToolTipLabel();
		AddChild(TooltipLabel);
		ScrollBindingLabel = new Label
		{
			SelfActive = false
		};
		WidgetSingleChild<Label> labelChild = new WidgetSingleChild<Label>(DockedChildren, ScrollBindingLabel);
		Components.Insert(Components.IndexOf(ChildMask.EndMaskComponent), labelChild);
		ScrollBarController.ScrollBarsRefreshed += (object? _, EventArgs _) =>
		{
			UpdateScrollBindingLabel();
		};
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
		RootChanged += OnRootChanged;
		Components.Add(TooltipLabel.ToolTipDisplayController);
	}

	public ToolTipBox()
		: this(Default)
	{
	}

	public void SetToolTipSource(IToolTipSource source)
	{
		TooltipLabel.SetToolTipSource(source);
	}

	public void ClearToolTipSource(IToolTipSource currentSource)
	{
		TooltipLabel.ClearToolTipSource(currentSource);
	}

	public void CopySettingsFrom(ToolTipBox other)
	{
		ArgumentNullException.ThrowIfNull(other, "other");
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			TooltipLabel.CopySettingsFrom(other.TooltipLabel);
			ScrollBindingLabel.CopySettingsFrom(other.ScrollBindingLabel);
			ScrollBinding = other.ScrollBinding;
			ScrollBindingTextProvider = other.ScrollBindingTextProvider;
		});
	}

	private void RegisterForScrollHandling(object? _ = null, EventArgs? __ = null)
	{
		BeforeFrameInput += HandleScrollViaBinding;
	}

	private void DeregisterForScrollHandling(object? _ = null, EventArgs? __ = null)
	{
		BeforeFrameInput -= HandleScrollViaBinding;
	}

	private void HandleScrollViaBinding(object? _, EventArgs? __)
	{
		IInputButton? scrollBinding = ScrollBinding;
		if (scrollBinding == null || scrollBinding.IsDown)
		{
			ScrollWheelController.DoMouseWheelScroll();
			App.Input.SetAxisValue(InputAxisID.MouseWheelVelocity, 0f);
		}
	}

	private void UpdateScrollBindingLabel()
	{
		if (ScrollBinding == null || ScrollBinding.IsDown || ScrollBindingTextProvider == null || !VerticalScrollBar.IsActive)
		{
			ScrollBindingLabel.SelfActive = false;
		}
		else
		{
			ScrollBindingLabel.SelfActive = true;
		}
	}

	private void OnScrollBindingInput(object? sender, EventArgs e)
	{
		UpdateScrollBindingLabel();
	}

	private void OnRootChanged(object? sender, EventArgs e)
	{
		AutoSize.Bounds = Root?.RectProvider;
	}
}
