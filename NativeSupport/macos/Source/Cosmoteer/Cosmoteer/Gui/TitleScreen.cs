using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Backgrounds;
using Cosmoteer.Codex;
using Cosmoteer.Crew;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Gui.SettingsConfig;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.News;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Dialogs;
using Halfling.Logging;

namespace Cosmoteer.Gui;

/// <summary>
/// The main game menu that is the very first interactive screen shown to the user.
/// </summary>
internal class TitleScreen : GuiRoot
{
	/// <summary>
	/// Displays a single clickable news alert.
	/// </summary>
	private class NewsAlertItem : LayoutBox
	{
		private readonly NewsAlert _alert;

		/// <summary>
		/// Creates a new NewsAlertItem for the specified NewsAlert.
		/// </summary>
		public NewsAlertItem(NewsAlert alert)
		{
			if (alert == null)
			{
				throw new ArgumentNullException("alert");
			}
			_alert = alert;
			NineSlice.Flags = NineSliceFlags.None;
			AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			Button linkBtn = new Button(WidgetRules.Instance.GoodButton)
			{
				Text = alert.Text
			};
			linkBtn.StateNormalNineSlice.Bleed += new Borders(0f, 0f, 32f, 0f);
			linkBtn.StateNormalNineSlice.ProvidedRectPadding += new Borders(0f, 0f, 32f, 0f);
			linkBtn.StateHighlightedNineSlice.Bleed += new Borders(0f, 0f, 32f, 0f);
			linkBtn.StateHighlightedNineSlice.ProvidedRectPadding += new Borders(0f, 0f, 32f, 0f);
			linkBtn.StatePressedNineSlice.Bleed += new Borders(0f, 0f, 32f, 0f);
			linkBtn.StatePressedNineSlice.ProvidedRectPadding += new Borders(0f, 0f, 32f, 0f);
			linkBtn.StateDisabledNineSlice.Bleed += new Borders(0f, 0f, 32f, 0f);
			linkBtn.StateDisabledNineSlice.ProvidedRectPadding += new Borders(0f, 0f, 32f, 0f);
			linkBtn.StateNormalTextRenderer.XmlFormatting = true;
			linkBtn.StateNormalTextRenderer.HAlignment = HAlignment.Right;
			linkBtn.StateHighlightedTextRenderer.XmlFormatting = true;
			linkBtn.StateHighlightedTextRenderer.HAlignment = HAlignment.Right;
			linkBtn.StatePressedTextRenderer.XmlFormatting = true;
			linkBtn.StatePressedTextRenderer.HAlignment = HAlignment.Right;
			linkBtn.StateDisabledTextRenderer.XmlFormatting = true;
			linkBtn.StateDisabledTextRenderer.HAlignment = HAlignment.Right;
			linkBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			linkBtn.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			linkBtn.AutoSize.WidthPadding = 6f;
			linkBtn.AutoSize.HeightPadding = 6f;
			linkBtn.Clicked += OnLinkBtnClicked;
			AddChild(linkBtn);
			ImageButton hideBtn = new ImageButton(WindowBox.Default.CloseButton);
			hideBtn.Clicked += OnHideClicked;
			DockedChildren.Add(hideBtn);
			Components.Remove(Children);
			Components.Insert(Components.IndexOf(DockedChildren), Children);
		}

		/// <summary>
		/// Called when the link button is clicked.
		/// </summary>
		private void OnLinkBtnClicked(object? sender, EventArgs e)
		{
			_alert.OpenAlert();
		}

		/// <summary>
		/// Called when the hide button is clicked.
		/// </summary>
		private void OnHideClicked(object? sender, EventArgs e)
		{
			SelfActive = false;
			Settings.HiddenNewsAlerts.Add(_alert.ID);
		}
	}

	private const float FTL_JUMP_SPEED = 0.65f;

	private readonly ImageButton _continueGameBtn;

	private readonly ImageButton _newsBtn;

	private readonly LayoutBox _alertsBox;

	private readonly SimpleToggle _uiToggle = new SimpleToggle(isOn: true);

