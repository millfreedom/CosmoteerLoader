using System;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Hierarchy;

namespace Cosmoteer.Codex;

/// <summary>
/// Displays a codex page in a window box.
/// </summary>
internal class CodexPageWindow : WindowBox
{
	private readonly CodexPageRules _page;

	private readonly Widget _fromWidget;

	/// <summary>
	/// Creates a CodexPageWindow for the specified codex page.
	/// </summary>
	public CodexPageWindow(CodexPageRules page, Widget fromWidget)
	{
		if (page == null)
		{
			throw new ArgumentNullException("page");
		}
		if (fromWidget == null)
		{
			throw new ArgumentNullException("fromWidget");
		}
		_page = page;
		_fromWidget = fromWidget;
		TitleTextProvider = page.TitleKey;
		Rect = new Rect(50f, 50f, 442f, 550f);
		ResizeController.MinSize = new Vector2(Width, 250f);
		ResizeController.MaxSize = Size * 2f;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AutoSize.MaxHeight = Height;
		BoundsProvider = _fromWidget.Root.RootWidget;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		CloseButton.ImageSprite.SelfActive = false;
		CloseButton.Text = "—";
		CodexPageBox pageBox = new CodexPageBox(page, WidgetRules.Instance.ShadowFont);
		pageBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		pageBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		AddChild(pageBox);
		SimpleBox sb = new SimpleBox();
		sb.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		sb.NineSlice.Flags = NineSliceFlags.None;
		sb.Children.BorderPadding = new Borders(0f, 10f, 0f, 10f);
		AddChild(sb);
		Button okayBtn = new Button();
		okayBtn.AnchorRect = AnchorPresets.TopCenter;
		okayBtn.Height = 40f;
		okayBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		okayBtn.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		okayBtn.AutoSize.Anchor = new Vector2(0.5f, 0f);
		okayBtn.AutoSize.WidthPadding = 50f;
		okayBtn.AutoSize.HeightPadding = 10f;
		okayBtn.TextProvider = Strings.KeyString("Codex/Okay");
		okayBtn.StateNormalTextRenderer.XmlFormatting = true;
		okayBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		okayBtn.StatePressedTextRenderer.XmlFormatting = true;
		okayBtn.StateDisabledTextRenderer.XmlFormatting = true;
		okayBtn.Clicked += OnOkayClicked;
		sb.AddChild(okayBtn);
		RootChanged += OnRootChanged;
		Parented += OnParented;
		WidgetRules.AddBlur(this);
	}

	/// <summary>
	/// Called when the root of this widget has changed.
	/// </summary>
	private void OnRootChanged(object? sender, EventArgs e)
	{
		BoundsProvider = Root?.RectProvider;
	}

	/// <summary>
	/// Called when this widget is parented.
	/// </summary>
	private void OnParented(object? sender, ParentEventArgs e)
	{
		Root.AddOneTimePreInputOrDrawCallback(delegate
		{
			AutoSize.AutoHeightMode = AutoSizeMode.Disable;
			ResizeController.MaxSize = new Vector2(ResizeController.MaxSize.X, Height);
			if (_page.CenterScreen)
			{
				X = e.Parent.RectProvider.ScreenRect.Size.X / 2f - Width / 2f;
				Y = e.Parent.RectProvider.ScreenRect.Size.Y / 2f - Height / 2f;
			}
			Animator.TweenColorFrom(new Color(1f, 1f, 1f, 0.5f), 0.2f);
			Animator.TweenScaleFrom(_fromWidget.ScreenRect.Size / Size, 0.2f);
			Animator.TweenOffsetFrom(_fromWidget.ScreenRect.Center - Rect.Center, 0.2f);
		}, int.MaxValue);
	}

	/// <summary>
	/// Called when the Close button is clicked. If not overridden in a derived class, deactivates this WindowBox.
	/// </summary>
	protected override void OnCloseClicked(object? sender, EventArgs? args)
	{
		Animator.TweenColorTo(new Color(1f, 1f, 1f, 0.5f), 0.2f, null, forceWidgetRendering: true);
		Animator.TweenScaleTo(_fromWidget.ScreenRect.Size / Size, 0.2f, null, forceWidgetRendering: true);
		Animator.TweenOffsetTo(_fromWidget.ScreenRect.Center - Rect.Center, 0.2f, null, forceWidgetRendering: true);
		SelfActive = false;
		SelfRenderingDeactivated += delegate
		{
			((GameGui)Root).RootWidget.Children.Remove(this);
		};
	}

	/// <summary>
	/// Called when the player clicks to dismiss this codex page.
	/// </summary>
	private void OnOkayClicked(object? sender, EventArgs e)
	{
		_page.IsHidden = true;
		Animator.TweenColorTo(new Color(1f, 1f, 1f, 0f), 0.2f, null, forceWidgetRendering: true);
		Animator.TweenScaleTo(new Vector2(1f, 0.1f), 0.2f, Mathx.EaseOut, forceWidgetRendering: true);
		Animator.TweenOffsetTo(new Vector2(750f, 0f), 0.2f, Mathx.EaseIn, forceWidgetRendering: true);
		SelfActive = false;
		SelfRenderingDeactivated += delegate
		{
			((GameGui)Root).RootWidget.Children.Remove(this);
		};
	}
}
