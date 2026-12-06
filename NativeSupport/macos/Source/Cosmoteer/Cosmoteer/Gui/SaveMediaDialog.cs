using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Timing;
using KGySoft.Drawing.Imaging;

namespace Cosmoteer.Gui;

/// <summary>
/// Allows the player to save a screenshot or animated GIF.
/// </summary>
internal class SaveMediaDialog : DialogBase
{
	/// <summary>
	/// Specifies whether a still image or animated GIF should be saved.
	/// </summary>
	private enum Mode
	{
		Image,
		Gif
	}

	private const int CROP_EDGE = 4;

	private const int FRAME_TRIM_EDGE = 8;

	private const byte GIF_ALPHA_THRESHOLD = 64;

	private static int s_displayCount;

	private readonly Mode _mode;

	private readonly Texture[] _frames;

	private float _accumulatedFrames;

	private readonly WindowBox _window;

	private readonly Halfling.Gui.Image _img;

	private readonly WindowBox _cropBox;

	private readonly Halfling.Gui.Label _infoLbl;

	private readonly Halfling.Gui.ScrollBar _scale;

	private readonly Halfling.Gui.ScrollBar? _slider;

	private readonly WindowBox? _frameTrim;

	private readonly ToggledImageButton? _play;

	private IntVector2 _scaledSize;

	private int _framerate;

	private IntRect _cropRect;

	private Range<int> _trimRange;

	/// <summary>
	/// Gets whether there are any SaveMediaDialogs currently displayed.
	/// </summary>
	public static bool IsDisplayed => s_displayCount > 0;

