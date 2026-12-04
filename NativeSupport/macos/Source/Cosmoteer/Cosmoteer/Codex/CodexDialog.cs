using System;
using System.Collections.Generic;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.Codex;

/// <summary>
/// Displays a list of all of the codex pages and allows each one to be viewed.
/// </summary>
internal class CodexDialog : DialogBase
{
	private readonly WindowBox _window;

	/// <summary>
	/// Creates a new CodexDialog.
	/// </summary>
	public CodexDialog()
	{
		_window = new WindowBox();
		_window.Size = new Vector2(800f, 600f);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		_window.TitleTextProvider = Strings.KeyString("Codex/CodexDialog");
		_window.CloseButton.Hotkey = Inputs.General.Cancel;
		_window.CloseButton.Clicked += OnCloseClicked;
		_window.AutoClose = false;
		_window.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		_window.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_window.HorizontalScrollBar.SelfActive = false;
		_window.VerticalScrollBar.SelfActive = false;
		AddChild(_window);
		TabBox tabBox = new TabBox();
		tabBox.AnchorRect = AnchorPresets.Fill;
		tabBox.NineSlice.Flags = NineSliceFlags.None;
		tabBox.TabsListBox.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
		tabBox.TabsListBox.Children.BorderPadding = new Borders(10f);
		tabBox.TabsListBox.Children.WidgetPadding = new Vector2(10f);
		tabBox.TabsListBox.Height = 50f;
		_window.AddChild(tabBox);
		Dictionary<KeyString, ScrollBox> tabs = new Dictionary<KeyString, ScrollBox>();
		CodexPageRules[] codexPages = GameApp.Rules.Codex.CodexPages;
		foreach (CodexPageRules page in codexPages)
		{
			_GetOrCreateTab(page.TabNameKey, out var listBox, out var pageBox);
			CodexItem btn = new CodexItem(page);
			listBox.AddChild(btn);
			btn.Deselected += delegate
			{
				pageBox.Children.Clear();
			};
			btn.Selected += delegate
			{
				CodexPageBox child = new CodexPageBox(page)
				{
					AnchorRect = AnchorPresets.Fill
				};
				pageBox.AddChild(child);
				page.IsShown = true;
				page.IsSeen = true;
				page.IsHidden = true;
			};
			btn.ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				ContextMenu contextMenu = new ContextMenu();
				contextMenu.AddItem(Strings.KeyString("Codex/MarkUnread"), null, delegate
				{
					page.IsSeen = false;
					btn.IsSelected = false;
				});
				contextMenu.ShowNearCursor(this);
			}, WidgetRules.Instance.RightClickCursor);
			void _GetOrCreateTab(KeyString tabNameKey, out ListBox reference2, out ScrollBox reference)
			{
				if (tabs.TryGetValue(tabNameKey, out ScrollBox existing))
				{
					reference = existing;
					WidgetDockedChildren<Widget> dockedChildren = reference.DockedChildren;
					reference2 = (ListBox)dockedChildren[dockedChildren.Count - 1];
				}
				else
				{
					reference = tabBox.AddTab(tabNameKey);
					reference.NineSlice.Flags = NineSliceFlags.None;
					reference.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
					reference.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
					reference.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
					tabs.Add(tabNameKey, reference);
					reference2 = new ListBox();
					reference2.NineSlice.Flags = NineSliceFlags.Right | NineSliceFlags.Center;
					reference2.DockMode = DockMode.Left;
					reference2.Width = _window.Size.X - 442f;
					reference2.SelectionManager.MinSelected = 0;
					reference.DockedChildren.Add(reference2);
				}
			}
		}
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
	/// Called when the user presses the close button.
	/// </summary>
	private void OnCloseClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}
}
