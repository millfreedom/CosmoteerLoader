using System;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Text;
using Halfling.Input;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// A widget that allows the player to transfer some kind of abstract resources from one location to another.
/// </summary>
internal class TransferWidget<T> : LayoutBox
{
	/// <summary>
	/// Allows the player to "drag" the attached widget to adjust the transfer delta.
	/// </summary>
	private class TextSliderController : BaseWidgetDragController
	{
		private readonly TransferWidget<T> _tw;

		private int _startDelta;

		/// <summary>
		/// Creates a new TextSliderController.
		/// </summary>
		public TextSliderController(TransferWidget<T> tw)
		{
			_tw = tw;
			DragCursor = WindowBox.Default.ResizeController.ResizeLeftCursor;
		}

		/// <summary>
		/// Called when the user has started to drag the Widget.
		/// </summary>
		/// <param name="cursorStartLoc">The current location of the mouse cursor.</param>
		protected override void OnDragStarted(Vector2 cursorStartLoc)
		{
			_startDelta = _tw.Delta;
		}

		/// <summary>
		/// Called as the user continues to drag the Widget.
		/// </summary>
		/// <param name="cursorStartLoc">The location of the mouse cursor when the drag was started.</param>
		/// <param name="totalCursorDelta">The difference between the current cursor location and its location when the drag was started.</param>
		/// <returns>Whether the drag caused a movement.</returns>
		protected override bool OnDragContinued(Vector2 cursorStartLoc, Vector2 totalCursorDelta)
		{
			_tw.SetDelta(_startDelta + (int)(totalCursorDelta.X / 2f) * _tw._incrementSmall * TransferWidget<T>.GetTransferMultiplier());
			return true;
		}

		/// <summary>
		/// Called when the user stops dragging the Widget.
		/// </summary>
		/// <param name="cursorStartLoc">The location of the mouse cursor when the drag was started.</param>
		/// <param name="totalCursorDelta">The difference between the current cursor location and its location when the drag was started.</param>
		protected override void OnDragEnded(Vector2 cursorStartLoc, Vector2 totalCursorDelta)
		{
			OnDragContinued(cursorStartLoc, totalCursorDelta);
		}
	}

	private readonly TextEditField _leftCount;

	private readonly Label _leftMax;

	private readonly Button _leftAddSmallBtn;

	private readonly Button _leftAddBigBtn;

	private readonly Button _leftAddMaxBtn;

	private readonly TextEditField _rightCount;

	private readonly Label _rightMax;

	private readonly Button _rightAddSmallBtn;

	private readonly Button _rightAddBigBtn;

	private readonly Button _rightAddMaxBtn;

	private readonly TextEditField _deltaField;

	private readonly Label _costLbl;

	private readonly int _incrementSmall;

	private readonly int _incrementBig;

	private readonly Func<int, int>? _getTradeCost;

	private int _curLeft = int.MinValue;

	private int _availableLeft = int.MinValue;

	private int _usedLeft = int.MinValue;

	private int _maxLeft = int.MinValue;

	private int _curRight = int.MinValue;

	private int _availableRight = int.MinValue;

	private int _usedRight = int.MinValue;

	private int _maxRight = int.MinValue;

	private bool _maxLeftLimited;

	private bool _maxRightLimited;

	private int _remainingFunds = int.MaxValue;

	/// <summary>
	/// Gets the type of resource being transferred.
	/// </summary>
	public T ResourceType { get; }

	/// <summary>
	/// Gets or sets the number of units that will be transferred from left-to-right (positive) or right-to-left (negative).
	/// </summary>
	public int Delta { get; set; }

	/// <summary>
	/// Gets the amount of resources currently in progress of being transferred as of the last call to Update().
	/// </summary>
	public int InProgress { get; private set; }

	/// <summary>
	/// Gets the maximum amount of resources that can be transferred from left to right.
	/// </summary>
	public int MaxTransferRight { get; private set; }

	/// <summary>
	/// Gets the maximum amount of resources that can be transferred from right to left.
	/// </summary>
	public int MaxTransferLeft { get; private set; }

