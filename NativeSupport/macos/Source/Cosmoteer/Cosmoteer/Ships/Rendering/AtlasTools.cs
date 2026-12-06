using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Atlasing;
using Halfling.Gui.Quick;
using Halfling.IO;
using Halfling.Logging;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Contains tools for building the game atlases.
/// </summary>
internal static class AtlasTools
{
	public const float SOURCE_DEFLATE_PIXELS = 0.15f;

	private static readonly ParallelOptions SpritePreparationOptions = new()
	{
		TaskScheduler = new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default,
			Math.Max(1, Environment.ProcessorCount - 1)).ConcurrentScheduler,
	};

	private static void PrepareAtlasSprites(IEnumerable<AtlasSprite> sprites, int requireSizeMultiple, bool loadNormals,
		MultiDictionary<TextureData, (AtlasSprite, Vector2, int)> animDatas,
		List<TextureData> baseDatasInOrder, List<TextureData>? normalsDatasInOrder)
	{
		var indicesByPath = new Dictionary<string, int>();
		var uniqueSprites = new List<AtlasSprite>();
		var indexedSprites = new List<(AtlasSprite Sprite, int Index)>();
		foreach (AtlasSprite sprite in sprites)
		{
			string path = sprite.GetCombinedPaths();
			if (!indicesByPath.TryGetValue(path, out int index))
			{
				index = uniqueSprites.Count;
				indicesByPath.Add(path, index);
				uniqueSprites.Add(sprite);
			}
			indexedSprites.Add((sprite, index));
		}

		var prepared = new (TextureData? Base, TextureData? Normals, Vector2 UvFactor, int FramesPerRow)[uniqueSprites.Count];
		try
		{
			if (ParallelDeserializeAttribute.EnableParallelDeserialization &&
				uniqueSprites.Count > 1 && SpritePreparationOptions.TaskScheduler!.MaximumConcurrencyLevel > 1)
			{
				Parallel.For(0, uniqueSprites.Count, SpritePreparationOptions, Prepare);
			}
			else
			{
				for (int index = 0; index < uniqueSprites.Count; index++)
				{
					Prepare(index);
				}
			}

			// Keep first-occurrence order so atlas placement and serialized UVs stay deterministic.
			foreach (var result in prepared)
			{
				if (result.Base != null)
				{
					baseDatasInOrder.Add(result.Base);
					normalsDatasInOrder?.Add(result.Normals!);
				}
			}
			foreach (var (sprite, index) in indexedSprites)
			{
				var (baseData, _, uvFactor, framesPerRow) = prepared[index];
				if (baseData != null)
				{
					animDatas.Add(baseData, (sprite, uvFactor, framesPerRow));
				}
			}
		}
		catch
		{
			foreach (var result in prepared)
			{
				result.Base?.Dispose();
				result.Normals?.Dispose();
			}
			throw;
		}

		void Prepare(int index)
		{
			uniqueSprites[index].CreateAnimationTextureData(requireSizeMultiple, loadNormals,
				out var baseData, out var normalsData, out var uvFactor, out var framesPerRow);
			prepared[index] = (baseData, normalsData, uvFactor, framesPerRow);
		}
	}

	/// <summary>
	/// Returns the maximum size of a single atlas.
	/// </summary>
	public static IntVector2 GetMaxSingleAtlasSize()
	{
		if (GameApp.Assets.HasMods)
		{
			return App.Graphics.Capabilities.MaxTextureSize;
		}
		return IntVector2.Min(App.Graphics.Capabilities.MaxTextureSize, new IntVector2(2048, 2048));
	}

	/// <summary>
	/// Builds the atlases for the specified sprites and params.
	/// </summary>
	public static void BuildAtlas(IEnumerable<AtlasSprite> inputAtlasSprites, AtlasTextureParams parameters, bool loadNormals, out Texture? baseAtlas, out Texture? normalsXYAtlas, out Texture? normalsZAAtlas)
	{
		if (inputAtlasSprites == null)
		{
			throw new ArgumentNullException("inputAtlasSprites");
		}
		if (parameters == null)
		{
			throw new ArgumentNullException("parameters");
		}
		PostProcessParams ppp = parameters.GetPostProcessParams();
		using HashWriter hashWriter = new HashWriter();
		hashWriter.Write(2);
		hashWriter.Write(loadNormals);
		bool hasSprites = false;
		foreach (AtlasSprite sprite in inputAtlasSprites)
		{
			hasSprites = true;
			if (sprite.Files != null)
			{
				FilePath[] files = sprite.Files;
				foreach (FilePath path in files)
				{
					hashWriter.Write(path);
					hashWriter.Write(File.GetLastWriteTimeUtc(App.Platform?.ResolveAssetPath(path) ?? path).Ticks);
				}
			}
			if (loadNormals && sprite.NormalsFiles != null)
			{
				FilePath[] normalsFiles = sprite.NormalsFiles;
				foreach (FilePath path2 in normalsFiles)
				{
					hashWriter.Write(path2);
					hashWriter.Write(File.GetLastWriteTimeUtc(App.Platform?.ResolveAssetPath(path2) ?? path2).Ticks);
				}
			}
		}
		ppp.WriteTo(hashWriter);
		hashWriter.Write(GetMaxSingleAtlasSize());
		string cacheFile = Paths.TextureCacheFolder / (hashWriter.ComputeHashString() + ".cache");
		if (!hasSprites)
		{
			baseAtlas = null;
			normalsXYAtlas = null;
			normalsZAAtlas = null;
			return;
		}
		if (!GameApp.IsCachingDisabled && File.Exists(cacheFile))
		{
			baseAtlas = null;
			normalsXYAtlas = null;
			normalsZAAtlas = null;
			try
			{
				TextureCache.MarkCacheFileUsed(new AbsolutePath(cacheFile));
				using FileStream fs = File.OpenRead(cacheFile);
				using MemoryStream decompressed = fs.DecompressGzip();
				using BinaryReader reader = new BinaryReader(decompressed);
				using TextureData baseData = TextureData.ReadFromRaw(reader);
				using TextureData normalsXYData = (loadNormals ? TextureData.ReadFromRaw(reader) : null);
				using TextureData normalsZAData = (loadNormals ? TextureData.ReadFromRaw(reader) : null);
				foreach (AtlasSprite sprite2 in inputAtlasSprites)
				{
					sprite2.UVOffsetPerFrame = reader.ReadVector2();
					sprite2.FramesPerRow = reader.ReadInt32();
					sprite2.UVRect = reader.ReadRect();
					sprite2.SubLayerIndex = 0;
				}
				baseAtlas = App.Graphics.Textures.Create(baseData, parameters.GetSampleMode());
				normalsXYAtlas = App.Graphics.Textures.Create(normalsXYData, parameters.GetSampleMode());
				normalsZAAtlas = App.Graphics.Textures.Create(normalsZAData, parameters.GetSampleMode());
				return;
			}
			catch (Exception ex)
			{
				baseAtlas?.Dispose();
				normalsXYAtlas?.Dispose();
				normalsZAAtlas?.Dispose();
				Logger.Log(ex.ToString());
				try
				{
					File.Delete(cacheFile);
				}
				catch (Exception ex2)
				{
					Logger.Log(ex2.ToString());
				}
			}
		}
		GameApp.Assets.LoadingUncachedAssets = true;
		int requireSizeMultiple = 1 << Mathx.Max(parameters.MipLevels ?? App.Graphics.Textures.DefaultMipLevels, 1) - 1;
		MultiDictionary<TextureData, (AtlasSprite, Vector2, int)> animDatas = new MultiDictionary<TextureData, (AtlasSprite, Vector2, int)>(allowDuplicateValues: false);
		List<TextureData> baseDatasInOrder = new List<TextureData>();
		List<TextureData> normalsDatasInOrder = (loadNormals ? new List<TextureData>() : null);
		PrepareAtlasSprites(inputAtlasSprites, requireSizeMultiple, loadNormals, animDatas, baseDatasInOrder, normalsDatasInOrder);
		if (baseDatasInOrder.Count == 0)
		{
			baseAtlas = null;
			normalsXYAtlas = null;
			normalsZAAtlas = null;
			return;
		}
		List<KeyValuePair<TextureData, IntRect>> baseRects = new List<KeyValuePair<TextureData, IntRect>>();
		using TextureData baseAtlasData = AtlasGenerator.CreateAtlasTextureData(baseDatasInOrder, GetMaxSingleAtlasSize(), 0, baseRects, ppp);
		if (baseAtlasData == null)
		{
			throw new Exception("Could not build atlas -- maximum size too small.");
		}
		baseAtlas = App.Graphics.Textures.Create(baseAtlasData, parameters.GetSampleMode());
		List<KeyValuePair<TextureData, IntRect>> normalsRects = (loadNormals ? new List<KeyValuePair<TextureData, IntRect>>() : null);
		PostProcessParams nppp = ppp;
		nppp.IsNormalMap = true;
		nppp.Compression = CompressionFormat.None;
		using TextureData normalsXYAtlasData = ((!loadNormals) ? null : AtlasGenerator.CreateAtlasTextureData(normalsDatasInOrder, GetMaxSingleAtlasSize(), 0, normalsRects, nppp));
		using TextureData normalsZAAtlasData = normalsXYAtlasData?.Clone();
		if (loadNormals)
		{
			if (normalsXYAtlasData == null)
			{
				throw new Exception("Could not build atlas -- maximum size too small.");
			}
			foreach (KeyValuePair<TextureData, IntRect> item in normalsRects)
			{
				item.Key.Dispose();
			}
			normalsXYAtlasData.Compress(CompressionFormat.NormalMap);
			normalsXYAtlas = App.Graphics.Textures.Create(normalsXYAtlasData, parameters.GetSampleMode());
			ConvertToNormalZA(normalsZAAtlasData);
			normalsZAAtlasData.Compress(CompressionFormat.FullAlpha);
			normalsZAAtlas = App.Graphics.Textures.Create(normalsZAAtlasData, parameters.GetSampleMode());
		}
		else
		{
			normalsXYAtlas = null;
			normalsZAAtlas = null;
		}
		foreach (KeyValuePair<TextureData, IntRect> item2 in baseRects)
		{
			var (data, rect) = item2;
			foreach (var item3 in animDatas[data])
			{
				AtlasSprite sprite4 = item3.Item1;
				Vector2 uvFactor = item3.Item2;
				int framesPerRow = item3.Item3;
				Rect source = rect;
				source.Width /= framesPerRow;
				int rows = (sprite4.FrameCount + framesPerRow - 1) / framesPerRow;
				source.Height /= rows;
				sprite4.UVOffsetPerFrame = baseAtlas.GetUVRect(source).Size;
				sprite4.FramesPerRow = framesPerRow;
				source.Size *= uvFactor;
				source = source.Inflate(-0.15f, -0.15f);
				sprite4.UVRect = baseAtlas.GetUVRect(source);
				sprite4.SubLayerIndex = 0;
			}
			data.Dispose();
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
			using BinaryWriter writer = new BinaryWriter(gz);
			baseAtlasData.WriteToRaw(writer);
			if (loadNormals)
			{
				normalsXYAtlasData.WriteToRaw(writer);
				normalsZAAtlasData.WriteToRaw(writer);
			}
			foreach (AtlasSprite sprite5 in inputAtlasSprites)
			{
				writer.Write(sprite5.UVOffsetPerFrame);
				writer.Write(sprite5.FramesPerRow);
				writer.Write(sprite5.UVRect);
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

	/// <summary>
	/// Builds the atlases for the specified sprites and params.
	/// </summary>
	public static void BuildAtlases(IEnumerable<AtlasSprite> inputAtlasSprites, AtlasTextureParams parameters, bool loadNormals, out Texture[]? baseAtlases, out Texture[]? normalsXYAtlases, out Texture[]? normalsZAAtlases)
	{
		if (inputAtlasSprites == null)
		{
			throw new ArgumentNullException("inputAtlasSprites");
		}
		if (parameters == null)
		{
			throw new ArgumentNullException("parameters");
		}
		PostProcessParams ppp = parameters.GetPostProcessParams();
		using HashWriter hashWriter = new HashWriter();
		hashWriter.Write(2);
		hashWriter.Write(loadNormals);
		bool hasSprites = false;
		foreach (AtlasSprite sprite in inputAtlasSprites)
		{
			hasSprites = true;
			if (sprite.Files != null)
			{
				FilePath[] files = sprite.Files;
				foreach (FilePath path in files)
				{
					hashWriter.Write(path);
					hashWriter.Write(File.GetLastWriteTimeUtc(App.Platform?.ResolveAssetPath(path) ?? path).Ticks);
				}
			}
			if (loadNormals && sprite.NormalsFiles != null)
			{
				FilePath[] normalsFiles = sprite.NormalsFiles;
				foreach (FilePath path2 in normalsFiles)
				{
					hashWriter.Write(path2);
					hashWriter.Write(File.GetLastWriteTimeUtc(App.Platform?.ResolveAssetPath(path2) ?? path2).Ticks);
				}
			}
		}
		ppp.WriteTo(hashWriter);
		hashWriter.Write(App.Graphics.Capabilities.MaxTextureSize);
		string cacheFile = Paths.TextureCacheFolder / (hashWriter.ComputeHashString() + ".cache");
		if (!hasSprites)
		{
			baseAtlases = null;
			normalsXYAtlases = null;
			normalsZAAtlases = null;
			return;
		}
		if (!GameApp.IsCachingDisabled && File.Exists(cacheFile))
		{
			baseAtlases = null;
			normalsXYAtlases = null;
			normalsZAAtlases = null;
			try
			{
				TextureCache.MarkCacheFileUsed(new AbsolutePath(cacheFile));
				using FileStream fs = File.OpenRead(cacheFile);
				using MemoryStream decompressed = fs.DecompressGzip();
				using BinaryReader reader = new BinaryReader(decompressed);
				int count = reader.ReadInt32();
				baseAtlases = new Texture[count];
				for (int k = 0; k < count; k++)
				{
					using TextureData data = TextureData.ReadFromRaw(reader);
					baseAtlases[k] = App.Graphics.Textures.Create(data, parameters.GetSampleMode());
				}
				if (loadNormals)
				{
					normalsXYAtlases = new Texture[count];
					for (int l = 0; l < count; l++)
					{
						using TextureData data2 = TextureData.ReadFromRaw(reader);
						normalsXYAtlases[l] = App.Graphics.Textures.Create(data2, parameters.GetSampleMode());
					}
					normalsZAAtlases = new Texture[count];
					for (int m = 0; m < count; m++)
					{
						using TextureData data3 = TextureData.ReadFromRaw(reader);
						normalsZAAtlases[m] = App.Graphics.Textures.Create(data3, parameters.GetSampleMode());
					}
				}
				else
				{
					normalsXYAtlases = null;
					normalsZAAtlases = null;
				}
				foreach (AtlasSprite sprite2 in inputAtlasSprites)
				{
					sprite2.UVOffsetPerFrame = reader.ReadVector2();
					sprite2.FramesPerRow = reader.ReadInt32();
					sprite2.UVRect = reader.ReadRect();
					sprite2.SubLayerIndex = reader.ReadInt32();
				}
				return;
			}
			catch (Exception ex)
			{
				DisposeAtlases(baseAtlases);
				DisposeAtlases(normalsXYAtlases);
				DisposeAtlases(normalsZAAtlases);
				Logger.Log(ex.ToString());
				try
				{
					File.Delete(cacheFile);
				}
				catch (Exception ex2)
				{
					Logger.Log(ex2.ToString());
				}
				static void DisposeAtlases(Texture[]? atlases)
				{
					if (atlases == null)
						return;
					foreach (Texture? atlas in atlases)
						atlas?.Dispose();
				}
			}
		}
		GameApp.Assets.LoadingUncachedAssets = true;
		int requireSizeMultiple = 1 << Mathx.Max(parameters.MipLevels ?? App.Graphics.Textures.DefaultMipLevels, 1) - 1;
		MultiDictionary<TextureData, (AtlasSprite, Vector2, int)> animDatas = new MultiDictionary<TextureData, (AtlasSprite, Vector2, int)>(allowDuplicateValues: false);
		List<TextureData> baseDatasInOrder = new List<TextureData>();
		List<TextureData> normalsDatasInOrder = (loadNormals ? new List<TextureData>() : null);
		PrepareAtlasSprites(inputAtlasSprites, requireSizeMultiple, loadNormals, animDatas, baseDatasInOrder, normalsDatasInOrder);
		if (baseDatasInOrder.Count == 0)
		{
			baseAtlases = null;
			normalsXYAtlases = null;
			normalsZAAtlases = null;
			return;
		}
		List<KeyValuePair<TextureData, (int, IntRect)>> baseRects = new List<KeyValuePair<TextureData, (int, IntRect)>>();
		TextureData[] baseAtlasDatas = CreateAtlasTextureDatas(baseDatasInOrder, App.Graphics.Capabilities.MaxTextureSize, 0, baseRects, ppp);
		baseAtlases = new Texture[baseAtlasDatas.Length];
		for (int n = 0; n < baseAtlases.Length; n++)
		{
			baseAtlases[n] = App.Graphics.Textures.Create(baseAtlasDatas[n], parameters.GetSampleMode());
		}
		TextureData[] normalsXYAtlasDatas = null;
		TextureData[] normalsZAAtlasDatas = null;
		if (loadNormals)
		{
			List<KeyValuePair<TextureData, (int, IntRect)>> normalsRects = new List<KeyValuePair<TextureData, (int, IntRect)>>();
			PostProcessParams nppp = ppp;
			nppp.IsNormalMap = true;
			nppp.Compression = CompressionFormat.None;
			normalsXYAtlasDatas = CreateAtlasTextureDatas(normalsDatasInOrder, App.Graphics.Capabilities.MaxTextureSize, 0, normalsRects, nppp);
			foreach (KeyValuePair<TextureData, (int, IntRect)> item in normalsRects)
			{
				item.Key.Dispose();
			}
			normalsZAAtlasDatas = new TextureData[normalsXYAtlasDatas.Length];
			normalsXYAtlases = new Texture[normalsXYAtlasDatas.Length];
			normalsZAAtlases = new Texture[normalsXYAtlasDatas.Length];
			for (int num = 0; num < normalsXYAtlasDatas.Length; num++)
			{
				normalsZAAtlasDatas[num] = normalsXYAtlasDatas[num].Clone();
				normalsXYAtlasDatas[num].Compress(CompressionFormat.NormalMap);
				normalsXYAtlases[num] = App.Graphics.Textures.Create(normalsXYAtlasDatas[num], parameters.GetSampleMode());
				ConvertToNormalZA(normalsZAAtlasDatas[num]);
				normalsZAAtlasDatas[num].Compress(CompressionFormat.FullAlpha);
				normalsZAAtlases[num] = App.Graphics.Textures.Create(normalsZAAtlasDatas[num], parameters.GetSampleMode());
			}
		}
		else
		{
			normalsXYAtlases = null;
			normalsZAAtlases = null;
		}
		foreach (KeyValuePair<TextureData, (int, IntRect)> item2 in baseRects)
		{
			var (textureData2, tuple2) = item2;
			Rect rect = tuple2.Item2;
			TextureData data4 = textureData2;
			int subLayerIndex = tuple2.Item1;
			Rect rect2 = rect;
			foreach (var item3 in animDatas[data4])
			{
				AtlasSprite sprite4 = item3.Item1;
				Vector2 uvFactor = item3.Item2;
				int framesPerRow = item3.Item3;
				Rect source = rect2;
				source.Width /= framesPerRow;
				int rows = (sprite4.FrameCount + framesPerRow - 1) / framesPerRow;
				source.Height /= rows;
				sprite4.UVOffsetPerFrame = baseAtlases[subLayerIndex].GetUVRect(source).Size;
				sprite4.FramesPerRow = framesPerRow;
				source.Size *= uvFactor;
				source = source.Inflate(-0.15f, -0.15f);
				sprite4.UVRect = baseAtlases[subLayerIndex].GetUVRect(source);
				sprite4.SubLayerIndex = subLayerIndex;
			}
			data4.Dispose();
		}
		if (!GameApp.IsCachingDisabled)
		{
			try
			{
				Directory.CreateDirectory(Paths.TextureCacheFolder);
				using FileStream fs2 = File.Create(cacheFile);
				using GZipStream gz = new GZipStream(fs2, CompressionLevel.Optimal);
				using BinaryWriter writer = new BinaryWriter(gz);
				writer.Write(baseAtlasDatas.Length);
				TextureData[] array = baseAtlasDatas;
				foreach (TextureData atlas in array)
				{
					atlas.WriteToRaw(writer);
				}
				if (loadNormals)
				{
					TextureData[] array2 = normalsXYAtlasDatas;
					foreach (TextureData atlas2 in array2)
					{
						atlas2.WriteToRaw(writer);
					}
					TextureData[] array3 = normalsZAAtlasDatas;
					foreach (TextureData atlas3 in array3)
					{
						atlas3.WriteToRaw(writer);
					}
				}
				foreach (AtlasSprite sprite5 in inputAtlasSprites)
				{
					writer.Write(sprite5.UVOffsetPerFrame);
					writer.Write(sprite5.FramesPerRow);
					writer.Write(sprite5.UVRect);
					writer.Write(sprite5.SubLayerIndex);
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
					}
					catch (Exception ex3)
					{
						Logger.Log(ex3.ToString());
					}
				}
			}
		}
		for (int num5 = 0; num5 < baseAtlasDatas.Length; num5++)
		{
			baseAtlasDatas[num5].Dispose();
		}
		if (loadNormals)
		{
			for (int num6 = 0; num6 < normalsXYAtlasDatas.Length; num6++)
			{
				normalsXYAtlasDatas[num6].Dispose();
			}
			for (int num7 = 0; num7 < normalsZAAtlasDatas.Length; num7++)
			{
				normalsZAAtlasDatas[num7].Dispose();
			}
		}
	}

	/// <summary>
	/// Called to generate the debug menus.
	/// </summary>
	public static void OnDebugMenus(QuickGui gui)
	{
		bool atlasesOpen;
		using (gui.MenuCategory("Atlases", out atlasesOpen))
		{
			if (!atlasesOpen)
			{
				return;
			}
			ShipRules[] ships = GameApp.Rules.Ships;
			foreach (ShipRules shipRules in ships)
			{
				bool shipOpen;
				using (gui.MenuSubCategory(shipRules.ID.ToString(), out shipOpen))
				{
					if (!shipOpen)
					{
						continue;
					}
					bool partsOpen;
					using (gui.MenuSubCategory("View Parts", out partsOpen))
					{
						if (partsOpen)
						{
							foreach (ID<ShipRenderLayerRules> layerID in shipRules.RenderLayers.Keys.OrderBy((ID<ShipRenderLayerRules> s) => s.ToString()))
							{
								(Texture, Texture, Texture)[] atlasTextures = shipRules.RenderLayers[layerID].AtlasTextures;
								if (atlasTextures == null)
								{
									continue;
								}
								bool layerOpen;
								using (gui.MenuSubCategory($"View Layer: \"{layerID}\"", out layerOpen))
								{
									if (!layerOpen)
									{
										continue;
									}
									for (int i2 = 0; i2 < atlasTextures.Length; i2++)
									{
										var (baseTex, normalsXYTex, normalsZATex) = atlasTextures[i2];
										if (gui.MenuItem($"Sub-Layer {i2} (Base)"))
										{
											App.Dev.ViewTexture(baseTex);
										}
										if (normalsXYTex != null && gui.MenuItem($"Sub-Layer {i2} (Normals XY)"))
										{
											App.Dev.ViewTexture(normalsXYTex);
										}
										if (normalsZATex != null && gui.MenuItem($"Sub-Layer {i2} (Normals ZA)"))
										{
											App.Dev.ViewTexture(normalsZATex);
										}
									}
								}
							}
						}
					}
					if (shipRules.Blueprints.AtlasTextures != null)
					{
						bool blueprintsOpen;
						using (gui.MenuSubCategory("View Blueprints", out blueprintsOpen))
						{
							if (blueprintsOpen)
							{
								for (int i3 = 0; i3 < shipRules.Blueprints.AtlasTextures.Length; i3++)
								{
									if (gui.MenuItem($"Sub-Layer {i3}"))
									{
										App.Dev.ViewTexture(shipRules.Blueprints.AtlasTextures[i3]);
									}
								}
							}
						}
					}
					if (shipRules.Redprints.IndicatorsAtlasTextures != null)
					{
						bool repairOpen;
						using (gui.MenuSubCategory("View Repair Indicators", out repairOpen))
						{
							if (repairOpen)
							{
								for (int i4 = 0; i4 < shipRules.Redprints.IndicatorsAtlasTextures.Length; i4++)
								{
									if (gui.MenuItem($"Sub-Layer {i4}"))
									{
										App.Dev.ViewTexture(shipRules.Redprints.IndicatorsAtlasTextures[i4]);
									}
								}
							}
						}
					}
					Texture[]? atlasTextures2 = shipRules.Roofs.AtlasTextures;
					if (atlasTextures2 == null || atlasTextures2.Length == 0)
					{
						continue;
					}
					bool decalsOpen;
					using (gui.MenuSubCategory("View Roof Decals", out decalsOpen))
					{
						if (!decalsOpen)
						{
							continue;
						}
						for (int i5 = 0; i5 < shipRules.Roofs.AtlasTextures.Length; i5++)
						{
							if (gui.MenuItem($"Sub-Layer {i5}"))
							{
								App.Dev.ViewTexture(shipRules.Roofs.AtlasTextures[i5]);
							}
						}
					}
				}
			}
			gui.MenuSeparator();
			bool crewOpen;
			using (gui.MenuSubCategory("Crew", out crewOpen))
			{
				if (crewOpen)
				{
					if (gui.MenuItem("Base"))
					{
						App.Dev.ViewTexture(GameApp.Rules.Crew.ShipCrewAtlasMaterial.Texture);
					}
					if (gui.MenuItem("Normals XY"))
					{
						App.Dev.ViewTexture((Texture)GameApp.Rules.Crew.SpaceCrewAtlasMaterial.ShaderConstants[ShaderConstantIDs.NormalsXYTexture, ShaderConstantType.Texture]);
					}
					if (gui.MenuItem("Normals ZA"))
					{
						App.Dev.ViewTexture((Texture)GameApp.Rules.Crew.SpaceCrewAtlasMaterial.ShaderConstants[ShaderConstantIDs.NormalsZATexture, ShaderConstantType.Texture]);
					}
				}
			}
		}
	}

	/// <summary>
	/// Combines the specified bitmaps into one large atlas texture.
	/// </summary>
	/// <param name="datas">The textures to place into the new atlas.</param>
	/// <param name="maxSize">The maximum size of the atlas bitmap.</param>
	/// <param name="padding">The number of pixels between each image in the atlas.</param>
	/// <param name="resultRects">A collection that will be filled with the passed bitmaps and their associated locations in the atlas.</param>
	/// <returns>The resulting atlas bitmap, or null if the specified bitmaps could not fit in the atlas.</returns>
	public static TextureData[] CreateAtlasTextureDatas(IEnumerable<TextureData> datas, IntVector2 maxSize, int padding, ICollection<KeyValuePair<TextureData, (int, IntRect)>> resultRects, PostProcessParams postProcessParams)
	{
		if (datas == null)
		{
			throw new ArgumentNullException("datas");
		}
		if (resultRects == null)
		{
			throw new ArgumentNullException("resultRects");
		}
		if (resultRects.Count > 0)
		{
			throw new ArgumentException("The specified resultRects collection must not contain any initial items.", "resultRects");
		}
		Dictionary<TextureData, IntVector2> sizes = new Dictionary<TextureData, IntVector2>();
		foreach (TextureData data in datas)
		{
			sizes.Add(data, data.PixelSize);
		}
		List<TextureData> textures = new List<TextureData>();
		while (sizes.Count > 0)
		{
			Dictionary<TextureData, IntRect> subResultRects = new Dictionary<TextureData, IntRect>();
			AtlasUtil.ComputeAtlasRects(sizes, maxSize, padding, subResultRects, out var atlasSize);
			_ = atlasSize == IntVector2.Zero;
			TextureData atlasData = TextureData.CreateEmpty(atlasSize);
			foreach (var (data2, r) in subResultRects)
			{
				sizes.Remove(data2);
				resultRects.Add(new KeyValuePair<TextureData, (int, IntRect)>(data2, (textures.Count, r)));
				data2.CopyTo(atlasData, r.Location);
			}
			atlasData.ApplyPostProcessParams(postProcessParams);
			textures.Add(atlasData);
		}
		return textures.ToArray();
	}

	/// <summary>
	/// Converts the specified TextureData to use the green channel for normal map Z values and the alpha channel for alpha values.
	/// The red and blue channels will be zeroed.
	/// </summary>
	private unsafe static void ConvertToNormalZA(TextureData data)
	{
		for (int lvl = 0; lvl < data.MipLevels; lvl++)
		{
			data.GetMipLevelData(lvl, out var ptr, out var pixelSize, out var _, out var stride);
			for (int y = 0; y < pixelSize.Y; y++)
			{
				IntColor* rowPtr = (IntColor*)(ptr + y * stride);
				for (int x = 0; x < pixelSize.X; x++)
				{
					IntColor* pixel = rowPtr + x;
					IntColor c = *pixel;
					*pixel = new IntColor(0, c.B, 0, c.A);
				}
			}
		}
	}
}
