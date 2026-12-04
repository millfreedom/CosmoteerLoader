using System;
using System.Collections.Generic;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.News;

/// <summary>
/// Displays a sequence of news articles to the player.
/// </summary>
internal class NewsDialog : DialogBase
{
	private const int DEFAULT_WIDTH = 600;

	private const int DEFAULT_HEIGHT = 700;

	private readonly List<NewsArticle> _articles;

	private int _curArticle;

	private readonly WindowBox _window;

	private readonly Button _prevBtn;

	private readonly Button _nextBtn;

	private readonly Button _closeBtn;

	/// <summary>
	/// Creates a NewsDialog that displays the specified articles.
	/// </summary>
	public NewsDialog(IEnumerable<NewsArticle> articles)
	{
		if (articles == null)
		{
			throw new ArgumentNullException("articles");
		}
		_articles = new List<NewsArticle>(articles);
		_window = new WindowBox();
		_window.Size = new IntVector2(600, 700);
		_window.ResizeController.MinSize = _window.Size;
		_window.CloseButton.Hotkey = Inputs.General.Cancel;
		_window.AutoClose = false;
		_window.Children.BorderPadding = new Borders(10f);
		_window.Children.WidgetPadding = new Vector2(10f, 10f);
		_window.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_window.CloseButton.Clicked += OnCloseClicked;
		AddChild(_window);
		LayoutBox bottomBox = new LayoutBox();
		bottomBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		bottomBox.NineSlice.Flags = NineSliceFlags.Top;
		bottomBox.Height = 60f;
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.DockedChildren.BorderPadding = new Borders(10f);
		_window.DockedChildren.Insert(0, bottomBox);
		_prevBtn = new Button();
		_prevBtn.TextProvider = Strings.KeyString("News/Previous");
		_prevBtn.DockMode = DockMode.Left;
		_prevBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_prevBtn.AutoSize.WidthPadding = 40f;
		_prevBtn.Clicked += OnPrevClicked;
		bottomBox.DockedChildren.Add(_prevBtn);
		_nextBtn = new Button(WidgetRules.Instance.OkayButton);
		_nextBtn.TextProvider = Strings.KeyString("News/Next");
		_nextBtn.DockMode = DockMode.Right;
		_nextBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_nextBtn.AutoSize.WidthPadding = 40f;
		_nextBtn.Hotkey = Inputs.General.Confirm;
		_nextBtn.Clicked += OnNextClicked;
		bottomBox.DockedChildren.Add(_nextBtn);
		_closeBtn = new Button(WidgetRules.Instance.OkayButton);
		_closeBtn.TextProvider = Strings.KeyString("Misc/Close");
		_closeBtn.DockMode = DockMode.Right;
		_closeBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_closeBtn.AutoSize.WidthPadding = 40f;
		_closeBtn.Clicked += OnCloseClicked;
		bottomBox.DockedChildren.Add(_closeBtn);
		DisplayArticle(0);
		WidgetRules.AddDialogTweens(this);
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
	/// Displays the specified NewsArticle.
	/// </summary>
	private void DisplayArticle(int index)
	{
		_window.Children.Clear();
		_curArticle = index;
		NewsArticle article = _articles[_curArticle];
		NewsChecker.MarkArticleAsRead(article);
		NewsItem[] items = article.Items;
		foreach (NewsItem item in items)
		{
			_window.AddChild(item.CreateWidget());
		}
		_window.TitleTextProvider = Strings.KeyStringFmt("News/TitleFmt", _curArticle + 1, _articles.Count);
		_prevBtn.SelfActive = _curArticle > 0;
		_nextBtn.SelfActive = _curArticle < _articles.Count - 1;
		_closeBtn.SelfActive = _curArticle >= _articles.Count - 1;
	}

	/// <summary>
	/// Called when the previous button is clicked.
	/// </summary>
	private void OnPrevClicked(object? sender, EventArgs e)
	{
		DisplayArticle(_curArticle - 1);
	}

	/// <summary>
	/// Called when the next button is clicked.
	/// </summary>
	private void OnNextClicked(object? sender, EventArgs e)
	{
		DisplayArticle(_curArticle + 1);
	}

	/// <summary>
	/// Called when the done button is clicked.
	/// </summary>
	private void OnCloseClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}
}