	/// <summary>
	/// Invoked when the context menu has been opened by the player.
	/// </summary>
	public event EventHandler<ContextMenu>? ContextMenuOpened;

	/// <summary>
	/// Creates a new TransferWidget.
	/// </summary>
	public TransferWidget(T resourceType, ITextProvider name, ISprite? icon = null, int incrementSmall = 1, int incrementBig = 10, Func<int, int>? getTradeCost = null, ITextProvider? description = null)
	{
		TransferWidget<T> transferWidget = this;
		if (name == null)
		{
			throw new ArgumentNullException("name");
		}
		ResourceType = resourceType;
		_incrementSmall = incrementSmall;
		_incrementBig = incrementBig;
		_getTradeCost = getTradeCost;
		NineSlice.Flags = NineSliceFlags.None;
		Height = 60f;
		DockedChildren.WidgetPadding = new Vector2(5f);
		SimpleBox iconBox = new SimpleBox();
		iconBox.NineSlice.Flags = NineSliceFlags.None;
		iconBox.DockMode = DockMode.Left;
		iconBox.Width = 72f;
		iconBox.ConfigureAltClick(Inputs.General.UIAltClick, OnShowContextMenu, WidgetRules.Instance.RightClickCursor);
		iconBox.ToolTips.TextProvider = description;
		DockedChildren.Add(iconBox);
		if (icon != null)
		{
			Image img = new Image(icon);
			img.AnchorRect = AnchorPresets.TopRight;
			img.Left = -40f;
			img.Bottom = 40f;
			img.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			iconBox.AddChild(img);
		}
		Label nameLbl = new Label();
		nameLbl.AnchorRect = AnchorPresets.BottomStretch;
		nameLbl.Y = -7f;
		nameLbl.Right = -4f;
		nameLbl.TextProvider = name;
		nameLbl.TextRenderer.HAlignment = HAlignment.Right;
		nameLbl.TextRenderer.VAlignment = VAlignment.Bottom;
		nameLbl.TextRenderer.FontSize = 12;
		nameLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		iconBox.AddChild(nameLbl);
		_CreateSideUI(DockMode.Left, 1, out _leftCount, out _leftMax, out _leftAddSmallBtn, out _leftAddBigBtn, out _leftAddMaxBtn);
		_CreateSideUI(DockMode.Right, -1, out _rightCount, out _rightMax, out _rightAddSmallBtn, out _rightAddBigBtn, out _rightAddMaxBtn);
		_leftCount.FocusController.Focused += delegate
		{
			OnSideTextFocused(transferWidget._leftCount, transferWidget._curLeft - transferWidget.Delta);
		};
		_rightCount.FocusController.Focused += delegate
		{
			OnSideTextFocused(transferWidget._rightCount, transferWidget._curRight + transferWidget.Delta);
		};
		_leftCount.TextChanged += delegate
		{
			transferWidget.OnSideTextChanged(transferWidget._leftCount, transferWidget._curLeft, -1);
		};
		_rightCount.TextChanged += delegate
		{
			transferWidget.OnSideTextChanged(transferWidget._rightCount, transferWidget._curRight, 1);
		};
		_leftCount.FocusController.Defocused += delegate
		{
			OnSideTextDefocused(transferWidget._leftCount, transferWidget._curLeft - transferWidget.Delta);
		};
		_rightCount.FocusController.Defocused += delegate
		{
			OnSideTextDefocused(transferWidget._rightCount, transferWidget._curRight + transferWidget.Delta);
		};
		SimpleBox deltaBox = new SimpleBox();
		deltaBox.NineSlice.Flags = NineSliceFlags.None;
		deltaBox.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		deltaBox.ConfigureAltClick(Inputs.General.UIAltClick, OnShowContextMenu);
		AddChild(deltaBox);
		_costLbl = new Label();
		_costLbl.PercentileRect = ((_getTradeCost != null) ? new Rect(0f, 60f, 100f, 40f) : new Rect(0f, 0f, 100f, 100f));
		_costLbl.TextRenderer.FontSize = 16;
		_costLbl.TextRenderer.HAlignment = HAlignment.Center;
		_costLbl.TextRenderer.VAlignment = VAlignment.Top;
		_costLbl.TextRenderer.XmlFormatting = true;
		_costLbl.Components.Add(new TextSliderController(this));
		deltaBox.AddChild(_costLbl);
		_deltaField = new TextEditField(TextEditField.Style.SingleLine);
		_deltaField.PercentileRect = ((_getTradeCost != null) ? new Rect(0f, 0f, 100f, 60f) : new Rect(0f, 20f, 100f, 60f));
		_deltaField.NineSlice.Flags = NineSliceFlags.None;
		_deltaField.Text = "--";
		_deltaField.StateEnabledTextRenderer.FontSize = 24;
		_deltaField.StateEnabledTextRenderer.Color = WidgetRules.Instance.Label.TextRenderer.Color;
		_deltaField.StateEnabledTextRenderer.HAlignment = HAlignment.Center;
		_deltaField.StateEnabledTextRenderer.VAlignment = ((_getTradeCost == null) ? VAlignment.Center : VAlignment.Bottom);
		_deltaField.StateDisabledTextRenderer.FontSize = 24;
		_deltaField.StateDisabledTextRenderer.Color = WidgetRules.Instance.Label.TextRenderer.Color;
		_deltaField.StateDisabledTextRenderer.HAlignment = HAlignment.Center;
		_deltaField.StateDisabledTextRenderer.VAlignment = ((_getTradeCost == null) ? VAlignment.Center : VAlignment.Bottom);
		_deltaField.TextCaretRenderer.CaretColor = WidgetRules.Instance.Label.TextRenderer.Color;
		_deltaField.TextEditController.CharFilter = CharFilters.SignedInteger;
		_deltaField.BlockOtherInputWhileFocused = true;
		_deltaField.InternalTextField.Components.Remove(_deltaField.MouseTextSelector);
		_deltaField.FocusController.Focused += OnDeltaTextFocused;
		_deltaField.TextChanged += OnDeltaTextChanged;
		_deltaField.FocusController.Defocused += OnDeltaTextDefocused;
		_deltaField.ConfigureEnterDefocus();
		_deltaField.FocusController.Focused += delegate
		{
			transferWidget._deltaField.MaxTextLength = 6;
		};
		_deltaField.FocusController.Defocused += delegate
		{
			transferWidget._deltaField.MaxTextLength = int.MaxValue;
		};
		deltaBox.AddChild(_deltaField);
		Components.Insert(0, new WidgetDelegatedRenderer(OnRenderProgressAnimation, this));
		void _CreateSideUI(DockMode dockMode, int sign, out TextEditField countField, out Label maxLbl, out Button addSmallBtn, out Button addBigBtn, out Button addMaxBtn)
		{
			SimpleBox countBox = new SimpleBox();
			countBox.DockMode = dockMode;
			countBox.NineSlice.Flags = NineSliceFlags.None;
			countBox.Width = 70f;
			countBox.ConfigureAltClick(Inputs.General.UIAltClick, transferWidget.OnShowContextMenu);
			transferWidget.DockedChildren.Add(countBox);
			countField = new TextEditField(TextEditField.Style.SingleLine);
			countField.PercentileRect = new Rect(0f, 0f, 100f, 60f);
			countField.NineSlice.Flags = NineSliceFlags.None;
			countField.StateEnabledTextRenderer.FontSize = 24;
			countField.StateEnabledTextRenderer.Color = WidgetRules.Instance.Label.TextRenderer.Color;
			countField.StateEnabledTextRenderer.HAlignment = HAlignment.Center;
			countField.StateEnabledTextRenderer.VAlignment = VAlignment.Bottom;
			countField.StateDisabledTextRenderer.FontSize = 24;
			countField.StateDisabledTextRenderer.Color = WidgetRules.Instance.Label.TextRenderer.Color;
			countField.StateDisabledTextRenderer.HAlignment = HAlignment.Center;
			countField.StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
			countField.TextCaretRenderer.CaretColor = WidgetRules.Instance.Label.TextRenderer.Color;
			countField.TextEditController.CharFilter = CharFilters.UnsignedInteger;
			countField.BlockOtherInputWhileFocused = true;
			countField.InternalTextField.Components.Remove(countField.MouseTextSelector);
			countField.ConfigureEnterDefocus();
			TextEditField countField2 = countField;
			countField.FocusController.Focused += delegate
			{
				countField2.MaxTextLength = 5;
			};
			countField.FocusController.Defocused += delegate
			{
				countField2.MaxTextLength = int.MaxValue;
			};
			countBox.AddChild(countField);
			maxLbl = new Label();
			maxLbl.PercentileRect = new Rect(0f, 60f, 100f, 40f);
			maxLbl.TextRenderer.FontSize = 16;
			maxLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			maxLbl.TextRenderer.Color = Color.Gray;
			maxLbl.TextRenderer.HAlignment = HAlignment.Center;
			maxLbl.TextRenderer.VAlignment = VAlignment.Top;
			maxLbl.Components.Add(new TextSliderController(transferWidget));
			countBox.AddChild(maxLbl);
			addSmallBtn = new Button();
			addSmallBtn.DockMode = dockMode;
			addSmallBtn.Width = 50f;
			addSmallBtn.Clicked += delegate
			{
				transferWidget.AddDelta(incrementSmall * sign * GetTransferMultiplier());
			};
			addSmallBtn.StateNormalTextRenderer.OversizeMode = OversizeMode.Shrink;
			addSmallBtn.StateNormalTextRenderer.XmlFormatting = true;
			addSmallBtn.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Shrink;
			addSmallBtn.StateHighlightedTextRenderer.XmlFormatting = true;
			addSmallBtn.StatePressedTextRenderer.OversizeMode = OversizeMode.Shrink;
			addSmallBtn.StatePressedTextRenderer.XmlFormatting = true;
			addSmallBtn.StateDisabledTextRenderer.OversizeMode = OversizeMode.Shrink;
			addSmallBtn.StateDisabledTextRenderer.XmlFormatting = true;
			transferWidget.SetTransferButtonText(addSmallBtn, incrementSmall * sign);
			transferWidget.DockedChildren.Add(addSmallBtn);
			addBigBtn = new Button();
			addBigBtn.DockMode = dockMode;
			addBigBtn.Width = 50f;
			addBigBtn.Clicked += delegate
			{
				transferWidget.AddDelta(incrementBig * sign * GetTransferMultiplier());
			};
			addBigBtn.StateNormalTextRenderer.OversizeMode = OversizeMode.Shrink;
			addBigBtn.StateNormalTextRenderer.XmlFormatting = true;
			addBigBtn.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Shrink;
			addBigBtn.StateHighlightedTextRenderer.XmlFormatting = true;
			addBigBtn.StatePressedTextRenderer.OversizeMode = OversizeMode.Shrink;
			addBigBtn.StatePressedTextRenderer.XmlFormatting = true;
			addBigBtn.StateDisabledTextRenderer.OversizeMode = OversizeMode.Shrink;
			addBigBtn.StateDisabledTextRenderer.XmlFormatting = true;
			transferWidget.SetTransferButtonText(addBigBtn, incrementBig * sign);
			transferWidget.DockedChildren.Add(addBigBtn);
			addMaxBtn = new Button();
			addMaxBtn.DockMode = dockMode;
			addMaxBtn.Width = 50f;
			addMaxBtn.Clicked += delegate
			{
				transferWidget.SetDelta(sign * int.MaxValue);
			};
			addMaxBtn.StateNormalTextRenderer.OversizeMode = OversizeMode.Shrink;
			addMaxBtn.StateNormalTextRenderer.XmlFormatting = true;
			addMaxBtn.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Shrink;
			addMaxBtn.StateHighlightedTextRenderer.XmlFormatting = true;
			addMaxBtn.StatePressedTextRenderer.OversizeMode = OversizeMode.Shrink;
			addMaxBtn.StatePressedTextRenderer.XmlFormatting = true;
			addMaxBtn.StateDisabledTextRenderer.OversizeMode = OversizeMode.Shrink;
			addMaxBtn.StateDisabledTextRenderer.XmlFormatting = true;
			transferWidget.SetTransferButtonText(addMaxBtn, 0);
			transferWidget.DockedChildren.Add(addMaxBtn);
		}
	}

