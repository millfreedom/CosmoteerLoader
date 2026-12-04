using System;
using System.ComponentModel;
using System.Reflection;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Quick;
using Halfling.IO;
using Halfling.Serialization;

namespace Halfling.Graphics;

/// <summary>
/// Stores a renderable bitmap image in video memory.
/// </summary>
[TrackMultipleReferences]
[ReflectiveEditing(Explicit = true)]
public abstract class Texture : ISprite, IMaterial, IDisposable, ICloneable<Texture>, ICloneable, IEditable
{
	/// <summary>
	/// Stores the parameters that were passed in to the texture during creation.
	/// </summary>
	public class CreationParameters : IEquatable<CreationParameters>
	{
		/// <summary>
		/// Gets the file path from which the Texture was originally loaded, or null if it was not loaded from a file.
		/// </summary>
		public AbsolutePath? FilePath { get; }

		/// <summary>
		/// Gets the color key used to assign transparencies when the Texture was originally loaded, or IntColor.Zero if it was not loaded from a file or Bitmap.
		/// </summary>
		public IntColor ColorKey { get; }

		/// <summary>
		/// Gets whether an expensive post-process was performed to fix the colors of fully-transparent pixels to prevent visual artifacts and color bleed from the transparent pixels.
		/// </summary>
		public bool FixTransparentColors { get; }

		/// <summary>
		/// Gets whether the normalied (0-1) values of the red, green, and blue channels for each pixel were multiplied by the normalized alpha channel.
		/// </summary>
		public bool MultiplyByAlpha { get; }

		/// <summary>
		/// Gets the compression, if any, that was applied to the Texture.
		/// </summary>
		public CompressionFormat Compression { get; }

		/// <summary>
		/// Creates a new CreationParameters object.
		/// </summary>
		public CreationParameters(AbsolutePath? filePath, IntColor colorKey, bool fixTransparentColors, bool multiplyByAlpha, CompressionFormat compression)
		{
			FilePath = filePath;
			ColorKey = colorKey;
			FixTransparentColors = fixTransparentColors;
			MultiplyByAlpha = multiplyByAlpha;
			Compression = compression;
		}

		/// <summary>
		/// Returns whether this this CreationParameters is equal to the specified other CreationParameters.
		/// </summary>
		public bool Equals(CreationParameters? other)
		{
			if ((object)other == null)
			{
				return false;
			}
			if ((object)this == other)
			{
				return true;
			}
			if (object.Equals(FilePath, other.FilePath) && ColorKey.Equals(other.ColorKey) && FixTransparentColors == other.FixTransparentColors)
			{
				return MultiplyByAlpha == other.MultiplyByAlpha;
			}
			return false;
		}

		/// <summary>
		/// Returns whether this this CreationParameters is equal to the specified object.
		/// </summary>
		public override bool Equals(object? obj)
		{
			if (obj == null)
			{
				return false;
			}
			if (this == obj)
			{
				return true;
			}
			if (obj.GetType() != GetType())
			{
				return false;
			}
			return Equals((CreationParameters)obj);
		}

		/// <summary>
		/// Returns the hash code for this CreationParameters object.
		/// </summary>
		public override int GetHashCode()
		{
			int hashCode = FilePath?.GetHashCode() ?? 0;
			hashCode = (hashCode * 397) ^ ColorKey.GetHashCode();
			hashCode = (hashCode * 397) ^ FixTransparentColors.GetHashCode();
			return (hashCode * 397) ^ MultiplyByAlpha.GetHashCode();
		}

		/// <summary>
		/// Returns whether the specified CreationParameters objects are equal.
		/// </summary>
		public static bool operator ==(CreationParameters? cp1, CreationParameters? cp2)
		{
			return object.Equals(cp1, cp2);
		}

		/// <summary>
		/// Returns whether the specified CreationParameters objects are equal.
		/// </summary>
		public static bool operator !=(CreationParameters? cp1, CreationParameters? cp2)
		{
			return !object.Equals(cp1, cp2);
		}
	}

	/// <summary>
	/// Gets or sets the pixel at the specified coordinates.
	/// </summary>
	public abstract IntColor this[int x, int y, int mipLevel = 0] { get; set; }

	/// <summary>
	/// Gets the UV coordinates that can be used to draw the entire original source image.
	/// </summary>
	public Rect SourceUVRect => new Rect(0f, 0f, (float)SourceSize.X / (float)ActualSize.X, (float)SourceSize.Y / (float)ActualSize.Y);

	/// <summary>
	/// Gets the pixel size of this Texture as stored in video memory.
	/// </summary>
	public abstract IntVector2 ActualSize { get; }

