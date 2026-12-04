using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Input;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// A dialog that allows the user to customize a single input.
/// </summary>
internal class CustomizeInputDialog : DialogBase
{
	private static readonly MouseButton[] MOUSE_BUTTONS = new MouseButton[5]
	{
		MouseButton.Left,
		MouseButton.Right,
		MouseButton.Middle,
		MouseButton.Button4,
		MouseButton.Button5
	};

	private static readonly ViKey[] KEYS = new ViKey[102]
	{
		ViKey.Control,
		ViKey.Alt,
		ViKey.Shift,
		ViKey.Command,
		ViKey.D0,
		ViKey.D1,
		ViKey.D2,
		ViKey.D3,
		ViKey.D4,
		ViKey.D5,
		ViKey.D6,
		ViKey.D7,
		ViKey.D8,
		ViKey.D9,
		ViKey.A,
		ViKey.B,
		ViKey.C,
		ViKey.D,
		ViKey.E,
		ViKey.F,
		ViKey.G,
		ViKey.H,
		ViKey.I,
		ViKey.J,
		ViKey.K,
		ViKey.L,
		ViKey.M,
		ViKey.N,
		ViKey.O,
		ViKey.P,
		ViKey.Q,
		ViKey.R,
		ViKey.S,
		ViKey.T,
		ViKey.U,
		ViKey.V,
		ViKey.W,
		ViKey.X,
		ViKey.Y,
		ViKey.Z,
		ViKey.Quote,
		ViKey.Backspace,
		ViKey.BackslashPipe,
		ViKey.CapsLock,
		ViKey.Colon,
		ViKey.CommaLesser,
		ViKey.Delete,
		ViKey.DownArrow,
		ViKey.End,
		ViKey.PlusEquals,
		ViKey.Escape,
		ViKey.F1,
		ViKey.F2,
		ViKey.F3,
		ViKey.F4,
		ViKey.F5,
		ViKey.F6,
		ViKey.F7,
		ViKey.F8,
		ViKey.F9,
		ViKey.F10,
		ViKey.F11,
		ViKey.F12,
		ViKey.F13,
		ViKey.F14,
		ViKey.F15,
		ViKey.TildeBacktick,
		ViKey.Home,
		ViKey.Insert,
		ViKey.LeftBracket,
		ViKey.LeftArrow,
		ViKey.MinusUnderscore,
		ViKey.NumLock,
		ViKey.NumPad0,
		ViKey.NumPad1,
		ViKey.NumPad2,
		ViKey.NumPad3,
		ViKey.NumPad4,
		ViKey.NumPad5,
		ViKey.NumPad6,
		ViKey.NumPad7,
		ViKey.NumPad8,
		ViKey.NumPad9,
		ViKey.NumPadMinus,
		ViKey.NumPadPeriod,
		ViKey.NumPadPlus,
		ViKey.NumPadSlash,
		ViKey.NumPadStar,
		ViKey.PageDown,
		ViKey.PageUp,
		ViKey.Pause,
		ViKey.PeriodGreater,
		ViKey.RightBracket,
		ViKey.Enter,
		ViKey.RightArrow,
		ViKey.ScrollLock,
		ViKey.SlashQuestion,
		ViKey.Space,
		ViKey.PrintScreen,
		ViKey.Tab,
		ViKey.UpArrow,
		ViKey.Apps
	};

	private readonly SimpleBox _clickBox;

	private readonly Label _buttonsLbl;

	private readonly Label _conflictsLbl;

	private readonly Dictionary<CustomInput, ControlBindingsTab.CustomInputState> _inputStates;

	/// <summary>
	/// Gets the CustomInput that the user is customizing.
	/// </summary>
	public CustomInput CustomInput { get; }