	/// <summary>
	/// Updates the state of this TransferWidget with the specified current and maximum values.
	/// </summary>
	/// <param name="curLeft">The current value of the left side, not counting any pending player changes.</param>
	/// <param name="availableLeft">The amount of units on the left side that are actually available for transfer.</param>
	/// <param name="usedLeft">The amount of storage units on the left side that are being used.</param>
	/// <param name="maxLeft">The maximum value of the left side.</param>
	/// <param name="curRight">The current value of the right side, not counting any pending player changes.</param>
	/// <param name="availableRight">The amount of units on the right side that are actually available for transfer.</param>
	/// <param name="usedRight">The amount of storage units on the right side that are being used.</param>
	/// <param name="maxRight">The maximum value of the right side.</param>
	/// <param name="inProgress">The amount of resources currently in progress of being transferred.</param>
	/// <param name="remainingFunds">The amount of money that the player has available to spend.</param>
	public void Update(int curLeft, int availableLeft, int usedLeft, int maxLeft, bool maxLeftLimited, int curRight, int availableRight, int usedRight, int maxRight, bool maxRightLimited, int inProgress = 0, int remainingFunds = int.MaxValue)
	{
		_curLeft = curLeft;
		_availableLeft = availableLeft;
		_usedLeft = usedLeft;
		_maxLeft = maxLeft;
		_maxLeftLimited = maxLeftLimited;
		_curRight = curRight;
		_availableRight = availableRight;
		_usedRight = usedRight;
		_maxRight = maxRight;
		_maxRightLimited = maxRightLimited;
		_remainingFunds = remainingFunds;
		int inProgressDelta = inProgress - InProgress;
		InProgress = inProgress;
		int leftCapacity = maxLeft - usedLeft;
		int rightCapacity = maxRight - usedRight;
		MaxTransferLeft = Mathx.Max(Mathx.Min(leftCapacity, availableRight), 0);
		MaxTransferRight = Mathx.Max(Mathx.Min(rightCapacity, availableLeft), 0);
		Delta = Mathx.Clamp(Delta + inProgressDelta, -MaxTransferLeft, MaxTransferRight);
		if (!_leftCount.FocusController.IsFocused)
		{
			_leftCount.Text = $"{curLeft - Delta:n0}";
		}
		if (!_rightCount.FocusController.IsFocused)
		{
			_rightCount.Text = $"{curRight + Delta:n0}";
		}
		if (maxLeftLimited)
		{
			_leftMax.Text = $"/{maxLeft:n0}*";
			_leftMax.TextRenderer.Color = WidgetRules.Instance.LimitedTextColor;
		}
		else
		{
			_leftMax.Text = $"/{maxLeft:n0}";
			_leftMax.TextRenderer.Color = Color.Gray;
		}
		if (maxRightLimited)
		{
			_rightMax.Text = $"/{maxRight:n0}*";
			_rightMax.TextRenderer.Color = WidgetRules.Instance.LimitedTextColor;
		}
		else
		{
			_rightMax.Text = $"/{maxRight:n0}";
			_rightMax.TextRenderer.Color = Color.Gray;
		}
		bool canModify = _UpdateButtons(usedRight + Delta, _maxRight, availableLeft - Delta, _leftAddSmallBtn, _leftAddBigBtn, _leftAddMaxBtn);
		canModify |= _UpdateButtons(usedLeft - Delta, _maxLeft, availableRight + Delta, _rightAddSmallBtn, _rightAddBigBtn, _rightAddMaxBtn);
		if (!_deltaField.FocusController.IsFocused)
		{
			_deltaField.Text = GetDeltaText();
		}
		if (_getTradeCost != null)
		{
			int cost = _getTradeCost(Delta) - _getTradeCost(InProgress);
			_costLbl.Text = ((cost != 0) ? cost.ToXmlCostString(remainingFunds + cost) : ("<gray>" + 0.ToXmlMoneyString() + "</gray>"));
			_costLbl.SelfInputActive = canModify;
		}
		_leftCount.SelfInputActive = canModify;
		_rightCount.SelfInputActive = canModify;
		_deltaField.SelfInputActive = canModify;
		_leftMax.SelfInputActive = canModify;
		_rightMax.SelfInputActive = canModify;
		int multiplier = GetTransferMultiplier();
		Range<int> clampRange = new Range<int>(Mathx.Min(-MaxTransferLeft - Delta, -1), Mathx.Max(MaxTransferRight - Delta, 1));
		SetTransferButtonText(_leftAddSmallBtn, Mathx.Clamp(_incrementSmall * multiplier, clampRange));
		SetTransferButtonText(_leftAddBigBtn, Mathx.Clamp(_incrementBig * multiplier, clampRange));
		SetTransferButtonText(_leftAddMaxBtn, Mathx.Clamp(int.MaxValue, clampRange));
		SetTransferButtonText(_rightAddSmallBtn, Mathx.Clamp(-_incrementSmall * multiplier, clampRange));
		SetTransferButtonText(_rightAddBigBtn, Mathx.Clamp(-_incrementBig * multiplier, clampRange));
		SetTransferButtonText(_rightAddMaxBtn, Mathx.Clamp(int.MinValue, clampRange));
		static bool _UpdateButtons(int total, int max, int available, Button addSmallBtn, Button addBigBtn, Button addMaxBtn)
		{
			return addMaxBtn.SelfInputActive = (addBigBtn.SelfInputActive = (addSmallBtn.SelfInputActive = total < max && available > 0));
		}
	}

