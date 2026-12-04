using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Selection;
using Halfling.Pooling;

namespace Cosmoteer.Codex;

/// <summary>
/// The list of viewable codex pages in the upper-left corner.
/// </summary>
internal class CodexHudGui : ScrollBox, IDisposable
{
	private readonly GameRoot _game;

	private readonly Dictionary<CodexPageRules, CodexPageWindowItem> _codexButtons = new Dictionary<CodexPageRules, CodexPageWindowItem>();

	private readonly SelectionManager _selectionManager = new SelectionManager
	{
		MinSelected = 0,
		MaxSelected = 1
	};

	/// <summary>
	/// Gets the codex rules.
	/// </summary>
	public CodexRules Rules => GameApp.Rules.Codex;

	/// <summary>
	/// Creates the CodexHudGui.
	/// </summary>
	public CodexHudGui(GameRoot game, GameGui gameGui)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (gameGui == null)
		{
			throw new ArgumentNullException("gameGui");
		}
		_game = game;
		Name = "CodexHudGui";
		NineSlice.Flags = NineSliceFlags.None;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.WidgetPadding = new Vector2(2f);
		Children.BorderPadding = new Borders(0f, 0f, 5f, 0f);
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AutoSize.MaxHeight = 128f;
		AutoSize.Bounds = gameGui.ShipGui.CodexBoundsProvider;
		InputBlockMode = InputBlockMode.Auto;
		RenderSettings.PerformanceMode = RenderPerformanceMode.Static;
		ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		HorizontalScrollBar.SelfActive = false;
		VerticalScrollBar.SelfActive = false;
		VerticalScrollBar.RenderSettings.TransformAnchor = new Vector2(0f, 0f);
		DockedChildren.ClipChildren = false;
		Label lbl = new Label();
		lbl.DockMode = DockMode.Top;
		lbl.TextProvider = Strings.KeyString("Codex/HowToPlay");
		lbl.TextRenderer.FontSize = 20;
		lbl.TextRenderer.FontStyle = FontStyle.Bold;
		lbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
		lbl.TextRenderer.HAlignment = HAlignment.Left;
		lbl.TextRenderer.Padding = new Borders(0f, 0f, 0f, 5f);
		lbl.TextRenderer.OversizeMode = OversizeMode.None;
		lbl.TextRenderer.Clip = false;
		lbl.AutoSize.AutoWidthMode = AutoSizeMode.CalculateOnly;
		lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		DockedChildren.Insert(0, lbl);
		gameGui.IndicatorBlockers.Add(this);
		gameGui.BeforeFrameInput += OnUpdatingUIState;
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this CodexHudGui.
	/// </summary>
	public void Dispose()
	{
		CodexPageRules[] codexPages = Rules.CodexPages;
		foreach (CodexPageRules page in codexPages)
		{
			page.UpdateState(null);
		}
	}

	/// <summary>
	/// Called when the CodexHudGui should update its state.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		if (!Settings.ShowTutorials || !_game.Mode.ShowTutorials)
		{
			SelfActive = false;
			return;
		}
		CodexPageRules[] codexPages = Rules.CodexPages;
		foreach (CodexPageRules page in codexPages)
		{
			page.UpdateState(_game);
			if (_selectionManager.SelectedCount == 0 && page.IsVisible && !_codexButtons.ContainsKey(page))
			{
				CodexPageWindowItem btn = new CodexPageWindowItem(page, _selectionManager);
				AddChild(btn);
				_codexButtons.Add(page, btn);
				App.Audio.Play(Rules.NewTutorialSound, AudioGroups.Interface);
				if (page.AutoOpen)
				{
					btn.Open();
				}
			}
		}
		using TempList<CodexPageRules> toRemove = TempList<CodexPageRules>.Alloc();
		foreach (CodexPageRules page2 in _codexButtons.Keys)
		{
			if (!page2.IsVisible)
			{
				toRemove.Add(page2);
			}
		}
		foreach (CodexPageRules page3 in toRemove)
		{
			Children.Remove(_codexButtons[page3]);
			_codexButtons.Remove(page3);
		}
		SelfActive = Children.Count > 0;
	}
}
