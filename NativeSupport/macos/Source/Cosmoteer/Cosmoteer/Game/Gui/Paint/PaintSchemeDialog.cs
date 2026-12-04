using System;
using System.Threading.Tasks;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// Allows the player to select a paint scheme to load.
/// </summary>
internal class PaintSchemeDialog : DialogBase
{
	/// <summary>
	/// Specifies the user's response to the dialog.
	/// </summary>
	public enum DialogResponse
	{
		None,
		Confirmed,
		Canceled
	}

	private const int DEFAULT_WIDTH = 800;

	private const int DEFAULT_HEIGHT = 600;

	private readonly WindowBox _window;

	private readonly Button _okayBtn;

	private readonly ListBox<ImageListItem> _schemes;

	/// <summary>
	/// Gets the rules for this PaintSchemeDialog.
	/// </summary>
	public PaintGuiRules Rules => GameApp.Rules.Game.GameGui.Paint;

	/// <summary>
	/// Gets the user's response to this dialog.
	/// </summary>
	public DialogResponse Response { get; private set; }

	/// <summary>
	/// Gets the PaintScheme, if any, selected by the player.
	/// </summary>
	public PaintScheme? PaintScheme => (PaintScheme)(_schemes.SelectedWidget?.UserData);

	/// <summary>
	/// Invoked when loading a paint scheme canceled by the player and the dialog has been popped off the stack.
	/// </summary>
	public event EventHandler<EventArgs>? Canceled;

	/// <summary>
	/// Invoked when the user has selected a paint scheme to load and clicked the okay button and the dialog has been popped off the stack.
	/// </summary>
	public event EventHandler<EventArgs>? Confirmed;