	/// <summary>
	/// Creates a new SaveMediaDialog that saves the specified frames as a still image (1 frame) or animated GIF (&gt;=1 frames).
	/// </summary>
	private SaveMediaDialog(Mode mode, Texture[] frames, int framerate = 0)
	{
		SaveMediaDialog saveMediaDialog = this;
		_mode = mode;
		_frames = frames;
		_framerate = framerate;
		_scaledSize = frames[0].ActualSize;
		_cropRect = new IntRect(in IntVector2.Zero, in _scaledSize);
		_trimRange = new Range<int>(0, frames.Length);
		_window = new WindowBox();
		_window.Size = new IntVector2(800, 650);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		WindowBox window = _window;
		window.TitleTextProvider = mode switch
		{
			Mode.Image => (ITextProvider?)Strings.KeyString("SaveMedia/TitleImage"), 
			Mode.Gif => Strings.KeyString("SaveMedia/TitleGif"), 
			_ => throw new ArgumentOutOfRangeException("mode", mode, null), 
		};
		_window.CloseButton.Hotkey = Inputs.General.Cancel;
		_window.CloseButton.Clicked += OnCanceled;
		_window.AutoClose = false;
		AddChild(_window);
		_img = new Halfling.Gui.Image(frames[0]);
		_img.AnchorRect = AnchorPresets.Fill;
		_img.NineSlice.Flags = NineSliceFlags.Center;
		_img.NineSlice.CenterSprite.CopyFrom(new Sprite
		{
			VertexColor = Halfling.Graphics.Color.Black,
			Color = Halfling.Graphics.Color.Black
		});
		_img.Sprite.ScaleMode = SpriteScaleMode.ShrinkFitMaintainAspect;
		_img.Sprite.Padding = new Borders(50f);
		_window.AddChild(_img);
		OffsetRectProvider cropBoundsProvider = new OffsetRectProvider(_img.Sprite, -4f, -4f, 4f, 4f);
		cropBoundsProvider.ScreenRectChanged += OnCropBoundsChanged;
		_cropBox = new WindowBox();
		_cropBox.TitleBox.SelfActive = false;
		_cropBox.NineSlice.Flags = NineSliceFlags.Borders;
		_cropBox.NineSlice.CopyBordersFrom(new Sprite
		{
			VertexColor = Halfling.Graphics.Color.White,
			Color = Halfling.Graphics.Color.White
		});
		_cropBox.NineSlice.Borders = new Borders(4f);
		_cropBox.NineSlice.Bleed = Borders.Zero;
		_cropBox.NineSlice.ProvidedRectPadding = Borders.Zero;
		_cropBox.BoundsProvider = cropBoundsProvider;
		_cropBox.ResizeController.EdgedMoved += OnCropResized;
		_cropBox.ResizeController.MinSize = new Vector2(9f);
		_cropBox.TitleLabel.Components.Remove(_cropBox.DragController);
		Widget dragWidget = new Widget
		{
			AnchorRect = AnchorPresets.Fill
		};
		_cropBox.AddChild(dragWidget);
		dragWidget.Components.Add(_cropBox.DragController);
		_cropBox.Components.Insert(0, new WidgetDelegatedRenderer(OnDrawCrop, _window.Children.RectProvider));
		_cropBox.DragController.DragMoved += OnCropMoved;
		_cropBox.RaiseController.SelfActive = false;
		_cropBox.ScrollBarController.SelfActive = false;
		_window.AddChild(_cropBox);
		_infoLbl = new Halfling.Gui.Label();
		_infoLbl.Location = new Vector2(10f, 10f);
		_infoLbl.TextRenderer.HAlignment = HAlignment.Left;
		_infoLbl.TextRenderer.VAlignment = VAlignment.Top;
		_infoLbl.TextRenderer.OversizeMode = OversizeMode.None;
		_window.AddChild(_infoLbl);
		LayoutBox scaleBox = new LayoutBox();
		scaleBox.NineSlice.Flags = NineSliceFlags.None;
		scaleBox.AnchorRect = AnchorPresets.TopRight;
		scaleBox.Location = new Vector2(-10f, 10f);
		scaleBox.Height = 32f;
		scaleBox.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		scaleBox.AutoSize.Anchor = new Vector2(1f, 0f);
		scaleBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		_window.AddChild(scaleBox);
		Halfling.Gui.Label scaleLbl = new Halfling.Gui.Label();
		scaleLbl.TextProvider = Strings.KeyString("SaveMedia/Scale");
		scaleLbl.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		scaleBox.AddChild(scaleLbl);
		_scale = new Halfling.Gui.ScrollBar(WidgetRules.Instance.HorizontalSlider);
		_scale.Width = 150f;
		_scale.MinValue = 1f;
		_scale.MaxValue = 100f;
		_scale.Value = 100f;
		_scale.Interval = 1f;
		_scale.IncrementAmount = 1f;
		_scale.PageSize = 10f;
		_scale.ValueChanged += OnScaleChanged;
		scaleBox.AddChild(_scale);
		Halfling.Gui.Label scalePercLbl = new Halfling.Gui.Label();
		scalePercLbl.Text = " 100%";
		scalePercLbl.Width = 60f;
		scalePercLbl.TextRenderer.HAlignment = HAlignment.Left;
		scaleBox.AddChild(scalePercLbl);
		_scale.ValueChanged += delegate
		{
			scalePercLbl.Text = $" {saveMediaDialog._scale.Value}%";
		};
		if (_mode == Mode.Gif)
		{
			LayoutBox fpsBox = new LayoutBox();
			fpsBox.NineSlice.Flags = NineSliceFlags.None;
			fpsBox.AnchorRect = AnchorPresets.TopRight;
			fpsBox.Location = new Vector2(-10f, 52f);
			fpsBox.Height = 28f;
			fpsBox.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
			fpsBox.AutoSize.Anchor = new Vector2(1f, 0f);
			fpsBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
			_window.AddChild(fpsBox);
			Halfling.Gui.Label fps1Lbl = new Halfling.Gui.Label();
			fps1Lbl.TextProvider = Strings.KeyString("SaveMedia/Framerate1");
			fps1Lbl.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
			fpsBox.AddChild(fps1Lbl);
			TextEditField fps = new TextEditField(TextEditField.Style.SingleLine);
			fps.Width = 50f;
			fps.Text = _framerate.ToString();
			fps.TextEditController.CharFilter = CharFilters.UnsignedInteger;
			fpsBox.AddChild(fps);
			fps.TextChanged += delegate
			{
				int.TryParse(fps.Text, out var result);
				saveMediaDialog._framerate = Mathx.Clamp(result, 1, 100);
				saveMediaDialog.RefreshInfo();
			};
			fps.FocusController.Defocused += delegate
			{
				fps.Text = saveMediaDialog._framerate.ToString();
			};
			Halfling.Gui.Label fps2Lbl = new Halfling.Gui.Label();
			fps2Lbl.TextProvider = Strings.KeyString("SaveMedia/Framerate2");
			fps2Lbl.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
			fpsBox.AddChild(fps2Lbl);
			_slider = new Halfling.Gui.ScrollBar(Halfling.Gui.ScrollBar.Direction.Horizontal);
			_slider.AnchorRect = AnchorPresets.BottomStretch;
			_slider.Rect = Rect.FromEdges(100f, -48f, -146f, -20f);
			_slider.DecrementButton.SelfActive = false;
			_slider.IncrementButton.SelfActive = false;
			_slider.Paddle.CopySettingsFrom(WidgetRules.Instance.DynamicWidget);
			_slider.Paddle.RectController.PaddlePixelSize = 28f;
			_slider.MinValue = 0f;
			_slider.MaxValue = frames.Length - 1;
			_slider.Value = 0f;
			_slider.Interval = 1f;
			_slider.IncrementAmount = 1f;
			_slider.PageSize = 1f;
			_slider.ValueChanged += OnSliderChanged;
			_window.AddChild(_slider);
			_play = new ToggledImageButton(Halfling.Gui.ScrollBar.DefaultHorizontal.IncrementButton.ImageSprite);
			_play.AnchorRect = AnchorPresets.BottomRight;
			_play.Rect = Rect.FromEdges(-128f, -48f, -100f, -20f);
			_play.IsSelected = true;
			_play.SelectionController.EnableDeselect = true;
			_play.Hotkey = Inputs.Game.PauseToggle;
			_window.AddChild(_play);
			OffsetRectProvider timelineBoundsProvider = new OffsetRectProvider(_slider, -8f, 0f, 8f);
			timelineBoundsProvider.ScreenRectChanged += OnTimelineBoundsChanged;
			_frameTrim = new WindowBox();
			_frameTrim.TitleBox.SelfActive = false;
			_frameTrim.NineSlice.Flags = NineSliceFlags.Left | NineSliceFlags.Right;
			_frameTrim.NineSlice.CopyBordersFrom(new Sprite
			{
				VertexColor = Halfling.Graphics.Color.White,
				Color = Halfling.Graphics.Color.White
			});
			_frameTrim.NineSlice.Borders = new Borders(8f);
			_frameTrim.NineSlice.Bleed = Borders.Zero;
			_frameTrim.NineSlice.ProvidedRectPadding = Borders.Zero;
			_frameTrim.BoundsProvider = timelineBoundsProvider;
			_frameTrim.ResizeController.EdgedMoved += OnFrameTrimChanged;
			_frameTrim.ResizeController.MinSize = new Vector2(16f + _slider.Paddle.RectController.PaddlePixelSize);
			_frameTrim.ResizeController.AllowedEdges = Edges.Left | Edges.Right;
			_frameTrim.RaiseController.SelfActive = false;
			_frameTrim.ScrollBarController.SelfActive = false;
			_frameTrim.InputBlockMode = InputBlockMode.Auto;
			_frameTrim.ScrollWheelController.SelfActive = false;
			_window.AddChild(_frameTrim);
			BeforeFrameDraw += OnAnimate;
		}
		LayoutBox bottomBox = new LayoutBox();
		bottomBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.Height = 70f;
		bottomBox.NineSlice.Flags = NineSliceFlags.Top;
		bottomBox.DockedChildren.BorderPadding = new Borders(10f);
		bottomBox.Children.WidgetPadding = new Vector2(10f);
		bottomBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		_window.DockedChildren.Insert(0, bottomBox);
		ToolTipBox toolTipAbove = new ToolTipBox();
		toolTipAbove.TooltipLabel.ToolTipDisplayController.SourceCorner = Corner.TopLeft;
		toolTipAbove.TooltipLabel.ToolTipDisplayController.ToolTipCorner = Corner.BottomLeft;
		toolTipAbove.TooltipLabel.ToolTipDisplayController.PositionOffset = new Vector2(0f, -5f);
		AddDropTarget(toolTipAbove);
		bottomBox.ToolTipDisplay = toolTipAbove;
		Halfling.Gui.Button quickSaveBtn = new Halfling.Gui.Button(WidgetRules.Instance.OkayButton);
		quickSaveBtn.Width = 125f;
		quickSaveBtn.TextProvider = Strings.KeyString("SaveMedia/QuickSave");
		quickSaveBtn.ToolTips.TextProvider = Strings.KeyString("SaveMedia/QuickSaveTip");
		quickSaveBtn.Hotkey = Inputs.General.Confirm;
		quickSaveBtn.Clicked += OnQuickSaveClicked;
		bottomBox.AddChild(quickSaveBtn);
		bool networked = App.Director.States.OfType<GameRoot>().FirstOrDefault()?.NetManager.RequiresNetworkedInputs ?? false;
		Halfling.Gui.Button saveAsBtn = new Halfling.Gui.Button(WidgetRules.Instance.OkayButton);
		saveAsBtn.Width = 125f;
		saveAsBtn.TextProvider = Strings.KeyString("SaveMedia/SaveAs");
		saveAsBtn.ToolTips.TextProvider = Strings.KeyString("SaveMedia/SaveAsTip");
		saveAsBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("SaveMedia/MPNotAvailable");
		saveAsBtn.SelfInputActive = !networked;
		saveAsBtn.Clicked += OnSaveAsClicked;
		bottomBox.AddChild(saveAsBtn);
		if (_mode == Mode.Gif)
		{
			Halfling.Gui.Button calcBtn = new Halfling.Gui.Button();
			calcBtn.Width = 125f;
			calcBtn.TextProvider = Strings.KeyString("SaveMedia/CalculateSize");
			calcBtn.Clicked += OnCalculateSizeClicked;
			bottomBox.AddChild(calcBtn);
		}
		else if (_mode == Mode.Image)
		{
			Halfling.Gui.Button copyBtn = new Halfling.Gui.Button();
			copyBtn.Width = 125f;
			copyBtn.TextProvider = Strings.KeyString("SaveMedia/Copy");
			copyBtn.ToolTips.TextProvider = Strings.KeyString("SaveMedia/CopyTip");
			copyBtn.Hotkey = App.Keyboard.CreateHotkey(ViKey.PlatformCmdCtrl, ViKey.C);
			copyBtn.Clicked += OnCopyClicked;
			bottomBox.AddChild(copyBtn);
		}
		Halfling.Gui.Button cancelBtn = new Halfling.Gui.Button();
		cancelBtn.Width = 125f;
		cancelBtn.DockMode = DockMode.Right;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Clicked += OnCanceled;
		bottomBox.DockedChildren.Add(cancelBtn);
		RefreshInfo();
		RootWidget.RenderingDeactivated += OnRenderingDeactivated;
		WidgetRules.AddDialogTweens(this, _window);
		WidgetRules.AddBlur(_window);
	}

