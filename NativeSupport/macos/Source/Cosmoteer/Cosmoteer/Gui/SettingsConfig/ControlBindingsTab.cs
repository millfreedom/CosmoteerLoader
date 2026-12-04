using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Contains control bindings.
/// </summary>
internal class ControlBindingsTab : SettingsTab
{
	/// <summary>
	/// Stores the state of a CustomInput.
	/// </summary>
	public class CustomInputState
	{
		public readonly CustomInput CustomInput;

		public readonly ITextProvider CategoryName;

		public readonly ITextProvider InputName;

		public CustomInputInfo? CurPrimary;

		public CustomInputInfo? CurSecondary;

		public CustomInputState(CustomInput ci, ITextProvider categoryName, ITextProvider inputName)
		{
			if (ci == null)
			{
				throw new ArgumentNullException("ci");
			}
			if (categoryName == null)
			{
				throw new ArgumentNullException("categoryName");
			}
			if (inputName == null)
			{
				throw new ArgumentNullException("inputName");
			}
			CustomInput = ci;
			CategoryName = categoryName;
			InputName = inputName;
			CurPrimary = ci.Primary;
			CurSecondary = ci.Secondary;
		}

		/// <summary>
		/// Commits the new inputs chosen by the player to the underlying CustomInput object.
		/// </summary>
		/// <returns>Whether any changes were made.</returns>
		public bool Apply()
		{
			bool ret = !object.Equals(CustomInput.Primary, CurPrimary) || !object.Equals(CustomInput.Secondary, CurSecondary);
			CustomInput.Primary = CurPrimary;
			CustomInput.Secondary = CurSecondary;
			return ret;
		}

		/// <summary>
		/// Returns whether either the primary or secondary inputs of this CustomInputState conflict with the specified input.
		/// </summary>
		public bool ConflictsWith(CustomInputInfo info, CustomInput customInput)
		{
			if (info == null)
			{
				throw new ArgumentNullException("info");
			}
			if (customInput == null)
			{
				throw new ArgumentNullException("customInput");
			}
			if (!CanConflictWith(customInput, out var isForwardConflicting, out var isReverseConflicting))
			{
				return false;
			}
			if (CurPrimary != null)
			{
				if (isForwardConflicting && CurPrimary.WillTrigger(info, customInput.ExclusiveModifiers))
				{
					return true;
				}
				if (isReverseConflicting && info.WillTrigger(CurPrimary, CustomInput.ExclusiveModifiers))
				{
					return true;
				}
			}
			if (CurSecondary != null)
			{
				if (isForwardConflicting && CurSecondary.WillTrigger(info, customInput.ExclusiveModifiers))
				{
					return true;
				}
				if (isReverseConflicting && info.WillTrigger(CurSecondary, CustomInput.ExclusiveModifiers))
				{
					return true;
				}
			}
			return false;
		}

		/// <summary>
		/// Returns whether the primary input of this CustomInputState is conflicted with either primary or secondary inputs of any other CustomInputState.
		/// </summary>
		public bool IsPrimaryConflicted(Dictionary<CustomInput, CustomInputState> inputStates)
		{
			if (inputStates == null)
			{
				throw new ArgumentNullException("inputStates");
			}
			foreach (var (_, other) in inputStates)
			{
				if (other != this && PrimaryConflictsWith(other))
				{
					return true;
				}
			}
			return false;
		}

		/// <summary>
		/// Returns whether the secondary input of this CustomInputState is conflicted with either primary or secondary inputs of any other CustomInputState.
		/// </summary>
		public bool IsSecondaryConflicted(Dictionary<CustomInput, CustomInputState> inputStates)
		{
			if (inputStates == null)
			{
				throw new ArgumentNullException("inputStates");
			}
			foreach (var (_, other) in inputStates)
			{
				if (other != this && SecondaryConflictsWith(other))
				{
					return true;
				}
			}
			return false;
		}

