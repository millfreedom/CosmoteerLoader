using System;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;

namespace Cosmoteer.Codex;

/// <summary>
/// The layout box in which the codex entries for a particular page are listed.
/// </summary>
internal class CodexPageBox : ScrollBox
{
	/// <summary>
	/// Creates a a new CodexPageBox widget for the specified codex page.
	/// </summary>
	public CodexPageBox(CodexPageRules page, Font? font = null)
	{
		if (page == null)
		{
			throw new ArgumentNullException("page");
		}
		NineSlice.Flags = NineSliceFlags.None;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(0f, 10f);
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		CodexPageEntryRules[] entries = page.Entries;
		foreach (CodexPageEntryRules entry in entries)
		{
			if (entry.TextKey != null && entry.Image != null)
			{
				LayoutBox box = new LayoutBox();
				box.NineSlice.Flags = NineSliceFlags.None;
				box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				box.AutoSize.MinHeight = entry.Image.Size.Y + 2f;
				AddChild(box);
				Image img = new Image(entry.Image);
				img.DockMode = DockMode.Left;
				img.Width = entry.Image.Size.X + 2f;
				img.NineSlice.SelfActive = true;
				img.NineSlice.Flags = NineSliceFlags.None;
				img.Sprite.ScaleMode = SpriteScaleMode.None;
				box.DockedChildren.Add(img);
				Label lbl = new Label();
				lbl.TextProvider = entry.TextKey;
				lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				lbl.DockMode = DockMode.Top;
				if (font != null)
				{
					lbl.TextRenderer.Font = font;
				}
				lbl.TextRenderer.XmlFormatting = true;
				lbl.TextRenderer.HAlignment = HAlignment.Left;
				lbl.TextRenderer.VAlignment = VAlignment.Top;
				lbl.TextRenderer.Padding = new Borders(10f, 0f, 0f, 0f);
				box.DockedChildren.Add(lbl);
			}
			else if (entry.TextKey != null)
			{
				Label lbl2 = new Label();
				lbl2.TextProvider = entry.TextKey;
				lbl2.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				if (font != null)
				{
					lbl2.TextRenderer.Font = font;
				}
				lbl2.TextRenderer.XmlFormatting = true;
				lbl2.TextRenderer.HAlignment = HAlignment.Left;
				lbl2.TextRenderer.VAlignment = VAlignment.Top;
				lbl2.TextRenderer.Padding = new Borders(10f, 0f, 0f, 0f);
				AddChild(lbl2);
			}
			else if (entry.Image != null)
			{
				Image img2 = new Image(entry.Image);
				img2.Sprite.ScaleMode = SpriteScaleMode.None;
				img2.Height = entry.Image.Size.Y;
				AddChild(img2);
			}
		}
	}
}