	/// <summary>
	/// Returns the current multiplier to apply to transferred quantities.
	/// </summary>
	private static int GetTransferMultiplier()
	{
		if (!Inputs.Resources.Transfer5)
		{
			return 1;
		}
		return 5;
	}

	/// <summary>
	/// Returns the current text to display in the delta text field.
	/// </summary>
	private string GetDeltaText()
	{
		if (Delta < 0)
		{
			return $"⮜ {-Delta:n0}";
		}
		if (Delta > 0)
		{
			return $"{Delta:n0} ⮞";
		}
		return "--";
	}

	/// <summary>
	/// Adds the specified amount to the current delta and clamps the result.
	/// </summary>
	private void AddDelta(int delta)
	{
		SetDelta(Delta + delta);
	}

	/// <summary>
	/// Sets the delta to be equal to the specified amount, but clamped.
	/// Automatically updates the UI.
	/// </summary>
	private void SetDelta(int delta)
	{
		_remainingFunds += _getTradeCost?.Invoke(Delta) ?? 0;
		Delta = ClampDelta(delta);
		_remainingFunds -= _getTradeCost?.Invoke(Delta) ?? 0;
		Update(_curLeft, _availableLeft, _usedLeft, _maxLeft, _maxLeftLimited, _curRight, _availableRight, _usedRight, _maxRight, _maxRightLimited, InProgress, _remainingFunds);
	}