		/// <summary>
		/// Returns whether the primary input of this CustomInputState conflicts with either primary or secondary inputs of the specified other CustomInputState.
		/// </summary>
		private bool PrimaryConflictsWith(CustomInputState other)
		{
			if (other == null)
			{
				throw new ArgumentNullException("other");
			}
			if (!CanConflictWith(other.CustomInput, out var isForwardConflicting, out var isReverseConflicting))
			{
				return false;
			}
			if ((CurPrimary != null) & isForwardConflicting)
			{
				if (other.CurPrimary != null && CurPrimary.WillTrigger(other.CurPrimary, other.CustomInput.ExclusiveModifiers))
				{
					return true;
				}
				if (other.CurSecondary != null && CurPrimary.WillTrigger(other.CurSecondary, other.CustomInput.ExclusiveModifiers))
				{
					return true;
				}
			}
			if (isReverseConflicting)
			{
				if (other.CurPrimary != null && CurPrimary != null && other.CurPrimary.WillTrigger(CurPrimary, CustomInput.ExclusiveModifiers))
				{
					return true;
				}
				if (other.CurSecondary != null && CurPrimary != null && other.CurSecondary.WillTrigger(CurPrimary, CustomInput.ExclusiveModifiers))
				{
					return true;
				}
			}
			return false;
		}

		/// <summary>
		/// Returns whether the secondary input of this CustomInputState conflicts with either primary or secondary inputs of the specified other CustomInputState.
		/// </summary>
		private bool SecondaryConflictsWith(CustomInputState other)
		{
			if (other == null)
			{
				throw new ArgumentNullException("other");
			}
			if (!CanConflictWith(other.CustomInput, out var isForwardConflicting, out var isReverseConflicting))
			{
				return false;
			}
			if ((CurSecondary != null) & isForwardConflicting)
			{
				if (other.CurPrimary != null && CurSecondary.WillTrigger(other.CurPrimary, other.CustomInput.ExclusiveModifiers))
				{
					return true;
				}
				if (other.CurSecondary != null && CurSecondary.WillTrigger(other.CurSecondary, other.CustomInput.ExclusiveModifiers))
				{
					return true;
				}
			}
			if (isReverseConflicting)
			{
				if (other.CurPrimary != null && CurSecondary != null && other.CurPrimary.WillTrigger(CurSecondary, CustomInput.ExclusiveModifiers))
				{
					return true;
				}
				if (other.CurSecondary != null && CurSecondary != null && other.CurSecondary.WillTrigger(CurSecondary, CustomInput.ExclusiveModifiers))
				{
					return true;
				}
			}
			return false;
		}

		/// <summary>
		/// Returns whether this input can conflict with the specified other input.
		/// </summary>
		private bool CanConflictWith(CustomInput other, out bool isForwardConflicting, out bool isReverseConflicting)
		{
			isForwardConflicting = false;
			isReverseConflicting = false;
			if (!CustomInput.Context.ConflictsWith(other.Context))
			{
				return false;
			}
			if (CustomInput.UICursorContext.HasValue && other.UICursorContext.HasValue && CustomInput.UICursorContext != other.UICursorContext)
			{
				return false;
			}
			Predicate<CustomInput>? dontConflictWith = CustomInput.DontConflictWith;
			if (dontConflictWith != null && dontConflictWith(other))
			{
				return false;
			}
			Predicate<CustomInput>? dontConflictWith2 = other.DontConflictWith;
			if (dontConflictWith2 != null && dontConflictWith2(CustomInput))
			{
				return false;
			}
			if ((CustomInput.IgnoreNonExclusiveConflicts || other.IgnoreNonExclusiveConflicts) && !CustomInput.ExclusiveModifiers && !other.ExclusiveModifiers)
			{
				return false;
			}
			isForwardConflicting = other.ExclusiveModifiers || CustomInput.ExclusiveModifiers == other.ExclusiveModifiers;
			isReverseConflicting = CustomInput.ExclusiveModifiers || CustomInput.ExclusiveModifiers == other.ExclusiveModifiers;
			return isForwardConflicting | isReverseConflicting;
		}
	}

	/// <summary>
	/// A widget that allows a single CustomInput to be customized.
	/// </summary>
	private class CustomInputWidget : SimpleBox
	{
		private readonly CustomInputState _state;

		private readonly Button _primaryBtn;

		private readonly Button _secondaryBtn;

		private readonly Label _primaryConflictLbl;

		private readonly Label _secondaryConflictLbl;

		/// <summary>
		/// Gets the human-readable name of this input.
		/// </summary>
		public string InputName => _state.InputName.Text;

