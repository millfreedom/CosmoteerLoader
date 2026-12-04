using System;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.Codex;

/// <summary>
/// Shows a tip to the player and allows the player to cycle through tips.
/// </summary>
internal class TipsDialog : DialogBase
{
	private readonly WindowBox _window;

	private CodexPageRules _curPage;

	/// <summary>
	/// Creates a new TipsDialog.
	/// </summary>
	/// <param name="page">The initial tip to show to the player.</param>
	public TipsDialog(CodexPageRules page)
	{
		if (page == null)
		{
			throw new ArgumentNullException("page");
		}
		_window = new WindowBox();
		_window.Size = new Vector2(500f, 400f);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		_window.TitleTextProvider = Strings.KeyString("TipsDialog/Title");
		_window.CloseButton.Hotkey = Inputs.General.Cancel;
		_window.CloseButton.Clicked += OnCloseClicked;
		_window.AutoClose = false;
		_window.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		_window.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_window.HorizontalScrollBar.SelfActive = false;
		_window.VerticalScrollBar.SelfActive = false;
		AddChild(_window);
		LayoutBox bottomBox = new LayoutBox();
		bottomBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		bottomBox.NineSlice.Flags = NineSliceFlags.Top;
		bottomBox.Height = 102f;
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.DockedChildren.BorderPadding = new Borders(10f);
		bottomBox.DockedChildren.WidgetPadding = new Vector2(10f);
		bottomBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterMiddleByRow;
		_window.DockedChildren.Insert(0, bottomBox);
		ToggleButton showToggle = new ToggleButton(ToggleButton.Style.Check);
		showToggle.IsSelected = Settings.ShowTipsOnStartup;
		showToggle.TextProvider = Strings.KeyString("Settings/Misc/ShowTips");
		showToggle.DockMode = DockMode.Top;
		showToggle.SelectionChanged += delegate
		{
			Settings.ShowTipsOnStartup = showToggle.IsSelected;
		};
		bottomBox.DockedChildren.Add(showToggle);
		Button prevBtn = new Button();
		prevBtn.TextProvider = Strings.KeyString("News/Previous");
		prevBtn.DockMode = DockMode.Left;
		prevBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		prevBtn.AutoSize.WidthPadding = 40f;
		prevBtn.Clicked += OnPrevClicked;
		bottomBox.DockedChildren.Add(prevBtn);
		Button nextBtn = new Button();
		nextBtn.TextProvider = Strings.KeyString("News/Next");
		nextBtn.DockMode = DockMode.Left;
		nextBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		nextBtn.AutoSize.WidthPadding = 40f;
		nextBtn.Clicked += OnNextClicked;
		bottomBox.DockedChildren.Add(nextBtn);
		Button closeBtn = new Button(WidgetRules.Instance.OkayButton);
		closeBtn.TextProvider = Strings.KeyString("Misc/Okay");
		closeBtn.DockMode = DockMode.Right;
		closeBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		closeBtn.AutoSize.WidthPadding = 40f;
		closeBtn.Hotkey = Inputs.General.Confirm;
		closeBtn.Clicked += OnCloseClicked;
		bottomBox.DockedChildren.Add(closeBtn);
		ShowPage(page);
		WidgetRules.AddDialogTweens(this, _window);
		WidgetRules.AddBlur(_window);
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		base.Pushed();
		_window.Location = RootWidget.ScreenRect.Center - _window.Size / 2f;
	}

	/// <summary>
	/// Shows the specified codex page in this dialog.
	/// </summary>
	[MemberNotNull("_curPage")]
	private void ShowPage(CodexPageRules page)
	{
		_curPage = page;
		_window.Children.Clear();
		CodexPageBox codexPageBox = new CodexPageBox(page);
		codexPageBox.AnchorRect = AnchorPresets.Fill;
		_window.Children.Add(codexPageBox);
		page.IsShown = true;
		page.IsSeen = true;
		page.IsHidden = true;
	}

	/// <summary>
	/// Called when the user presses the close button.
	/// </summary>
	private void OnCloseClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the player clicks to view the next tip.
	/// </summary>
	private void OnNextClicked(object? sender, EventArgs e)
	{
		CodexPageRules[] allPages = GameApp.Rules.Codex.CodexPages;
		int curIndex = allPages.IndexOf(_curPage, null);
		for (int i = 1; i <= allPages.Length; i++)
		{
			int j = Mathx.Wrap(curIndex + i, allPages.Length);
			CodexPageRules page = allPages[j];
			if (page.IsTip)
			{
				ShowPage(page);
				break;
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to view the previous tip.
	/// </summary>
	private void OnPrevClicked(object? sender, EventArgs e)
	{
		CodexPageRules[] allPages = GameApp.Rules.Codex.CodexPages;
		int curIndex = allPages.IndexOf(_curPage, null);
		for (int i = 1; i <= allPages.Length; i++)
		{
			int j = Mathx.Wrap(curIndex - i, allPages.Length);
			CodexPageRules page = allPages[j];
			if (page.IsTip)
			{
				ShowPage(page);
				break;
			}
		}
	}
}