	/// <summary>
	/// Clamps the specified delta to the allowable range.
	/// </summary>
	private int ClampDelta(int delta)
	{
		int leftCapacity = Mathx.Max(_maxLeft - _curLeft, 0);
		int rightCapacity = Mathx.Max(_maxRight - _curRight, 0);
		return Mathx.Clamp(delta, Mathx.Max(-leftCapacity, -_availableRight), Mathx.Min(rightCapacity, _availableLeft));
	}

	/// <summary>
	/// Called when the player focuses one of the side text fields.
	/// </summary>
	private static void OnSideTextFocused(TextEditField textField, int curTotal)
	{
		textField.Text = curTotal.ToString();
		textField.TextSelection.SelectAll();
		textField.InternalTextField.Components.Add(textField.MouseTextSelector);
	}

	/// <summary>
	/// Called when the number typed into one of the side text fields has changed.
	/// </summary>
	private void OnSideTextChanged(TextEditField field, int current, int sign)
	{
		if (field.FocusController.IsFocused && int.TryParse(field.Text, out var desired))
		{
			SetDelta((desired - current) * sign);
		}
	}

	/// <summary>
	/// Called when the player defocuses one of the side text fields.
	/// </summary>
	private static void OnSideTextDefocused(TextEditField textField, int curTotal)
	{
		textField.Text = $"{curTotal:n0}";
		textField.InternalTextField.Components.Remove(textField.MouseTextSelector);
	}

