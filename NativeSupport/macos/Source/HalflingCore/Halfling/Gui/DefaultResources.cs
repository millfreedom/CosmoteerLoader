using System.IO;
using Halfling.Graphics;
using HalflingCore.Properties;

namespace Halfling.Gui;

/// <summary>
/// Contains references to default GUI resources.
/// </summary>
public static class DefaultResources
{
	public static readonly Texture ArrowLeft = App.Graphics.Textures.Load(new MemoryStream(Resources.ArrowLeft));

	public static readonly Texture ArrowRight = App.Graphics.Textures.Load(new MemoryStream(Resources.ArrowRight));

	public static readonly Texture ArrowUp = App.Graphics.Textures.Load(new MemoryStream(Resources.ArrowUp));

	public static readonly Texture ArrowDown = App.Graphics.Textures.Load(new MemoryStream(Resources.ArrowDown));

	public static readonly Texture CheckFull = App.Graphics.Textures.Load(new MemoryStream(Resources.CheckFull));

	public static readonly Texture CheckEmpty = App.Graphics.Textures.Load(new MemoryStream(Resources.CheckEmpty));

	public static readonly Texture RadioFull = App.Graphics.Textures.Load(new MemoryStream(Resources.RadioFull));

	public static readonly Texture RadioEmpty = App.Graphics.Textures.Load(new MemoryStream(Resources.RadioEmpty));
}
