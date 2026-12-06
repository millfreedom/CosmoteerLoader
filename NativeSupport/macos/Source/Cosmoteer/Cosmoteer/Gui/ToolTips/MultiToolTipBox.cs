using System;
using System.ComponentModel;
using Cosmoteer.Game.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.ToolTips;
using Halfling.Gui.Triggers;
using Halfling.Input;

namespace Cosmoteer.Gui.ToolTips;

/// <summary>
/// A horizontally laid out tooltip pair for displaying primary tooltip text and optionally secondary tooltip text from <see cref="T:Cosmoteer.Gui.ToolTips.IMultiToolTipSource" /> objects.
/// </summary>
internal class MultiToolTipBox : LayoutBox, IToolTipTextUpdater, IToolTipDisplay
{
	private readonly Label _secondaryToggleLabel;

	private readonly ReloadableFuncString _secondaryToggleLabelText;

	private bool _sourceHasSecondaryToolTip;

	public ToolTipBox PrimaryToolTip { get; }

	public ToolTipBox SecondaryToolTip { get; }

	public WidgetToolTipDisplayController ToolTipDisplayController => PrimaryToolTip.TooltipLabel.ToolTipDisplayController;

	/// <summary>
	/// The corner of the widget that should be 'attached' to the source rect.
	/// Determines the layout for the primary and secondary tooltip widgets. 
	/// </summary>
	public Corner ToolTipCorner
	{
		get
		{
			return ToolTipDisplayController.ToolTipCorner;
		}
		set
		{
			ToolTipDisplayController.ToolTipCorner = value;
			switch (ToolTipCorner)
			{
			case Corner.TopLeft:
				Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
				PrimaryToolTip.AutoSize.Anchor = new Vector2(0f, 0f);
				SecondaryToolTip.AutoSize.Anchor = new Vector2(0f, 0f);
				break;
			case Corner.TopRight:
				Children.LayoutAlgorithm = LayoutAlgorithms.TileTopRightHorizontal;
				PrimaryToolTip.AutoSize.Anchor = new Vector2(1f, 0f);
				SecondaryToolTip.AutoSize.Anchor = new Vector2(1f, 0f);
				break;
			case Corner.BottomLeft:
				Children.LayoutAlgorithm = LayoutAlgorithms.TileBottomLeftHorizontal;
				PrimaryToolTip.AutoSize.Anchor = new Vector2(0f, 1f);
				SecondaryToolTip.AutoSize.Anchor = new Vector2(0f, 1f);
				break;
			case Corner.BottomRight:
				Children.LayoutAlgorithm = LayoutAlgorithms.TileBottomRightHorizontal;
				PrimaryToolTip.AutoSize.Anchor = new Vector2(1f, 1f);
				SecondaryToolTip.AutoSize.Anchor = new Vector2(1f, 1f);
				break;
			default:
				throw new InvalidEnumArgumentException();
			}
		}
	}

	public MultiToolTipBox(MultiToolTipBox? copySettingsFrom = null)
		: base(null)
	{
		NineSlice.Flags = NineSliceFlags.None;
		InputBlockMode = InputBlockMode.Never;
		SelfActive = false;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
		Children.WidgetPadding = new Vector2(5f, 5f);
		PrimaryToolTip = new ToolTipBox();
		PrimaryToolTip.TooltipLabel.ToolTipDisplayController.TextUpdater = this;
		PrimaryToolTip.TooltipLabel.ToolTipDisplayController.Widget = this;
		PrimaryToolTip.ProcessScrollInput = false;
		PrimaryToolTip.SelfActive = true;
		PrimaryToolTip.Triggers.Clear();
		AddChild(PrimaryToolTip);
		SecondaryToolTip = new ToolTipBox();
		SecondaryToolTip.TooltipLabel.ToolTipDisplayController.Widget = null;
		SecondaryToolTip.ProcessScrollInput = false;
		SecondaryToolTip.SelfActive = Settings.SecondaryToolTips;
		SecondaryToolTip.Triggers.Clear();
		AddChild(SecondaryToolTip);
		SecondaryToolTip.Triggers.Add(new WidgetSelfActivatedTrigger(_FadeWidgetIn));
		SecondaryToolTip.Triggers.Add(new WidgetSelfDeactivatedTrigger(_FadeWidgetOut));
		Triggers.Add(new WidgetToolTipDisplayedTrigger((Widget w) => ((MultiToolTipBox)w).ToolTipDisplayController, _FadeWidgetIn));
		Triggers.Add(new WidgetToolTipClearedTrigger((Widget w) => ((MultiToolTipBox)w).ToolTipDisplayController, _FadeWidgetOut));
		_secondaryToggleLabel = new Label(PrimaryToolTip.ScrollBindingLabel);
		_secondaryToggleLabel.DockMode = DockMode.Bottom;
		_secondaryToggleLabel.SelfActive = true;
		PrimaryToolTip.DockedChildren.Add(_secondaryToggleLabel);
		_secondaryToggleLabelText = new ReloadableFuncString(() =>
		{
			string key = (Settings.SecondaryToolTips ? "BuildBox/HideSecondaryTooltip" : "BuildBox/ShowSecondaryTooltip");
			return Strings.FormatText(key, Inputs.Design.ToggleSecondaryTooltip);
		});
		_secondaryToggleLabel.TextProvider = _secondaryToggleLabelText;
		SecondaryToolTip.SelfActivated += _ReloadToggleString;
		SecondaryToolTip.SelfDeactivated += _ReloadToggleString;
		WeakEventHandler.Subscribe<CustomInput, EventArgs>(Inputs.Design.ToggleSecondaryTooltip, "Pressed", OnToggleSecondaryPressed);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
		RootChanged += OnRootChanged;
		this.BeforeInputWhileActive(HandleToolTipScrolling);
		static void _FadeWidgetIn(Widget w)
		{
			if (Settings.UIAnimations)
			{
				w.Animator.TweenColorFrom(Color.TransparentWhite, 0.25f);
			}
		}
		static void _FadeWidgetOut(Widget w)
		{
			if (Settings.UIAnimations)
			{
				w.Animator.TweenColorTo(Color.TransparentWhite, 0.25f, null, forceWidgetRendering: true);
			}
		}
		void _ReloadToggleString(object? _, EventArgs __)
		{
			_secondaryToggleLabelText.Reload();
		}
	}

