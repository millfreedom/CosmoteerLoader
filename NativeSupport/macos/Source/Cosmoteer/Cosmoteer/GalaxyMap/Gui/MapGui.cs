using System;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Rects;

namespace Cosmoteer.GalaxyMap.Gui;

/// <summary>
/// The U.I. displayed when the galaxy map is open.
/// </summary>
internal class MapGui : LayoutBox
{
	private readonly ImageListItem _ftlJumpBtn;

	private readonly Button? _cancelJumpBtn;

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Creates the MapGui.
	/// </summary>
	public MapGui(GameRoot game, GameGui gameGui)
	{
		MapGui mapGui = this;
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		NineSlice.Flags = NineSliceFlags.Left | NineSliceFlags.Right | NineSliceFlags.Bottom | NineSliceFlags.Center;
		AnchorRect = AnchorPresets.TopCenter;
		Y = 0f;
		SelfActive = false;
		Components.Add(WidgetFader.ShowWhenMapDisplayed(game, controlActiveState: true, controlOpacity: true, new Vector2(0f, -50f)));
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AutoSize.Anchor = new Vector2(0.5f, 0f);
		Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
		if (!GameApp.IsDemo)
		{
			Children.BorderPadding = new Borders(5f);
		}
		else
		{
			DockedChildren.BorderPadding = new Borders(5f);
		}
		Children.WidgetPadding = new Vector2(5f);
		_ftlJumpBtn = new ImageListItem(game.Rules.GameGui.FtlJumpIcon, WidgetRules.Instance.ToolButton);
		_ftlJumpBtn.Height = 50f;
		_ftlJumpBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_ftlJumpBtn.AutoSize.WidthPadding = 20f;
		_ftlJumpBtn.TextProvider = Strings.KeyString("GalaxyMap/PlotCourse");
		_ftlJumpBtn.ToolTips.TextProvider = Strings.KeyString("GalaxyMap/PlotCourseTip");
		_ftlJumpBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("GalaxyMap/CantPlotCourseTip");
		_ftlJumpBtn.Hotkey = Inputs.Game.MapFtlJump;
		_ftlJumpBtn.ImageRectController.InnerRectMode = InnerRectMode.Left;
		_ftlJumpBtn.ImageRectController.InnerRectSize = new Vector2(48f, 48f);
		_ftlJumpBtn.SelectionController.EnableDeselect = true;
		_ftlJumpBtn.SelectionController.DeselectWhenDeactivated = true;
		_ftlJumpBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		if (!GameApp.IsDemo)
		{
			_ftlJumpBtn.InputActivated += delegate
			{
				mapGui._ftlJumpBtn.ImageSprite.Shader = game.Rules.GameGui.FtlJumpIcon.Shader;
			};
			_ftlJumpBtn.InputDeactivated += delegate
			{
				mapGui._ftlJumpBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
			};
			gameGui.SelectionStates.Add(_ftlJumpBtn, new MapFtlJumpState(game));
		}
		else
		{
			_ftlJumpBtn.SelectionController.EnableSelect = false;
			_ftlJumpBtn.Clicked += delegate
			{
				WishlistDialog.ShowFeatureMissing();
			};
		}
		AddChild(_ftlJumpBtn);
		if (!GameApp.IsDemo)
		{
			_cancelJumpBtn = new Button(WidgetRules.Instance.BadButton);
			_cancelJumpBtn.Height = 50f;
			_cancelJumpBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_cancelJumpBtn.AutoSize.WidthPadding = 40f;
			_cancelJumpBtn.TextProvider = Strings.KeyString("GalaxyMap/CancelJump");
			_cancelJumpBtn.Clicked += OnCancelJumpClicked;
			AddChild(_cancelJumpBtn);
		}
		else
		{
			Label notInDemo = new Label();
			notInDemo.DockMode = DockMode.Bottom;
			notInDemo.TextProvider = Strings.KeyString("Wishlist/NotInDemo");
			notInDemo.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			notInDemo.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
			notInDemo.TextRenderer.Padding = new Borders(0f, 4f, 0f, 0f);
			DockedChildren.Add(notInDemo);
		}
		WidgetRules.AddBlur(this);
		this.BeforeInputWhileActive(OnBeforeInput);
	}

	/// <summary>
	/// Called every frame before user input is handled.
	/// </summary>
	private void OnBeforeInput(object? sender, EventArgs e)
	{
		SelfInputActive = !Game.IsMapInteractionBlocked;
		_ftlJumpBtn.SelfActive = Game.DestinationMapNode.Displayed == null;
		_ftlJumpBtn.SelfInputActive = Game.Sim.Ships.LocalPlayerSignificantShips.Any((Ship s) => s.Ftl.HasFtlDrives);
		Button? cancelJumpBtn = _cancelJumpBtn;
		if (cancelJumpBtn != null)
		{
			cancelJumpBtn.SelfActive = Game.DestinationMapNode.Displayed != null;
		}
	}

	/// <summary>
	/// Called when the player clicks to cancel an FTL jump.
	/// </summary>
	private void OnCancelJumpClicked(object? sender, EventArgs e)
	{
		Game.NetManager.EnqueueInput(new MPSetDestinationMapNodeInput(null, playLocalSound: false));
	}
}
