using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Game.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Quick;
using Halfling.Gui.Triggers;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Input;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Windows;
using Steamworks;

namespace Cosmoteer.Gui;

/// <summary>
/// Stores the templates for various different kinds of widgets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class WidgetRules
{
	private static readonly ConditionalWeakTable<WidgetChildren<ScrollBox>, WeakReference<ScrollBox>> s_prevActiveTabs = new ConditionalWeakTable<WidgetChildren<ScrollBox>, WeakReference<ScrollBox>>();

	[Serialize]
	public Shader PulsingTextShader;

	[Serialize]
	public Cursor RightClickCursor;

	[Serialize]
	public Cursor InvalidCursor;

	[Serialize]
	public Color GoodTextColor;

	[Serialize]
	public Color BadTextColor;

	[Serialize]
	public Color MoneyTextColor;

	[Serialize]
	public Color InsufficientMoneyTextColor;

	[Serialize]
	public Color MoneyRefundTextColor;

	[Serialize]
	public Color FameTextColor;

	[Serialize]
	public Color InsufficientFameTextColor;

	[Serialize]
	public Color FuelTextColor;

	[Serialize]
	public Color InsufficientFuelTextColor;

	[Serialize]
	public Color LimitedTextColor;

	[Serialize]
	public ISprite ResizerTLBRIcon;

	[Serialize]
	public ISprite ResizerTRBLIcon;

	[Serialize]
	public ISprite MoverIcon;

	[Serialize]
	public ISoundEffect DialogOpenSoundEffect;

	[Serialize]
	public ISoundEffect DialogCloseSoundEffect;

	[Serialize]
	public ISoundEffect DragAndDropCompleteSoundEffect;

	[Serialize]
	public Shader DisabledIconShader;

	[Serialize]
	public Shader PulsingIconShader;

	[Serialize]
	public Shader GrayscaleIconShader;

	[Serialize]
	public Shader BlurShader;

	[Serialize]
	public int BlurPasses;

	[Serialize]
	public IMaterial BlurFallbackMaterial;

	public static WidgetRules Instance => GameApp.Rules.Widgets;

	[Serialize]
	public Font DefaultFont
	{
		get
		{
			return Font.Default;
		}
		private set
		{
			Font.Default = value;
		}
	}

	[Serialize]
	public Font ShadowFont { get; set; }

	[Serialize]
	public Font GlowFont { get; set; }

	[Serialize]
	public Font ShadowGlowFont { get; set; }

	[Serialize]
	public Cursor DefaultCursor
	{
		get
		{
			return App.Director.DefaultCursor;
		}
		set
		{
			App.Director.DefaultCursor = value;
		}
	}

	[Serialize(ReadContentOnly = true)]
	public Widget Widget => Halfling.Gui.Widget.Default;

	[Serialize(ReadContentOnly = true)]
	public StaticWidget StaticWidget => Halfling.Gui.StaticWidget.Default;

	[Serialize(ReadContentOnly = true)]
	public DynamicWidget DynamicWidget => Halfling.Gui.DynamicWidget.Default;

	[Serialize(ReadContentOnly = true)]
	public SimpleBox SimpleBox => Halfling.Gui.SimpleBox.Default;

	[Serialize(ReadContentOnly = true)]
	public LayoutBox LayoutBox => Halfling.Gui.LayoutBox.Default;

	[Serialize(ReadContentOnly = true)]
	public ScrollBox ScrollBox => Halfling.Gui.ScrollBox.Default;

	[Serialize(ReadContentOnly = true)]
	public ListBox ListBox => Halfling.Gui.ListBox.Default;

	[Serialize(ReadContentOnly = true)]
	public WindowBox WindowBox => Halfling.Gui.WindowBox.Default;

	[Serialize(ReadContentOnly = true)]
	public TabBox TabBox => Halfling.Gui.TabBox.Default;

	[Serialize(ReadContentOnly = true)]
	public ListItem TabButton => Halfling.Gui.TabBox.DefaultTabButton;

	[Serialize(ReadContentOnly = true)]
	public ScrollBox TabPageBox => Halfling.Gui.TabBox.DefaultPageBox;

	[Serialize(ReadContentOnly = true)]
	public Label Label => Halfling.Gui.Label.Default;

	[Serialize(ReadContentOnly = true)]
	public Image Image => Halfling.Gui.Image.Default;

	[Serialize(ReadContentOnly = true)]
	public Button Button => Halfling.Gui.Button.Default;

	[Serialize(ReadContentOnly = true)]
	public SelectableButton SelectableButton => Halfling.Gui.SelectableButton.Default;

	[Serialize(ReadContentOnly = true)]
	public ToggledImageButton ToggledImageButton => Cosmoteer.Game.Gui.ToggledImageButton.Default;

	[Serialize(ReadContentOnly = true)]
	public ImageButton ImageButton => Halfling.Gui.ImageButton.Default;

	[Serialize(ReadContentOnly = true)]
	public ListItem ListItem => Halfling.Gui.ListItem.Default;

	[Serialize(ReadContentOnly = true)]
	public ImageListItem ImageListItem => Halfling.Gui.ImageListItem.Default;

	[Serialize(ReadContentOnly = true)]
	public TreeItem TreeItem => Halfling.Gui.TreeItem.Default;

	[Serialize(ReadContentOnly = true)]
	public ToggleButton ToggleCheckButton => ToggleButton.DefaultCheck;

	[Serialize(ReadContentOnly = true)]
	public ToggleButton ToggleRadioButton => ToggleButton.DefaultRadio;

	[Serialize(ReadContentOnly = true)]
	public ToggleButton ToggleExpanderButton => ToggleButton.DefaultExpander;

	[Serialize(ReadContentOnly = true)]
	public DropButton DropButton => Halfling.Gui.DropButton.Default;

	[Serialize(ReadContentOnly = true)]
	public DropList DropList => Halfling.Gui.DropList.Default;

	[Serialize(ReadContentOnly = true)]
	public ScrollBar HorizontalScrollBar => ScrollBar.DefaultHorizontal;

	[Serialize(ReadContentOnly = true)]
	public ScrollBar VerticalScrollBar => ScrollBar.DefaultVertical;

	[Serialize(ReadContentOnly = true)]
	public ScrollBar HorizontalSlider => ScrollBar.DefaultHorizontalSlider;

	[Serialize(ReadContentOnly = true)]
	public ProgressBar ProgressBar => Halfling.Gui.ProgressBar.Default;

	[Serialize(ReadContentOnly = true)]
	public TextEditField SingleLineTextEditField => TextEditField.DefaultSingleLine;

	[Serialize(ReadContentOnly = true)]
	public TextEditField SingleLinePasswordTextEditField => TextEditField.DefaultSingleLinePassword;

	[Serialize(ReadContentOnly = true)]
	public TextEditField MultiLineTextEditField => TextEditField.DefaultMultiLine;

	[Serialize(ReadContentOnly = true)]
	public TextEditField MultiLineWrappedTextEditField => TextEditField.DefaultMultiLineWrapped;

	[Serialize(ReadContentOnly = true)]
	public MenuBar MenuBar => Halfling.Gui.MenuBar.Default;

	[Serialize(ReadContentOnly = true)]
	public MenuItem MenuItem => Halfling.Gui.MenuItem.Default;

	[Serialize(ReadContentOnly = true)]
	public MenuToggleItem MenuToggleCheckItem => MenuToggleItem.DefaultCheck;

	[Serialize(ReadContentOnly = true)]
	public MenuToggleItem MenuToggleRadioItem => MenuToggleItem.DefaultRadio;

	[Serialize(ReadContentOnly = true)]
	public MenuCategory MenuCategory => Halfling.Gui.MenuCategory.Default;

	[Serialize(ReadContentOnly = true)]
	public MenuSubCategory MenuSubCategory => Halfling.Gui.MenuSubCategory.Default;

	[Serialize(ReadContentOnly = true)]
	public MenuSeparator MenuSeparator => Halfling.Gui.MenuSeparator.Default;

	[Serialize(ReadContentOnly = true)]
	public ContextMenu ContextMenu => Halfling.Gui.ContextMenu.Default;

	[Serialize(ReadContentOnly = true)]
	public ToolTipLabel ToolTipLabel => Halfling.Gui.ToolTipLabel.Default;

	[Serialize(ReadContentOnly = true)]
	public ToolTipBox ToolTipBox => Halfling.Gui.ToolTipBox.Default;

	[Serialize(ReadContentOnly = true)]
	public ZeroButtonDialog ZeroButtonDialog => Halfling.Gui.Dialogs.ZeroButtonDialog.Default;

	[Serialize(ReadContentOnly = true)]
	public OneButtonDialog OneButtonDialog => Halfling.Gui.Dialogs.OneButtonDialog.Default;

	[Serialize(ReadContentOnly = true)]
	public TwoButtonDialog TwoButtonDialog => Halfling.Gui.Dialogs.TwoButtonDialog.Default;

	[Serialize(ReadContentOnly = true)]
	public ThreeButtonDialog ThreeButtonDialog => Halfling.Gui.Dialogs.ThreeButtonDialog.Default;

	[Serialize(ReadContentOnly = true)]
	public OneButtonTextEntryDialog OneButtonTextEntryDialog => Halfling.Gui.Dialogs.OneButtonTextEntryDialog.Default;

	[Serialize(ReadContentOnly = true)]
	public TwoButtonTextEntryDialog TwoButtonTextEntryDialog => Halfling.Gui.Dialogs.TwoButtonTextEntryDialog.Default;

	[Serialize(ReadContentOnly = true)]
	public TwoButtonTextEntryDialog TwoButtonPasswordEntryDialog => Halfling.Gui.Dialogs.TwoButtonTextEntryDialog.DefaultPassword;

	[Serialize(ReadContentOnly = true)]
	public StaticWidget HollowWidget { get; } = new StaticWidget();

	[Serialize(ReadContentOnly = true)]
	public SimpleBox MaskedSimpleBox { get; } = new SimpleBox();

	[Serialize(ReadContentOnly = true)]
	public LayoutBox MaskedLayoutBox { get; } = new LayoutBox();

	[Serialize(ReadContentOnly = true)]
	public ScrollBox MaskedScrollBox { get; } = new ScrollBox();

	[Serialize(ReadContentOnly = true)]
	public ListBox MaskedListBox { get; } = new ListBox();

	[Serialize(ReadContentOnly = true)]
	public TabBox MaskedTabBox { get; } = new TabBox();

	[Serialize(ReadContentOnly = true)]
	public StaticWidget BoxInnerShadow { get; } = new StaticWidget();

	[Serialize(ReadContentOnly = true)]
	public Button SquareButton { get; } = new Button();

	[Serialize(ReadContentOnly = true)]
	public Button FlatButton { get; } = new Button();

	[Serialize(ReadContentOnly = true)]
	public Button OkayButton { get; } = new Button();

	[Serialize(ReadContentOnly = true)]
	public Button GoodButton { get; } = new Button();

	[Serialize(ReadContentOnly = true)]
	public Button BadButton { get; } = new Button();

	[Serialize(ReadContentOnly = true)]
	public Button TitleBarButton { get; } = new Button();

	[Serialize(ReadContentOnly = true)]
	public MenuSeparator VerticalSeparator { get; } = new MenuSeparator();

	[Serialize(ReadContentOnly = true)]
	public Button MainMenuButton { get; } = new Button();

	[Serialize(ReadContentOnly = true)]
	public ImageButton MainMenuIconButton { get; } = new ImageButton();

	[Serialize(ReadContentOnly = true)]
	public ImageButton SelectedMainMenuButton { get; } = new ImageButton();

	[Serialize(ReadContentOnly = true)]
	public MenuCategory MainMenuCategory { get; } = new MenuCategory();

	[Serialize(ReadContentOnly = true)]
	public MenuItem MainMenuItem { get; } = new MenuItem();

	[Serialize(ReadContentOnly = true)]
	public ListItem CodexItem { get; } = new ListItem();

	[Serialize(ReadContentOnly = true)]
	public ImageListItem ToolButton { get; } = new ImageListItem();

	[Serialize(ReadContentOnly = true)]
	public ImageListItem IconItem { get; } = new ImageListItem();

	[Serialize(ReadContentOnly = true)]
	public ImageButton PopoutButton { get; } = new ImageButton();

	[Serialize(ReadContentOnly = true)]
	public ImageButton FlatPopoutButton { get; } = new ImageButton();

	[Serialize(ReadContentOnly = true)]
	public ToggledImageButton SwitchButton { get; } = new ToggledImageButton();

	[Serialize(ReadContentOnly = true)]
	public ToggledImageButton OffAlertSwitchButton { get; } = new ToggledImageButton();

	[Serialize(ReadContentOnly = true)]
	public ToggledImageButton OnAlertSwitchButton { get; } = new ToggledImageButton();

	[Serialize(ReadContentOnly = true)]
	public ToggledImageButton FlatSwitchButton { get; } = new ToggledImageButton();

	[Serialize(ReadContentOnly = true)]
	public ToggledImageButton FlatOffAlertSwitchButton { get; } = new ToggledImageButton();

	[Serialize(ReadContentOnly = true)]
	public ToggledImageButton FlatOnAlertSwitchButton { get; } = new ToggledImageButton();

	[Serialize(ReadContentOnly = true)]
	public ListItem LeftTabButton { get; } = new ListItem(Halfling.Gui.TabBox.DefaultTabButton);

	[Serialize(ReadContentOnly = true)]
	public ScrollBox VerticalTabPageBox { get; } = new ScrollBox(Halfling.Gui.TabBox.DefaultPageBox);

	[Serialize(ReadContentOnly = true)]
	public ToggleButton HorizontalExpanderButton { get; } = new ToggleButton(ToggleButton.Style.Expander);

	[Serialize(ReadContentOnly = true)]
	public ToggleButton VerticalExpanderButton { get; } = new ToggleButton(ToggleButton.Style.Expander);

	[Serialize(ReadContentOnly = true)]
	public LayoutBox CategoryBox { get; } = new LayoutBox();

	[Serialize(ReadContentOnly = true)]
	public WindowBox FixedWindowBox { get; } = new WindowBox();

	[Serialize(ReadContentOnly = true)]
	public ProgressBar ProgressBarWhite { get; } = new ProgressBar();

	[Serialize(ReadContentOnly = true)]
	public ProgressBar ThinProgressBarGood { get; } = new ProgressBar();

	[Serialize(ReadContentOnly = true)]
	public ProgressBar ThinProgressBarBad { get; } = new ProgressBar();

	[Serialize(ReadContentOnly = true)]
	public ProgressBar ThinProgressBarFame { get; } = new ProgressBar();

	[Serialize(ReadContentOnly = true)]
	public Image ProgressDotEmpty { get; } = new Image();

	[Serialize(ReadContentOnly = true)]
	public Image ProgressDotGood { get; } = new Image();

	[Serialize(ReadContentOnly = true)]
	public Image ProgressDotBad { get; } = new Image();

	[Serialize(ReadContentOnly = true)]
	public Image ProgressDotFame { get; } = new Image();

	[Serialize(ReadContentOnly = true)]
	public ProgressBar StatBar { get; } = new ProgressBar();

	[Serialize(ReadContentOnly = true)]
	public StaticWidget IdealStatBar { get; } = new StaticWidget();

	[Serialize(ReadContentOnly = true)]
	public MenuCategory HamburgerMenuDown { get; } = new MenuCategory();

	[Serialize(ReadContentOnly = true)]
	public MenuCategory HamburgerMenuUp { get; } = new MenuCategory();

	[Serialize(ReadContentOnly = true)]
	public MenuCategory HamburgerButtonDown { get; } = new MenuCategory();

	[Serialize(ReadContentOnly = true)]
	public MenuCategory HamburgerButtonUp { get; } = new MenuCategory();

	[Serialize(ReadContentOnly = true)]
	public MenuCategory HamburgerFlatButtonDown { get; } = new MenuCategory();

	[Serialize(ReadContentOnly = true)]
	public MenuCategory HamburgerFlatButtonUp { get; } = new MenuCategory();

	[Serialize(ReadContentOnly = true)]
	public ImageButton UndoButton { get; } = new ImageButton();

	[Serialize(ReadContentOnly = true)]
	public ImageButton RedoButton { get; } = new ImageButton();

	[Serialize(ReadContentOnly = true)]
	public ListItem ArrowUpLeft { get; } = new ListItem();

	[Serialize(ReadContentOnly = true)]
	public ListItem ArrowUp { get; } = new ListItem();

	[Serialize(ReadContentOnly = true)]
	public ListItem ArrowUpRight { get; } = new ListItem();

	[Serialize(ReadContentOnly = true)]
	public ListItem ArrowRight { get; } = new ListItem();

	[Serialize(ReadContentOnly = true)]
	public ListItem ArrowDownRight { get; } = new ListItem();

	[Serialize(ReadContentOnly = true)]
	public ListItem ArrowDown { get; } = new ListItem();

	[Serialize(ReadContentOnly = true)]
	public ListItem ArrowDownLeft { get; } = new ListItem();

	[Serialize(ReadContentOnly = true)]
	public ListItem ArrowLeft { get; } = new ListItem();

	[Serialize(ReadContentOnly = true)]
	public Image PopoutConnector { get; } = new Image();

	[Serialize(ReadContentOnly = true)]
	public WidgetNineSlice DragCandidateNineSlice { get; } = new WidgetNineSlice(new Widget());

	[Serialize(ReadContentOnly = true)]
	public WidgetNineSlice DragHoverNineSlice { get; } = new WidgetNineSlice(new Widget());

	/// <summary>
	/// Adds location tweens to all of the specified children.
	/// </summary>
	public static void AddChildrenLocationTweens<TChild>(WidgetChildren<TChild> children) where TChild : Widget
	{
		if (children == null)
		{
			throw new ArgumentNullException("children");
		}
		foreach (TChild child in children)
		{
			AddWidgetLocationTweens(child);
		}
	}

	/// <summary>
	/// Adds tweens that cause a widget to "slide" whenever it moves.
	/// </summary>
	public static void AddWidgetLocationTweens(Widget widget, float duration = 0.1f)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
        bool requiresSetup = true;
		widget.Activated += delegate
		{
			requiresSetup = true;
		};
		widget.Deactivated += delegate
		{
			requiresSetup = true;
		};
		widget.AfterFrameDraw += delegate
		{
			requiresSetup = false;
		};
		OffsetInfluencer oi = null;
		widget.LocalRectChanged += (object? o, RectEventArgs rArgs) =>
		{
			if (Settings.UIAnimations && !requiresSetup)
			{
				Vector2 v = rArgs.OldRect.Value.Location - rArgs.NewRect.Value.Location;
				if (!(v == Vector2.Zero))
				{
					if (oi == null)
					{
						float startTime = App.Clock.Time;
						oi = new OffsetInfluencer(v, () =>
						{
							float num = 1f - Mathx.InverseLerp(startTime, startTime + duration, App.Clock.Time);
							if (num > 0f)
							{
								return num;
							}
							oi = null;
							return (float?)null;
						});
						widget.Animator.AddActiveInfluencer(oi);
					}
					else
					{
						OffsetInfluencer offsetInfluencer = oi;
						offsetInfluencer.Offset += v;
					}
				}
			}
		};
	}

	/// <summary>
	/// Adds open/close tweens to the specified dialog.
	/// </summary>
	public static void AddDialogTweens(DialogBase dialog, Widget? centeredOn = null)
	{
		if (dialog == null)
		{
			throw new ArgumentNullException("dialog");
		}
		AddDialogTweens(dialog.RootWidget, centeredOn);
	}

	/// <summary>
	/// Adds open/close tweens to the specified dialog.
	/// </summary>
	public static void AddDialogTweens(Widget rootWidget, Widget? centeredOn = null)
	{
		if (rootWidget == null)
		{
			throw new ArgumentNullException("rootWidget");
		}
		rootWidget.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () =>
				{
					float? num = weightFunc();
					return num.HasValue ? new float?(Mathx.InverseLerp(0.8f, 0f, num.Value)) : ((float?)null);
				}, forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(0f, 0f), () =>
				{
					if (centeredOn != null)
					{
						Rect screenRect = rootWidget.ScreenRect;
						Rect rect = centeredOn.Rect;
						rect.Location -= screenRect.Location;
						Vector2 transformAnchor = rect.Center / screenRect.Size;
						rootWidget.RenderSettings.TransformAnchor = transformAnchor;
					}
					float? num = weightFunc();
					return num.HasValue ? new float?(Mathx.InverseLerp(0.66f, 0f, num.Value)) : ((float?)null);
				}, forceWidgetRendering: true, DimensionMask.X));
				widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(0f, 0.33f), () =>
				{
					if (centeredOn != null)
					{
						Rect screenRect = rootWidget.ScreenRect;
						Rect rect = centeredOn.Rect;
						rect.Location -= screenRect.Location;
						Vector2 transformAnchor = rect.Center / screenRect.Size;
						rootWidget.RenderSettings.TransformAnchor = transformAnchor;
					}
					float? num = weightFunc();
					return num.HasValue ? new float?(Mathx.InverseLerp(1f, 0.66f, num.Value)) : ((float?)null);
				}, forceWidgetRendering: true, DimensionMask.Y));
			}
		})
		{
			InTime = 0.2f,
			OutTime = 0.2f,
			DontAnimateAtFull = true
		});
		rootWidget.Triggers.Add(new WidgetActivatedTrigger((Widget w) =>
		{
			App.Clock.ResetThisFrameElapsedTime();
			App.Audio.Play(Instance.DialogOpenSoundEffect, AudioGroups.Interface);
		}));
		rootWidget.Triggers.Add(new WidgetDeactivatedTrigger((Widget w) =>
		{
			App.Audio.Play(Instance.DialogCloseSoundEffect, AudioGroups.Interface);
		}));
	}

	/// <summary>
	/// Adds a blur behind the specified widget.
	/// </summary>
	public static WidgetDelegatedRenderer AddBlur(Widget widget)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		WidgetNineSlice widgetNineSlice;
		if (!(widget is StaticWidget sw))
		{
			if (!(widget is DynamicWidget dw))
			{
				throw new ArgumentException("WidgetRules");
			}
			widgetNineSlice = dw.StateNormalNineSlice;
		}
		else
		{
			widgetNineSlice = sw.NineSlice;
		}
		WidgetNineSlice nineSlice = widgetNineSlice;
		WidgetDelegatedRenderer renderer = new WidgetDelegatedRenderer(_OnRender, widget);
		widget.Components.Insert(0, renderer);
		return renderer;
		void _DrawSprite(GuiSprite sprite, NineSliceFlags flags, in Matrix uiToPixel, in IntRect pixelRect)
		{
			if ((nineSlice.Flags & flags) == flags)
			{
				Rect uiRect = sprite.RectProvider.ScreenRect;
				Rect uiPixelRect = uiToPixel.TransformRect(in uiRect);
				Rect uvRect = new Rect((uiPixelRect.X - (float)pixelRect.X) / (float)pixelRect.Width, (uiPixelRect.Y - (float)pixelRect.Y) / (float)pixelRect.Height, uiPixelRect.Width / (float)pixelRect.Width, uiPixelRect.Height / (float)pixelRect.Height);
				App.Graphics.Draw<BlurQuad>(new BlurQuad(uiRect, uvRect, sprite.UVRect));
			}
		}
		void _DrawSprite2(GuiSprite sprite, NineSliceFlags flags)
		{
			if ((nineSlice.Flags & flags) == flags)
			{
				App.Graphics.Draw<Quad>(new Quad(sprite.RectProvider.ScreenRect, sprite.UVRect));
			}
		}
		void _OnRender(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
		{
			if (Settings.FancyUIEffects)
			{
				_OnRenderBlur(gfx, pixelRect, uiScreenRect, colorScale);
			}
			else
			{
				_OnRenderFallback(gfx, pixelRect, uiScreenRect, colorScale);
			}
		}
		void _OnRenderBlur(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
		{
			Matrix uiToPixel = Matrix.ProjectionOrthographic(App.Graphics).Invert() * App.Graphics.Transform;
			pixelRect = (IntRect)ILSpyHelper_AsRefReadOnly(uiToPixel.TransformRect(nineSlice.Bleed.ExtendRect(uiScreenRect)).Inflate(1f));
			pixelRect = pixelRect.FindIntersection(new IntRect(in IntVector2.Zero, App.Window.Size)) ?? IntRect.Zero;
			if (pixelRect.Width > 0 && pixelRect.Height > 0)
			{
				RenderTarget rt = RenderTargetCache.Alloc(pixelRect.Size, depthStencil: false, 1, TextureSampleMode.Linear);
				App.Graphics.SetToMaterial(rt);
				App.Graphics.Shader = Instance.BlurShader;
				App.Graphics.SetVector2(ShaderConstantIDs.TextureSize, rt.ActualSize);
				App.Graphics.SetTexture(ShaderConstantIDs.Mask, nineSlice.CenterSprite.Texture);
				for (int i = 0; i < Instance.BlurPasses * 2; i++)
				{
					if (App.Graphics.RenderTarget == null)
					{
						App.Graphics.CopyBackBufferTo(rt, pixelRect, IntVector2.Zero);
					}
					else
					{
						App.Graphics.RenderTarget.CopyTo(rt, pixelRect, IntVector2.Zero);
					}
					Vector2 direction = (((i & 1) == 0) ? new Vector2(1f, 0f) : new Vector2(0f, 1f));
					direction *= colorScale.A;
					App.Graphics.SetVector2(ShaderConstantIDs.BlurDirection, direction);
					_DrawSprite(nineSlice.TopLeftSprite, NineSliceFlags.Left | NineSliceFlags.Top, in uiToPixel, in pixelRect);
					_DrawSprite(nineSlice.TopSprite, NineSliceFlags.Top, in uiToPixel, in pixelRect);
					_DrawSprite(nineSlice.TopRightSprite, NineSliceFlags.Top | NineSliceFlags.Right, in uiToPixel, in pixelRect);
					_DrawSprite(nineSlice.LeftSprite, NineSliceFlags.Left, in uiToPixel, in pixelRect);
					_DrawSprite(nineSlice.CenterSprite, NineSliceFlags.Center, in uiToPixel, in pixelRect);
					_DrawSprite(nineSlice.RightSprite, NineSliceFlags.Right, in uiToPixel, in pixelRect);
					_DrawSprite(nineSlice.BottomLeftSprite, NineSliceFlags.Left | NineSliceFlags.Bottom, in uiToPixel, in pixelRect);
					_DrawSprite(nineSlice.BottomSprite, NineSliceFlags.Bottom, in uiToPixel, in pixelRect);
					_DrawSprite(nineSlice.BottomRightSprite, NineSliceFlags.Right | NineSliceFlags.Bottom, in uiToPixel, in pixelRect);
				}
				App.Graphics.Texture = null;
				RenderTargetCache.Release(rt);
			}
			static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
			{
				//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
				return ref temp;
			}
		}
		void _OnRenderFallback(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
		{
			App.Graphics.SetToMaterial(Instance.BlurFallbackMaterial);
			App.Graphics.Texture = nineSlice.CenterSprite.Texture;
			_DrawSprite2(nineSlice.TopLeftSprite, NineSliceFlags.Left | NineSliceFlags.Top);
			_DrawSprite2(nineSlice.TopSprite, NineSliceFlags.Top);
			_DrawSprite2(nineSlice.TopRightSprite, NineSliceFlags.Top | NineSliceFlags.Right);
			_DrawSprite2(nineSlice.LeftSprite, NineSliceFlags.Left);
			_DrawSprite2(nineSlice.CenterSprite, NineSliceFlags.Center);
			_DrawSprite2(nineSlice.RightSprite, NineSliceFlags.Right);
			_DrawSprite2(nineSlice.BottomLeftSprite, NineSliceFlags.Left | NineSliceFlags.Bottom);
			_DrawSprite2(nineSlice.BottomSprite, NineSliceFlags.Bottom);
			_DrawSprite2(nineSlice.BottomRightSprite, NineSliceFlags.Right | NineSliceFlags.Bottom);
		}
	}

	/// <summary>
	/// Reads a new WidgetRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private static WidgetRules ReadFrom(GenericSerialReader reader, ProgressTracker? pt)
	{
		InitializeDefaults();
		MemberInfo[] members = typeof(WidgetRules).GetMembers();
		foreach (MemberInfo member in members)
		{
			Type type = (member as FieldInfo)?.FieldType ?? (member as PropertyInfo)?.PropertyType;
			if (type == null || type.IsGenericTypeDefinition || (!type.IsSubclassOf(typeof(Widget)) && !type.IsSubclassOf(typeof(GuiRoot))))
			{
				continue;
			}
			PropertyInfo[] properties = type.GetProperties(BindingFlags.Static | BindingFlags.Public);
			foreach (PropertyInfo pi in properties)
			{
				if (pi.Name.StartsWith("Default", StringComparison.Ordinal) && (pi.PropertyType.IsSubclassOf(typeof(Widget)) || pi.PropertyType.IsSubclassOf(typeof(GuiRoot))))
				{
					pi.GetValue(null);
				}
			}
		}
		WidgetRules wr = new WidgetRules();
		reader.ReadContent(wr, ReadFlags.None, pt);
		wr.InitializeCustom();
		return wr;
	}

	/// <summary>
	/// Initializes widget defaults.
	/// </summary>
	private static void InitializeDefaults()
	{
		if (Steam.IsSteamDeck)
		{
			TextEditField.DefaultSingleLine.Triggers.Add(WidgetFocusedTrigger.ForTextEditBox((TextEditField tef) =>
			{
				_OnTextEditFieldFocused(tef, multiline: false);
			}));
			TextEditField.DefaultMultiLine.Triggers.Add(WidgetFocusedTrigger.ForTextEditBox((TextEditField tef) =>
			{
				_OnTextEditFieldFocused(tef, multiline: true);
			}));
			TextEditField.DefaultMultiLineWrapped.Triggers.Add(WidgetFocusedTrigger.ForTextEditBox((TextEditField tef) =>
			{
				_OnTextEditFieldFocused(tef, multiline: true);
			}));
			TextEditField.DefaultSingleLinePassword.Triggers.Add(WidgetFocusedTrigger.ForTextEditBox((TextEditField tef) =>
			{
				_OnTextEditFieldFocused(tef, multiline: false);
			}));
		}
		Halfling.Gui.DynamicWidget.Default.Triggers.Add(WidgetInputStateTrigger.ForDynamicWidget(InputState.Highlighted, (DynamicWidget dw, InputState state) =>
		{
			if (Settings.UIAnimations && !(dw is ListItem { IsSelected: not false }))
			{
				SetShaderConstant(dw, ShaderConstantIDs.HighlightTime, App.Clock.Time);
			}
		}, InputState.Normal));
		Halfling.Gui.DynamicWidget.Default.Triggers.Add(WidgetInputStateTrigger.ForDynamicWidget(InputState.Normal, (DynamicWidget dw, InputState state) =>
		{
			if (Settings.UIAnimations && !(dw is ListItem { IsSelected: not false }))
			{
				SetShaderConstant(dw, ShaderConstantIDs.UnhighlightTime, App.Clock.Time);
			}
		}, InputState.Highlighted));
		Halfling.Gui.DynamicWidget.Default.Triggers.Add(WidgetInputStateTrigger.ForDynamicWidget(InputState.Normal | InputState.Highlighted, (DynamicWidget dw, InputState state) =>
		{
			if (Settings.UIAnimations)
			{
				SetShaderConstant(dw, ShaderConstantIDs.ClickTime, App.Clock.Time);
			}
		}, InputState.Pressed | InputState.HotkeyPressed));
		Halfling.Gui.ScrollBox.Default.VerticalScrollBar.RenderSettings.TransformAnchor = new Vector2(1f, 0f);
		Halfling.Gui.ScrollBox.Default.VerticalScrollBar.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(0f, 1f), () => 1f - weightFunc(), forceWidgetRendering: true));
			}
		})
		{
			InTime = 0.15f,
			OutTime = 0.15f,
			DontAnimateAtFull = true
		});
		Halfling.Gui.ScrollBox.Default.HorizontalScrollBar.RenderSettings.TransformAnchor = new Vector2(0f, 1f);
		Halfling.Gui.ScrollBox.Default.HorizontalScrollBar.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(1f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
			}
		})
		{
			InTime = 0.15f,
			OutTime = 0.15f,
			DontAnimateAtFull = true
		});
		Halfling.Gui.ToolTipLabel.Default.ToolTipDisplayController.Delay = 0.5f;
		Halfling.Gui.ToolTipBox.Default.Triggers.Add(WidgetToolTipDisplayedTrigger.ForToolTipBox((ToolTipBox toolTip) =>
		{
			if (Settings.UIAnimations)
			{
				toolTip.Animator.TweenColorFrom(Color.TransparentWhite, 0.25f);
			}
		}));
		Halfling.Gui.ToolTipBox.Default.Triggers.Add(WidgetToolTipClearedTrigger.ForToolTipBox((ToolTipBox toolTip) =>
		{
			if (Settings.UIAnimations)
			{
				toolTip.Animator.TweenColorTo(Color.TransparentWhite, 0.25f, null, forceWidgetRendering: true);
			}
		}));
		Halfling.Gui.ToolTipBox.Default.ScrollBinding = Inputs.Design.ScrollTooltip;
		Halfling.Gui.ToolTipBox.Default.ScrollBindingTextProvider = Strings.KeyStringFmt("BuildBox/ScrollTooltip", Inputs.Design.ScrollTooltip);
		Halfling.Gui.ToolTipBox.Default.VerticalScrollBar.Triggers.Clear();
		Halfling.Gui.MenuCategory.Default.MenuBox.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(0.5f, 0.5f), () => 1f - weightFunc(), forceWidgetRendering: true));
			}
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		Halfling.Gui.MenuCategory.Default.MenuBox.Triggers.Add(new WidgetScreenRectChangedTrigger((Widget w, RectEventArgs ea) =>
		{
			if (Settings.UIAnimations)
			{
				w.RenderSettings.TransformAnchor = w.AutoSize.Anchor;
			}
		}));
		Halfling.Gui.ContextMenu.Default.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(0.5f, 0.5f), () => 1f - weightFunc(), forceWidgetRendering: true));
			}
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		Halfling.Gui.ContextMenu.Default.Triggers.Add(new WidgetScreenRectChangedTrigger((Widget w, RectEventArgs ea) =>
		{
			if (Settings.UIAnimations)
			{
				w.RenderSettings.TransformAnchor = w.AutoSize.Anchor;
			}
		}));
		Halfling.Gui.DropButton.Default.Triggers.Add(new WidgetFocusedTweenTrigger((Widget w) => ((DropButton)w).FocusController, (Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				Widget dropTarget = ((DropButton)widget).DropTargetController.DropTarget;
				if (dropTarget != null)
				{
					dropTarget.RenderSettings.TransformAnchor = dropTarget.AutoSize.Anchor;
					dropTarget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
					dropTarget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(1f, 0.5f), () => 1f - weightFunc(), forceWidgetRendering: true));
				}
			}
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f
		});
		Halfling.Gui.TabBox.DefaultPageBox.Triggers.Add(new WidgetSelfDeactivatedTrigger((Widget widget) =>
		{
			if (Settings.UIAnimations)
			{
				ScrollBox scrollBox = (ScrollBox)widget;
				WidgetLayoutChildren<ScrollBox> key = (WidgetLayoutChildren<ScrollBox>)scrollBox.Parent;
				s_prevActiveTabs.AddOrUpdate(key, new WeakReference<ScrollBox>(scrollBox));
				scrollBox.Animator.TweenColorTo(Color.TransparentWhite, 0.1f, null, forceWidgetRendering: true);
			}
		}));
		Halfling.Gui.TabBox.DefaultPageBox.Triggers.Add(new WidgetSelfActivatedTrigger((Widget widget) =>
		{
			if (Settings.UIAnimations)
			{
				ScrollBox scrollBox = (ScrollBox)widget;
				WidgetLayoutChildren<ScrollBox> widgetLayoutChildren = (WidgetLayoutChildren<ScrollBox>)scrollBox.Parent;
				if (s_prevActiveTabs.TryGetValue(widgetLayoutChildren, out WeakReference<ScrollBox> value) && value.TryGetTarget(out var target))
				{
					int num = widgetLayoutChildren.IndexOf(target);
					int num2 = widgetLayoutChildren.IndexOf(scrollBox);
					int num3 = Mathx.Sign(num2 - num);
					target.Animator.TweenOffsetTo(new Vector2(-50 * num3, 0f), 0.1f);
					scrollBox.Animator.TweenColorFrom(Color.TransparentWhite, 0.1f);
					scrollBox.Animator.TweenOffsetFrom(new Vector2(50 * num3, 0f), 0.1f);
					s_prevActiveTabs.Remove(widgetLayoutChildren);
				}
			}
		}));
		Halfling.Gui.ContextMenu.Default.FocusController.MouseButton = new MultiInputButton(App.Input, ButtonCombineMode.Any, Inputs.General.UIClick, Inputs.General.UIAltClick);
		Halfling.Gui.Dialogs.ZeroButtonDialog.Default.MessageLabel.TextRenderer.XmlFormatting = true;
		Halfling.Gui.Dialogs.OneButtonDialog.Default.Button.TextProvider = Strings.KeyString("Misc/Okay");
		Halfling.Gui.Dialogs.OneButtonDialog.Default.Button.Hotkey = Inputs.General.Confirm;
		Halfling.Gui.Dialogs.TwoButtonDialog.Default.Option1Button.TextProvider = Strings.KeyString("Misc/Okay");
		Halfling.Gui.Dialogs.TwoButtonDialog.Default.Option2Button.TextProvider = Strings.KeyString("Misc/Cancel");
		Halfling.Gui.Dialogs.TwoButtonDialog.Default.Option1Button.Hotkey = Inputs.General.Confirm;
		Halfling.Gui.Dialogs.TwoButtonDialog.Default.Option2Button.Hotkey = Inputs.General.Cancel;
		Halfling.Gui.Dialogs.ThreeButtonDialog.Default.Option1Button.TextProvider = Strings.KeyString("Misc/Yes");
		Halfling.Gui.Dialogs.ThreeButtonDialog.Default.Option2Button.TextProvider = Strings.KeyString("Misc/No");
		Halfling.Gui.Dialogs.ThreeButtonDialog.Default.Option3Button.TextProvider = Strings.KeyString("Misc/Cancel");
		Halfling.Gui.Dialogs.ThreeButtonDialog.Default.Option3Button.Hotkey = Inputs.General.Cancel;
		Halfling.Gui.Dialogs.OneButtonTextEntryDialog.Default.Button.TextProvider = Strings.KeyString("Misc/Okay");
		Halfling.Gui.Dialogs.OneButtonTextEntryDialog.Default.Button.Hotkey = Inputs.General.Confirm;
		Halfling.Gui.Dialogs.TwoButtonTextEntryDialog.Default.Option1Button.TextProvider = Strings.KeyString("Misc/Okay");
		Halfling.Gui.Dialogs.TwoButtonTextEntryDialog.Default.Option2Button.TextProvider = Strings.KeyString("Misc/Cancel");
		Halfling.Gui.Dialogs.TwoButtonTextEntryDialog.Default.Option1Button.Hotkey = Inputs.General.Confirm;
		Halfling.Gui.Dialogs.TwoButtonTextEntryDialog.Default.Option2Button.Hotkey = Inputs.General.Cancel;
		AddDialogTweens(Halfling.Gui.Dialogs.ZeroButtonDialog.Default);
		AddDialogTweens(Halfling.Gui.Dialogs.OneButtonDialog.Default);
		AddDialogTweens(Halfling.Gui.Dialogs.TwoButtonDialog.Default);
		AddDialogTweens(Halfling.Gui.Dialogs.ThreeButtonDialog.Default);
		AddDialogTweens(Halfling.Gui.Dialogs.OneButtonTextEntryDialog.Default);
		AddDialogTweens(Halfling.Gui.Dialogs.TwoButtonTextEntryDialog.Default);
		AddDialogTweens(Halfling.Gui.Dialogs.ThreeButtonDialog.Default);
		AddDialogTweens(ExceptionDialog.Default);
		Halfling.Gui.Dialogs.ZeroButtonDialog.Default.OuterBox.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		Halfling.Gui.Dialogs.OneButtonDialog.Default.OuterBox.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		Halfling.Gui.Dialogs.TwoButtonDialog.Default.OuterBox.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		Halfling.Gui.Dialogs.ThreeButtonDialog.Default.OuterBox.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		Halfling.Gui.Dialogs.OneButtonTextEntryDialog.Default.OuterBox.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		Halfling.Gui.Dialogs.TwoButtonTextEntryDialog.Default.OuterBox.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		Halfling.Gui.Dialogs.ThreeButtonDialog.Default.OuterBox.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		ExceptionDialog.Default.OuterBox.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		Halfling.Gui.ToolTipBox.Default.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		Halfling.Gui.MenuCategory.Default.MenuBox.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		Halfling.Gui.ContextMenu.Default.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		Halfling.Gui.DropList.Default.ListBox.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			AddBlur((StaticWidget)args.DestWidget);
		};
		static void _OnTextEditFieldFocused(TextEditField tef, bool multiline)
		{
			IntRect r = (IntRect)ILSpyHelper_AsRefReadOnly(tef.Root.TransformToPixels(tef.ScreenRect));
			SteamUtils.ShowFloatingGamepadTextInput(multiline ? EFloatingGamepadTextInputMode.k_EFloatingGamepadTextInputModeModeMultipleLines : EFloatingGamepadTextInputMode.k_EFloatingGamepadTextInputModeModeSingleLine, r.X, r.Y, r.Width, r.Height);
			static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
			{
				//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
				return ref temp;
			}
		}
	}

	/// <summary>
	/// Sets a shader constant for the specified widget.
	/// </summary>
	private static void SetShaderConstant(DynamicWidget dw, ShaderConstantID id, float value)
	{
		dw.StateNormalNineSlice.TopLeftSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateNormalNineSlice.TopSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateNormalNineSlice.TopRightSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateNormalNineSlice.LeftSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateNormalNineSlice.CenterSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateNormalNineSlice.RightSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateNormalNineSlice.BottomLeftSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateNormalNineSlice.BottomSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateNormalNineSlice.BottomRightSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateHighlightedNineSlice.TopLeftSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateHighlightedNineSlice.TopSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateHighlightedNineSlice.TopRightSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateHighlightedNineSlice.LeftSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateHighlightedNineSlice.CenterSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateHighlightedNineSlice.RightSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateHighlightedNineSlice.BottomLeftSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateHighlightedNineSlice.BottomSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StateHighlightedNineSlice.BottomRightSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StatePressedNineSlice.TopLeftSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StatePressedNineSlice.TopSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StatePressedNineSlice.TopRightSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StatePressedNineSlice.LeftSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StatePressedNineSlice.CenterSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StatePressedNineSlice.RightSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StatePressedNineSlice.BottomLeftSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StatePressedNineSlice.BottomSprite.GetShaderConstants().FloatConstants[id] = value;
		dw.StatePressedNineSlice.BottomRightSprite.GetShaderConstants().FloatConstants[id] = value;
		if (dw is ListItem li)
		{
			li.SelectedNineSlice.TopLeftSprite.GetShaderConstants().FloatConstants[id] = value;
			li.SelectedNineSlice.TopSprite.GetShaderConstants().FloatConstants[id] = value;
			li.SelectedNineSlice.TopRightSprite.GetShaderConstants().FloatConstants[id] = value;
			li.SelectedNineSlice.LeftSprite.GetShaderConstants().FloatConstants[id] = value;
			li.SelectedNineSlice.CenterSprite.GetShaderConstants().FloatConstants[id] = value;
			li.SelectedNineSlice.RightSprite.GetShaderConstants().FloatConstants[id] = value;
			li.SelectedNineSlice.BottomLeftSprite.GetShaderConstants().FloatConstants[id] = value;
			li.SelectedNineSlice.BottomSprite.GetShaderConstants().FloatConstants[id] = value;
			li.SelectedNineSlice.BottomRightSprite.GetShaderConstants().FloatConstants[id] = value;
		}
		if (dw is ToggledImageButton tib)
		{
			tib.StateHighlightedSelectedNineSlice.TopLeftSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StateHighlightedSelectedNineSlice.TopSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StateHighlightedSelectedNineSlice.TopRightSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StateHighlightedSelectedNineSlice.LeftSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StateHighlightedSelectedNineSlice.CenterSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StateHighlightedSelectedNineSlice.RightSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StateHighlightedSelectedNineSlice.BottomLeftSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StateHighlightedSelectedNineSlice.BottomSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StateHighlightedSelectedNineSlice.BottomRightSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StatePressedSelectedNineSlice.TopLeftSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StatePressedSelectedNineSlice.TopSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StatePressedSelectedNineSlice.TopRightSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StatePressedSelectedNineSlice.LeftSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StatePressedSelectedNineSlice.CenterSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StatePressedSelectedNineSlice.RightSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StatePressedSelectedNineSlice.BottomLeftSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StatePressedSelectedNineSlice.BottomSprite.GetShaderConstants().FloatConstants[id] = value;
			tib.StatePressedSelectedNineSlice.BottomRightSprite.GetShaderConstants().FloatConstants[id] = value;
		}
	}

	/// <summary>
	/// Initializes custom widget after they've been loaded from data.
	/// </summary>
	private void InitializeCustom()
	{
		QuickWindowBox.Default.CopySettingsFrom(WindowBox);
		CategoryBox.RenderSettings.TransformAnchor = new Vector2(0f, 0f);
		CategoryBox.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				IWidgetParent? parent = widget.Parent;
				if (parent != null && parent.WidgetStatus.IsActive)
				{
					widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
					widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(1f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
				}
			}
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		VerticalTabPageBox.Triggers.Clear();
		VerticalTabPageBox.Triggers.Add(new WidgetSelfDeactivatedTrigger((Widget widget) =>
		{
			if (Settings.UIAnimations)
			{
				ScrollBox scrollBox = (ScrollBox)widget;
				WidgetLayoutChildren<ScrollBox> key = (WidgetLayoutChildren<ScrollBox>)scrollBox.Parent;
				s_prevActiveTabs.AddOrUpdate(key, new WeakReference<ScrollBox>(scrollBox));
				scrollBox.Animator.TweenColorTo(Color.TransparentWhite, 0.1f, null, forceWidgetRendering: true);
			}
		}));
		VerticalTabPageBox.Triggers.Add(new WidgetSelfActivatedTrigger((Widget widget) =>
		{
			if (Settings.UIAnimations)
			{
				ScrollBox scrollBox = (ScrollBox)widget;
				WidgetLayoutChildren<ScrollBox> widgetLayoutChildren = (WidgetLayoutChildren<ScrollBox>)scrollBox.Parent;
				if (s_prevActiveTabs.TryGetValue(widgetLayoutChildren, out WeakReference<ScrollBox> value) && value.TryGetTarget(out var target))
				{
					int num = widgetLayoutChildren.IndexOf(target);
					int num2 = widgetLayoutChildren.IndexOf(scrollBox);
					int num3 = Mathx.Sign(num2 - num);
					target.Animator.TweenOffsetTo(new Vector2(0f, -50 * num3), 0.1f);
					scrollBox.Animator.TweenColorFrom(Color.TransparentWhite, 0.1f);
					scrollBox.Animator.TweenOffsetFrom(new Vector2(0f, 50 * num3), 0.1f);
					s_prevActiveTabs.Remove(widgetLayoutChildren);
				}
			}
		}));
	}
}
