using System;
using System.IO;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Logging;
using Halfling.Serialization;

namespace Cosmoteer.News;

/// <summary>
/// Displays an image in a news article.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Image")]
internal class NewsImageItem : NewsItem
{
	[Serialize]
	public string ImageUrl;

	[Serialize(Optional = true)]
	public IntVector2? Size;

	/// <summary>
	/// Creates the widget for this NewsItem.
	/// </summary>
	public override Widget CreateWidget()
	{
		Image img = new Image();
		img.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		img.Sprite.ScaleMode = SpriteScaleMode.None;
		_LoadImage();
		return img;
		async void _LoadImage()
		{
			_ = 1;
			try
			{
				await using MemoryStream data = new MemoryStream();
				await Util.DownloadFileAsync(ImageUrl, data);
				data.Position = 0L;
				using TextureData td = TextureData.LoadFrom(data);
				Texture tex = App.Graphics.Textures.Create(td);
				img.Sprite.CopySpriteFrom(tex);
				if (Size.HasValue)
				{
					img.Sprite.DesiredSize = Size.Value;
				}
				img.RenderingDeactivated += delegate
				{
					tex.Dispose();
				};
			}
			catch (Exception ex)
			{
				Logger.Log(ex.ToString());
			}
		}
	}
}