		/// <summary>
		/// Invoked when this input has been changed by the user.
		/// </summary>
		public event Action? Changed;

		/// <summary>
		/// Creates a new CustomInputWidget for the specified CustomInput object.
		/// </summary>
		public CustomInputWidget(CustomInputState state, ITextProvider name, ITextProvider? description, Dictionary<CustomInput, CustomInputState> inputStates)
		{
			CustomInputWidget customInputWidget = this;
			if (state == null)
			{
				throw new ArgumentNullException("state");
			}
			if (name == null)
			{
				throw new ArgumentNullException("name");
			}
			_state = state;
			Height = 40f;
			Children.BorderPadding = new Borders(2f);
			if (description != null)
			{
				ToolTips.TextProvider = description;
			}
			Label lbl = new Label();
			lbl.PercentileRect = new Rect(0f, 0f, 50f, 100f);
			lbl.TextProvider = name;
			lbl.TextRenderer.HAlignment = HAlignment.Left;
			lbl.TextRenderer.FontSize = 14;
			lbl.TextRenderer.Padding = new Borders(10f, 0f, 0f, 0f);
			AddChild(lbl);
			_primaryBtn = new Button();
			_primaryBtn.PercentileRect = new Rect(50f, 0f, 25f, 100f);
			_primaryBtn.Right--;
			_primaryBtn.Text = _state.CurPrimary?.ToString() ?? "";
			_primaryBtn.StateNormalTextRenderer.XmlFormatting = true;
			_primaryBtn.StateNormalTextRenderer.FontSize = 14;
			_primaryBtn.StateHighlightedTextRenderer.XmlFormatting = true;
			_primaryBtn.StateHighlightedTextRenderer.FontSize = 14;
			_primaryBtn.StatePressedTextRenderer.XmlFormatting = true;
			_primaryBtn.StatePressedTextRenderer.FontSize = 14;
			_primaryBtn.StateDisabledTextRenderer.XmlFormatting = true;
			_primaryBtn.StateDisabledTextRenderer.FontSize = 14;
			_primaryBtn.Clicked += async delegate
			{
				CustomInputState state2 = customInputWidget._state;
				state2.CurPrimary = await CustomizeInputDialog.Show(customInputWidget._state.CustomInput, customInputWidget._state.CurPrimary, customInputWidget._state.CustomInput.DefaultPrimary, inputStates);
				customInputWidget._primaryBtn.Text = customInputWidget._state.CurPrimary?.ToString() ?? "";
				customInputWidget.Changed?.Invoke();
			};
			AddChild(_primaryBtn);
			_primaryConflictLbl = new Label();
			_primaryConflictLbl.Text = "❗";
			_primaryConflictLbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
			_primaryConflictLbl.TextRenderer.Font = WidgetRules.Instance.GlowFont;
			_primaryConflictLbl.TextRenderer.FontSize = 24;
			_primaryConflictLbl.PercentileHeight = 100f;
			_primaryConflictLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_primaryBtn.Components.Insert(_primaryBtn.Components.IndexOf(_primaryBtn.StateNormalTextRenderer), new WidgetSingleChild<Label>(_primaryBtn.StateNormalTextRenderer.RectProvider, _primaryConflictLbl));
			_secondaryBtn = new Button();
			_secondaryBtn.PercentileRect = new Rect(75f, 0f, 25f, 100f);
			_secondaryBtn.Left++;
			_secondaryBtn.Text = _state.CurSecondary?.ToString() ?? "";
			_secondaryBtn.StateNormalTextRenderer.XmlFormatting = true;
			_secondaryBtn.StateNormalTextRenderer.FontSize = 14;
			_secondaryBtn.StateHighlightedTextRenderer.XmlFormatting = true;
			_secondaryBtn.StateHighlightedTextRenderer.FontSize = 14;
			_secondaryBtn.StatePressedTextRenderer.XmlFormatting = true;
			_secondaryBtn.StatePressedTextRenderer.FontSize = 14;
			_secondaryBtn.StateDisabledTextRenderer.XmlFormatting = true;
			_secondaryBtn.StateDisabledTextRenderer.FontSize = 14;
			_secondaryBtn.Clicked += async delegate
			{
				CustomInputState state2 = customInputWidget._state;
				state2.CurSecondary = await CustomizeInputDialog.Show(customInputWidget._state.CustomInput, customInputWidget._state.CurSecondary, customInputWidget._state.CustomInput.DefaultSecondary, inputStates);
				customInputWidget._secondaryBtn.Text = customInputWidget._state.CurSecondary?.ToString() ?? "";
				customInputWidget.Changed?.Invoke();
			};
			AddChild(_secondaryBtn);
			_secondaryConflictLbl = new Label();
			_secondaryConflictLbl.Text = "❗";
			_secondaryConflictLbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
			_secondaryConflictLbl.TextRenderer.Font = WidgetRules.Instance.GlowFont;
			_secondaryConflictLbl.TextRenderer.FontSize = 24;
			_secondaryConflictLbl.PercentileHeight = 100f;
			_secondaryConflictLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_secondaryBtn.Components.Insert(_secondaryBtn.Components.IndexOf(_secondaryBtn.StateNormalTextRenderer), new WidgetSingleChild<Label>(_secondaryBtn.StateNormalTextRenderer.RectProvider, _secondaryConflictLbl));
		}

