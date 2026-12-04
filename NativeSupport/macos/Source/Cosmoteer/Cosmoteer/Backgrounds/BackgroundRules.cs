using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Atlasing;
using Halfling.IO;
using Halfling.Logging;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// Stores rules for the procedural game backgrounds.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class BackgroundRules
{
	[Serialize]
	[ParallelDeserialize]
	public BackgroundStyleRules[] Styles;

	[Serialize]
	public AtlasTextureParams AtlasTextureParams;

	[Serialize]
	public Material ShroudMaterial;

	[Serialize]
	public float SightMaskScale;

	[Serialize]
	public float SightMaskEdgeSize;

	[Serialize]
	public IntVector2 StaticBackgroundTextureSize;

	public BackgroundStyleRules[] InGameStyles;

	public BackgroundStyleRules[] DefaultInGameStyles;

	/// <summary>
	/// Reads a new BackgroundRules object from a GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private BackgroundRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		InGameStyles = new List<BackgroundStyleRules>(Styles.Where((BackgroundStyleRules s) => s.InGameBackground)).ToArray();
		DefaultInGameStyles = new List<BackgroundStyleRules>(InGameStyles.Where((BackgroundStyleRules s) => s.IsDefault)).ToArray();
		BuildAtlas();
	}

	/// <summary>
	/// Returns the background style that corresponds to the specified ID, or null if there is no such style.
	/// </summary>
	public BackgroundStyleRules? GetStyleByID(ID<BackgroundStyleRules> id)
	{
		return Styles.FirstOrDefault((BackgroundStyleRules bsr) => bsr.ID == id);
	}

	/// <summary>
	/// Builds the background atlas.
	/// </summary>
	private void BuildAtlas()
	{
		PostProcessParams ppp = AtlasTextureParams.GetPostProcessParams();
		string cacheFile;
		using (HashWriter writer = new HashWriter())
		{
			writer.Write(2);
			BackgroundStyleRules[] styles = Styles;
			foreach (BackgroundStyleRules style in styles)
			{
				BackgroundObjectRules[] objects = style.Objects;
				foreach (BackgroundObjectRules obj in objects)
				{
					AbsolutePath[] textureFiles = obj.TextureFiles;
					foreach (AbsolutePath file in textureFiles)
					{
						writer.Write(file);
						writer.Write(File.GetLastWriteTimeUtc(file).Ticks);
					}
				}
			}
			ppp.WriteTo(writer);
			writer.Write(AtlasTools.GetMaxSingleAtlasSize());
			cacheFile = Paths.TextureCacheFolder / (writer.ComputeHashString() + ".cache");
		}
		if (!GameApp.IsCachingDisabled && File.Exists(cacheFile))
		{
			try
			{
				TextureCache.MarkCacheFileUsed(new AbsolutePath(cacheFile));
				using FileStream fs = File.OpenRead(cacheFile);
				using MemoryStream decompressed = fs.DecompressGzip();
				using BinaryReader reader = new BinaryReader(decompressed);
				using TextureData data = TextureData.ReadFromRaw(reader);
				Texture tex = App.Graphics.Textures.Create(data, AtlasTextureParams.GetSampleMode());
				BackgroundStyleRules[] styles2 = Styles;
				foreach (BackgroundStyleRules style2 in styles2)
				{
					style2.Material.Texture = tex;
					BackgroundObjectRules[] objects2 = style2.Objects;
					foreach (BackgroundObjectRules obj2 in objects2)
					{
						obj2.UVRects = new Rect[obj2.TextureFiles.Length];
						for (int n = 0; n < obj2.TextureFiles.Length; n++)
						{
							obj2.UVRects[n] = reader.ReadRect();
						}
					}
				}
				return;
			}
			catch (Exception ex)
			{
				Logger.Log(ex.ToString());
				try
				{
					File.Delete(cacheFile);
				}
				catch (Exception ex2)
				{
					Logger.Log(ex2.ToString());
				}
				BuildAtlas();
				return;
			}
		}
		GameApp.Assets.LoadingUncachedAssets = true;
		int requireSizeMultiple = 1 << Mathx.Max(ppp.MipLevels, 1) - 1;
		Dictionary<string, (TextureData, Vector2)> spritesByFile = new Dictionary<string, (TextureData, Vector2)>();
		BackgroundStyleRules[] styles3 = Styles;
		foreach (BackgroundStyleRules style3 in styles3)
		{
			BackgroundObjectRules[] objects3 = style3.Objects;
			foreach (BackgroundObjectRules obj3 in objects3)
			{
				AbsolutePath[] textureFiles2 = obj3.TextureFiles;
				foreach (AbsolutePath file2 in textureFiles2)
				{
					if (!spritesByFile.ContainsKey(file2))
					{
						TextureData sprite = TextureData.LoadFrom(file2);
						IntVector2 newSize = new IntVector2(Mathx.MultipleCeiling(sprite.PixelSize.X, requireSizeMultiple), Mathx.MultipleCeiling(sprite.PixelSize.Y, requireSizeMultiple));
						Vector2 uvFactor = new Vector2((float)sprite.PixelSize.X / (float)newSize.X, (float)sprite.PixelSize.Y / (float)newSize.Y);
						sprite.Resize(newSize, ResizeMode.CanvasOnly);
						spritesByFile.Add(file2, (sprite, uvFactor));
					}
				}
			}
		}
		Dictionary<TextureData, IntRect> rects = new Dictionary<TextureData, IntRect>();
		using TextureData atlas = AtlasGenerator.CreateAtlasTextureData(spritesByFile.Values.Select(((TextureData Sprite, Vector2 UVFactor) t) => t.Sprite), AtlasTools.GetMaxSingleAtlasSize(), 0, rects, ppp);
		if (atlas == null)
		{
			throw new Exception("Could not build background atlas. Maximum size too small.");
		}
		Texture tex2 = App.Graphics.Textures.Create(atlas, AtlasTextureParams.GetSampleMode());
		BackgroundStyleRules[] styles4 = Styles;
		foreach (BackgroundStyleRules style4 in styles4)
		{
			style4.Material.Texture = tex2;
			BackgroundObjectRules[] objects4 = style4.Objects;
			foreach (BackgroundObjectRules obj4 in objects4)
			{
				obj4.UVRects = new Rect[obj4.TextureFiles.Length];
				for (int i2 = 0; i2 < obj4.TextureFiles.Length; i2++)
				{
					(TextureData, Vector2) tuple = spritesByFile[obj4.TextureFiles[i2]];
					TextureData sprite2 = tuple.Item1;
					Vector2 uvFactor2 = tuple.Item2;
					Rect r = tex2.GetUVRect(rects[sprite2]);
					r.Size *= uvFactor2;
					obj4.UVRects[i2] = r;
				}
			}
		}
		foreach (var value in spritesByFile.Values)
		{
			TextureData sprite3 = value.Item1;
			sprite3.Dispose();
		}
		if (GameApp.IsCachingDisabled)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Paths.TextureCacheFolder);
			using FileStream fs2 = File.Create(cacheFile);
			using GZipStream gz = new GZipStream(fs2, CompressionLevel.Optimal);
			using BinaryWriter writer2 = new BinaryWriter(gz);
			atlas.WriteToRaw(writer2);
			BackgroundStyleRules[] styles5 = Styles;
			foreach (BackgroundStyleRules style5 in styles5)
			{
				BackgroundObjectRules[] objects5 = style5.Objects;
				foreach (BackgroundObjectRules obj5 in objects5)
				{
					for (int i3 = 0; i3 < obj5.UVRects.Length; i3++)
					{
						writer2.Write(obj5.UVRects[i3]);
					}
				}
			}
			TextureCache.MarkCacheFileUsed(new AbsolutePath(cacheFile));
		}
		catch
		{
			if (File.Exists(cacheFile))
			{
				try
				{
					File.Delete(cacheFile);
					return;
				}
				catch (Exception ex3)
				{
					Logger.Log(ex3.ToString());
					return;
				}
			}
		}
	}
}