	/// <summary>
	/// Called when the player focuses the delta text field.
	/// </summary>
	private void OnDeltaTextFocused(object? sender, EventArgs e)
	{
		_deltaField.Text = Delta.ToString();
		_deltaField.TextSelection.SelectAll();
		_deltaField.InternalTextField.Components.Add(_deltaField.MouseTextSelector);
	}

	/// <summary>
	/// Called when the number typed into the delta text field has changed.
	/// </summary>
	private void OnDeltaTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		if (_deltaField.FocusController.IsFocused && int.TryParse(_deltaField.Text, out var desired))
		{
			SetDelta(desired);
		}
	}

	/// <summary>
	/// Called when the player defocuses the delta text field.
	/// </summary>
	private void OnDeltaTextDefocused(object? sender, EventArgs e)
	{
		_deltaField.Text = GetDeltaText();
		_deltaField.InternalTextField.Components.Remove(_deltaField.MouseTextSelector);
	}

	/// <summary>
	/// Called when the player right-clicks to show the context menu.
	/// </summary>
	private void OnShowContextMenu(object? sender, EventArgs e)
	{
		ContextMenu menu = new ContextMenu();
		MenuItem reset = menu.AddItem(Strings.KeyString("Misc/TransferReset"));
		reset.SelfInputActive = Delta != InProgress;
		reset.Clicked += delegate
		{
			Delta = InProgress;
		};
		ContextMenuOpened?.Invoke(this, menu);
		menu.ShowNearCursor(Root);
	}

	/// <summary>
	/// Sets the text to display on a transfer button with the specified count.
	/// </summary>
	private void SetTransferButtonText(Button btn, int count)
	{
		string text = $"{Mathx.Abs(count)}x";
		if (_getTradeCost != null)
		{
			int cost = GetCurrentTradeCost(count);
			if (btn.SelfInputActive)
			{
				if (cost > 0)
				{
					text = ((cost > _remainingFunds) ? (text + "<s12>\n" + WidgetRules.Instance.InsufficientMoneyTextColor.FormatWithXml(cost.ToXmlShortMoneyString()) + "</s12>") : (text + "<s12>\n" + WidgetRules.Instance.MoneyTextColor.FormatWithXml(cost.ToXmlShortMoneyString()) + "</s12>"));
				}
				else
				{
					text = ((cost >= 0) ? (text + "<s12>\n" + Color.Gray.FormatWithXml(0.ToXmlMoneyString()) + "</s12>") : (text + "<s12>\n" + WidgetRules.Instance.MoneyRefundTextColor.FormatWithXml((-cost).ToXmlShortMoneyString()) + "</s12>"));
				}
			}
			else
			{
				text = text + "<s12>\n" + Color.Gray.FormatWithXml(Mathx.Abs(cost).ToXmlShortMoneyString()) + "</s12>";
			}
		}
		btn.Text = text;
	}

	/// <summary>
	/// Return the current money cost to make the specified trade delta, taking into account any existing trade delta.
	/// </summary>
	private int GetCurrentTradeCost(int count)
	{
		int cost = 0;
		if (count > 0)
		{
			int buybackCount = Mathx.Max(-Delta, 0);
			cost -= _getTradeCost(-buybackCount);
			cost += _getTradeCost(count - buybackCount);
		}
		else if (count < 0)
		{
			int sellbackCount = Mathx.Max(Delta, 0);
			cost -= _getTradeCost(sellbackCount);
			cost += _getTradeCost(count + sellbackCount);
		}
		return cost;
	}

	/// <summary>
	/// Called to render the transfer progress animation.
	/// </summary>
	private void OnRenderProgressAnimation(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		if (InProgress != 0)
		{
			App.Graphics.SetToMaterial(GameApp.Rules.Game.GameGui.Resources.ResourceTransferProgressAnimationSprite);
			App.Graphics.SetFloat(ShaderConstantIDs.TransferDirection, Mathx.Sign(InProgress));
			App.Graphics.Draw<Quad>(new Quad(uiScreenRect, GameApp.Rules.Game.GameGui.Resources.ResourceTransferProgressAnimationSprite));
		}
	}
}