		/// <summary>
		/// Sets the current primary and secondary inputs to their defaults.
		/// </summary>
		public void SetToDefault(bool invokeChanged)
		{
			_state.CurPrimary = _state.CustomInput.DefaultPrimary;
			_primaryBtn.Text = _state.CurPrimary?.ToString() ?? "";
			_state.CurSecondary = _state.CustomInput.DefaultSecondary;
			_secondaryBtn.Text = _state.CurSecondary?.ToString() ?? "";
			if (invokeChanged)
			{
				Changed?.Invoke();
			}
		}

		/// <summary>
		/// Refreshes the conflicted status of this input.
		/// </summary>
		public void RefreshConflicted(Dictionary<CustomInput, CustomInputState> inputStates)
		{
			if (inputStates == null)
			{
				throw new ArgumentNullException("inputStates");
			}
			_primaryConflictLbl.SelfActive = _state.IsPrimaryConflicted(inputStates);
			_secondaryConflictLbl.SelfActive = _state.IsSecondaryConflicted(inputStates);
		}
	}

	private readonly Dictionary<CustomInput, CustomInputState> _inputStates = new Dictionary<CustomInput, CustomInputState>();

	private readonly List<CustomInputWidget> _inputWidgets = new List<CustomInputWidget>();

	private readonly List<(Widget, LayoutBox)> _inputCategories = new List<(Widget, LayoutBox)>();

	private bool _hasChanges;

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public override bool HasChanges()
	{
		return _hasChanges;
	}

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public override void ApplySettings()
	{
		bool changed = false;
		foreach (CustomInputState cis in _inputStates.Values)
		{
			changed |= cis.Apply();
		}
		_hasChanges = false;
		if (changed)
		{
			Strings.Reload();
		}
	}

