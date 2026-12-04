using System;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Input;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to edit the name, author, and description of a ship.
/// </summary>
internal class ShipInfoDialog : DialogBase
{
	private const int DEFAULT_WIDTH = 550;

	private const int DEFAULT_HEIGHT = 400;

	private readonly Ship _ship;

	private readonly WindowBox _window;

	private readonly TextEditField _name;

	private readonly TextEditField _author;

	private readonly TextEditField _description;

	private readonly Button _okayBtn;

	/// <summary>
	/// Creates a new ShipInfoDialog that edits the specified ship.
	/// </summary>
	public ShipInfoDialog(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		_ship = ship;
		_window = new WindowBox();
		_window.TitleTextProvider = Strings.KeyString("ShipInfoDialog/Title");
		_window.Size = new IntVector2(550, 400);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		_window.Children.BorderPadding = new Borders(10f);
		_window.RenderSettings.PerformanceMode = RenderPerformanceMode.Static;
		_window.CloseButton.Clicked += OnCancelClicked;
		_window.AutoClose = false;
		AddChild(_window);
		LayoutBox topBox = new LayoutBox();
		topBox.DockMode = DockMode.Top;
		topBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		topBox.NineSlice.Flags = NineSliceFlags.None;
		topBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		topBox.Children.BorderPadding = new Borders(10f, 10f, 10f, 0f);
		topBox.Children.WidgetPadding = new Vector2(10f);
		topBox.Children.ClipChildren = false;
		_window.DockedChildren.Add(topBox);
		_name = new TextEditField(TextEditField.Style.SingleLine);
		_name.Text = ship.Metadata.PlainShipName;
		_name.MaxTextLength = 32;
		_name.TextEditController.CharFilter = CharFilters.FileName;
		_name.TextChanged += delegate
		{
			RefreshOkayButton();
		};
		topBox.AddChild(UITools.WrapInFixedLabeledBox(_name, Strings.KeyString("ShipInfoDialog/Name"), 200f));
		LayoutBox authorBox = new LayoutBox();
		authorBox.NineSlice.Flags = NineSliceFlags.None;
		authorBox.DockedChildren.RemainderPadding = new Borders(0f, 0f, 10f, 0f);
		topBox.AddChild(UITools.WrapInFixedLabeledBox(authorBox, Strings.KeyString("ShipInfoDialog/Author"), 200f));
		_author = new TextEditField(TextEditField.Style.SingleLine);
		_author.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_author.Text = ship.Metadata.Author;
		authorBox.AddChild(_author);
		MenuCategory authorMenu = new MenuCategory(WidgetRules.Instance.HamburgerButtonDown)
		{
			Width = authorBox.Height,
			DockMode = DockMode.Right
		};
		authorBox.DockedChildren.Add(authorMenu);
		authorMenu.AddItem(Strings.KeyString("ShipInfoDialog/SetDefaultAuthor"), null, OnSetDefaultAuthorClicked);
		_description = new TextEditField(TextEditField.Style.MultiLineWrapped);
		_description.Text = ship.Metadata.Description;
		_description.MaxTextLength = 1000;
		_description.BlockOtherInputWhileFocused = true;
		SimpleBox descBox = UITools.WrapInFixedLabeledBox(_description, Strings.KeyString("ShipInfoDialog/Description"), 200f);
		descBox.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_description.PercentileHeight = 100f;
		_window.AddChild(descBox);
		SimpleBox buttonsBox = new SimpleBox();
		buttonsBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		buttonsBox.DockMode = DockMode.Bottom;
		buttonsBox.Height = 68f;
		buttonsBox.NineSlice.Flags = NineSliceFlags.Top;
		buttonsBox.Children.BorderPadding = new Borders(10f);
		_window.DockedChildren.Add(buttonsBox);
		_okayBtn = new Button(WidgetRules.Instance.OkayButton);
		_okayBtn.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_okayBtn.Right = -5f;
		_okayBtn.TextProvider = Strings.KeyString("Misc/Okay");
		_okayBtn.Hotkey = Inputs.General.Confirm;
		_okayBtn.Clicked += OnOkayClicked;
		buttonsBox.AddChild(_okayBtn);
		Button cancelBtn = new Button();
		cancelBtn.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		cancelBtn.Left = 5f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCancelClicked;
		buttonsBox.AddChild(cancelBtn);
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(_window);
		if (!Steam.IsSteamDeck)
		{
			_name.FocusController.RequestFocus();
			_name.TextSelection.SelectAll();
		}
		RefreshOkayButton();
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		_window.Location = RootWidget.ScreenRect.Center - _window.Size / 2f;
	}

	/// <summary>
	/// Refresh the enabled/disabled status of the okay button.
	/// </summary>
	private void RefreshOkayButton()
	{
		_okayBtn.SelfInputActive = !string.IsNullOrWhiteSpace(_name.Text) && ShipMetadata.IsValidShipName(_name.Text);
	}

	/// <summary>
	/// Called when the okay button is clicked.
	/// </summary>
	private void OnOkayClicked(object? sender, EventArgs e)
	{
		MPSetShipInfoInput mpInput = new MPSetShipInfoInput(_ship, _name.Text, _author.Text, _description.Text);
		_ship.Game?.NetManager.EnqueueInput(mpInput);
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the cancel button is clicked.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the player clicks to set the entered author name as the default for new ships.
	/// </summary>
	private void OnSetDefaultAuthorClicked(object? sender, EventArgs e)
	{
		Settings.DefaultAuthorName = _author.Text;
	}
}