	/// <summary>
	/// Gets the CustomInputInfo as chosen by the user, or null if the player has cleared the input.
	/// </summary>
	public CustomInputInfo? InputInfo
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				_buttonsLbl.Text = field?.ToString() ?? "";
				RefreshConflicts();
			}
		}
	}

	/// <summary>
	/// Gets whether the user canceled customizing the input.
	/// </summary>
	public bool Canceled { get; private set; }

	/// <summary>
	/// Creates a new CustomizeInputDialog.
	/// </summary>
	public CustomizeInputDialog(CustomInput customInput, CustomInputInfo? curInput, CustomInputInfo? defaultInput, Dictionary<CustomInput, ControlBindingsTab.CustomInputState> inputStates)
	{
		CustomizeInputDialog customizeInputDialog = this;
		if (customInput == null)
		{
			throw new ArgumentNullException("customInput");
		}
		if (inputStates == null)
		{
			throw new ArgumentNullException("inputStates");
		}
		CustomInput = customInput;
		_inputStates = inputStates;
		LayoutBox box = new LayoutBox();
		box.AnchorRect = AnchorPresets.Center;
		box.Left = -150f;
		box.Right = 150f;
		box.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
		box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		box.DockedChildren.BorderPadding = new Borders(10f);
		box.DockedChildren.WidgetPadding = new Vector2(10f, 10f);
		box.DockedChildren.RemainderPadding = new Borders(0f, 10f, 0f, 0f);
		AddChild(box);
		Label clickLbl = new Label();
		clickLbl.DockMode = DockMode.Top;
		clickLbl.TextProvider = Strings.KeyString("Inputs/PressKeyOrClick");
		clickLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		box.DockedChildren.Add(clickLbl);
		_clickBox = new SimpleBox();
		_clickBox.DockMode = DockMode.Top;
		_clickBox.Height = 125f;
		_clickBox.NineSlice.Flags = NineSliceFlags.Borders;
		box.DockedChildren.Add(_clickBox);
		_buttonsLbl = new Label();
		_buttonsLbl.AnchorRect = AnchorPresets.Fill;
		_buttonsLbl.TextRenderer.FontSize = 24;
		_buttonsLbl.TextRenderer.XmlFormatting = true;
		_clickBox.AddChild(_buttonsLbl);
		_conflictsLbl = new Label();
		_conflictsLbl.DockMode = DockMode.Top;
		_conflictsLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_conflictsLbl.TextRenderer.XmlFormatting = true;
		_conflictsLbl.TextRenderer.Font = WidgetRules.Instance.GlowFont;
		box.DockedChildren.Add(_conflictsLbl);
		ToolTipBox conflictsTooltip = new ToolTipBox();
		conflictsTooltip.TooltipLabel.ToolTipDisplayController.Delay = 0f;
		conflictsTooltip.TooltipLabel.AutoSize.MaxWidth = 1000000f;
		conflictsTooltip.TooltipLabel.TextRenderer.OversizeMode = OversizeMode.None;
		conflictsTooltip.TooltipLabel.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
		AddDropTarget(conflictsTooltip);
		_conflictsLbl.ToolTipDisplay = conflictsTooltip;
		Button clearBtn = new Button();
		clearBtn.PercentileLeft = 0f;
		clearBtn.PercentileRight = 50f;
		clearBtn.Right = -5f;
		clearBtn.Height = 50f;
		clearBtn.TextProvider = Strings.KeyString("Inputs/Clear");
		clearBtn.Clicked += delegate
		{
			customizeInputDialog.InputInfo = null;
		};
		box.AddChild(clearBtn);
		Button defaultBtn = new Button();
		defaultBtn.PercentileLeft = 50f;
		defaultBtn.PercentileRight = 100f;
		defaultBtn.Left = 5f;
		defaultBtn.Height = 50f;
		defaultBtn.TextProvider = Strings.KeyString("Inputs/Default");
		defaultBtn.Clicked += delegate
		{
			customizeInputDialog.InputInfo = defaultInput;
		};
		box.AddChild(defaultBtn);
		Button okayBtn = new Button(WidgetRules.Instance.OkayButton);
		okayBtn.PercentileLeft = 0f;
		okayBtn.PercentileRight = 50f;
		okayBtn.Right = -5f;
		okayBtn.Y = 60f;
		okayBtn.Height = 50f;
		okayBtn.TextProvider = Strings.KeyString("Misc/Okay");
		okayBtn.Clicked += delegate
		{
			customizeInputDialog.Canceled = false;
			App.Director.PopState(customizeInputDialog);
		};
		box.AddChild(okayBtn);
		Button cancelBtn = new Button();
		cancelBtn.PercentileLeft = 50f;
		cancelBtn.PercentileRight = 100f;
		cancelBtn.Left = 5f;
		cancelBtn.Y = 60f;
		cancelBtn.Height = 50f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Clicked += delegate
		{
			customizeInputDialog.Canceled = true;
			App.Director.PopState(customizeInputDialog);
		};
		box.AddChild(cancelBtn);
		InputInfo = curInput;
		if (curInput == null)
		{
			RefreshConflicts();
		}
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(box);
	}

	/// <summary>
	/// Handles user input.
	/// </summary>
	public override void Input()
	{
		base.Input();
		if (ButtonsWerePressed())
		{
			GetButtonsDown(out ViKey[] keys, out MouseButton[] mouseButtons);
			InputInfo = ((keys != null || mouseButtons != null) ? new CustomInputInfo(keys, mouseButtons) : null);
		}
	}

	/// <summary>
	/// Shows a new CustomizeInputDialog and returns the new CustomInputInfo as customized by the user.
	/// </summary>
	public static async Task<CustomInputInfo?> Show(CustomInput customInput, CustomInputInfo? curInput, CustomInputInfo? defaultInput, Dictionary<CustomInput, ControlBindingsTab.CustomInputState> inputStates)
	{
		CustomizeInputDialog cid = new CustomizeInputDialog(customInput, curInput, defaultInput, inputStates);
		await App.Director.PushState(cid);
		if (cid.Canceled)
		{
			return curInput;
		}
		return cid.InputInfo;
	}

	/// <summary>
	/// Returns whether any buttons have been pressed.
	/// </summary>
	private bool ButtonsWerePressed()
	{
		if (_clickBox.IsMouseOver)
		{
			MouseButton[] mOUSE_BUTTONS = MOUSE_BUTTONS;
			foreach (MouseButton mb in mOUSE_BUTTONS)
			{
				if (App.Mouse[mb].WasPressed)
				{
					return true;
				}
			}
		}
		ViKey[] kEYS = KEYS;
		foreach (ViKey key in kEYS)
		{
			if (App.Keyboard[key].WasPressed)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Outputs the buttons that are currently down.
	/// </summary>
	private void GetButtonsDown(out ViKey[]? keys, out MouseButton[]? mouseButtons)
	{
		List<ViKey> keysList = new List<ViKey>();
		List<MouseButton> mouseButtonsList = new List<MouseButton>();
		if (_clickBox.IsMouseOver)
		{
			MouseButton[] mOUSE_BUTTONS = MOUSE_BUTTONS;
			foreach (MouseButton mb in mOUSE_BUTTONS)
			{
				if ((bool)App.Mouse[mb])
				{
					mouseButtonsList.Add(mb);
				}
			}
		}
		ViKey[] kEYS = KEYS;
		foreach (ViKey key in kEYS)
		{
			if ((bool)App.Keyboard[key])
			{
				keysList.Add(key);
			}
		}
		keys = ((keysList.Count > 0) ? keysList.ToArray() : null);
		mouseButtons = ((mouseButtonsList.Count > 0) ? mouseButtonsList.ToArray() : null);
	}

	/// <summary>
	/// Refreshes the conflict status of the current hotkey.
	/// </summary>
	private void RefreshConflicts()
	{
		List<string> conflicts = GetConflicts();
		if (conflicts.Count > 0)
		{
			_conflictsLbl.TextProvider = Strings.KeyStringFmt("Settings/Controls/ConflictsFmt", conflicts.Count);
			StringBuilder sb = new StringBuilder();
			foreach (string conflict in GetConflicts())
			{
				sb.AppendLine(StringTools.EscapeForXml(conflict));
			}
			_conflictsLbl.ToolTips.Text = sb.ToString().Trim();
		}
		else
		{
			_conflictsLbl.TextProvider = Strings.KeyString("Settings/Controls/NoConflicts");
			_conflictsLbl.ToolTips.Text = null;
		}
	}

	/// <summary>
	/// Returns the CustomInput objects that are conflicting with the current hotkey.
	/// </summary>
	private List<string> GetConflicts()
	{
		List<string> ret = new List<string>();
		if (InputInfo != null)
		{
			foreach (var (ci, state) in _inputStates)
			{
				if (ci != CustomInput && ci.Context.ConflictsWith(CustomInput.Context) && state.ConflictsWith(InputInfo, CustomInput))
				{
					ret.Add($"● {state.CategoryName} ⯈ {state.InputName}");
				}
			}
		}
		return ret;
	}
}