	public void CopySettingsFrom(MultiToolTipBox other)
	{
		ArgumentNullException.ThrowIfNull(other, "other");
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			PrimaryToolTip.CopySettingsFrom(other.PrimaryToolTip);
			SecondaryToolTip.CopySettingsFrom(other.SecondaryToolTip);
		});
	}

	/// <summary>
	/// Sets the source of the tool tip text and position to the specified object.
	/// </summary>
	public void SetToolTipSource(IToolTipSource source)
	{
		if (ToolTipDisplayController.CurrentSource is IMultiToolTipSource multiToolTipSource)
		{
			ITextProvider currentSecondary = multiToolTipSource.SecondaryTextProvider;
			if (currentSecondary != null)
			{
				currentSecondary.TextChanged -= OnSecondaryTextChanged;
			}
		}
		if (source is IMultiToolTipSource multiToolTipSource2)
		{
			ITextProvider nextSecondary = multiToolTipSource2.SecondaryTextProvider;
			if (nextSecondary != null)
			{
				nextSecondary.TextChanged += OnSecondaryTextChanged;
			}
		}
		ToolTipDisplayController.SetToolTipSource(source);
	}

	/// <summary>
	/// Clears the tool tip source, but only if the current source matches the specified object.
	/// </summary>
	public void ClearToolTipSource(IToolTipSource currentSource)
	{
		if (ToolTipDisplayController.CurrentSource == currentSource && ToolTipDisplayController.CurrentSource is IMultiToolTipSource multiToolTipSource)
		{
			ITextProvider currentSecondary = multiToolTipSource.SecondaryTextProvider;
			if (currentSecondary != null)
			{
				currentSecondary.TextChanged -= OnSecondaryTextChanged;
			}
		}
		ToolTipDisplayController.ClearToolTipSource(currentSource);
	}

	void IToolTipTextUpdater.UpdateToolTipText(IToolTipSource source)
	{
		PrimaryToolTip.TooltipLabel.Text = source.TextProvider.Text;
		if (source is IMultiToolTipSource multiSource)
		{
			ITextProvider secondaryTextProvider = multiSource.SecondaryTextProvider;
			if (secondaryTextProvider != null)
			{
				string text = secondaryTextProvider.Text;
				if (text != null && text.Length > 0)
				{
					SecondaryToolTip.TooltipLabel.Text = multiSource.SecondaryTextProvider.Text;
					_sourceHasSecondaryToolTip = true;
					SecondaryToolTip.SelfActive = Settings.SecondaryToolTips;
					_secondaryToggleLabel.SelfActive = true;
					return;
				}
			}
		}
		SecondaryToolTip.TooltipLabel.Text = string.Empty;
		_sourceHasSecondaryToolTip = false;
		SecondaryToolTip.SelfActive = false;
		_secondaryToggleLabel.SelfActive = false;
	}

	void IToolTipTextUpdater.ClearToolTipText()
	{
		PrimaryToolTip.TooltipLabel.Text = string.Empty;
		SecondaryToolTip.TooltipLabel.Text = string.Empty;
	}

	private void HandleToolTipScrolling(object? _, EventArgs? __)
	{
		bool primaryScrolling = PrimaryToolTip.ScrollBinding?.IsDown ?? false;
		bool secondaryScrolling = SecondaryToolTip.ScrollBinding?.IsDown ?? false;
		if (primaryScrolling)
		{
			PrimaryToolTip.ScrollWheelController.DoMouseWheelScroll();
		}
		if (secondaryScrolling)
		{
			SecondaryToolTip.ScrollWheelController.DoMouseWheelScroll();
		}
		if (primaryScrolling | secondaryScrolling)
		{
			App.Input.SetAxisValue(InputAxisID.MouseWheelVelocity, 0f);
		}
	}

	private void OnRootChanged(object? sender, EventArgs e)
	{
		AutoSize.Bounds = Root?.RectProvider;
	}

	private void OnToggleSecondaryPressed(object? sender, EventArgs e)
	{
		if (SelfActive && _secondaryToggleLabel.SelfActive)
		{
			Settings.SecondaryToolTips = !Settings.SecondaryToolTips;
			_secondaryToggleLabelText.Reload();
			bool newSecondarySelfActive = Settings.SecondaryToolTips && _sourceHasSecondaryToolTip;
			bool refreshDisplay = SecondaryToolTip.SelfActive != newSecondarySelfActive;
			SecondaryToolTip.SelfActive = newSecondarySelfActive;
			if (refreshDisplay)
			{
				Root?.AddOneTimePreDrawCallback(RefreshDisplay);
			}
		}
	}

	private void RefreshDisplay(IGuiRoot root)
	{
		ToolTipDisplayController.ForceRefresh();
	}

	private void OnSecondaryTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		ToolTipDisplayController.ForceRefresh();
	}
}
