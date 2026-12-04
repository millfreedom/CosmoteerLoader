using System.IO;
using Cosmoteer.Backgrounds;
using Cosmoteer.Input;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;

namespace Cosmoteer.Gui;

/// <summary>
/// Displays the game's credits.
/// </summary>
internal class CreditsMenu : GuiRoot
{
	private readonly ScrollBox _creditsBox;

	/// <summary>
	/// Creates the CreditsMenu.
	/// </summary>
	public CreditsMenu()
	{
		MenuBackground bg = new MenuBackground(new BackgroundKey(GameApp.Rules.Menus.CreditsBackground.BackgroundStyle, App.Rand.UInt64()));
		AddChild(bg);
		_creditsBox = new ScrollBox();
		_creditsBox.NineSlice.Flags = NineSliceFlags.None;
		_creditsBox.AnchorRect = new Rect(0f, 0.5f, 1f, 0f);
		_creditsBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_creditsBox.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
		_creditsBox.AutoSize.Bounds = RootWidget;
		_creditsBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_creditsBox.Children.WidgetPadding = new Vector2(0f, 4f);
		_creditsBox.Children.BorderPadding = new Borders(25f, 100f, 25f, 100f);
		_creditsBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_creditsBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Always;
		_creditsBox.HorizontalScrollBar.SelfActive = false;
		_creditsBox.VerticalScrollBar.Width = 0f;
		AddChild(_creditsBox);
		foreach (string line in File.ReadLines(Paths.CreditsFile))
		{
			string[] parts = line.Split('|');
			if (parts.Length <= 1)
			{
				Label lineLbl = new Label();
				lineLbl.Text = line.Trim();
				lineLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
				lineLbl.TextRenderer.XmlFormatting = true;
				lineLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				_creditsBox.AddChild(lineLbl);
				continue;
			}
			SimpleBox lineBox = new SimpleBox();
			lineBox.NineSlice.Flags = NineSliceFlags.None;
			lineBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_creditsBox.AddChild(lineBox);
			Label leftLbl = new Label();
			leftLbl.Text = parts[0].Trim();
			leftLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			leftLbl.TextRenderer.HAlignment = HAlignment.Right;
			leftLbl.TextRenderer.XmlFormatting = true;
			leftLbl.PercentileRect = new Rect(0f, 0f, 50f, 100f);
			leftLbl.Right = -10f;
			leftLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			lineBox.AddChild(leftLbl);
			Label rightLbl = new Label();
			rightLbl.Text = parts[1].Trim();
			rightLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			rightLbl.TextRenderer.HAlignment = HAlignment.Left;
			rightLbl.TextRenderer.XmlFormatting = true;
			rightLbl.PercentileRect = new Rect(50f, 0f, 50f, 100f);
			rightLbl.Left = 10f;
			rightLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			lineBox.AddChild(rightLbl);
		}
		Button closeBtn = new Button();
		closeBtn.AnchorRect = AnchorPresets.TopRight;
		closeBtn.Rect = new Rect(-40f, 8f, 32f, 32f);
		closeBtn.Text = "X";
		closeBtn.Hotkey = Inputs.General.Cancel;
		closeBtn.Clicked += delegate
		{
			App.Director.PopState(this);
		};
		AddChild(closeBtn);
	}

	/// <summary>
	/// Handles user input.
	/// </summary>
	public override void Input()
	{
		_creditsBox.VerticalScrollBar.Interval = 0f;
		if (!_creditsBox.ScrollWheelController.IsSmoothScrolling)
		{
			_creditsBox.VerticalScrollBar.Value = Mathx.Min(_creditsBox.VerticalScrollBar.Value + (float)App.Clock.DeltaTime * 20f, _creditsBox.VerticalScrollBar.MaxValue);
		}
		base.Input();
	}
}
