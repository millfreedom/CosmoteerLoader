#define STEAM
using System;
using System.Threading.Tasks;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Logging;

namespace Cosmoteer;

/// <summary>
/// Prompts the user to wishlist the game.
/// </summary>
internal class WishlistDialog : DialogBase
{
	/// <summary>
	/// Creates a new WishlistDialog.
	/// </summary>
	public WishlistDialog(ITextProvider? customMsg = null)
	{
		LayoutBox box = new LayoutBox();
		box.AnchorRect = AnchorPresets.Center;
		box.Left = -250f;
		box.Right = 250f;
		box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		box.AutoSize.Anchor = Vector2.Half;
		box.DockedChildren.BorderPadding = new Borders(15f);
		box.Children.WidgetPadding = new Vector2(15f);
		box.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		AddChild(box);
		Label caption = new Label();
		caption.TextProvider = Strings.KeyString("Wishlist/Caption");
		caption.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		caption.TextRenderer.Font = WidgetRules.Instance.GlowFont;
		caption.TextRenderer.FontSize = 32;
		caption.TextRenderer.Color = WidgetRules.Instance.GoodTextColor;
		box.AddChild(caption);
		if (customMsg != null)
		{
			Label msg = new Label();
			msg.TextProvider = customMsg;
			msg.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			msg.TextRenderer.FontStyle = FontStyle.Bold;
			msg.TextRenderer.XmlFormatting = true;
			box.AddChild(msg);
		}
		if (ABTestShowFeatures())
		{
			SimpleBox featuresBox = new SimpleBox();
			featuresBox.Children.BorderPadding = new Borders(10f);
			featuresBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			box.AddChild(featuresBox);
			Label features = new Label();
			features.TextProvider = Strings.KeyString("Wishlist/Features");
			features.AnchorRect = AnchorPresets.TopStretch;
			features.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			features.TextRenderer.XmlFormatting = true;
			features.TextRenderer.HAlignment = HAlignment.Left;
			featuresBox.AddChild(features);
		}
		box.AddChild(new MenuSeparator());
		SimpleBox buttonsBox = new SimpleBox();
		buttonsBox.NineSlice.Flags = NineSliceFlags.None;
		buttonsBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		buttonsBox.Children.ClipChildren = false;
		box.AddChild(buttonsBox);
		Button wishlistBtn = new Button(WidgetRules.Instance.GoodButton);
		wishlistBtn.TextProvider = Strings.KeyString("Wishlist/Yes");
		wishlistBtn.PercentileX = 0f;
		wishlistBtn.PercentileWidth = 100f;
		wishlistBtn.Height = 70f;
		wishlistBtn.StateNormalTextRenderer.XmlFormatting = true;
		wishlistBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		wishlistBtn.StatePressedTextRenderer.XmlFormatting = true;
		wishlistBtn.StateDisabledTextRenderer.XmlFormatting = true;
		wishlistBtn.Hotkey = Inputs.General.Confirm;
		wishlistBtn.Clicked += OnWishlistClicked;
		buttonsBox.AddChild(wishlistBtn);
		Button cancelBtn = new Button();
		cancelBtn.TextProvider = Strings.KeyString("Wishlist/No");
		cancelBtn.PercentileX = 50f;
		cancelBtn.Y = wishlistBtn.Height + 15f;
		cancelBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		cancelBtn.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		cancelBtn.AutoSize.Anchor = new Vector2(0.5f, 0f);
		cancelBtn.AutoSize.WidthPadding = 20f;
		cancelBtn.AutoSize.HeightPadding = 20f;
		cancelBtn.StateNormalTextRenderer.XmlFormatting = true;
		cancelBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		cancelBtn.StatePressedTextRenderer.XmlFormatting = true;
		cancelBtn.StateDisabledTextRenderer.XmlFormatting = true;
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCancelClicked;
		buttonsBox.AddChild(cancelBtn);
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(box);
	}

	/// <summary>
	/// Shows the WishlistDialog with an optional custom message.
	/// </summary>
	public static async Task Show(ITextProvider? customMsg = null)
	{
		WishlistDialog dialog = new WishlistDialog(customMsg);
		await App.Director.PushState(dialog);
	}

	/// <summary>
	/// Shows the WishlistDialog with a "feature not available" message.
	/// </summary>
	public static async Task ShowFeatureMissing()
	{
		WishlistDialog dialog = new WishlistDialog(Strings.KeyString("Wishlist/FeatureMissingMsg"));
		await App.Director.PushState(dialog);
	}

	/// <summary>
	/// Called when the user clicks the wishlist button.
	/// </summary>
	private async void OnWishlistClicked(object? sender, EventArgs e)
	{
		ABTestWishlistClicked();
		bool overlayActive = false;
		try
		{
			Steam.RegisterGameOverlayActivated((bool active) =>
			{
				overlayActive = active;
			});
			Steam.OpenStorePage(out overlayActive);
		}
		catch (Exception ex)
		{
			Logger.LogError(ex.ToString());
		}
		while (overlayActive)
		{
			await App.Director.UntilEndOfFrame();
		}
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the user clicks the cancel button.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}

	/// <summary>
	/// Returns whether the features list should be shown.
	/// </summary>
	private static bool ABTestShowFeatures()
	{
		if (App.Preferences.TryGet("ABTestShowFeatures", out bool showFeatures))
		{
			return showFeatures;
		}
		showFeatures = true;
		if (showFeatures)
		{
			ABTester.Report("wishlistprompt_bullets_viewed");
		}
		else
		{
			ABTester.Report("wishlistprompt_nobullets_viewed");
		}
		App.Preferences.Set("ABTestShowFeatures", showFeatures);
		return showFeatures;
	}

	/// <summary>
	/// Should be called when the wishlist button is clicked.
	/// </summary>
	private static void ABTestWishlistClicked()
	{
		if (App.Preferences.TryGet("ABTestShowFeatures", out bool showFeatures) && !App.Preferences.Get("ABTestShowFeaturesClicked", defaultValue: false))
		{
			if (showFeatures)
			{
				ABTester.Report("wishlistprompt_bullets_clicked");
			}
			else
			{
				ABTester.Report("wishlistprompt_nobullets_clicked");
			}
			App.Preferences.Set("ABTestShowFeaturesClicked", true);
		}
	}
}