	/// <summary>
	/// Creates a new PaintSchemeDialog.
	/// </summary>
	public PaintSchemeDialog(ShipRules shipRules)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		_window = new WindowBox();
		_window.Size = new Vector2(800f, 600f);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		_window.TitleTextProvider = Strings.KeyString("LoadPaintScheme/Title");
		_window.CloseButton.Hotkey = Inputs.General.Cancel;
		_window.CloseButton.Clicked += OnCanceled;
		_window.AutoClose = false;
		AddChild(_window);
		LayoutBox layoutBox = new LayoutBox();
		layoutBox.AnchorRect = AnchorPresets.Fill;
		layoutBox.NineSlice.Flags = NineSliceFlags.None;
		layoutBox.Children.BorderPadding = new Borders(0f, 0f, 0f, 10f);
		layoutBox.DockedChildren.BorderPadding = new Borders(10f);
		layoutBox.DockedChildren.WidgetPadding = new Vector2(10f, 10f);
		_window.AddChild(layoutBox);
		LayoutBox lowerBox = new LayoutBox();
		lowerBox.DockMode = DockMode.Bottom;
		lowerBox.Height = 48f;
		lowerBox.NineSlice.Flags = NineSliceFlags.None;
		lowerBox.Children.BorderPadding = new Borders(0f, 0f, 10f, 0f);
		lowerBox.DockedChildren.WidgetPadding = new Vector2(10f, 10f);
		layoutBox.DockedChildren.Add(lowerBox);
		_okayBtn = new Button(WidgetRules.Instance.OkayButton);
		_okayBtn.DockMode = DockMode.Right;
		_okayBtn.Width = 128f;
		_okayBtn.TextProvider = Strings.KeyString("LoadPaintScheme/Okay");
		_okayBtn.StateNormalTextRenderer.XmlFormatting = true;
		_okayBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		_okayBtn.StatePressedTextRenderer.XmlFormatting = true;
		_okayBtn.StateDisabledTextRenderer.XmlFormatting = true;
		_okayBtn.Hotkey = Inputs.General.Confirm;
		_okayBtn.SelfInputActive = false;
		_okayBtn.Clicked += OnConfirmed;
		lowerBox.DockedChildren.Add(_okayBtn);
		_schemes = new ListBox<ImageListItem>();
		_schemes.AnchorRect = AnchorPresets.Fill;
		_schemes.NineSlice.Flags = NineSliceFlags.None;
		_schemes.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		_schemes.Children.WidgetPadding = new Vector2(5f, 5f);
		_schemes.SelectionManager.WidgetSelected += OnSchemeSelected;
		_schemes.Children.BorderPadding = new Borders(8f);
		_schemes.Children.ClipPadding = new Borders(-8f);
		layoutBox.AddChild(_schemes);
		ContextMenu contextMenu = new ContextMenu();
		contextMenu.AddItem(Strings.KeyString("LoadPaintScheme/Delete"), null, async delegate
		{
			bool flag = Inputs.General.SuppressConfirmation;
			bool flag2 = flag;
			if (!flag2)
			{
				flag2 = await TwoButtonDialog.Show(Strings.GetText("LoadPaintScheme/ConfirmDelete")) == TwoButtonDialog.DialogResponse.Option1;
			}
			if (flag2)
			{
				ImageListItem ili2 = _schemes.SelectedWidget;
				if (ili2 != null)
				{
					PaintScheme ps2 = (PaintScheme)ili2.UserData;
					Settings.PaintSchemes.Remove(ps2);
					_schemes.Children.Remove(ili2);
					_okayBtn.SelfInputActive = false;
				}
			}
		});
		foreach (PaintScheme ps in Settings.PaintSchemes)
		{
			ImageListItem ili = new ImageListItem(Rules.PaintSchemeIcon, WidgetRules.Instance.IconItem);
			ili.UserData = ps;
			WidgetSingleSprite imageSprite = ili.ImageSprite;
			if (imageSprite.ShaderConstants == null)
			{
				ShaderConstantCollection shaderConstantCollection = (imageSprite.ShaderConstants = new ShaderConstantCollection());
			}
			ili.ImageSprite.ShaderConstants.Add(ShaderConstantIDs.RoofBaseColor, ShaderConstantType.Color, ps.RoofBaseColor);
			Texture roofBaseTexture = shipRules.Roofs.GetRoofTexture(ps.RoofBaseTexture) ?? shipRules.Roofs.DefaultRoofTexture;
			ili.ImageSprite.ShaderConstants.Add(ShaderConstantIDs.RoofBaseTexture, ShaderConstantType.Texture, roofBaseTexture);
			ShaderConstantCollection? shaderConstants = ili.ImageSprite.ShaderConstants;
			ShaderConstantID roofBaseTextureScale = ShaderConstantIDs.RoofBaseTextureScale;
			IntVector2? intVector = roofBaseTexture?.ActualSize;
			Vector2? vector = (intVector.HasValue ? new Vector2?(intVector.GetValueOrDefault()) : ((Vector2?)null));
			Vector2 denominator = shipRules.Roofs.RoofTextureSizePerTile;
			shaderConstants.Add(roofBaseTextureScale, ShaderConstantType.Vector2, (vector.HasValue ? new Vector2?(vector.GetValueOrDefault() / denominator) : ((Vector2?)null)) ?? Vector2.Zero);
			for (int layer = 0; layer < ShaderConstantIDs.RoofDecalColors.Length; layer++)
			{
				Color c = ps.RoofDecalColors[layer];
				if (c.A <= 0f)
				{
					c = ps.RoofBaseColor;
				}
				ili.ImageSprite.ShaderConstants.Add(ShaderConstantIDs.RoofDecalColors[layer], ShaderConstantType.Color, c);
			}
			ili.Size = new Vector2(122f, 122f);
			ili.ImageRectController.InnerRectMode = InnerRectMode.Fill;
			ili.DoubleClicked += OnConfirmed;
			ili.ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				ili.IsSelected = true;
				contextMenu.ShowNearCursor(this);
			}, WidgetRules.Instance.RightClickCursor);
			_schemes.AddChild(ili);
		}
		WidgetRules.AddDialogTweens(RootWidget, _window);
		WidgetRules.AddBlur(_window);
	}

	/// <summary>
	/// Shows a PaintSchemeDialog to the user.
	/// </summary>
	public static async Task<PaintScheme?> Show(ShipRules shipRules)
	{
		PaintSchemeDialog psd = new PaintSchemeDialog(shipRules);
		await App.Director.PushState(psd);
		return (psd.Response == DialogResponse.Confirmed) ? psd.PaintScheme : null;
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
	/// Called when the player cancels loading a paint scheme.
	/// </summary>
	private void OnCanceled(object? sender, EventArgs e)
	{
		Response = DialogResponse.Canceled;
		App.Director.PopState(this);
		Canceled?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the player has selected a paint scheme and pressed the okay button.
	/// </summary>
	private void OnConfirmed(object? sender, EventArgs e)
	{
		if (_okayBtn.SelfInputActive)
		{
			Response = DialogResponse.Confirmed;
			App.Director.PopState(this);
			Confirmed?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called when the player has selected a paint scheme.
	/// </summary>
	private void OnSchemeSelected(object? sender, WidgetEventArgs e)
	{
		_okayBtn.SelfInputActive = true;
	}
}
