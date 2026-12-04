using System;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Halfling.Gui;
using Halfling.Gui.Components.Selection;

namespace Cosmoteer.Codex;

/// <summary>
/// Can be clicked to display a codex page in a window.
/// </summary>
internal class CodexPageWindowItem : LayoutBox
{
	private readonly CodexPageRules _page;

	private readonly CodexItem _btn;

	private CodexPageWindow? _win;

	/// <summary>
	/// Creates a new CodexPageWindowItem for the specified codex page.
	/// </summary>
	public CodexPageWindowItem(CodexPageRules page, SelectionManager selectionManager)
		: base(WidgetRules.Instance.MaskedLayoutBox)
	{
		if (page == null)
		{
			throw new ArgumentNullException("page");
		}
		_page = page;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		Height = 30f;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_btn = new CodexItem(page);
		_btn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_btn.SelectionController.SelectionManager = selectionManager;
		_btn.SelectedNineSlice.CopySettingsFrom(_btn.StateDisabledNineSlice);
		_btn.SelectedTextRenderer.CopySettingsFrom(_btn.StateDisabledTextRenderer);
		_btn.Selected += OnSelected;
		_btn.Deselected += OnDeselected;
		AddChild(_btn);
		ImageButton hideBtn = new ImageButton(WidgetRules.Instance.WindowBox.CloseButton);
		hideBtn.Width = 28f;
		hideBtn.DockMode = DockMode.Right;
		hideBtn.Clicked += OnHidden;
		DockedChildren.Add(hideBtn);
	}

	/// <summary>
	/// Opens the page window for this tutorial.
	/// </summary>
	public void Open()
	{
		_btn.IsSelected = true;
	}

	/// <summary>
	/// Called when this codex page is selected.
	/// </summary>
	private void OnSelected(object? sender, EventArgs e)
	{
		_page.IsSeen = true;
		SelfInputActive = false;
		_win = new CodexPageWindow(_page, this);
		_win.SelfDeactivated += OnCodexWindowClosed;
		((GameGui)Root).RootWidget.AddChild(_win);
	}

	/// <summary>
	/// Called when this codex page is deselected.
	/// </summary>
	private void OnDeselected(object? sender, EventArgs e)
	{
		SelfInputActive = true;
		_win?.CloseButton.ClickController.InvokeClicked();
		_win = null;
	}

	/// <summary>
	/// Called when the codex page window has been closed.
	/// </summary>
	private void OnCodexWindowClosed(object? sender, EventArgs e)
	{
		_win = null;
		_btn.IsSelected = false;
	}

	/// <summary>
	/// Called when the player clicks to hide this codex page.
	/// </summary>
	private void OnHidden(object? sender, EventArgs e)
	{
		_page.IsHidden = true;
	}
}