	/// <summary>
	/// Gets or sets the pixel size of the source file from which this Texture was originally loaded.
	/// </summary>
	public IntVector2 SourceSize
	{
		get;
		set
		{
			if (value.X <= 0 || value.Y <= 0)
			{
				throw new ArgumentOutOfRangeException("value", "SourceSize must be at least 0x0.");
			}
			if (ActualSize != default(IntVector2) && (value.X > ActualSize.X || value.Y > ActualSize.Y))
			{
				throw new ArgumentException("SourceSize must be at most ActualSize.", "value");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets the number of mipmap levels created for this Texture.
	/// </summary>
	public abstract int MipLevels { get; }

	/// <summary>
	/// Gets or sets how this texture is sampled.
	/// </summary>
	[Editable]
	public abstract TextureSampleMode SampleMode { get; set; }

	/// <summary>
	/// Gets or sets how texture UV coordinates are used to lookup a particular sample in this texture.
	/// Getting this value will throw an exception if UMode and VMode are different.
	/// </summary>
	public TextureUVMode UVMode
	{
		get
		{
			if (UMode != VMode)
			{
				throw new InvalidOperationException("UMode and VMode are different.");
			}
			return UMode;
		}
		set
		{
			UMode = value;
			VMode = value;
		}
	}

	/// <summary>
	/// Gets or sets how texture U coordinates are used to lookup a particular sample in this texture.
	/// </summary>
	[Editable]
	public abstract TextureUVMode UMode { get; set; }

	/// <summary>
	/// Gets or sets how texture V coordinates are used to lookup a particular sample in this texture.
	/// </summary>
	[Editable]
	public abstract TextureUVMode VMode { get; set; }

	/// <summary>
	/// Gets the parameters that were used to create this Texture.
	/// </summary>
	public CreationParameters CreateParams { get; }

	/// <summary>
	/// Gets whether this Texture is modifiable and, if so, how modifications to it are optimized.
	/// </summary>
	public PerformanceMode PerformanceMode { get; }

	/// <summary>
	/// Gets or sets the debug name for this texture. May be useful to identify the texture in graphics debugging tools.
	/// </summary>
	public abstract string? DebugName { get; set; }

	/// <summary>
	/// Gets null.
	/// </summary>
	Shader? IMaterial.Shader => null;

	/// <summary>
	/// Gets null.
	/// </summary>
	ShaderConstantCollection? IMaterial.ShaderConstants => null;

	/// <summary>
	/// Gets this Texture.
	/// </summary>
	Texture IMaterial.Texture => this;

	/// <summary>
	/// Gets white.
	/// </summary>
	Color IMaterial.Color => Color.White;

	/// <summary>
	/// Gets TargetBlendMode.AlphaBlend.
	/// </summary>
	TargetBlendMode IMaterial.TargetBlendMode => TargetBlendMode.AlphaBlend;

	/// <summary>
	/// Gets the color White.
	/// </summary>
	Color ISprite.VertexColor => Color.White;

	/// <summary>
	/// Gets the size of this Texture.
	/// </summary>
	Vector2 ISprite.Size => SourceSize;

	/// <summary>
	/// Gets the source rectangle that represents this entire Texture.
	/// </summary>
	Rect ISprite.UVRect => SourceUVRect;

	/// <summary>
	/// Initializes a new Texture with the specified initial values.
	/// </summary>
	protected Texture(CreationParameters createParams, PerformanceMode perfMode, IntVector2 sourceSize)
	{
		if (createParams == null)
		{
			throw new ArgumentNullException("createParams");
		}
		if (!Enum.IsDefined(perfMode))
		{
			throw new InvalidEnumArgumentException("perfMode", (int)perfMode, typeof(PerformanceMode));
		}
		CreateParams = createParams;
		PerformanceMode = perfMode;
		SourceSize = sourceSize;
	}

	/// <summary>
	/// Releases the video memory allocated by this Texture.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
	}

	/// <summary>
	/// Releases the video memory allocated by this Texture.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
		if (!disposing)
		{
			return;
		}
		GraphicsManager gfx = GetGraphicsManager();
		Shader curShader = gfx.Shader ?? gfx.DefaultShader;
		foreach (ShaderConstant sc in curShader.Constants)
		{
			if (sc.Type == ShaderConstantType.Texture && gfx.GetTexture(sc.ID) == this)
			{
				gfx.SetTexture(sc.ID, null);
			}
		}
	}

	/// <summary>
	/// Provides a hint to the graphics subsystem that the data in this Texture is done being modified and thus now would be a good time to upload it to the GPU.
	/// Calling this has no semantic effect, but calling it well before this Texture is actually rendered may improve performance.
	/// </summary>
	public virtual void UploadHint()
	{
	}

	/// <summary>
	/// Returns an exact copy of this Texture.
	/// </summary>
	/// <param name="perfMode">Specifies how modifications to the returned Texture should be optimized.</param>
	public abstract Texture Clone(PerformanceMode perfMode);

	/// <summary>
	/// Returns an exact copy of this Texture using its same PerformanceMode.
	/// </summary>
	public Texture Clone()
	{
		return Clone(PerformanceMode);
	}

	/// <summary>
	/// Returns an exact copy of this Texture.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Changes the pixel dimensions of this texture.
	/// </summary>
	/// <param name="newSize">The new size of this texture, or null to use the existing size.</param>
	/// <param name="newMipLevels">The new number of mip levels, or null to use the existing number.</param>
	/// <param name="keepData">Whether the existing pixel data should be kept.</param>
	public abstract void Resize(IntVector2? newSize, int? newMipLevels, bool keepData);

	/// <summary>
	/// Reloads the contents of this texture from the specified TextureData object, which may include resizing it.
	/// </summary>
	public abstract void Reload(TextureData data);

	/// <summary>
	/// Returns a pointer that can be used to read and/or write the contents of this Texture.
	/// The returned pointer is only guaranteed to be valid until the next time this Texture
	/// is used, such as being used to render geometry or being set as a shader constant.
	/// </summary>
	/// <param name="mipLevel">Which mipmap level's pointer should be returned.</param>
	/// <param name="strideBytes">The size in bytes of each row of pixels. This is not necessarily equal to ActualSize.X * sizeof(IntColor) and may be larger.</param>
	/// <param name="readOnly">If true, the caller promises not to modify the returned data.</param>
	public abstract nint GetUnsafeTempPointer(int mipLevel, out int strideBytes, bool readOnly);

	/// <summary>
	/// Returns the contents of this Texture's mipmap level 0 as a new TextureData object.
	/// Modifying the returned TextureData object will not affect this Texture.
	/// </summary>
	/// <param name="useSourceSize">
	/// True if the TextureData should be sized to match the original source file.
	/// False to use the actual size of the Texture in video memory.
	/// </param>
	public TextureData ToData(bool useSourceSize)
	{
		IntVector2 size = (useSourceSize ? SourceSize : ActualSize);
		TextureData ret = TextureData.CreateEmpty(size);
		CopyTo(new IntRect(in IntVector2.Zero, in size), ret, IntVector2.Zero);
		return ret;
	}

	/// <summary>
	/// Returns the contents of this Texture's data on all mipmap levels as a new TextureData object.
	/// Modifying the returned TextureData object will not affect this Texture.
	/// </summary>
	public TextureData ToData()
	{
		TextureData ret = new TextureData(ActualSize, MipLevels);
		for (int lvl = 0; lvl < MipLevels; lvl++)
		{
			CopyTo(new IntRect(in IntVector2.Zero, GetMipLevelSize(lvl)), ret, IntVector2.Zero, lvl, lvl);
		}
		return ret;
	}

	/// <summary>
	/// Copies a rectangular block of pixel data from this Texture to the specified TextureData object.
	/// </summary>
	/// <param name="fromRect">The rectangular portion of this Texture to copy to the TextureData object.</param>
	/// <param name="toData">The TextureData object to which the data will be copied.</param>
	/// <param name="toLoc">The upper-left corner of the rectangular location on the TextureData to which the data will be copied.</param>
	/// <param name="fromMipLevel">The mipmap level from which the data will be copied.</param>
	/// <param name="toMipLevel">The mipmap level of the TextureData object to which the data will be copied.</param>
	public void CopyTo(IntRect fromRect, TextureData toData, IntVector2 toLoc, int fromMipLevel = 0, int toMipLevel = 0)
	{
		if (toData == null)
		{
			throw new ArgumentNullException("toData");
		}
		if (toData.Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot copy data to a compressed TextureData.");
		}
		if (fromMipLevel < 0 || fromMipLevel >= MipLevels)
		{
			throw new ArgumentOutOfRangeException("fromMipLevel");
		}
		IntVector2 texSize = GetMipLevelSize(fromMipLevel);
		if (fromRect.X < 0 || fromRect.Width < 0 || fromRect.Right > texSize.X || fromRect.Y < 0 || fromRect.Height < 0 || fromRect.Bottom > texSize.Y)
		{
			throw new ArgumentException("The from rectangle must be entirely inside the Texture.");
		}
		toData.GetMipLevelData(toMipLevel, out var toPtr, out var toPixelSize, out var _, out var toByteStride);
		if (toLoc.X < 0 || toLoc.X + fromRect.Width > toPixelSize.X || toLoc.Y < 0 || toLoc.Y + fromRect.Height > toPixelSize.Y)
		{
			throw new ArgumentException("The to rectangle must be entirely inside the texture data.");
		}
		nint fromPtr = GetUnsafeTempPointer(fromMipLevel, out var fromStride, readOnly: true);
		TextureData.CopyRect(fromPtr, fromStride, fromRect, toPtr, toByteStride, toLoc);
	}

	/// <summary>
	/// Copies a rectangular block of pixel data from the specified TextureData object into this Texture.
	/// </summary>
	/// <param name="fromData">The TextureData object containing the data to copy.</param>
	/// <param name="fromRect">The rectangular portion of the TextureData object to copy to this Texture.</param>
	/// <param name="toLoc">The upper-left corner of the rectangular location on this Texture to which the data will be copied.</param>
	/// <param name="fromMipLevel">The mipmap level of the TextureData object from which the data will be copied.</param>
	/// <param name="toMipLevel">The mipmap level to which the data will be copied.</param>
	public void CopyFrom(TextureData fromData, IntRect fromRect, IntVector2 toLoc, int fromMipLevel = 0, int toMipLevel = 0)
	{
		if (fromData == null)
		{
			throw new ArgumentNullException("fromData");
		}
		if (fromData.Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot copy data from a compressed TextureData object.");
		}
		if (toMipLevel < 0 || toMipLevel >= MipLevels)
		{
			throw new ArgumentOutOfRangeException("toMipLevel");
		}
		IntVector2 texSize = GetMipLevelSize(toMipLevel);
		if (toLoc.X < 0 || toLoc.X + fromRect.Width > texSize.X || toLoc.Y < 0 || toLoc.Y + fromRect.Height > texSize.Y)
		{
			throw new ArgumentException("The to rectangle must be entirely inside the Texture.");
		}
		fromData.GetMipLevelData(fromMipLevel, out var fromPtr, out var fromPixelSize, out var _, out var fromByteStride);
		if (fromRect.X < 0 || fromRect.Width < 0 || fromRect.Right > fromPixelSize.X || fromRect.Y < 0 || fromRect.Height < 0 || fromRect.Bottom > fromPixelSize.Y)
		{
			throw new ArgumentException("The from rectangle must be entirely inside the texture data.");
		}
		nint toPtr = GetUnsafeTempPointer(toMipLevel, out var toStride, readOnly: false);
		TextureData.CopyRect(fromPtr, fromByteStride, fromRect, toPtr, toStride, toLoc);
	}

	/// <summary>
	/// Returns the UV rect used to render the specified pixel rect from the source image.
	/// </summary>
	public Rect GetUVRect(Rect pixelSourceRect)
	{
		return new Rect(pixelSourceRect.X / (float)ActualSize.X, pixelSourceRect.Y / (float)ActualSize.Y, pixelSourceRect.Width / (float)ActualSize.X, pixelSourceRect.Height / (float)ActualSize.Y);
	}

	/// <summary>
	/// Returns the pixel rect from the source image given the specified UV rect.
	/// </summary>
	public Rect GetPixelSourceRect(Rect uvRect)
	{
		return new Rect(uvRect.X * (float)ActualSize.X, uvRect.Y * (float)ActualSize.Y, uvRect.Width * (float)ActualSize.X, uvRect.Height * (float)ActualSize.Y);
	}

	/// <summary>
	/// Returns the actual size of the specified mipmap level.
	/// </summary>
	public abstract IntVector2 GetMipLevelSize(int mipLevel);

	/// <summary>
	/// Returns the GraphicsManager that owns this Texture.
	/// </summary>
	protected abstract GraphicsManager GetGraphicsManager();

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return ef.GetEditorFormFactor(typeof(Texture), member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for this object.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new object value as edited by the user.</returns>
	object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		using (gui.InlineLabelLayout("Size"))
		{
			gui.Label($"{ActualSize.X} x {ActualSize.Y}", QuickWidgetModifiers.TextAlignLeft);
		}
		if (ef.AllowPopouts)
		{
			IGuiRoot root = gui.Root;
			GuiRoot guiRoot = root as GuiRoot;
			if (guiRoot != null)
			{
				if (gui.ImageButton("PREVIEW", this))
				{
					WindowBox previewWindow = new WindowBox();
					previewWindow.Width = 200f;
					previewWindow.Height = 200f;
					previewWindow.Location = guiRoot.UIMouseLocation;
					WindowBox windowBox = previewWindow;
					AbsolutePath filePath = CreateParams.FilePath;
					windowBox.TitleText = (((object)filePath != null) ? ((string?)filePath) : "Texture");
					Image img = new Image(this);
					img.AnchorRect = AnchorPresets.Fill;
					img.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
					previewWindow.AddChild(img);
					guiRoot.AddChild(previewWindow);
					previewWindow.CloseButton.Clicked += (object? sender, EventArgs e) =>
					{
						guiRoot.RootWidget.Children.Remove(previewWindow);
					};
				}
				goto IL_0189;
			}
		}
		gui.Image(this);
		goto IL_0189;
		IL_0189:
		return ef.OnEditorGui(gui, typeof(Texture), member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
	}
}