	/// <summary>
	/// Shows a SaveMediaDialog that saves the specified image.
	/// </summary>
	public static void SaveImage(Texture tex)
	{
		if (tex == null)
		{
			throw new ArgumentNullException("tex");
		}
		App.Director.PushState(new SaveMediaDialog(Mode.Image, new Texture[1] { tex }, 1));
	}

	/// <summary>
	/// Shows a SaveMediaDialog that saves the specified image.
	/// </summary>
	public static void SaveImage(TextureData td)
	{
		if (td == null)
		{
			throw new ArgumentNullException("td");
		}
		SaveImage(App.Graphics.Textures.Create(td, TextureSampleMode.Linear, TextureUVMode.Clamp, TextureUVMode.Clamp, PerformanceMode.Static));
	}

	/// <summary>
	/// Shows a SaveMediaDialog that saves the specified frames as an animated GIF.
	/// </summary>
	public static void SaveGif(Texture[] frames, int framerate)
	{
		if (frames == null)
		{
			throw new ArgumentNullException("frames");
		}
		if (frames.Length == 0)
		{
			throw new ArgumentException("Value cannot be an empty collection.", "frames");
		}
		App.Director.PushState(new SaveMediaDialog(Mode.Gif, frames, framerate));
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		_window.Location = RootWidget.ScreenRect.Center - _window.Size / 2f;
		s_displayCount++;
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		s_displayCount--;
	}

