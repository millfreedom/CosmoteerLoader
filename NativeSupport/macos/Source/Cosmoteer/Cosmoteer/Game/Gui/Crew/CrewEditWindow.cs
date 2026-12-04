using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Dialogs;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Crew;

/// <summary>
/// Allows the player to customize the name and appearance of a crew.
/// </summary>
internal class CrewEditWindow : WindowBox
{
	public const int MAX_OPEN_WINDOWS = 3;

	private static readonly ConditionalWeakTable<GameRoot, Dictionary<CrewSoul, CrewEditWindow>> s_openWindows = new ConditionalWeakTable<GameRoot, Dictionary<CrewSoul, CrewEditWindow>>();

	private static CopiedCrew? s_copiedCrew;

	private readonly TextEditField _name;

	private readonly Image _favorite;

	private readonly LayoutBox<ImageListItem, Widget> _skinColors;

	private readonly LayoutBox<ImageListItem, Widget> _bodyTypes;

	private readonly LayoutBox<ImageListItem, Widget> _hairColors;

	private readonly MenuToggleItem _randomizeName;

	private readonly MenuToggleItem _randomizeSkinColor;

	private readonly MenuToggleItem _randomizeBodyType;

	private readonly MenuToggleItem _randomizeHairColor;

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the SimRoot.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the crew gui rules.
	/// </summary>
	public CrewGuiRules Rules => Game.Rules.GameGui.Crew;

	/// <summary>
	/// Gets the crew being edited in this window.
	/// </summary>
	public CrewSoul Crew { get; }