	/// <summary>
	/// Creates the GUI for this settings tab.
	/// </summary>
	public override void CreateSettingsGui(ScrollBox page)
	{
		SimpleBox topBox = new SimpleBox();
		topBox.Height = 28f;
		topBox.NineSlice.Flags = NineSliceFlags.None;
		page.AddChild(topBox);
		TextSearchField searchBox = new TextSearchField();
		searchBox.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		searchBox.Right = -5f;
		topBox.AddChild(searchBox);
		searchBox.TextChanged += OnSearchChanged;
		Button defaultsBtn = new Button();
		defaultsBtn.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		defaultsBtn.Left = 5f;
		defaultsBtn.TextProvider = Strings.KeyString("Settings/Controls/Defaults");
		topBox.AddChild(defaultsBtn);
		defaultsBtn.Clicked += OnDefaultsClicked;
		Type[] nestedTypes = typeof(Inputs).GetNestedTypes();
		foreach (Type category in nestedTypes)
		{
			InputCategoryAttribute categoryAttr = category.GetCustomAttribute<InputCategoryAttribute>();
			if (categoryAttr == null)
			{
				continue;
			}
			Widget catToggle = SettingsTab.CreateToggledCategory(categoryAttr.Name, expanded: false, out LayoutBox catBox, out ToggleButton _);
			page.AddChild(catToggle);
			_inputCategories.Add((catToggle, catBox));
			FieldInfo[] fields = category.GetFields(BindingFlags.Static | BindingFlags.Public);
			foreach (FieldInfo fi in fields)
			{
				CustomInputAttribute attr = fi.GetCustomAttribute<CustomInputAttribute>();
				if (attr != null)
				{
					CustomInput ci = (CustomInput)fi.GetValue(null);
					if (!_inputStates.TryGetValue(ci, out CustomInputState cis))
					{
						_inputStates.Add(ci, cis = new CustomInputState(ci, categoryAttr.Name, attr.Name));
					}
					CustomInputWidget widget = new CustomInputWidget(cis, attr.Name, attr.Description, _inputStates);
					widget.Changed += OnInputChanged;
					catBox.AddChild(widget);
					_inputWidgets.Add(widget);
				}
				CustomInputArrayAttribute arrAttr = fi.GetCustomAttribute<CustomInputArrayAttribute>();
				if (arrAttr == null)
				{
					continue;
				}
				CustomInput[] arr = (CustomInput[])fi.GetValue(null);
				for (int k = 0; k < arr.Length; k++)
				{
					FormattedKeyString name = arrAttr.FormatName(k + arrAttr.IndexOffset);
					FormattedKeyString desc = arrAttr.FormatDescription(k + arrAttr.IndexOffset);
					CustomInput ci2 = arr[k];
					if (!_inputStates.TryGetValue(ci2, out CustomInputState cis2))
					{
						_inputStates.Add(ci2, cis2 = new CustomInputState(ci2, categoryAttr.Name, name));
					}
					CustomInputWidget widget2 = new CustomInputWidget(cis2, name, desc, _inputStates);
					widget2.Changed += OnInputChanged;
					catBox.AddChild(widget2);
					_inputWidgets.Add(widget2);
				}
			}
			PropertyInfo[] properties = category.GetProperties(BindingFlags.Static | BindingFlags.Public);
			foreach (PropertyInfo pi in properties)
			{
				DynamicCustomInputsAttribute dynAttr = pi.GetCustomAttribute<DynamicCustomInputsAttribute>();
				if (dynAttr == null)
				{
					continue;
				}
				IEnumerable<KeyValuePair<CustomInput, KeyString>> enumerable = (IEnumerable<KeyValuePair<CustomInput, KeyString>>)pi.GetValue(null);
				foreach (var (ci3, ks) in enumerable)
				{
					if (!_inputStates.TryGetValue(ci3, out CustomInputState cis3))
					{
						_inputStates.Add(ci3, cis3 = new CustomInputState(ci3, categoryAttr.Name, ks));
					}
					CustomInputWidget widget3 = new CustomInputWidget(cis3, ks, null, _inputStates);
					widget3.Changed += OnInputChanged;
					catBox.AddChild(widget3);
					_inputWidgets.Add(widget3);
				}
			}
		}
		WidgetRules.AddChildrenLocationTweens(page.Children);
		OnInputChanged();
		_hasChanges = false;
	}

	/// <summary>
	/// Called when the player changes the text in the search box.
	/// </summary>
	private void OnSearchChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		foreach (CustomInputWidget w in _inputWidgets)
		{
			w.SelfActive = w.InputName.Contains(e.NewValue, StringComparison.CurrentCultureIgnoreCase);
		}
		foreach (var inputCategory in _inputCategories)
		{
			Widget catToggle = inputCategory.Item1;
			LayoutBox catBox = inputCategory.Item2;
			catToggle.SelfActive = catBox.Children.Any((Widget c) => c.SelfActive);
		}
	}

	/// <summary>
	/// Called when the player clicks to reset the inputs to their defaults.
	/// </summary>
	private async void OnDefaultsClicked(object? sender, EventArgs e)
	{
		if (await TwoButtonDialog.Show(Strings.GetText("Settings/Controls/ConfirmDefaults")) != TwoButtonDialog.DialogResponse.Option1)
		{
			return;
		}
		foreach (CustomInputWidget ciw in _inputWidgets)
		{
			ciw.SetToDefault(invokeChanged: false);
		}
		OnInputChanged();
	}

	/// <summary>
	/// Called when the player changes an input.
	/// </summary>
	private void OnInputChanged()
	{
		foreach (CustomInputWidget widget in _inputWidgets)
		{
			widget.RefreshConflicted(_inputStates);
		}
		_hasChanges = true;
	}
}