	/// <summary>
	/// Called after rendering has been deactivated.
	/// </summary>
	private void OnRenderingDeactivated(object? sender, EventArgs e)
	{
		Texture[] frames = _frames;
		foreach (Texture frame in frames)
		{
			frame.Dispose();
		}
	}

	/// <summary>
	/// Called when the player clicks to save the media without picking a filename or folder first.
	/// </summary>
	private void OnQuickSaveClicked(object? sender, EventArgs e)
	{
		switch (_mode)
		{
		case Mode.Image:
		{
			string ext = Settings.DefaultScreenshotFormat switch
			{
				ImageFileFormat.Jpeg => "jpeg", 
				ImageFileFormat.Png => "png", 
				ImageFileFormat.Bmp => "bmp", 
				_ => throw new ArgumentOutOfRangeException(), 
			};
			string filename2 = $"{DateTime.Now:yyyy-MM-dd HH_mm_ss}.{ext}";
			AbsolutePath filepath2 = new AbsolutePath(Paths.ScreenshotsFolder, filename2);
			SaveAsImage(filepath2, Settings.DefaultScreenshotFormat);
			break;
		}
		case Mode.Gif:
		{
			string filename = $"{DateTime.Now:yyyy-MM-dd HH_mm_ss}.gif";
			AbsolutePath filepath = new AbsolutePath(Paths.GifsFolder, filename);
			SaveAsGif(filepath);
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Called when the player clicks to save the media with a filename and folder of their choosing.
	/// </summary>
	private void OnSaveAsClicked(object? sender, EventArgs e)
	{
		switch (_mode)
		{
		case Mode.Image:
		{
			int defaultFilter = Settings.DefaultScreenshotFormat switch
			{
				ImageFileFormat.Jpeg => 1, 
				ImageFileFormat.Png => 2, 
				ImageFileFormat.Bmp => 3, 
				_ => throw new ArgumentOutOfRangeException(), 
			};
			if (DesktopFileDialog.Save("JPEG (*.jpg;*.jpeg)|*.jpg;*.jpeg|PNG (*.png)|*.png|BMP (*.bmp)|*.bmp",
				filterIndex: defaultFilter) is { } selection)
			{
				ImageFileFormat format = selection.FilterIndex switch
				{
					1 => ImageFileFormat.Jpeg, 
					2 => ImageFileFormat.Png, 
					3 => ImageFileFormat.Bmp, 
					_ => throw new ArgumentOutOfRangeException(), 
				};
				SaveAsImage(new AbsolutePath(selection.Filename), format);
			}
			break;
		}
		case Mode.Gif:
		{
			string? selectedPath = DesktopFileDialog.Save("GIF (*.gif)|*.gif")?.Filename;
			if (selectedPath != null)
			{
				SaveAsGif(new AbsolutePath(selectedPath));
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Called when the user clicks to calculate the file size of a GIF.
	/// </summary>
	private async void OnCalculateSizeClicked(object? sender, EventArgs e)
	{
		await using Stream stream = new MemoryStream();
		await SaveGifTo(stream);
		int bytes = (int)stream.Length;
		OneButtonDialog.Show(Strings.FormatText("SaveMedia/FileSizeFmt", bytes.ToFileSize(2)));
	}

	/// <summary>
	/// Called when the player clicks to copy the image onto the OS clipboard.
	/// </summary>
	private void OnCopyClicked(object? sender, EventArgs e)
	{
		using (TextureData td = _GetData())
		{
			EditFrame(td);
			App.Platform.SetClipboardImage(td);
		}
		TextureData _GetData()
		{
			using (App.Graphics.BeginDraw())
			{
				return _frames[0].ToData();
			}
		}
	}

	/// <summary>
	/// Saves the frame as an image file.
	/// </summary>
	private void SaveAsImage(AbsolutePath filepath, ImageFileFormat format)
	{
		try
		{
			Directory.CreateDirectory(filepath.Directory);
			using Stream stream = File.OpenWrite(filepath);
			SaveImageTo(stream, format);
			ShowSavedDialog(filepath);
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
		}
	}

	/// <summary>
	/// Saves the frame as an image to the specified stream.
	/// </summary>
	private void SaveImageTo(Stream stream, ImageFileFormat format)
	{
		using (TextureData td = _GetData())
		{
			EditFrame(td);
			td.SaveTo(stream, format);
		}
		TextureData _GetData()
		{
			using (App.Graphics.BeginDraw())
			{
				return _frames[0].ToData();
			}
		}
	}

	/// <summary>
	/// Saves the frames as an animated GIF.
	/// </summary>
	private async void SaveAsGif(AbsolutePath filepath)
	{
		_ = 1;
		try
		{
			Directory.CreateDirectory(filepath.Directory);
			await using Stream stream = File.OpenWrite(filepath);
			await SaveGifTo(stream);
			ShowSavedDialog(filepath);
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
		}
	}

	/// <summary>
	/// Saves the frames as an animated GIF.
	/// </summary>
	private async Task SaveGifTo(Stream stream)
	{
		var progressDialog = new ZeroButtonDialog(Strings.GetText("SaveMedia/SavingGif"));
		App.Director.PushState(progressDialog);
		var frames = new List<TextureData>();
		try
		{
			using (App.Graphics.BeginDraw())
			{
				for (int i = _trimRange.Min; i < _trimRange.Max; i++)
				{
					frames.Add(_frames[i].ToData());
				}
			}
			var delay = TimeSpan.FromMilliseconds(Mathx.Round(100f / _framerate) * 10);
			var gif = new AnimatedGifConfiguration(ReadFrames(), delay)
			{
				AnimationMode = AnimationMode.Repeat,
				AllowDeltaFrames = false,
				AllowClippedFrames = false,
			};
			await Task.Run(() => GifEncoder.EncodeAnimation(gif, stream));
		}
		finally
		{
			foreach (TextureData frame in frames)
			{
				frame.Dispose();
			}
			App.Director.TryPopState(progressDialog);
		}

		IEnumerable<IReadableBitmapData> ReadFrames()
		{
			foreach (TextureData frame in frames)
			{
				EditFrame(frame);
				using IReadWriteBitmapData bitmap = WrapGifFrame(frame);
				yield return bitmap;
			}
		}
	}

	private static unsafe IReadWriteBitmapData WrapGifFrame(TextureData frame)
	{
		frame.GetMipLevelData(0, out var data, out var size, out _, out var stride);
		// GIF has one bit of transparency. Keep the RGB of every opaque pixel.
		for (int y = 0; y < size.Y; y++)
		{
			Span<IntColor> row = new Span<IntColor>((void*)(data + y * stride), size.X);
			foreach (ref IntColor pixel in row)
			{
				if (pixel.A < GIF_ALPHA_THRESHOLD)
				{
					pixel = default;
				}
				else
				{
					pixel.A = byte.MaxValue;
				}
			}
		}
		return BitmapDataFactory.CreateBitmapData(data, new System.Drawing.Size(size.X, size.Y),
			stride, KnownPixelFormat.Format32bppArgb);
	}

	/// <summary>
	/// Shows a dialog telling the user where a screenshot was saved and providing an option of opening that folder.
	/// </summary>
	private static async void ShowSavedDialog(AbsolutePath filepath)
	{
		if (await TwoButtonDialog.Show(Strings.FormatText("SaveMedia/SavedFmt", StringTools.EscapeForXml(filepath)), null, Strings.GetText("Misc/ScreenshotOpenFolder")) == TwoButtonDialog.DialogResponse.Option2)
		{
			try
			{
				Util.ShellExecute(filepath.Directory);
			}
			catch (Exception ex)
			{
				OneButtonDialog.Show(ex.Message);
			}
		}
	}

	/// <summary>
	/// Called when the user cancels loading or saving a ship.
	/// </summary>
	private void OnCanceled(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called every frame to animate the gif.
	/// </summary>
	private void OnAnimate(object? sender, EventArgs e)
	{
		if (_play.IsSelected && _slider.Paddle.DragController.InputState != InputState.Pressed && !_frameTrim.ResizeController.IsResizing)
		{
			_accumulatedFrames += (float)App.Clock.DeltaTime * (float)_framerate;
			int wholeFrames = (int)Mathx.Floor(_accumulatedFrames);
			_slider.Value = Mathx.Wrap((int)_slider.Value + wholeFrames, _trimRange.Min, _trimRange.Max - 1);
			_accumulatedFrames -= wholeFrames;
		}
		else
		{
			_accumulatedFrames = 0f;
		}
	}

	/// <summary>
	/// Called when the value of the frame slider has changed.
	/// </summary>
	private void OnSliderChanged(object? sender, ValueChangedEventArgs<float> e)
	{
		_img.Sprite.Texture = _frames[(int)_slider.Value];
	}

	/// <summary>
	/// Called when the player changes the scale.
	/// </summary>
	private void OnScaleChanged(object? sender, ValueChangedEventArgs<float> e)
	{
		Rect normalizedCrop = new Rect((Vector2)_cropRect.Location / (Vector2)_scaledSize, (Vector2)_cropRect.Size / (Vector2)_scaledSize);
		float scale = _scale.Value / 100f;
		IntVector2 baseSize = _frames[0].ActualSize;
		_scaledSize.X = (int)Mathx.Ceiling((float)baseSize.X * scale);
		_scaledSize.Y = (int)Mathx.Ceiling((float)baseSize.Y * scale);
		_img.Sprite.DesiredSize = _scaledSize;
		_cropRect.Left = (int)Mathx.Round(normalizedCrop.Left * (float)_scaledSize.X);
		_cropRect.Right = (int)Mathx.Round(normalizedCrop.Right * (float)_scaledSize.X);
		_cropRect.Top = (int)Mathx.Round(normalizedCrop.Top * (float)_scaledSize.Y);
		_cropRect.Bottom = (int)Mathx.Round(normalizedCrop.Bottom * (float)_scaledSize.Y);
		_cropBox.ScreenRect = ScreenRectFromCrop(_cropRect);
		RefreshInfo();
	}

	/// <summary>
	/// Called when the bounds of the crop-able area has changed.
	/// </summary>
	private void OnCropBoundsChanged(object? sender, RectEventArgs e)
	{
		_cropBox.ScreenRect = ScreenRectFromCrop(_cropRect);
	}

	/// <summary>
	/// Called when the timeline bounds have changed.
	/// </summary>
	private void OnTimelineBoundsChanged(object? sender, RectEventArgs e)
	{
		Rect screenRect = _frameTrim.ResizeController.BoundsProvider.ScreenRect;
		screenRect.XRange = ScreenRangeFromFrameTrim(_trimRange);
		_frameTrim.ScreenRect = screenRect;
	}

	/// <summary>
	/// Called when the player has resized the crop.
	/// </summary>
	private void OnCropResized(object? sender, EventArgs e)
	{
		_cropRect = CropFromScreenRect(_cropBox.ScreenRect);
		_cropBox.ScreenRect = ScreenRectFromCrop(_cropRect);
		RefreshInfo();
	}

	/// <summary>
	/// Called when the player has moved the crop.
	/// </summary>
	private void OnCropMoved(object? sender, EventArgs e)
	{
		_cropRect.Location = CropFromScreenRect(_cropBox.ScreenRect).Location;
		_cropBox.ScreenRect = ScreenRectFromCrop(_cropRect);
		RefreshInfo();
	}

	/// <summary>
	/// Called when the player changes the frame trim.
	/// </summary>
	private void OnFrameTrimChanged(object? sender, EventArgs e)
	{
		Range<int> oldTrim = _trimRange;
		_trimRange = FrameTrimFromScreenRange(_frameTrim.ScreenRect.XRange);
		Rect screenRect = _frameTrim.ScreenRect;
		screenRect.XRange = ScreenRangeFromFrameTrim(_trimRange);
		_frameTrim.ScreenRect = screenRect;
		if (oldTrim.Min != _trimRange.Min)
		{
			_slider.Value = _trimRange.Min;
		}
		else if (oldTrim.Max != _trimRange.Max)
		{
			_slider.Value = _trimRange.Max - 1;
		}
		RefreshInfo();
	}

	/// <summary>
	/// Called when the crop darkness should be rendered.
	/// </summary>
	private void OnDrawCrop(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Halfling.Graphics.Color colorScale)
	{
		Halfling.Graphics.Color c = new Halfling.Graphics.Color(0f, 0f, 0f, 0.75f) * colorScale;
		Rect r = ScreenRectFromCrop(_cropRect);
		App.Graphics.SetToMaterial(null);
		App.Graphics.Draw<Quad>(new Quad(Rect.FromEdges(uiScreenRect.Left, uiScreenRect.Top, uiScreenRect.Right, r.Top), c));
		App.Graphics.Draw<Quad>(new Quad(Rect.FromEdges(uiScreenRect.Left, r.Top, r.Left, r.Bottom), c));
		App.Graphics.Draw<Quad>(new Quad(Rect.FromEdges(r.Right, r.Top, uiScreenRect.Right, r.Bottom), c));
		App.Graphics.Draw<Quad>(new Quad(Rect.FromEdges(uiScreenRect.Left, r.Bottom, uiScreenRect.Right, uiScreenRect.Bottom), c));
	}

	/// <summary>
	/// Returns the pixel crop rectangle that corresponds to the specified screen rect.
	/// </summary>
	private IntRect CropFromScreenRect(Rect screenRect)
	{
		screenRect = new Borders(4f).ShrinkRect(screenRect);
		Rect imgScreenRect = _img.Sprite.RenderedRect;
		float tl = Mathx.InverseLerp(imgScreenRect.XRange, screenRect.Left);
		float tr = Mathx.InverseLerp(imgScreenRect.XRange, screenRect.Right);
		float tt = Mathx.InverseLerp(imgScreenRect.YRange, screenRect.Top);
		float tb = Mathx.InverseLerp(imgScreenRect.YRange, screenRect.Bottom);
		int l = (int)(tl * (float)_scaledSize.X);
		int r = (int)Mathx.Ceiling(tr * (float)_scaledSize.X);
		int t = (int)(tt * (float)_scaledSize.Y);
		int b = (int)Mathx.Ceiling(tb * (float)_scaledSize.Y);
		return IntRect.FromEdges(l, t, r, b);
	}

	/// <summary>
	/// Returns the screen rectangle that corresponds to the specified pixel crop rect.
	/// </summary>
	private Rect ScreenRectFromCrop(IntRect crop)
	{
		float tl = (float)crop.Left / (float)_scaledSize.X;
		float tr = (float)crop.Right / (float)_scaledSize.X;
		float tt = (float)crop.Top / (float)_scaledSize.Y;
		float tb = (float)crop.Bottom / (float)_scaledSize.Y;
		Rect imgScreenRect = _img.Sprite.RenderedRect;
		float l = Mathx.Lerp(imgScreenRect.XRange, tl);
		float r = Mathx.Lerp(imgScreenRect.XRange, tr);
		float t = Mathx.Lerp(imgScreenRect.YRange, tt);
		float b = Mathx.Lerp(imgScreenRect.YRange, tb);
		return new Borders(4f).ExtendRect(Rect.FromEdges(l, t, r, b));
	}

	/// <summary>
	/// Returns the frame trim range that corresponds to the specified screen range.
	/// </summary>
	private Range<int> FrameTrimFromScreenRange(Range<float> screenRange)
	{
		float halfPaddleSize = _slider.Paddle.RectController.PaddlePixelSize / 2f;
		screenRange.Min += halfPaddleSize + 8f;
		screenRange.Max -= halfPaddleSize + 8f;
		Rect sliderScreenRect = _slider.ScreenRect;
		sliderScreenRect.Left += halfPaddleSize;
		sliderScreenRect.Right -= halfPaddleSize;
		float tl = Mathx.InverseLerp(sliderScreenRect.XRange, screenRange.Min);
		float tr = Mathx.InverseLerp(sliderScreenRect.XRange, screenRange.Max);
		int l = ((_frames.Length > 1) ? ((int)Mathx.Round(tl * (float)(_frames.Length - 1))) : 0);
		int r = ((_frames.Length <= 1) ? 1 : ((int)Mathx.Round(tr * (float)(_frames.Length - 1)) + 1));
		return new Range<int>(l, r);
	}

	/// <summary>
	/// Returns the screen range that corresponds to the specified frame trim range.
	/// </summary>
	private Range<float> ScreenRangeFromFrameTrim(Range<int> frameTrim)
	{
		float tl = ((_frames.Length > 1) ? ((float)frameTrim.Min / (float)(_frames.Length - 1)) : 0f);
		float tr = ((_frames.Length > 1) ? ((float)(frameTrim.Max - 1) / (float)(_frames.Length - 1)) : 1f);
		Rect sliderScreenRect = _slider.ScreenRect;
		float halfPaddleSize = _slider.Paddle.RectController.PaddlePixelSize / 2f;
		sliderScreenRect.Left += halfPaddleSize;
		sliderScreenRect.Right -= halfPaddleSize;
		float l = Mathx.Lerp(sliderScreenRect.XRange, tl) - halfPaddleSize - 8f;
		float r = Mathx.Lerp(sliderScreenRect.XRange, tr) + halfPaddleSize + 8f;
		return new Range<float>(l, r);
	}

	/// <summary>
	/// Refreshes the information displayed to the player.
	/// </summary>
	private void RefreshInfo()
	{
		switch (_mode)
		{
		case Mode.Image:
			_infoLbl.TextProvider = Strings.KeyStringFmt("SaveMedia/InfoFmt", _cropRect.Width, _cropRect.Height);
			break;
		case Mode.Gif:
		{
			int frames = _trimRange.Max - _trimRange.Min;
			Time duration = (Time)frames / (Time)_framerate;
			_infoLbl.TextProvider = Strings.KeyStringFmt("SaveMedia/InfoGifFmt", _cropRect.Width, _cropRect.Height, frames, duration);
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Modifies the specified frame according to the user's edits.
	/// </summary>
	private void EditFrame(TextureData frame)
	{
		if (_scaledSize != frame.PixelSize)
		{
			frame.Resize(_scaledSize, ResizeMode.Stretch);
		}
		if (_cropRect != new IntRect(in IntVector2.Zero, frame.PixelSize))
		{
			using (TextureData original = new TextureData(frame.PixelSize))
			{
				frame.CopyTo(original, IntVector2.Zero);
				frame.Resize(_cropRect.Size, ResizeMode.CanvasOnly);
				original.CopyTo(_cropRect, frame, IntVector2.Zero);
			}
		}
	}
}
