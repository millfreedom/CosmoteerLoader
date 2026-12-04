using System;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Input;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to pick a color by selecting desired hue, saturation, and value values.
/// </summary>
internal class ColorPicker : StaticWidget, IDisposable
{
	/// <summary>
	/// Assists with synchronizing color edit fields.
	/// </summary>
	private class EditFieldSyncer
	{
		public Action? SyncColor;
	}

	private static Color? s_copiedColor;

	private Texture? _hueTex;

	private readonly CircleRenderer _hueCircle;

	private readonly CircleRenderer _selectionCircle;

	private Color _initColor;

	/// <summary>
	/// Gets the GameRoot that owns this ColorPicker.
	/// </summary>
	public GameRoot? Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot? Sim => Game?.Sim;

	/// <summary>
	/// Gets or sets the current hue selection as a value in the range of [0,360).
	/// </summary>
	public float Hue
	{
		get;
		set
		{
			if (value < 0f || value >= 360f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets the current saturation selection as a value in the range of [0,1].
	/// </summary>
	public float Saturation
	{
		get;
		set
		{
			if (value < 0f || value > 1f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets the current value selection as a value in the range of [0,1].
	/// </summary>
	public float Value
	{
		get;
		set
		{
			if (value < 0f || value > 1f)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets the current color as selected by the user.
	/// </summary>
	public Color Color
	{
		get
		{
			return Color.FromHSV(Hue, Saturation, Value);
		}
		set
		{
			if (!value.Equals(Color))
			{
				value.ToHSV(out var h, out var s, out var v);
				Hue = Mathx.Clamp(h, HueRange);
				Saturation = Mathx.Clamp(s, SaturationRange);
				Value = Mathx.Clamp(v, ValueRange);
			}
		}
	}

	/// <summary>
	/// Gets or sets the range of Hue that the user can pick.
	/// </summary>
	public Range<float> HueRange
	{
		get;
		set
		{
			field = value;
			_hueTex?.Dispose();
			_hueTex = null;
			_hueCircle.Texture = null;
		}
	} = new Range<float>(0f, Mathx.BitDecrement(360f));

	/// <summary>
	/// Gets or sets the range of Saturation that the user can pick.
	/// </summary>
	public Range<float> SaturationRange { get; set; } = new Range<float>(0f, 1f);

	/// <summary>
	/// Gets or sets the range of Value that the user can pick.
	/// </summary>
	public Range<float> ValueRange { get; set; } = new Range<float>(0f, 1f);

	/// <summary>
	/// Gets the options menu that provides additional color options when clicked.
	/// </summary>
	public MenuCategory OptionsMenu { get; }

	/// <summary>
	/// Invoked when the user has started changing the color.
	/// </summary>
	public event EventHandler<ColorEventArgs>? ColorChangeStarted;

	/// <summary>
	/// Invoked every time the color has been tweaked by the user, even if they haven't committed to a color yet.
	/// Setting the various properties will not invoke this event.
	/// </summary>
	public event EventHandler<ColorEventArgs>? ColorChanged;

	/// <summary>
	/// Invoked when the user has released the mouse button to commit a color change.
	/// </summary>
	public event EventHandler<ColorEventArgs>? ColorChangeCommitted;

	/// <summary>
	/// Creates a new ColorPicker.
	/// </summary>
	public ColorPicker(GameRoot? game, Color c)
	{
		Game = game;
		_hueCircle = new CircleRenderer(null, 18f, 0f, 128);
		_hueCircle.Arc = new Arc(Direction.Up, Angle.ThreeSixty);
		_selectionCircle = new CircleRenderer(null, 3f, 6f, 16);
		_selectionCircle.VertexColor = Color.White;
		Color = c;
		Components.Add(new WidgetDelegatedRenderer(OnRender, NineSlice));
		OptionsMenu = new MenuCategory(WidgetRules.Instance.HamburgerFlatButtonDown);
		OptionsMenu.AnchorRect = AnchorPresets.TopRight;
		OptionsMenu.Location = new Vector2(-24f, 0f);
		OptionsMenu.Size = new Vector2(24f, 24f);
		Components.Add(new WidgetSingleChild<MenuCategory>(NineSlice, OptionsMenu));
		OptionsMenu.AddItem(Strings.KeyString("ColorPicker/Copy"), null, delegate
		{
			s_copiedColor = Color;
		});
		MenuItem pasteColor = OptionsMenu.AddItem(Strings.KeyString("ColorPicker/Paste"), null, delegate
		{
			if (s_copiedColor.HasValue)
			{
				ColorEventArgs e = new ColorEventArgs(Color, s_copiedColor.Value);
				Color = s_copiedColor.Value;
				ColorChangeStarted?.Invoke(this, e);
				ColorChanged?.Invoke(this, e);
				ColorChangeCommitted?.Invoke(this, e);
			}
		});
		OptionsMenu.DropTargetController.TargetShown += delegate
		{
			pasteColor.SelfInputActive = s_copiedColor.HasValue;
		};
		OptionsMenu.AddSeparator();
		MenuSubCategory rgbCategory = OptionsMenu.AddSubCategory(Strings.KeyString("ColorPicker/Rgb"));
		rgbCategory.MenuBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
		EditFieldSyncer rgbSyncer = new EditFieldSyncer();
		rgbCategory.MenuBox.AddChild(CreateEditField(_ToRString, _FromRString, 50f, CharFilters.UnsignedInteger, 3, rgbSyncer));
		rgbCategory.MenuBox.AddChild(CreateEditField(_ToGString, _FromGString, 50f, CharFilters.UnsignedInteger, 3, rgbSyncer));
		rgbCategory.MenuBox.AddChild(CreateEditField(_ToBString, _FromBString, 50f, CharFilters.UnsignedInteger, 3, rgbSyncer));
		IntColor rgbColor = default;
		rgbSyncer.SyncColor = (Action)Delegate.Combine(rgbSyncer.SyncColor, (Action)(() =>
		{
			Color = rgbColor;
		}));
		MenuSubCategory hsvCategory = OptionsMenu.AddSubCategory(Strings.KeyString("ColorPicker/Hsv"));
		hsvCategory.MenuBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
		hsvCategory.MenuBox.AddChild(CreateEditField(_ToHString, _FromHString, 50f, CharFilters.UnsignedInteger, 3));
		hsvCategory.MenuBox.AddChild(CreateEditField(_ToSString, _FromSString, 50f, CharFilters.UnsignedInteger, 3));
		hsvCategory.MenuBox.AddChild(CreateEditField(_ToVString, _FromVString, 50f, CharFilters.UnsignedInteger, 3));
		MenuSubCategory hexCategory = OptionsMenu.AddSubCategory(Strings.KeyString("ColorPicker/Hex"));
		hexCategory.MenuBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
		hexCategory.MenuBox.AddChild(CreateEditField(_ToHexString, _FromHexString, 150f, CharFilters.Hexadecimal, 6));
		RegisterMouseButtonPressed(Inputs.General.UIClick, OnMousePressed);
		void _FromBString(string str)
		{
			byte.TryParse(str, out rgbColor.B);
		}
		void _FromGString(string str)
		{
			byte.TryParse(str, out rgbColor.G);
		}
		void _FromHString(string str)
		{
			float.TryParse(str, out var h);
			Hue = Mathx.Wrap(h, HueRange);
		}
		void _FromHexString(string str)
		{
			str += new string('0', 6 - str.Length);
			Color = Color.FromHex(str + "FF");
		}
		void _FromRString(string str)
		{
			byte.TryParse(str, out rgbColor.R);
		}
		void _FromSString(string str)
		{
			float.TryParse(str, out var s);
			Saturation = Mathx.Clamp(s / 100f, SaturationRange);
		}
		void _FromVString(string str)
		{
			float.TryParse(str, out var v);
			Value = Mathx.Clamp(v / 100f, ValueRange);
		}
		string _ToBString()
		{
			return ((IntColor)Color).B.ToString();
		}
		string _ToGString()
		{
			return ((IntColor)Color).G.ToString();
		}
		string _ToHString()
		{
			return Hue.ToString("0");
		}
		string _ToHexString()
		{
			return ((IntColor)Color).ToHex().Substring(0, 6);
		}
		string _ToRString()
		{
			return ((IntColor)Color).R.ToString();
		}
		string _ToSString()
		{
			return (Saturation * 100f).ToString("0");
		}
		string _ToVString()
		{
			return (Value * 100f).ToString("0");
		}
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this ColorPicker.
	/// </summary>
	public void Dispose()
	{
		_hueTex?.Dispose();
		_hueCircle.Dispose();
		_selectionCircle.Dispose();
	}

	/// <summary>
	/// Creates an edit field that edits the color.
	/// </summary>
	private TextEditField CreateEditField(Func<string> toString, Action<string> fromString, float width, CharFilter charFilter, int maxLength, EditFieldSyncer? syncer = null)
	{
		TextEditField field = new TextEditField(TextEditField.Style.SingleLine);
		field.Width = width;
		field.TextEditController.CharFilter = charFilter;
		field.MaxTextLength = maxLength;
		field.BlockOtherInputWhileFocused = true;
		Color initColor = default;
		field.Activated += delegate
		{
			field.Text = toString();
			initColor = Color;
		};
		field.FocusController.Focused += delegate
		{
			initColor = Color;
			ColorChangeStarted?.Invoke(this, new ColorEventArgs(initColor, initColor));
		};
		field.TextChanged += delegate
		{
			if (field.FocusController.IsFocused)
			{
				if (syncer != null)
				{
					syncer.SyncColor?.Invoke();
				}
				else
				{
					fromString(field.Text);
				}
				ColorChanged?.Invoke(this, new ColorEventArgs(initColor, Color));
			}
		};
		if (syncer != null)
		{
			EditFieldSyncer? editFieldSyncer = syncer;
			editFieldSyncer.SyncColor = (Action)Delegate.Combine(editFieldSyncer.SyncColor, (Action)(() =>
			{
				fromString(field.Text);
			}));
		}
		field.FocusController.Defocused += delegate
		{
			ColorChangeCommitted?.Invoke(this, new ColorEventArgs(initColor, Color));
		};
		field.BeforeInputWhileFocused(delegate
		{
			IInputFilter inputFilter = App.Input.InputFilter;
			App.Input.InputFilter = null;
			bool wasPressed = Inputs.General.Confirm.WasPressed;
			App.Input.InputFilter = inputFilter;
			if (wasPressed)
			{
				field.FocusController.RelinquishFocus();
			}
		});
		return field;
	}

	/// <summary>
	/// Called when the color picker is being rendered.
	/// </summary>
	private void OnRender(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		RefreshHueTex();
		GetHueCircle(out var center, out var innerRadius, out var outerRadius);
		_hueCircle.InnerRadius = innerRadius;
		_hueCircle.Draw(gfx, center, colorScale);
		float selectionRadius = (innerRadius + outerRadius) / 2f;
		float t = Mathx.InverseLerp(HueRange, Hue);
		Direction selectionDir = Direction.Up + t * ((float)Math.PI * 2f);
		Vector2 selectionLoc = center + Vector2.FromAngle(selectionDir) * selectionRadius;
		_selectionCircle.Draw(gfx, selectionLoc, colorScale);
		Rect rect = GetSatValueRect();
		Quad q = new Quad(rect);
		q.V1.Color = Color.FromHSV(Hue, SaturationRange.Min, ValueRange.Max) * colorScale;
		q.V2.Color = Color.FromHSV(Hue, SaturationRange.Max, ValueRange.Max) * colorScale;
		q.V3.Color = Color.FromHSV(Hue, SaturationRange.Min, ValueRange.Min) * colorScale;
		q.V4.Color = Color.FromHSV(Hue, SaturationRange.Max, ValueRange.Min) * colorScale;
		gfx.SetToMaterial(null);
		gfx.Draw(in q);
		float selX = Mathx.Lerp(rect.Left, rect.Right, Mathx.InverseLerp(SaturationRange.Min, SaturationRange.Max, Saturation));
		float selY = Mathx.Lerp(rect.Bottom, rect.Top, Mathx.InverseLerp(ValueRange.Min, ValueRange.Max, Value));
		_selectionCircle.Draw(gfx, new Vector2(selX, selY), colorScale);
	}

	/// <summary>
	/// Called when the mouse button is pressed while over this widget.
	/// </summary>
	private void OnMousePressed(object? sender, InputButtonEventArgs e)
	{
		if (!OptionsMenu.ScreenRect.Contains(Root.UIMouseLocation))
		{
			_initColor = Color;
			if (ColorChangeStarted != null)
			{
				ColorEventArgs cea = new ColorEventArgs(_initColor, _initColor);
				ColorChangeStarted(this, cea);
				_initColor = cea.InitColor;
			}
			if (HueCircleContainsPoint(Root.UIMouseLocation))
			{
				AfterFrameInput += OnSelectingHue;
				Deactivated += OnSelectingHue;
			}
			else
			{
				AfterFrameInput += OnSelectingSatValue;
				Deactivated += OnSelectingSatValue;
			}
			if (Sim != null)
			{
				Sim.Camera.ViewController.DisablePanByMouse = true;
			}
		}
	}

	/// <summary>
	/// Called when the player is holding the left mouse button to select a hue.
	/// </summary>
	private void OnSelectingHue(object? sender, EventArgs e)
	{
		if (!Inputs.General.UIClick || !IsActive)
		{
			if (Sim != null)
			{
				Sim.Camera.ViewController.DisablePanByMouse = false;
			}
			ColorChangeCommitted?.Invoke(this, new ColorEventArgs(_initColor, Color));
			AfterFrameInput -= OnSelectingHue;
			Deactivated -= OnSelectingHue;
			return;
		}
		Color c = Color;
		GetHueCircle(out var center, out var _, out var _);
		float t = (float)Direction.Up.PositiveAngleTo(center.DirectionTo(Root.UIMouseLocation)) / ((float)Math.PI * 2f);
		Hue = Mathx.Lerp(HueRange, t);
		if (!Color.Equals(in c) && ColorChanged != null)
		{
			ColorEventArgs cea = new ColorEventArgs(_initColor, Color);
			ColorChanged(this, cea);
			_initColor = cea.InitColor;
		}
	}

	/// <summary>
	/// Called when the player is holding the left mouse button to select a saturation and value.
	/// </summary>
	private void OnSelectingSatValue(object? sender, EventArgs e)
	{
		if (!Inputs.General.UIClick || !IsActive)
		{
			if (Sim != null)
			{
				Sim.Camera.ViewController.DisablePanByMouse = false;
			}
			ColorChangeCommitted?.Invoke(this, new ColorEventArgs(_initColor, Color));
			AfterFrameInput -= OnSelectingSatValue;
			Deactivated -= OnSelectingSatValue;
			return;
		}
		Color c = Color;
		Rect r = GetSatValueRect();
		Saturation = Mathx.Lerp(SaturationRange.Min, SaturationRange.Max, Mathx.InverseLerp(r.Left, r.Right, Root.UIMouseLocation.X));
		Value = Mathx.Lerp(ValueRange.Min, ValueRange.Max, Mathx.InverseLerp(r.Bottom, r.Top, Root.UIMouseLocation.Y));
		if (!Color.Equals(in c) && ColorChanged != null)
		{
			ColorEventArgs cea = new ColorEventArgs(_initColor, Color);
			ColorChanged(this, cea);
			_initColor = cea.InitColor;
		}
	}

	/// <summary>
	/// Outputs the area covered by the hue circle in UI coordinates.
	/// </summary>
	private void GetHueCircle(out Vector2 center, out float innerRadius, out float outerRadius)
	{
		Rect uiScreenRect = NineSlice.InnerScreenRect;
		center = uiScreenRect.Center;
		outerRadius = Mathx.Min(uiScreenRect.Width, uiScreenRect.Height) / 2f;
		innerRadius = outerRadius - _hueCircle.Thickness;
	}

	/// <summary>
	/// Returns whether the hue circle contains the specified point.
	/// </summary>
	private bool HueCircleContainsPoint(Vector2 point)
	{
		GetHueCircle(out var center, out var innerRadius, out var _);
		float sqrDist = center.DistanceSquaredTo(in point);
		return sqrDist >= innerRadius.Squared();
	}

	/// <summary>
	/// Returns the rectangle covered by the saturation/value box in UI coordinates.
	/// </summary>
	private Rect GetSatValueRect()
	{
		GetHueCircle(out var center, out var innerRadius, out var _);
		float rectWidth = innerRadius / 1.5f * 2f;
		return Rect.CenteredOn(in center, new Vector2(rectWidth, rectWidth));
	}

	/// <summary>
	/// Ensures that the hue texture has been created.
	/// </summary>
	[MemberNotNull("_hueTex")]
	private void RefreshHueTex()
	{
		if (_hueTex != null)
		{
			return;
		}
		using (TextureData hueColors = new TextureData(256, 1))
		{
			for (int i = 0; i < 256; i++)
			{
				float t = (float)i / 256f;
				float hue = Mathx.Lerp(HueRange, t);
				hueColors[i, 0] = Color.FromHSV(hue, 1f, 1f).ToIntColor();
			}
			_hueTex = App.Graphics.Textures.Create(hueColors, TextureSampleMode.Linear, TextureUVMode.Wrap);
		}
		_hueCircle.CopyFrom(_hueTex);
	}
}
