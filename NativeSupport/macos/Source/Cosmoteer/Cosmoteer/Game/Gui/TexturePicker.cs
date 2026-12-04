using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Gui;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to select a texture from a list.
/// </summary>
internal class TexturePicker : ListBox<TexturePicker.TextureItem>
{
	/// <summary>
	/// A selectable item that displays a texture on top of a white (recolorable) background.
	/// </summary>
	public class TextureItem : ImageListItem
	{
		/// <summary>
		/// Gets the background sprite overtop which the main texture is displayed.
		/// </summary>
		public WidgetSingleSprite BackgroundSprite { get; }

		/// <summary>
		/// Creates a new IconItem.
		/// </summary>
		public TextureItem(Texture tex)
			: base(tex, WidgetRules.Instance.IconItem)
		{
			BackgroundSprite = new WidgetSingleSprite(StateNormalNineSlice);
			BackgroundSprite.VertexColor = Color.White;
			BackgroundSprite.Padding = ImageSprite.Padding;
			Components.Insert(Components.IndexOf(ImageSprite), BackgroundSprite);
		}
	}

	/// <summary>
	/// Gets or sets the texture that has been selected by the player.
	/// </summary>
	public Texture? Texture
	{
		get
		{
			return SelectedWidget.ImageSprite.Texture;
		}
		set
		{
			SelectedWidget = Children.FirstOrDefault((TextureItem c) => c.ImageSprite.Texture == value);
		}
	}

	/// <summary>
	/// Creates a new TexturePicker that allows the player to pick from the specified textures.
	/// </summary>
	public TexturePicker(IEnumerable<Texture> textures, Texture? selected)
	{
		if (textures == null)
		{
			throw new ArgumentNullException("textures");
		}
		Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		Children.WidgetPadding = new Vector2(4f, 4f);
		foreach (Texture tex in textures)
		{
			TextureItem item = new TextureItem(tex);
			item.Size = new Vector2(80f, 80f);
			item.ToolTips.Text = tex.CreateParams.FilePath?.FilenameWithoutExtension;
			item.Components.Add(new WidgetSingleSprite(item.StateNormalNineSlice, null));
			AddChild(item);
			if (tex == selected)
			{
				item.IsSelected = true;
			}
		}
	}
}
