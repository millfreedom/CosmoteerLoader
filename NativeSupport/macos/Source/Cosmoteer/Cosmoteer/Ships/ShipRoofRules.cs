using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships.Paint;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.Logging;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores rules related to ship roofs.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class ShipRoofRules
{
	[Serialize]
	public float RoofFadeInDuration;

	[Serialize]
	public float RoofFadeOutDuration;

	[Serialize(Optional = true)]
	public AbsolutePath[]? RoofTexturesFolders;

	[Serialize(Alias = "DefaultRoofTexture", Optional = true)]
	public ID<RoofTexture>? DefaultRoofTextureID;

	[Serialize]
	public Vector2 RoofTextureSizePerTile;

	[Serialize]
	public Shader DecalsShader;

	[Serialize(Optional = true)]
	public DecalGroupRules[]? RoofDecalGroups;

	[Serialize(Optional = true)]
	public Dictionary<ID<Decal>, IntVector2>? RoofDecalDefaultSizes;

	[Serialize(Optional = true)]
	[KeyValuePairNames(Key = "Old", Value = "New")]
	public Dictionary<ID<Decal>, Decal>? RoofDecalUpgrades;

	[Serialize]
	public AtlasTextureParams DecalsAtlasParams;

	[Serialize]
	public IntVector2 DecalSizePerTile;

	[Serialize]
	public Range<float> BaseColorSRange;

	[Serialize]
	public Range<float> BaseColorVRange;

	[Serialize]
	public Range<float> BaseTextureARange;

	[Serialize]
	public Range<float> DecalsSRange;

	[Serialize]
	public Range<float> DecalsVRange;

	[Serialize]
	public Color DefaultBaseColor;

	[Serialize]
	public Color[] DefaultDecalsColors;

	public readonly SortedDictionary<ID<RoofTexture>, Texture> RoofTextures = new SortedDictionary<ID<RoofTexture>, Texture>();

	[PortableHash]
	public readonly SortedDictionary<ID<Decal>, RoofDecalInfo> RoofDecals = new SortedDictionary<ID<Decal>, RoofDecalInfo>();

	public readonly Dictionary<DecalGroupRules, List<ID<Decal>>> RoofDecalsByGroup = new Dictionary<DecalGroupRules, List<ID<Decal>>>();

	public Texture[]? AtlasTextures;

	[PortableHash]
	public IEnumerable<ID<RoofTexture>> RoofTextureIDs => RoofTextures.Keys;

	public Texture? DefaultRoofTexture
	{
		get
		{
			ID<RoofTexture>? defaultRoofTextureID = DefaultRoofTextureID;
			if (defaultRoofTextureID.HasValue)
			{
				ID<RoofTexture> id = defaultRoofTextureID.GetValueOrDefault();
				return RoofTextures[id];
			}
			return null;
		}
	}

	/// <summary>
	/// Reads a ShipRoofRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private ShipRoofRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		LoadRoofTextures();
		BuildRoofDecalsAtlas();
		if (AtlasTextures != null)
		{
			for (int i = 0; i < AtlasTextures.Length; i++)
			{
				AtlasTextures[i].DebugName = $"decals#{i}";
			}
		}
	}

	/// <summary>
	/// Gets the roof texture specified in the save file.
	/// </summary>
	public Texture? ReadRoofTexture(GenericSerialReader reader, string keyName)
	{
		if (reader.TryReadFromPath<ID<RoofTexture>>(keyName, out var id))
		{
			return GetRoofTexture(id);
		}
		return DefaultRoofTexture;
	}

	/// <summary>
	/// Returns the roof texture corresponding with the specified ID, or the default texture
	/// if such a corresponding texture doesn't exist.
	/// </summary>
	public Texture? GetRoofTexture(ID<RoofTexture>? id)
	{
		if (id.HasValue && RoofTextures.TryGetValue(id.Value, out Texture tex))
		{
			return tex;
		}
		return DefaultRoofTexture;
	}

	/// <summary>
	/// Returns the ID of the specified roof texture, or null if that texture isn't a roof texture.
	/// </summary>
	public ID<RoofTexture>? GetRoofTextureID(Texture? tex)
	{
		if (tex == null)
		{
			return null;
		}
		foreach (var (name, t) in RoofTextures)
		{
			if (t == tex)
			{
				return name;
			}
		}
		return null;
	}

	/// <summary>
	/// Loads the base roof textures.
	/// </summary>
	private void LoadRoofTextures()
	{
		if (RoofTexturesFolders == null)
		{
			return;
		}
		for (int i = RoofTexturesFolders.Length - 1; i >= 0; i--)
		{
			AbsolutePath folder = RoofTexturesFolders[i];
			string sourceFolder = App.Platform?.ResolveAssetPath(folder) ?? folder;
			string[] files = Directory.GetFiles(sourceFolder, "*.png");
			foreach (string sourcePath in files)
			{
				string filename = Path.Combine(folder, Path.GetFileName(sourcePath));
				ID<RoofTexture> id = new ID<RoofTexture>(Path.GetFileNameWithoutExtension(filename));
				if (!RoofTextures.ContainsKey(id))
				{
					TextureFactory textures = App.Graphics.Textures;
					int? mipLevels = 0;
					TextureSampleMode? sampleMode = TextureSampleMode.Point;
					TextureUVMode? uMode = TextureUVMode.Wrap;
					TextureUVMode? vMode = TextureUVMode.Wrap;
					Texture tex = textures.Load(filename, mipLevels, null, null, null, null, sampleMode, uMode, vMode);
					RoofTextures.Add(id, tex);
				}
			}
		}
	}

	/// <summary>
	/// Creates the roof decals atlas.
	/// </summary>
	private void BuildRoofDecalsAtlas()
	{
		if (RoofDecalGroups == null)
		{
			return;
		}
		PostProcessParams ppp = DecalsAtlasParams.GetPostProcessParams();
		List<(string Filename, string SourcePath, ID<Decal> Id, DecalGroupRules Group)> files = new();
		HashSet<ID<Decal>> ids = new HashSet<ID<Decal>>();
		DecalGroupRules[] roofDecalGroups = RoofDecalGroups;
		foreach (DecalGroupRules group in roofDecalGroups)
		{
			for (int i2 = group.Folders.Length - 1; i2 >= 0; i2--)
			{
				AbsolutePath folder = group.Folders[i2];
				string sourceFolder = App.Platform?.ResolveAssetPath(folder) ?? folder;
				HashSet<string> whitelist = null;
				string whitelistPath = Path.Combine(sourceFolder, "whitelist.txt");
				whitelistPath = App.Platform?.ResolveAssetPath(whitelistPath) ?? whitelistPath;
				if (File.Exists(whitelistPath))
				{
					whitelist = new HashSet<string>(File.ReadAllLines(whitelistPath));
				}
				string[] files2 = Directory.GetFiles(sourceFolder, "*.png");
				foreach (string sourcePath in files2)
				{
					string idStr = Path.GetFileNameWithoutExtension(sourcePath);
					if (whitelist == null || whitelist.Contains(idStr))
					{
						ID<Decal> id = new ID<Decal>(idStr);
						if (ids.Add(id))
						{
							string filename = Path.Combine(folder, Path.GetFileName(sourcePath));
							files.Add((filename, sourcePath, id, group));
						}
					}
				}
			}
		}
		using HashWriter hashWriter = new HashWriter();
		hashWriter.Write(2);
		foreach (var item in files)
		{
			hashWriter.Write(item.Filename);
			hashWriter.Write(File.GetLastWriteTimeUtc(item.SourcePath).Ticks);
		}
		ppp.WriteTo(hashWriter);
		hashWriter.Write(App.Graphics.Capabilities.MaxTextureSize);
		string cacheFile = Paths.TextureCacheFolder / (hashWriter.ComputeHashString() + ".cache");
		if (!GameApp.IsCachingDisabled && File.Exists(cacheFile))
		{
			try
			{
				TextureCache.MarkCacheFileUsed(new AbsolutePath(cacheFile));
				using FileStream fs = File.OpenRead(cacheFile);
				using MemoryStream decompressed = fs.DecompressGzip();
				using BinaryReader reader = new BinaryReader(decompressed);
				int count = reader.ReadInt32();
				AtlasTextures = new Texture[count];
				for (int k = 0; k < count; k++)
				{
					using TextureData data = TextureData.ReadFromRaw(reader);
					AtlasTextures[k] = App.Graphics.Textures.Create(data, DecalsAtlasParams.GetSampleMode());
				}
				foreach (var item2 in files)
				{
					ID<Decal> id2 = item2.Id;
					DecalGroupRules group2 = item2.Group;
					Rect uv = reader.ReadRect();
					IntVector2 size = reader.ReadIntVector2();
					int subLayerIndex = reader.ReadInt32();
					Dictionary<ID<Decal>, IntVector2>? roofDecalDefaultSizes = RoofDecalDefaultSizes;
					if (roofDecalDefaultSizes == null || !roofDecalDefaultSizes.TryGetValue(id2, out var defaultSize))
					{
						defaultSize = size;
					}
					RoofDecals.Add(id2, new RoofDecalInfo(uv, defaultSize, size, subLayerIndex));
					if (!RoofDecalsByGroup.TryGetValue(group2, out List<ID<Decal>> list))
					{
						RoofDecalsByGroup.Add(group2, list = new List<ID<Decal>>());
					}
					list.Add(id2);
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
				BuildRoofDecalsAtlas();
				return;
			}
		}
		GameApp.Assets.LoadingUncachedAssets = true;
		int requireSizeMultiple = 1 << Mathx.Max(ppp.MipLevels, 1) - 1;
		Dictionary<ID<Decal>, (TextureData, Vector2, DecalGroupRules)> roofDatasByName = new Dictionary<ID<Decal>, (TextureData, Vector2, DecalGroupRules)>();
		foreach (var item3 in files)
		{
			ID<Decal> id3 = item3.Id;
			DecalGroupRules group3 = item3.Group;
			TextureData data2 = TextureData.LoadFrom(item3.SourcePath);
			data2.SetTransparentColors(IntColor.TransparentWhite);
			IntVector2 newSize = new IntVector2(Mathx.MultipleCeiling(data2.PixelSize.X, requireSizeMultiple), Mathx.MultipleCeiling(data2.PixelSize.Y, requireSizeMultiple));
			Vector2 uvFactor = new Vector2((float)data2.PixelSize.X / (float)newSize.X, (float)data2.PixelSize.Y / (float)newSize.Y);
			data2.Resize(newSize, ResizeMode.CanvasOnly);
			roofDatasByName.Add(id3, (data2, uvFactor, group3));
		}
		Dictionary<TextureData, (int, IntRect)> rects = new Dictionary<TextureData, (int, IntRect)>();
		TextureData[] atlases = AtlasTools.CreateAtlasTextureDatas(roofDatasByName.Values.Select(((TextureData Data, Vector2 UVFactor, DecalGroupRules Group) t) => t.Data), App.Graphics.Capabilities.MaxTextureSize, 0, rects, ppp);
		AtlasTextures = new Texture[atlases.Length];
		for (int i3 = 0; i3 < AtlasTextures.Length; i3++)
		{
			AtlasTextures[i3] = App.Graphics.Textures.Create(atlases[i3], DecalsAtlasParams.GetSampleMode());
		}
		foreach (KeyValuePair<ID<Decal>, (TextureData, Vector2, DecalGroupRules)> item4 in roofDatasByName)
		{
			item4.Deconstruct(out var key, out var value);
			(TextureData, Vector2, DecalGroupRules) tuple = value;
			ID<Decal> name = key;
			TextureData data3 = tuple.Item1;
			Vector2 uvFactor2 = tuple.Item2;
			DecalGroupRules group4 = tuple.Item3;
			(int, IntRect) tuple2 = rects[data3];
			Rect rect = tuple2.Item2;
			int subLayerIndex2 = tuple2.Item1;
			Rect uv2 = rect;
			uv2.Size *= uvFactor2;
			uv2 = uv2.Inflate(-0.15f, -0.15f);
			uv2 = AtlasTextures[subLayerIndex2].GetUVRect(uv2);
			IntVector2 size2 = data3.PixelSize / DecalSizePerTile;
			if (size2 * DecalSizePerTile != data3.PixelSize)
			{
				throw new Exception($"Dimensions of decal '{name}' must be multiples of {DecalSizePerTile.X}x{DecalSizePerTile.Y}.");
			}
			Dictionary<ID<Decal>, IntVector2>? roofDecalDefaultSizes2 = RoofDecalDefaultSizes;
			if (roofDecalDefaultSizes2 == null || !roofDecalDefaultSizes2.TryGetValue(name, out var defaultSize2))
			{
				defaultSize2 = size2;
			}
			RoofDecals.Add(name, new RoofDecalInfo(uv2, defaultSize2, size2, subLayerIndex2));
			if (!RoofDecalsByGroup.TryGetValue(group4, out List<ID<Decal>> list2))
			{
				RoofDecalsByGroup.Add(group4, list2 = new List<ID<Decal>>());
			}
			list2.Add(name);
			data3.Dispose();
		}
		if (!GameApp.IsCachingDisabled)
		{
			try
			{
				Directory.CreateDirectory(Paths.TextureCacheFolder);
				using FileStream fs2 = File.Create(cacheFile);
				using GZipStream gz = new GZipStream(fs2, CompressionLevel.Optimal);
				using BinaryWriter writer = new BinaryWriter(gz);
				writer.Write(atlases.Length);
				TextureData[] array = atlases;
				foreach (TextureData atlas in array)
				{
					atlas.WriteToRaw(writer);
				}
				foreach (var item5 in files)
				{
					ID<Decal> id4 = item5.Id;
					RoofDecalInfo info = RoofDecals[id4];
					writer.Write(info.UVRect);
					writer.Write(info.Rot0MaxSize);
					writer.Write(info.SubLayerIndex);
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
		for (int i4 = 0; i4 < atlases.Length; i4++)
		{
			atlases[i4].Dispose();
		}
	}
}