	/// <summary>
	/// Creates a new CrewEditWindow for the specified crew.
	/// </summary>
	private CrewEditWindow(GameRoot game, CrewSoul crew)
	{
		CrewEditWindow crewEditWindow = this;
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		Game = game;
		Crew = crew;
		TitleText = crew.Name;
		Size = new Vector2(500f, 500f);
		ResizeController.MinSize = Size;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.BorderPadding = new Borders(10f, 0f, 10f, 10f);
		LayoutBox headerBox = new LayoutBox();
		headerBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		headerBox.DockMode = DockMode.Top;
		headerBox.NineSlice.Flags = NineSliceFlags.Bottom;
		headerBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		headerBox.DockedChildren.BorderPadding = new Borders(10f);
		headerBox.DockedChildren.RemainderPadding = new Borders(10f, 0f, 10f, 0f);
		headerBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		DockedChildren.InsertAbove(TitleBox, headerBox);
		Button icon = new Button();
		icon.DockMode = DockMode.Left;
		icon.Width = 56f;
		icon.ToolTips.TextProvider = Strings.KeyString("CrewEditor/IconTip");
		icon.StateNormalNineSlice.Flags = NineSliceFlags.None;
		icon.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
		icon.StatePressedNineSlice.Flags = NineSliceFlags.Center;
		icon.StateDisabledNineSlice.Flags = NineSliceFlags.None;
		icon.Components.Add(new WidgetDelegatedRenderer(OnDrawIcon, icon));
		icon.Clicked += OnIconClicked;
		headerBox.DockedChildren.Add(icon);
		_favorite = new Image(Rules.FavoriteSprite);
		_favorite.Rect = new Rect(in Vector2.Zero, Rules.FavoriteSprite.Size);
		icon.Components.Add(new WidgetSingleChild<Image>(icon, _favorite));
		ImageButton randomize = new ImageButton(Rules.RandomizeCrewIcon);
		randomize.DockMode = DockMode.Right;
		randomize.Width = 56f;
		randomize.ToolTips.TextProvider = Strings.KeyString("CrewEditor/RandomizeTip");
		randomize.Clicked += OnRandomize;
		headerBox.DockedChildren.Add(randomize);
		ContextMenu randomizeMenu = new ContextMenu();
		_randomizeName = randomizeMenu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CrewEditor/Name"), selected: true);
		_randomizeSkinColor = randomizeMenu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CrewEditor/SkinColor"), selected: true);
		_randomizeBodyType = randomizeMenu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CrewEditor/BodyType"), selected: true);
		_randomizeHairColor = randomizeMenu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CrewEditor/HairColor"), selected: true);
		_randomizeName.CloseWhenClicked = false;
		_randomizeSkinColor.CloseWhenClicked = false;
		_randomizeBodyType.CloseWhenClicked = false;
		_randomizeHairColor.CloseWhenClicked = false;
		randomize.ConfigureAltClick(Inputs.General.UIAltClick, delegate
		{
			randomizeMenu.ShowNear(crewEditWindow.Root, randomize.ScreenRect);
		}, WidgetRules.Instance.RightClickCursor);
		Label nameLbl = new Label();
		nameLbl.TextProvider = Strings.KeyString("CrewEditor/Name");
		nameLbl.Height = 28f;
		nameLbl.TextRenderer.HAlignment = HAlignment.Left;
		headerBox.AddChild(nameLbl);
		_name = new TextEditField(TextEditField.Style.SingleLine);
		_name.Text = Crew.Name;
		_name.BlockOtherInputWhileFocused = true;
		_name.MaxTextLength = 30;
		_name.FocusController.Defocused += OnNameDefocused;
		headerBox.AddChild(_name);
		_name.ConfigureEnterDefocus();
		Label skinColorLbl = new Label();
		skinColorLbl.TextProvider = Strings.KeyString("CrewEditor/SkinColor");
		skinColorLbl.Height = 28f;
		skinColorLbl.TextRenderer.HAlignment = HAlignment.Left;
		AddChild(skinColorLbl);
		_skinColors = new LayoutBox<ImageListItem, Widget>();
		_skinColors.NineSlice.Flags = NineSliceFlags.None;
		_skinColors.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_skinColors.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		_skinColors.Children.WidgetPadding = new Vector2(5f);
		AddChild(_skinColors);
		AddChild(new Widget
		{
			Height = 10f
		});
		Label bodyLbl = new Label();
		bodyLbl.TextProvider = Strings.KeyString("CrewEditor/BodyType");
		bodyLbl.Height = 28f;
		bodyLbl.TextRenderer.HAlignment = HAlignment.Left;
		AddChild(bodyLbl);
		_bodyTypes = new LayoutBox<ImageListItem, Widget>();
		_bodyTypes.NineSlice.Flags = NineSliceFlags.None;
		_bodyTypes.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_bodyTypes.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		_bodyTypes.Children.WidgetPadding = new Vector2(5f);
		AddChild(_bodyTypes);
		CrewRules.BodyType[] bodyTypes = GameApp.Rules.Crew.BodyTypes;
		foreach (CrewRules.BodyType bt in bodyTypes)
		{
			ImageListItem ili = new ImageListItem(bt.IconSprite, WidgetRules.Instance.ToolButton);
			ili.Size = new Vector2(50f, 50f);
			ili.StateNormalNineSlice.Flags = NineSliceFlags.All;
			ili.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
			ili.StatePressedNineSlice.Flags = NineSliceFlags.All;
			ili.StateDisabledNineSlice.Flags = NineSliceFlags.All;
			ili.SelectedNineSlice.Flags = NineSliceFlags.All;
			ili.SelectionController.EnableSelect = false;
			ili.SelectionController.EnableDeselect = false;
			ili.ImageSprite.DesiredSize = new Vector2(72f);
			ili.ImageSprite.ScaleMode = SpriteScaleMode.None;
			ili.UserData = bt;
			_bodyTypes.AddChild(ili);
			ili.Clicked += delegate
			{
				uint bodyTypeIndex = (uint)Array.IndexOf(GameApp.Rules.Crew.BodyTypes, bt);
				crewEditWindow.Game.NetManager.EnqueueInput(new MPSetCrewBodyTypeInput(crewEditWindow.Crew, bodyTypeIndex));
				crewEditWindow.OnCustomized();
			};
		}
		AddChild(new Widget
		{
			Height = 10f
		});
		Label hairColorLbl = new Label();
		hairColorLbl.TextProvider = Strings.KeyString("CrewEditor/HairColor");
		hairColorLbl.Height = 28f;
		hairColorLbl.TextRenderer.HAlignment = HAlignment.Left;
		AddChild(hairColorLbl);
		_hairColors = new LayoutBox<ImageListItem, Widget>();
		_hairColors.NineSlice.Flags = NineSliceFlags.None;
		_hairColors.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_hairColors.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		_hairColors.Children.WidgetPadding = new Vector2(5f);
		AddChild(_hairColors);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuDown);
		menu.DockMode = DockMode.Right;
		menu.AddItem(Strings.KeyString("CrewEditor/Copy"), null, OnCopyClicked);
		MenuItem paste = menu.AddItem(Strings.KeyString("CrewEditor/Paste"), null, OnPasteClicked);
		menu.MenuBox.Activated += delegate
		{
			paste.SelfInputActive = s_copiedCrew.HasValue;
		};
		TitleBox.DockedChildren.Add(menu);
		Parented += OnParented;
		Unparenting += OnUnparenting;
		this.BeforeInputWhileActive(OnUpdateState);
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(this);
	}

	/// <summary>
	/// Returns the string descriptor of this CrewEditWindow.
	/// </summary>
	public override string ToString()
	{
		return "CrewEditWindow: " + Crew.Name;
	}

	/// <summary>
	/// Opens a CrewEditWindow for the specified crew if one is not already open.
	/// </summary>
	public static void OpenWindow(GameRoot game, CrewSoul crew)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		Dictionary<CrewSoul, CrewEditWindow> dict = s_openWindows.GetOrCreateValue(game);
		if (dict.TryGetValue(crew, out var window))
		{
			game.Gui.RootWidget.Children.RaiseToFront(window);
			return;
		}
		window = new CrewEditWindow(game, crew);
		game.Gui.RootWidget.AddChild(window);
		window.SelfRenderingDeactivated += delegate
		{
			game.Gui.RootWidget.Children.Remove(window);
		};
		dict.Add(crew, window);
	}

	/// <summary>
	/// Closes all open crew windows.
	/// </summary>
	public static void CloseAll(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (!s_openWindows.TryGetValue(game, out Dictionary<CrewSoul, CrewEditWindow> dict))
		{
			return;
		}
		using TempList<CrewEditWindow> list = TempList<CrewEditWindow>.Alloc(dict.Values);
		foreach (CrewEditWindow window in list)
		{
			window.SelfActive = false;
		}
	}

	/// <summary>
	/// Returns the number of open windows there are for the specified game instance.
	/// </summary>
	public static int GetOpenWindowCount(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (s_openWindows.TryGetValue(game, out Dictionary<CrewSoul, CrewEditWindow> dict))
		{
			return dict.Count;
		}
		return 0;
	}

	/// <summary>
	/// Called every frame to update the state of this RoleEditWindow.
	/// </summary>
	private void OnUpdateState(object? sender, EventArgs e)
	{
		if (Crew.Sim != Sim)
		{
			OnCloseClicked(null, null);
			return;
		}
		TitleText = Crew.Name;
		if (!_name.FocusController.IsFocused)
		{
			_name.Text = Crew.Name;
		}
		_favorite.SelfActive = Crew.IsFavorite;
		CrewRules.BodyType bodyType = GameApp.Rules.Crew.BodyTypes[Crew.BodyTypeIndex];
		Color shirtColor = Crew.Role?.Color.Displayed ?? Color.White;
		Color skinColor = bodyType.SkinColors[Crew.SkinColorIndex];
		Color hairColor = bodyType.HairColors[Crew.HairColorIndex];
		UpdateSkinColors(bodyType, shirtColor, hairColor);
		UpdateBodyTypes(bodyType, shirtColor, skinColor, hairColor);
		UpdateHairColors(bodyType, shirtColor, skinColor);
	}

	/// <summary>
	/// Updates the skin color buttons.
	/// </summary>
	private void UpdateSkinColors(CrewRules.BodyType bodyType, Color shirtColor, Color hairColor)
	{
		for (int i = 0; i < bodyType.SkinColors.Length; i++)
		{
			ImageListItem ili;
			if (i >= _skinColors.Children.Count)
			{
				ili = new ImageListItem(bodyType.IconSprite, WidgetRules.Instance.ToolButton);
				ili.Size = new Vector2(50f, 50f);
				ili.StateNormalNineSlice.Flags = NineSliceFlags.All;
				ili.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
				ili.StatePressedNineSlice.Flags = NineSliceFlags.All;
				ili.StateDisabledNineSlice.Flags = NineSliceFlags.All;
				ili.SelectedNineSlice.Flags = NineSliceFlags.All;
				ili.SelectionController.EnableSelect = false;
				ili.SelectionController.EnableDeselect = false;
				ili.ImageSprite.DesiredSize = new Vector2(72f);
				ili.ImageSprite.ScaleMode = SpriteScaleMode.None;
				_skinColors.AddChild(ili);
				uint skinColorIndex = (uint)i;
				ili.Clicked += delegate
				{
					Game.NetManager.EnqueueInput(new MPSetCrewSkinColorInput(Crew, skinColorIndex));
					OnCustomized();
				};
			}
			else
			{
				ili = _skinColors.Children[i];
				ili.ImageSprite.UVRect = bodyType.IconSprite.UVRect;
			}
			ili.IsSelected = i == Crew.SkinColorIndex;
			WidgetSingleSprite imageSprite = ili.ImageSprite;
			if (imageSprite.ShaderConstants == null)
			{
				ShaderConstantCollection shaderConstantCollection = (imageSprite.ShaderConstants = new ShaderConstantCollection());
			}
			ili.ImageSprite.ShaderConstants[ShaderConstantIDs.ShirtColor, ShaderConstantType.Color] = shirtColor;
			ili.ImageSprite.ShaderConstants[ShaderConstantIDs.SkinColor, ShaderConstantType.Color] = bodyType.SkinColors[i];
			ili.ImageSprite.ShaderConstants[ShaderConstantIDs.HairColor, ShaderConstantType.Color] = hairColor;
		}
		for (int i2 = _skinColors.Children.Count - 1; i2 >= bodyType.SkinColors.Length; i2++)
		{
			_skinColors.Children.RemoveAt(i2);
		}
	}

	/// <summary>
	/// Updates the body type buttons.
	/// </summary>
	private void UpdateBodyTypes(CrewRules.BodyType bodyType, Color shirtColor, Color skinColor, Color hairColor)
	{
		foreach (ImageListItem ili in _bodyTypes.Children)
		{
			ili.IsSelected = bodyType == ili.UserData;
			WidgetSingleSprite imageSprite = ili.ImageSprite;
			if (imageSprite.ShaderConstants == null)
			{
				ShaderConstantCollection shaderConstantCollection = (imageSprite.ShaderConstants = new ShaderConstantCollection());
			}
			ili.ImageSprite.ShaderConstants[ShaderConstantIDs.ShirtColor, ShaderConstantType.Color] = shirtColor;
			ili.ImageSprite.ShaderConstants[ShaderConstantIDs.SkinColor, ShaderConstantType.Color] = skinColor;
			ili.ImageSprite.ShaderConstants[ShaderConstantIDs.HairColor, ShaderConstantType.Color] = hairColor;
		}
	}

	/// <summary>
	/// Updates the hair color buttons.
	/// </summary>
	private void UpdateHairColors(CrewRules.BodyType bodyType, Color shirtColor, Color skinColor)
	{
		for (int i = 0; i < bodyType.HairColors.Length; i++)
		{
			ImageListItem ili;
			if (i >= _hairColors.Children.Count)
			{
				ili = new ImageListItem(bodyType.IconSprite, WidgetRules.Instance.ToolButton);
				ili.Size = new Vector2(50f, 50f);
				ili.StateNormalNineSlice.Flags = NineSliceFlags.All;
				ili.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
				ili.StatePressedNineSlice.Flags = NineSliceFlags.All;
				ili.StateDisabledNineSlice.Flags = NineSliceFlags.All;
				ili.SelectedNineSlice.Flags = NineSliceFlags.All;
				ili.SelectionController.EnableSelect = false;
				ili.SelectionController.EnableDeselect = false;
				ili.ImageSprite.DesiredSize = new Vector2(72f);
				ili.ImageSprite.ScaleMode = SpriteScaleMode.None;
				_hairColors.AddChild(ili);
				uint hairColorIndex = (uint)i;
				ili.Clicked += delegate
				{
					Game.NetManager.EnqueueInput(new MPSetCrewHairColorInput(Crew, hairColorIndex));
					OnCustomized();
				};
			}
			else
			{
				ili = _hairColors.Children[i];
				ili.ImageSprite.UVRect = bodyType.IconSprite.UVRect;
			}
			ili.IsSelected = i == Crew.HairColorIndex;
			WidgetSingleSprite imageSprite = ili.ImageSprite;
			if (imageSprite.ShaderConstants == null)
			{
				ShaderConstantCollection shaderConstantCollection = (imageSprite.ShaderConstants = new ShaderConstantCollection());
			}
			ili.ImageSprite.ShaderConstants[ShaderConstantIDs.ShirtColor, ShaderConstantType.Color] = shirtColor;
			ili.ImageSprite.ShaderConstants[ShaderConstantIDs.SkinColor, ShaderConstantType.Color] = skinColor;
			ili.ImageSprite.ShaderConstants[ShaderConstantIDs.HairColor, ShaderConstantType.Color] = bodyType.HairColors[i];
		}
		for (int i2 = _hairColors.Children.Count - 1; i2 >= bodyType.HairColors.Length; i2++)
		{
			_hairColors.Children.RemoveAt(i2);
		}
	}

	/// <summary>
	/// Called when this window is parented.
	/// </summary>
	private void OnParented(object? sender, ParentEventArgs e)
	{
		ScreenRect = Rect.CenteredOn(Parent.RectProvider.ScreenRect.Size / 2f, Size);
		BoundsProvider = Parent.RectProvider;
	}

	/// <summary>
	/// Called when this window is unparented.
	/// </summary>
	private void OnUnparenting(object? sender, ParentEventArgs e)
	{
		BoundsProvider = null;
		s_openWindows.GetOrCreateValue(Game).Remove(Crew);
	}

	/// <summary>
	/// Called to draw the crew's icon.
	/// </summary>
	private void OnDrawIcon(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		if (Crew.Form != null)
		{
			float size = Mathx.Min(uiScreenRect.Width, uiScreenRect.Height) * 1.5f;
			Vector2 center = uiScreenRect.Center;
			Rect r = Rect.CenteredOn(in center, new Vector2(size));
			Crew.Form.GetQuad(out var quad);
			quad.V1.Center = center;
			quad.V2.Center = center;
			quad.V3.Center = center;
			quad.V4.Center = center;
			quad.V1.FromOffset = Vector3.Zero;
			quad.V2.FromOffset = Vector3.Zero;
			quad.V3.FromOffset = Vector3.Zero;
			quad.V4.FromOffset = Vector3.Zero;
			quad.V1.VertexOffset = r.TopRightCorner - center;
			quad.V2.VertexOffset = r.BottomRightCorner - center;
			quad.V3.VertexOffset = r.TopLeftCorner - center;
			quad.V4.VertexOffset = r.BottomLeftCorner - center;
			App.Graphics.SetToMaterial(GameApp.Rules.Crew.ShipCrewAtlasMaterial);
			App.Graphics.Draw(in quad);
		}
	}

	/// <summary>
	/// Called when the name edit box is defocused.
	/// </summary>
	private void OnNameDefocused(object? sender, EventArgs e)
	{
		if (_name.Text != Crew.Name)
		{
			Game.NetManager.EnqueueInput(new MPSetCrewNameInput(Crew, _name.Text));
			OnCustomized();
		}
	}

	/// <summary>
	/// Called when the player clicks to randomize the crew.
	/// </summary>
	private void OnRandomize(object? sender, EventArgs e)
	{
		bool customized = false;
		if (_randomizeName.IsSelected)
		{
			string name = Crew.Rules.NameGenerator.GenerateName(App.Rand, 30);
			Game.NetManager.EnqueueInput(new MPSetCrewNameInput(Crew, name));
			customized = true;
		}
		CrewRules.BodyType bt;
		if (_randomizeBodyType.IsSelected)
		{
			uint bodyTypeIndex = App.Rand.UInt32(0u, (uint)(Crew.Rules.BodyTypes.Length - 1));
			bt = Crew.Rules.BodyTypes[bodyTypeIndex];
			Game.NetManager.EnqueueInput(new MPSetCrewBodyTypeInput(Crew, bodyTypeIndex));
			customized = true;
		}
		else
		{
			bt = Crew.Rules.BodyTypes[Crew.BodyTypeIndex];
		}
		if (_randomizeHairColor.IsSelected)
		{
			uint hairColorIndex = App.Rand.UInt32(0u, (uint)(bt.HairColors.Length - 1));
			Game.NetManager.EnqueueInput(new MPSetCrewHairColorInput(Crew, hairColorIndex));
			customized = true;
		}
		if (_randomizeSkinColor.IsSelected)
		{
			uint skinColorIndex = App.Rand.UInt32(0u, (uint)(bt.SkinColors.Length - 1));
			Game.NetManager.EnqueueInput(new MPSetCrewSkinColorInput(Crew, skinColorIndex));
			customized = true;
		}
		if (customized)
		{
			OnCustomized();
		}
	}

	/// <summary>
	/// Called when the player clicks the icon.
	/// </summary>
	private void OnIconClicked(object? sender, EventArgs e)
	{
		Game.NetManager.EnqueueInput(new MPSetCrewFavoriteInput(Crew, !Crew.IsFavorite));
	}

	/// <summary>
	/// Called when the player clicks to copy the crew's name and appearance.
	/// </summary>
	private void OnCopyClicked(object? sender, EventArgs e)
	{
		s_copiedCrew = new CopiedCrew(Crew);
	}

	/// <summary>
	/// Called when the player clicks to paste the crew's name and appearance.
	/// </summary>
	private async void OnPasteClicked(object? sender, EventArgs e)
	{
		ThreeButtonDialog.DialogResponse response = await ThreeButtonDialog.Show(Strings.GetText("CrewEditor/PasteMsg"), Strings.GetText("CrewEditor/PasteBoth"), Strings.GetText("CrewEditor/PasteAppearance"));
		if (s_copiedCrew.HasValue)
		{
			if (response == ThreeButtonDialog.DialogResponse.Option1)
			{
				Game.NetManager.EnqueueInput(new MPSetCrewNameInput(Crew, s_copiedCrew.Value.Name));
			}
			if (response == ThreeButtonDialog.DialogResponse.Option1 || response == ThreeButtonDialog.DialogResponse.Option2)
			{
				Game.NetManager.EnqueueInput(new MPSetCrewAppearanceSeedInput(Crew, s_copiedCrew.Value.AppearanceSeed));
			}
		}
	}

	private void OnCustomized()
	{
		if (!Crew.IsFavorite)
		{
			Game.NetManager.EnqueueInput(new MPSetCrewFavoriteInput(Crew, isFavorite: true));
		}
	}
}
