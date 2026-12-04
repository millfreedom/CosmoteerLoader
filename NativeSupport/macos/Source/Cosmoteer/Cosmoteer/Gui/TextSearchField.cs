using Halfling.Gui;

namespace Cosmoteer.Gui;

/// <summary>
/// A text box into which the user can type search criteria.
/// </summary>
internal class TextSearchField : TextEditField
{
	/// <summary>
	/// Creates a new TextSearchField.
	/// </summary>
	public TextSearchField()
		: base(Style.SingleLine)
	{
		Image searchIcon = new Image(GameApp.Rules.Menus.SearchIcon);
		searchIcon.Width = 26f;
		searchIcon.DockMode = DockMode.Left;
		searchIcon.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		DockedChildren.Add(searchIcon);
		Button clearBtn = new Button();
		clearBtn.Text = "X";
		clearBtn.Width = 26f;
		clearBtn.DockMode = DockMode.Right;
		clearBtn.SelfActive = Text.Length > 0;
		clearBtn.StateNormalNineSlice.Flags = NineSliceFlags.None;
		clearBtn.StateHighlightedNineSlice.Flags = NineSliceFlags.None;
		clearBtn.StatePressedNineSlice.Flags = NineSliceFlags.None;
		clearBtn.StateDisabledNineSlice.Flags = NineSliceFlags.None;
		clearBtn.StateNormalTextRenderer.Color = WidgetRules.Instance.BadTextColor;
		clearBtn.StateHighlightedTextRenderer.Color = WidgetRules.Instance.BadTextColor;
		clearBtn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.GlowFont;
		clearBtn.StatePressedTextRenderer.Color = WidgetRules.Instance.BadTextColor;
		DockedChildren.Add(clearBtn);
		clearBtn.Clicked += delegate
		{
			Text = "";
		};
		TextChanged += delegate
		{
			clearBtn.SelfActive = Text.Length > 0;
		};
	}
}