	/// <summary>
	/// Gets the menu rules.
	/// </summary>
	public MenuRules Rules => GameApp.Rules.Menus;

	/// <summary>
	/// Gets the MenuBackground displayed behind the user interface.
	/// </summary>
	public MenuBackground Background { get; }

	/// <summary>
	/// Creates the TitleScreen.
	/// </summary>
	public TitleScreen()
	{
		AutoClear = false;
		int bgIndex = Settings.MainMenuBackgroundIndex;
		if (bgIndex < 0 || bgIndex >= Rules.MainMenuBackgrounds.Length)
		{
			bgIndex = 0;
		}
		Background = new MenuBackground(new BackgroundKey(Rules.MainMenuBackgrounds[bgIndex].BackgroundStyle, App.Rand.UInt64()), new Vector3(-Rules.MainMenuBackgrounds[bgIndex].LightSource.XY.Normalize(), 0.75f).Normalize(), Rules.MainMenuBackgrounds[bgIndex].Planet, Rules.LogoShip);
		AddChild(Background);
		LayoutBox layout = new LayoutBox();
		layout.AnchorRect = AnchorPresets.Fill;
		layout.NineSlice.Flags = NineSliceFlags.None;
		AddChild(layout);
		LayoutBox topBox = new LayoutBox();
		topBox.DockMode = DockMode.Top;
		topBox.Height = 49f;
		topBox.AnchorRect = AnchorPresets.TopStretch;
		topBox.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
		topBox.DockedChildren.WidgetPadding = new Vector2(7f);
		topBox.ComponentToggles[topBox.Children] = _uiToggle;
		topBox.ComponentToggles[topBox.DockedChildren] = _uiToggle;
		topBox.ComponentToggles[topBox.NineSlice] = _uiToggle;
		WidgetRules.AddBlur(topBox);
		layout.DockedChildren.Add(topBox);
		_continueGameBtn = new ImageButton(Rules.ContinueGameIcon, WidgetRules.Instance.MainMenuIconButton);
		_continueGameBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_continueGameBtn.DockMode = DockMode.Left;
		_continueGameBtn.TextProvider = Strings.KeyString("TitleScreen/Continue");
		topBox.DockedChildren.Add(_continueGameBtn);
		_continueGameBtn.Clicked += LoadLastSavedGame;
		ImageButton newGameBtn = new ImageButton(Rules.NewGameIcon, WidgetRules.Instance.MainMenuIconButton);
		newGameBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		newGameBtn.DockMode = DockMode.Left;
		newGameBtn.TextProvider = Strings.KeyString("TitleScreen/NewGame");
		topBox.DockedChildren.Add(newGameBtn);
		newGameBtn.Clicked += OnNewGameClicked;
		ImageButton loadGameBtn = new ImageButton(Rules.LoadGameIcon, WidgetRules.Instance.MainMenuIconButton);
		loadGameBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		loadGameBtn.DockMode = DockMode.Left;
		loadGameBtn.TextProvider = Strings.KeyString("TitleScreen/LoadGame");
		topBox.DockedChildren.Add(loadGameBtn);
		loadGameBtn.Clicked += OnLoadGameClicked;
		ImageButton multiplayerBtn = new ImageButton(Rules.MultiplayerIcon, WidgetRules.Instance.MainMenuIconButton);
		multiplayerBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		multiplayerBtn.DockMode = DockMode.Left;
		if (!GameApp.IsDemo)
		{
			multiplayerBtn.TextProvider = Strings.KeyString("TitleScreen/Multiplayer");
		}
		else
		{
			multiplayerBtn.TextProvider = new ReloadableFuncString(() => Strings.GetText("TitleScreen/Multiplayer") + "<bad><s14>\n" + Strings.GetText("Wishlist/NotInDemo") + "</s14></bad>");
			multiplayerBtn.StateNormalTextRenderer.XmlFormatting = true;
			multiplayerBtn.StateHighlightedTextRenderer.XmlFormatting = true;
			multiplayerBtn.StatePressedTextRenderer.XmlFormatting = true;
			multiplayerBtn.StateDisabledTextRenderer.XmlFormatting = true;
		}
		topBox.DockedChildren.Add(multiplayerBtn);
		multiplayerBtn.Clicked += OnMultiplayerClicked;
		ImageButton exitBtn = new ImageButton(Rules.ExitIcon, WidgetRules.Instance.MainMenuIconButton);
		exitBtn.Hotkey = Inputs.General.Cancel;
		exitBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		exitBtn.DockMode = DockMode.Right;
		exitBtn.TextProvider = Strings.KeyString("TitleScreen/Exit");
		topBox.DockedChildren.Add(exitBtn);
		exitBtn.Clicked += OnExitClicked;
		_newsBtn = new ImageButton(Rules.NewsIcon, WidgetRules.Instance.MainMenuIconButton);
		_newsBtn.SelfActive = false;
		_newsBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_newsBtn.DockMode = DockMode.Right;
		_newsBtn.StateNormalTextRenderer.XmlFormatting = true;
		_newsBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		_newsBtn.StatePressedTextRenderer.XmlFormatting = true;
		_newsBtn.StateDisabledTextRenderer.XmlFormatting = true;
		topBox.DockedChildren.Add(_newsBtn);
		_newsBtn.Clicked += OnNewsClicked;
		LayoutBox bottomBox = new LayoutBox();
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.Height = 49f;
		bottomBox.NineSlice.Flags = NineSliceFlags.Top | NineSliceFlags.Center;
		bottomBox.DockedChildren.WidgetPadding = new Vector2(7f);
		bottomBox.ComponentToggles[bottomBox.Children] = _uiToggle;
		bottomBox.ComponentToggles[bottomBox.DockedChildren] = _uiToggle;
		bottomBox.ComponentToggles[bottomBox.NineSlice] = _uiToggle;
		WidgetRules.AddBlur(bottomBox);
		layout.DockedChildren.Add(bottomBox);
		ImageButton settingsBtn = new ImageButton(Rules.SettingsIcon, WidgetRules.Instance.MainMenuIconButton);
		settingsBtn.DockMode = DockMode.Left;
		settingsBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		settingsBtn.TextProvider = Strings.KeyString("TitleScreen/Settings");
		settingsBtn.Clicked += OnSettingsClicked;
		bottomBox.DockedChildren.Add(settingsBtn);
		ImageButton modsBtn = new ImageButton(Rules.ModsIcon, WidgetRules.Instance.MainMenuIconButton);
		modsBtn.DockMode = DockMode.Left;
		modsBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		if (!GameApp.IsDemo)
		{
			int modCount = GameApp.Assets.LoadedMods.Count;
			ITextProvider textProvider2;
			if (modCount <= 0)
			{
				ITextProvider textProvider = Strings.KeyString("TitleScreen/Mods");
				textProvider2 = textProvider;
			}
			else
			{
				ITextProvider textProvider = Strings.KeyStringFmt("TitleScreen/ModsFmt", modCount);
				textProvider2 = textProvider;
			}
			modsBtn.TextProvider = textProvider2;
		}
		else
		{
			modsBtn.TextProvider = new ReloadableFuncString(() => Strings.GetText("TitleScreen/Mods") + "<bad><s14>\n" + Strings.GetText("Wishlist/NotInDemo") + "</s14></bad>");
		}
		modsBtn.StateNormalTextRenderer.XmlFormatting = true;
		modsBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		modsBtn.StatePressedTextRenderer.XmlFormatting = true;
		modsBtn.StateDisabledTextRenderer.XmlFormatting = true;
		modsBtn.Clicked += OnModsClicked;
		bottomBox.DockedChildren.Add(modsBtn);
		MenuCategory moreMenu = new MenuCategory(WidgetRules.Instance.MainMenuCategory);
		moreMenu.IconSprite.CopySpriteFrom(WidgetRules.Instance.HamburgerFlatButtonUp.IconSprite);
		moreMenu.DockMode = DockMode.Left;
		moreMenu.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		moreMenu.TextProvider = Strings.KeyString("TitleScreen/More");
		moreMenu.MenuBox.Children.BorderPadding = new Borders(3f);
		moreMenu.MenuBox.Children.WidgetPadding = new Vector2(3f);
		bottomBox.DockedChildren.Add(moreMenu);
		MenuItem shipLibraryBtn = new MenuItem();
		shipLibraryBtn.CopySettingsFrom(WidgetRules.Instance.MainMenuIconButton);
		shipLibraryBtn.IconRectController.CopySettingsFrom(WidgetRules.Instance.MainMenuIconButton.ImageRectController);
		shipLibraryBtn.IconSprite.CopySpriteFrom(Rules.ShipLibraryIcon);
		shipLibraryBtn.IconSprite.SelfActive = true;
		shipLibraryBtn.IconBackingSprite.SelfActive = false;
		shipLibraryBtn.Height = 42f;
		shipLibraryBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		shipLibraryBtn.TextProvider = Strings.KeyString("TitleScreen/ShipLibrary");
		shipLibraryBtn.Clicked += OnShipLibraryClicked;
		moreMenu.MenuBox.AddChild(shipLibraryBtn);
		MenuItem codexBtn = new MenuItem();
		codexBtn.CopySettingsFrom(WidgetRules.Instance.MainMenuIconButton);
		codexBtn.IconRectController.CopySettingsFrom(WidgetRules.Instance.MainMenuIconButton.ImageRectController);
		codexBtn.IconSprite.CopySpriteFrom(Rules.CodexIcon);
		codexBtn.IconSprite.SelfActive = true;
		codexBtn.IconBackingSprite.SelfActive = false;
		codexBtn.Height = 42f;
		codexBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		codexBtn.TextProvider = Strings.KeyString("TitleScreen/Codex");
		codexBtn.Clicked += OnCodexClicked;
		moreMenu.MenuBox.AddChild(codexBtn);
		MenuSubCategory communityMenu = new MenuSubCategory();
		communityMenu.CopySettingsFrom(WidgetRules.Instance.MainMenuIconButton);
		communityMenu.IconRectController.CopySettingsFrom(WidgetRules.Instance.MainMenuIconButton.ImageRectController);
		communityMenu.IconSprite.CopySpriteFrom(Rules.CommunityIcon);
		communityMenu.IconSprite.SelfActive = true;
		communityMenu.IconBackingSprite.SelfActive = false;
		communityMenu.Height = 42f;
		communityMenu.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		communityMenu.TextProvider = Strings.KeyString("TitleScreen/Community");
		moreMenu.MenuBox.AddChild(communityMenu);
		MenuItem discordBtn = new MenuItem(WidgetRules.Instance.MainMenuItem);
		discordBtn.IconSprite.CopySpriteFrom(Rules.DiscordIcon);
		discordBtn.TextProvider = Strings.KeyString("TitleScreen/Discord");
		discordBtn.Clicked += delegate
		{
			Paths.OpenUrl("https://discord.gg/cosmoteer");
		};
		communityMenu.MenuBox.AddChild(discordBtn);
		MenuItem steamBtn = new MenuItem(WidgetRules.Instance.MainMenuItem);
		steamBtn.IconSprite.CopySpriteFrom(Rules.SteamIcon);
		steamBtn.TextProvider = Strings.KeyString("TitleScreen/Steam");
		steamBtn.Clicked += delegate
		{
			Paths.OpenUrl("http://steamcommunity.com/app/799600?utm_source=cosmoteer_client");
		};
		communityMenu.MenuBox.AddChild(steamBtn);
		MenuItem redditBtn = new MenuItem(WidgetRules.Instance.MainMenuItem);
		redditBtn.IconSprite.CopySpriteFrom(Rules.RedditIcon);
		redditBtn.TextProvider = Strings.KeyString("TitleScreen/Reddit");
		redditBtn.Clicked += delegate
		{
			Paths.OpenUrl("https://www.reddit.com/r/Cosmoteer/");
		};
		communityMenu.MenuBox.AddChild(redditBtn);
		MenuItem roadmapBtn = new MenuItem();
		roadmapBtn.CopySettingsFrom(WidgetRules.Instance.MainMenuIconButton);
		roadmapBtn.IconRectController.CopySettingsFrom(WidgetRules.Instance.MainMenuIconButton.ImageRectController);
		roadmapBtn.IconSprite.CopySpriteFrom(Rules.RoadmapIcon);
		roadmapBtn.IconSprite.SelfActive = true;
		roadmapBtn.IconBackingSprite.SelfActive = false;
		roadmapBtn.Height = 42f;
		roadmapBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		roadmapBtn.TextProvider = Strings.KeyString("TitleScreen/Roadmap");
		roadmapBtn.Clicked += delegate
		{
			Paths.OpenUrl("https://roadmap.cosmoteer.net");
		};
		moreMenu.MenuBox.AddChild(roadmapBtn);
		ImageButton feedbackbtn = new ImageButton(Rules.FeedbackIcon, WidgetRules.Instance.MainMenuIconButton);
		feedbackbtn.DockMode = DockMode.Right;
		feedbackbtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		feedbackbtn.TextProvider = Strings.KeyString("TitleScreen/Feedback");
		feedbackbtn.Clicked += OnFeedbackClicked;
		bottomBox.DockedChildren.Add(feedbackbtn);
		ImageButton creditsBtn = new ImageButton(Rules.CreditsIcon, WidgetRules.Instance.MainMenuIconButton);
		creditsBtn.DockMode = DockMode.Right;
		creditsBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		creditsBtn.TextProvider = Strings.KeyString("TitleScreen/Credits");
		creditsBtn.Clicked += OnCreditsClicked;
		bottomBox.DockedChildren.Add(creditsBtn);
		Label version = new Label();
		version.Text = "0.30.5a_steam";
		version.AnchorRect = AnchorPresets.Fill;
		version.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		version.TextRenderer.HAlignment = HAlignment.Left;
		version.TextRenderer.VAlignment = VAlignment.Bottom;
		version.TextRenderer.OversizeMode = OversizeMode.None;
		version.TextRenderer.Padding = new Borders(4f);
		WidgetTextRenderer textRenderer = version.TextRenderer;
		textRenderer.Color *= new Color(1f, 1f, 1f, 0.5f);
		version.TextRenderer.FontSize = 16;
		version.ComponentToggles[version] = _uiToggle;
		layout.AddChild(version);
		Label copyright = new Label();
		copyright.Text = Versions.Copyright;
		copyright.AnchorRect = AnchorPresets.Fill;
		copyright.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		copyright.TextRenderer.HAlignment = HAlignment.Right;
		copyright.TextRenderer.VAlignment = VAlignment.Bottom;
		copyright.TextRenderer.OversizeMode = OversizeMode.None;
		copyright.TextRenderer.Padding = new Borders(4f);
		WidgetTextRenderer textRenderer2 = copyright.TextRenderer;
		textRenderer2.Color *= new Color(1f, 1f, 1f, 0.5f);
		copyright.TextRenderer.FontSize = 16;
		copyright.ComponentToggles[copyright] = _uiToggle;
		layout.AddChild(copyright);
		_alertsBox = new LayoutBox();
		_alertsBox.SelfActive = Settings.ShowNewsAlerts;
		_alertsBox.AnchorRect = AnchorPresets.TopRight;
		_alertsBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_alertsBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_alertsBox.AutoSize.Anchor = new Vector2(1f, 0f);
		_alertsBox.NineSlice.Flags = NineSliceFlags.None;
		_alertsBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopRightVertical;
		_alertsBox.Children.BorderPadding = new Borders(10f);
		_alertsBox.Children.WidgetPadding = new Vector2(10f, 10f);
		_alertsBox.InputBlockMode = InputBlockMode.Auto;
		_alertsBox.ComponentToggles[_alertsBox] = _uiToggle;
		layout.AddChild(_alertsBox);
		if (GameApp.IsDemo)
		{
			Button wishlistBtn = new Button(WidgetRules.Instance.GoodButton);
			wishlistBtn.TextProvider = Strings.KeyString("TitleScreen/WishlistNow");
			wishlistBtn.AnchorRect = AnchorPresets.BottomCenter;
			wishlistBtn.Bottom = -20f;
			wishlistBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			wishlistBtn.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			wishlistBtn.AutoSize.Anchor = new Vector2(0.5f, 1f);
			wishlistBtn.AutoSize.WidthPadding = 20f;
			wishlistBtn.AutoSize.HeightPadding = 20f;
			wishlistBtn.AutoSize.MinWidth = 300f;
			wishlistBtn.StateNormalTextRenderer.XmlFormatting = true;
			wishlistBtn.StateHighlightedTextRenderer.XmlFormatting = true;
			wishlistBtn.StatePressedTextRenderer.XmlFormatting = true;
			wishlistBtn.StateDisabledTextRenderer.XmlFormatting = true;
			layout.AddChild(wishlistBtn);
			wishlistBtn.Clicked += delegate
			{
				Steam.OpenStorePage(out var _);
				if (!App.Preferences.Get("TitleScreenWishlistClicked", defaultValue: false))
				{
					ABTester.Report("wishlistprompt_titlescreen_clicked");
					App.Preferences.Set("TitleScreenWishlistClicked", true);
				}
			};
			if (!App.Preferences.Get("TitleScreenShown", defaultValue: false))
			{
				ABTester.Report("demo_titlescreen");
				App.Preferences.Set("TitleScreenShown", true);
			}
			if (!App.Preferences.Get("HasPlayedDemo", defaultValue: false) && !App.Preferences.Get("HasPlayedFullGame", defaultValue: false))
			{
				App.Preferences.Set("HasPlayedDemo", true);
				ABTester.Report("played_demo");
			}
		}
		else if (App.Preferences.Get("HasPlayedDemo", defaultValue: false) && !App.Preferences.Get("HasPlayedFullGame", defaultValue: false))
		{
			App.Preferences.Set("HasPlayedFullGame", true);
			ABTester.Report("played_demo_then_full");
		}
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		NewsChecker.NewsUpdated += OnNewsUpdated;
		if (GameApp.IsDemo && Directory.Exists(Paths.ClassicShipsFolder) && !App.Preferences.Get("ClassicDowngradeShown", defaultValue: false))
		{
			OneButtonDialog.Show(Strings.GetText("Misc/ClassicDowngrade"));
			App.Preferences.Set("ClassicDowngradeShown", true);
		}
		if (!Steam.IsInitialized && !Steam.IsSteamDisabled)
		{
			OneButtonDialog.Show(Strings.GetText("Misc/SteamNotInitialized"));
		}
	}

	/// <summary>
	/// Called soon after this state is pushed onto the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override async void PushedDelayed()
	{
		if (Background.LogoShip != null)
		{
			await AnimateJumpIn();
			Background.LogoShip.Crew.AdjustCrewPopulation();
			Background.LogoShip.InitializeToMax();
		}
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		NewsChecker.NewsUpdated -= OnNewsUpdated;
		Background.Dispose();
	}

	/// <summary>
	/// Called soon after this state becomes the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void ActivatedDelayed()
	{
		base.ActivatedDelayed();
		_alertsBox.SelfActive = Settings.ShowNewsAlerts;
		_continueGameBtn.SelfActive = GameRoot.GetLastSavedGame() != null;
	}

	/// <summary>
	/// Called when the new game button is clicked.
	/// </summary>
	private static void OnNewGameClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(new NewGameDialog(showFakeBackground: false));
	}

	/// <summary>
	/// Called when the load game button is clicked.
	/// </summary>
	private static async void OnLoadGameClicked(object? sender, EventArgs? e)
	{
		string filename = await LoadSaveGameDialog.Show(LoadSaveGameDialogMode.Load, allowModSync: true);
		if (filename != null)
		{
			GameRoot game = await GameRoot.TryLoadAsync(filename, SPManager.Create, showLoadingDialog: true, showErrorDialog: true, paused: true);
			if (game != null)
			{
				App.Director.PushState(game);
				App.Clock.ResetThisFrameElapsedTime();
			}
		}
	}

	/// <summary>
	/// Called when the multiplayer button is clicked.
	/// </summary>
	private void OnMultiplayerClicked(object? sender, EventArgs e)
	{
		if (GameApp.IsDemo)
		{
			WishlistDialog.ShowFeatureMissing();
			return;
		}
		if (!App.Platform.SupportsMultiplayerCpu)
		{
			OneButtonDialog.Show(Strings.GetText("Multiplayer/CpuNotSupported"));
			return;
		}
		bool error = true;
		try
		{
			GameApp.InitializeNetworking();
			error = false;
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			OneButtonDialog.Show(Strings.FormatText("Multiplayer/ErrorInitializingFmt", ex.Message));
		}
		if (!error)
		{
			App.Director.PushState(LobbyScreen.CreateDefault(Background));
		}
	}

	/// <summary>
	/// Called when the exit button is clicked.
	/// </summary>
	private async void OnExitClicked(object? sender, EventArgs e)
	{
		bool flag = (bool)Inputs.General.SuppressConfirmation != GameApp.IsDeveloperMode;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText("TitleScreen/ConfirmExitGame"), Strings.GetText("Misc/Yes"), Strings.GetText("Misc/No")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (!flag2)
		{
			return;
		}
		RootWidget.SelfInputActive = false;
		foreach (SpaceCrew sc in new List<SpaceCrew>(Background.Sim.Crew.InSpace))
		{
			sc.Soul.Kill(DeathCause.LostInSpace);
		}
		if (!Inputs.General.SuppressConfirmation && Background.LogoShip != null && !Background.LogoShip.Renderer.IsDoingFtlAnimation)
		{
			await AnimateJumpOut();
		}
		GameApp.UserExit();
	}

	/// <summary>
	/// Called when the settings button is clicked.
	/// </summary>
	private static void OnSettingsClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(new SettingsDialog(null));
	}

	/// <summary>
	/// Called when the mods button is clicked.
	/// </summary>
	private static void OnModsClicked(object? sender, EventArgs e)
	{
		if (GameApp.IsDemo)
		{
			WishlistDialog.ShowFeatureMissing();
		}
		else
		{
			App.Director.PushState(new ModsDialog());
		}
	}

	/// <summary>
	/// Called when the ship library button is clicked.
	/// </summary>
	private static void OnShipLibraryClicked(object? sender, EventArgs e)
	{
		ShipLibraryDialog.Show(ShipDialogMode.PlayTest);
	}

	/// <summary>
	/// Called when the codex button is clicked.
	/// </summary>
	private static void OnCodexClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(new CodexDialog());
	}

	/// <summary>
	/// Called when the credits button is clicked.
	/// </summary>
	private static void OnCreditsClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(new CreditsMenu());
	}

	/// <summary>
	/// Called when the send feedback button is clicked.
	/// </summary>
	private static void OnFeedbackClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(new FeedbackDialog());
	}

	/// <summary>
	/// Called when the news button is clicked.
	/// </summary>
	private static void OnNewsClicked(object? sender, EventArgs e)
	{
		if (NewsChecker.Articles.Any((NewsArticle a) => a.IsUnread))
		{
			App.Director.PushState(new NewsDialog(NewsChecker.Articles.Where((NewsArticle a) => a.IsUnread)));
		}
		else
		{
			App.Director.PushState(new NewsDialog(NewsChecker.Articles));
		}
	}

	/// <summary>
	/// Called when the news has been updated.
	/// </summary>
	private void OnNewsUpdated(object? sender, EventArgs e)
	{
		_newsBtn.SelfActive = NewsChecker.Articles.Count > 0;
		int unreadCount = Enumerable.Count(NewsChecker.Articles, (NewsArticle a) => a.IsUnread);
		if (unreadCount > 0)
		{
			_newsBtn.TextProvider = Strings.KeyStringFmt("TitleScreen/NewsFmt", unreadCount);
		}
		else
		{
			_newsBtn.TextProvider = Strings.KeyString("TitleScreen/News");
		}
		_alertsBox.Children.Clear();
		foreach (NewsAlert alert in NewsChecker.Alerts)
		{
			if (!alert.IsHidden)
			{
				_alertsBox.AddChild(new NewsAlertItem(alert));
			}
		}
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		if (Inputs.View.PanLeft.WasPressed)
		{
			Settings.MainMenuBackgroundIndex = Mathx.Wrap(Settings.MainMenuBackgroundIndex - 1, Rules.MainMenuBackgrounds.Length);
			App.Director.SwitchState(new TitleScreen());
		}
		else if (Inputs.View.PanRight.WasPressed)
		{
			Settings.MainMenuBackgroundIndex = Mathx.Wrap(Settings.MainMenuBackgroundIndex + 1, Rules.MainMenuBackgrounds.Length);
			App.Director.SwitchState(new TitleScreen());
		}
		if (Inputs.View.ToggleInteriors.WasPressed)
		{
			Background.ShowLogoShipRoof = !Background.ShowLogoShipRoof;
		}
		if (Inputs.Game.ToggleUI.WasPressed)
		{
			_uiToggle.IsOn = !_uiToggle.IsOn;
		}
		if (Inputs.Game.DoFtlJump.WasPressed && Background.LogoShip != null && !Background.LogoShip.Renderer.IsDoingFtlAnimation)
		{
			AnimateJumpOutIn();
		}
		if (Inputs.Game.QuickLoad.WasPressed)
		{
			LoadLastSavedGame(null, null);
		}
		else if ((bool)Inputs.Game.Load)
		{
			OnLoadGameClicked(null, null);
		}
	}

	/// <summary>
	/// Loads the most-recently-saved game file.
	/// </summary>
	private static async void LoadLastSavedGame(object? sender, EventArgs? eventArgs)
	{
		string latestFilename = GameRoot.GetLastSavedGame();
		if (latestFilename == null)
		{
			return;
		}
		bool isDemo = GameApp.IsDemo;
		bool flag = isDemo;
		if (flag)
		{
			flag = !(await LoadSaveGameDialog.PromptForModsSync(latestFilename, allowModSync: true));
		}
		if (!flag)
		{
			GameRoot game = await GameRoot.TryLoadAsync(latestFilename, SPManager.Create, showLoadingDialog: true, showErrorDialog: true, paused: true);
			if (game != null)
			{
				App.Director.PushState(game);
				App.Clock.ResetThisFrameElapsedTime();
			}
		}
	}

	/// <summary>
	/// Animates the logo ship jumping in.
	/// </summary>
	private async Task AnimateJumpIn()
	{
		if (Background.LogoShip != null)
		{
			Background.Sim.ClockScale = new MPValue<float>(0.65f);
			Background.Sim.Clock.ScaleFactor = 0.65f;
			Background.LogoShip.OnBeforeFtlJump();
			await Background.LogoShip.Renderer.AnimateFtlJumpIn(Background.LogoShip.FlightDirection, null, playIntroAudio: true);
			Background.Sim.ClockScale = new MPValue<float>(1f);
			Background.Sim.Clock.ScaleFactor = 1f;
		}
	}

	/// <summary>
	/// Animates the logo ship jumping out.
	/// </summary>
	private async Task AnimateJumpOut()
	{
		if (Background.LogoShip != null)
		{
			App.Audio.Play(GameApp.Rules.Menus.LogoShipFlyOutSound, AudioGroups.Interface);
			Background.Sim.ClockScale = new MPValue<float>(0.65f);
			Background.Sim.Clock.ScaleFactor = 0.65f;
			Background.LogoShip.OnBeforeFtlJump();
			await Background.LogoShip.Renderer.AnimateFtlJumpOut(Background.LogoShip.FlightDirection, null, GameApp.Rules.Menus.LogoShipFlyOutDelay);
			Background.Sim.ClockScale = new MPValue<float>(1f);
			Background.Sim.Clock.ScaleFactor = 1f;
		}
	}

	/// <summary>
	/// Animates the logo ship jumping out and back in.
	/// </summary>
	private async Task AnimateJumpOutIn()
	{
		await AnimateJumpOut();
		await AnimateJumpIn();
	}
}
