using System;
using System.Reflection;
using System.Text;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;
using Halfling.Timing;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores the data required to create a quad for a sprite in an atlas.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AtlasSprite : IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	/// <summary>
	/// Specifies the start time of the animation, if any.
	/// </summary>
	public enum AnimStartTimeMode
	{
		/// <summary>
		/// The animation should start at time 0.
		/// </summary>
		Zero = 0,
		/// <summary>
		/// The animation should start at a very low negative number.
		/// </summary>
		MinValue = 1,
		/// <summary>
		/// The animation should start when its sprite is spawned.
		/// </summary>
		WhenSpawned = 2,
		/// <summary>
		/// The animation should start at a random amount of time in the past.
		/// </summary>
		Random = 3,
		/// <summary>
		/// The default AnimStartTimeMode, which is one of the other values.
		/// </summary>
		Default = WhenSpawned
	}

	/// <summary>
	/// Gets or sets the original image files from which the combined atlas texture will be created.
	/// These original files will be laid out horizontally to form an animation sequence.
	/// </summary>
	public FilePath[]? Files { get; set; }

	/// <summary>
	/// Gets or sets the original normals files from which the combined normals atlas texture will be created.
	/// These original files will be laid out horizontally to form an animation sequence.
	/// </summary>
	public FilePath[]? NormalsFiles { get; set; }

	/// <summary>
	/// Gets the number of frames in this sprite's animation.
	/// </summary>
	public int FrameCount => Files?.Length ?? 0;

	/// <summary>
	/// Gets whether this sprite is animated.
	/// </summary>
	public bool IsAnimated => FrameCount > 1;

	/// <summary>
	/// Gets or sets the size of the sprite.
	/// </summary>
	public Vector2 Size { get; set; }

	/// <summary>
	/// Gets or sets the offset of the sprite.
	/// </summary>
	public Vector2 Offset { get; set; }

	/// <summary>
	/// Gets or sets the Z (height) value of the sprite.
	/// </summary>
	public float Z { get; set; }

	/// <summary>
	/// Gets or sets the vertex color of the Sprite.
	/// </summary>
	public Color VertexColor { get; set; }

	/// <summary>
	/// Gets or sets the rotation of UV coordinates in 90-degree clockwise increments.
	/// </summary>
	public int UVRotation { get; set; }

	/// <summary>
	/// Gets or sets whether U coordinates will be mirrored.
	/// </summary>
	public bool MirrorU { get; set; }

	/// <summary>
	/// Gets or sets whether V coordinates will be mirrored.
	/// </summary>
	public bool MirrorV { get; set; }

	/// <summary>
	/// Gets or sets the time between each frame of animation.
	/// </summary>
	public Time AnimationInterval { get; set; }

	/// <summary>
	/// Gets the total duration of one loop of animation.
	/// </summary>
	public Time AnimationDuration => (float)AnimationInterval * (float)FrameCount;

	/// <summary>
	/// Gets or sets when the animation, if any, should start.
	/// </summary>
	public AnimStartTimeMode AnimationStartTime { get; set; }

	/// <summary>
	/// Gets or sets whether the animation should be clamped or repeating.
	/// </summary>
	public bool ClampAnimation { get; set; }

	/// <summary>
	/// Gets or sets the rotational speed of this sprite around its center.
	/// </summary>
	public Angle RotSpeed { get; set; }

	/// <summary>
	/// Gets or sets the UV rect on Texture of the first frame of animation.
	/// This property is set during atlas generation.
	/// </summary>
	public Rect UVRect { get; set; }

	/// <summary>
	/// Gets or sets the sub-layer index for the particular texture in which this AtlasSprite is stored.
	/// </summary>
	public int SubLayerIndex { get; set; }

	/// <summary>
	/// Gets or sets the UV offset per frame of animation.
	/// This property is set during atlas generation.
	/// </summary>
	public Vector2 UVOffsetPerFrame { get; set; }

	/// <summary>
	/// Gets or sets the number of frames in a single row of animation.
	/// </summary>
	public int FramesPerRow { get; set; } = 1;

	/// <summary>
	/// Creates a new AtlasSprite initialized with the default values.
	/// </summary>
	public AtlasSprite()
	{
	}

	/// <summary>
	/// Creates a new AtlasSprite initialized with the specified values.
	/// </summary>
	public AtlasSprite(FilePath[]? files, FilePath[]? normalsFiles, Vector2 size, Vector2 offset, float z, Color vertexColor, Rect uvRect, int subLayerIndex, Vector2 uvOffsetPerFrame, int framesPerRow, int uvRot, bool mirrorU, bool mirrorV, Time animationInterval, bool clampAnimation, float rotSpeed)
	{
		Files = files;
		NormalsFiles = normalsFiles;
		Size = size;
		Offset = offset;
		Z = z;
		VertexColor = vertexColor;
		UVRect = uvRect;
		SubLayerIndex = subLayerIndex;
		UVOffsetPerFrame = uvOffsetPerFrame;
		FramesPerRow = framesPerRow;
		UVRotation = uvRot;
		MirrorU = mirrorU;
		MirrorV = mirrorV;
		AnimationInterval = animationInterval;
		ClampAnimation = clampAnimation;
		RotSpeed = rotSpeed;
	}

	/// <summary>
	/// Returns the time at which a new sprite should be considered to have started animating.
	/// </summary>
	public Time GetAnimationStartTime(Clock? gameClock)
	{
		return AnimationStartTime switch
		{
			AnimStartTimeMode.Zero => (Time)0f, 
			AnimStartTimeMode.MinValue => (Time)(-10000f), 
			AnimStartTimeMode.WhenSpawned => gameClock?.Time ?? ((Time)0f), 
			AnimStartTimeMode.Random => (gameClock?.Time ?? ((Time)0f)) - App.Rand.Single(0f, AnimationDuration), 
			_ => throw new NotSupportedException($"Unknown AnimationStartTime '{AnimationStartTime}'."), 
		};
	}

	/// <summary>
	/// Creates and returns a new AtlasSprite identical to this AtlasSprite except that its UV coordinates have been rotation by the specified amount.
	/// </summary>
	public AtlasSprite MakeWithUVRotation(int uvRot)
	{
		return new AtlasSprite(Files, NormalsFiles, Size, Offset, Z, VertexColor, UVRect, SubLayerIndex, UVOffsetPerFrame, FramesPerRow, UVRotation + uvRot, MirrorU, MirrorV, AnimationInterval, ClampAnimation, RotSpeed);
	}

	/// <summary>
	/// Creates a TextureData (and possibly another for normals) containing each frame of animation in horizontal sequence.
	/// </summary>
	public void CreateAnimationTextureData(int requireSizeMultiple, bool loadNormals, out TextureData? baseData, out TextureData? normalsData, out Vector2 uvSizeFactor, out int framesPerRow)
	{
		baseData = null;
		normalsData = null;
		uvSizeFactor = default;
		framesPerRow = 1;
		if (FrameCount == 0)
		{
			return;
		}
		TextureData[] baseDatas = new TextureData[FrameCount];
		TextureData[] normalsDatas = (loadNormals ? new TextureData[FrameCount] : null);
		bool transferredFrames = false;
		try
		{
			for (int i = 0; i < FrameCount; i++)
			{
				baseDatas[i] = TextureData.LoadFrom(Files[i]);
				if (i > 0 && baseDatas[i].PixelSize != baseDatas[0].PixelSize)
				{
					throw new InvalidOperationException($"Error with sprite \"{Files[i]}\": Each animation frame must be exactly the same size.");
				}
				if (!loadNormals)
				{
					continue;
				}
				if (NormalsFiles != null)
				{
					normalsDatas[i] = TextureData.LoadFrom(NormalsFiles[i]);
					if (normalsDatas[i].PixelSize != baseDatas[i].PixelSize)
					{
						throw new InvalidOperationException($"Error with normal map: \"{NormalsFiles[i]}\": Normal maps must be exactly the same size as the base sprites.");
					}
					continue;
				}
				normalsDatas[i] = new TextureData(baseDatas[i].PixelSize);
				for (int y = 0; y < normalsDatas[i].PixelSize.Y; y++)
				{
					for (int x = 0; x < normalsDatas[i].PixelSize.X; x++)
					{
						normalsDatas[i][x, y] = new IntColor(127, 127, 127, baseDatas[i][x, y].A);
					}
				}
			}
			for (int j = 0; j < FrameCount; j++)
			{
				IntVector2 newSize = new IntVector2(Mathx.MultipleCeiling(baseDatas[j].PixelSize.X, requireSizeMultiple), Mathx.MultipleCeiling(baseDatas[j].PixelSize.Y, requireSizeMultiple));
				uvSizeFactor = new Vector2((float)baseDatas[j].PixelSize.X / (float)newSize.X, (float)baseDatas[j].PixelSize.Y / (float)newSize.Y);
				baseDatas[j].Resize(newSize, ResizeMode.CanvasOnly);
				if (loadNormals)
				{
					normalsDatas[j].Resize(newSize, ResizeMode.CanvasOnly);
				}
			}
			if (baseDatas.Length == 1)
			{
				baseData = baseDatas[0];
				normalsData = ((normalsDatas != null) ? normalsDatas[0] : null);
				transferredFrames = true;
				return;
			}
			IntVector2 frameSize = baseDatas[0].PixelSize;
			framesPerRow = Mathx.Min(baseDatas.Length, App.Graphics.Capabilities.MaxTextureSize.Y / frameSize.X);
			int rows = (baseDatas.Length + framesPerRow - 1) / framesPerRow;
			while (framesPerRow * rows - baseDatas.Length >= rows)
			{
				framesPerRow--;
			}
			int width = framesPerRow * frameSize.X;
			int height = rows * frameSize.Y;
			baseData = new TextureData(width, height);
			normalsData = (loadNormals ? new TextureData(width, height) : null);
			int xLoc = 0;
			int yLoc = 0;
			for (int k = 0; k < baseDatas.Length; k++)
			{
				baseDatas[k].CopyTo(baseData, new IntVector2(xLoc, yLoc));
				if (loadNormals)
				{
					normalsDatas[k].CopyTo(normalsData, new IntVector2(xLoc, yLoc));
				}
				xLoc += frameSize.X;
				if (xLoc >= width)
				{
					xLoc = 0;
					yLoc += frameSize.Y;
				}
			}
			baseData.FixTransparentColors();
			if (loadNormals)
			{
				normalsData.FixTransparentColors();
			}
		}
		catch
		{
			baseData?.Dispose();
			normalsData?.Dispose();
			throw;
		}
		finally
		{
			if (!transferredFrames)
			{
				foreach (TextureData? frame in baseDatas)
				{
					frame?.Dispose();
				}
				if (normalsDatas != null)
				{
					foreach (TextureData? frame in normalsDatas)
					{
						frame?.Dispose();
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns a string containing the combined full paths of every frame of animation.
	/// </summary>
	public string GetCombinedPaths()
	{
		StringBuilder sb = new StringBuilder();
		for (int i = 0; i < FrameCount; i++)
		{
			sb.Append(string.Concat(new AbsolutePath(Files[i]), ";"));
		}
		if (NormalsFiles != null)
		{
			sb.Append("::");
			for (int j = 0; j < NormalsFiles.Length; j++)
			{
				sb.Append(string.Concat(new AbsolutePath(NormalsFiles[j]), ";"));
			}
		}
		return sb.ToString();
	}

	/// <summary>
	/// Writes this object to the specified ObjectText node.
	/// </summary>
	void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (Files != null || s.HasPath(node, "File") || s.HasPath(node, "AnimationFiles"))
		{
			if (FrameCount == 1 && !s.HasPath(node, "AnimationFiles"))
			{
				s.WriteToPath(node, "File", Files[0]);
			}
			else
			{
				s.WriteToPath(node, "AnimationFiles", Files);
			}
		}
		if (NormalsFiles != null || s.HasPath(node, "NormalsFile") || s.HasPath(node, "NormalsAnimationFiles"))
		{
			if (FrameCount == 1 && !s.HasPath(node, "NormalsAnimationFiles"))
			{
				s.WriteToPath(node, "NormalsFile", NormalsFiles[0]);
			}
			else
			{
				s.WriteToPath(node, "NormalsAnimationFiles", NormalsFiles);
			}
		}
		if (Size != Vector2.One || s.HasPath(node, "Size"))
		{
			s.WriteToPath(node, "Size", Size);
		}
		if (Offset != Vector2.Zero || s.HasPath(node, "Offset"))
		{
			s.WriteToPath(node, "Offset", Offset);
		}
		if (!Z.Equals(0f) || s.HasPath(node, "Z"))
		{
			s.WriteToPath(node, "Z", Z);
		}
		if (VertexColor != Color.White || s.HasPath(node, "VertexColor"))
		{
			s.WriteToPath(node, "VertexColor", VertexColor);
		}
		if (UVRotation != 0 || s.HasPath(node, "UVRotation"))
		{
			s.WriteToPath(node, "UVRotation", UVRotation);
		}
		if (MirrorU || s.HasPath(node, "MirrorU"))
		{
			s.WriteToPath(node, "MirrorU", MirrorU);
		}
		if (MirrorV || s.HasPath(node, "MirrorV"))
		{
			s.WriteToPath(node, "MirrorV", MirrorV);
		}
		if ((FrameCount > 1 && AnimationInterval != 1f) || s.HasPath(node, "AnimationInterval"))
		{
			s.WriteToPath(node, "AnimationInterval", AnimationInterval);
		}
		if ((FrameCount > 1 && AnimationStartTime != AnimStartTimeMode.WhenSpawned) || s.HasPath(node, "AnimationStartTime"))
		{
			s.WriteToPath(node, "AnimationStartTime", AnimationStartTime);
		}
		if (RotSpeed != 0f || s.HasPath(node, "RotSpeed"))
		{
			s.WriteToPath(node, "RotSpeed", RotSpeed);
		}
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(source is OTGroupNode g))
		{
			throw new DeserializeException("Unable to deserialize a AtlasSprite from non-Group node at path " + source.PathAndPosWithFile + ".");
		}
		FilePath[] animFiles;
		if (s.TryReadFromPath<FilePath>(g, "File", out var file))
		{
			Files = new FilePath[1] { file };
		}
		else if (s.TryReadFromPath<FilePath[]>(g, "AnimationFiles", out animFiles))
		{
			Files = animFiles;
		}
		FilePath[] normalsAnimFiles;
		if (s.TryReadFromPath<FilePath>(g, "NormalsFile", out var normalsFile))
		{
			NormalsFiles = new FilePath[1] { normalsFile };
		}
		else if (s.TryReadFromPath<FilePath[]>(g, "NormalsAnimationFiles", out normalsAnimFiles))
		{
			NormalsFiles = normalsAnimFiles;
		}
		if (NormalsFiles != null && NormalsFiles.Length != FrameCount)
		{
			throw new DeserializeException("Number of normals files must exactly match the number of sprite files.");
		}
		Size = s.ReadOptionalFromPath(g, "Size", (Files != null) ? Vector2.One : Vector2.Zero);
		Offset = s.ReadOptionalFromPath(g, "Offset", Vector2.Zero);
		Z = s.ReadOptionalFromPath(g, "Z", 0f);
		VertexColor = s.ReadOptionalFromPath(g, "VertexColor", (Files != null) ? Color.White : Color.TransparentWhite);
		UVRotation = s.ReadOptionalFromPath(g, "UVRotation", 0);
		MirrorU = s.ReadOptionalFromPath(g, "MirrorU", defaultValue: false);
		MirrorV = s.ReadOptionalFromPath(g, "MirrorV", defaultValue: false);
		AnimationInterval = s.ReadOptionalFromPath(g, "AnimationInterval", Time.FromSeconds(1.0));
		AnimationStartTime = s.ReadOptionalFromPath(g, "AnimationStartTime", AnimStartTimeMode.WhenSpawned);
		ClampAnimation = s.ReadOptionalFromPath(g, "ClampAnimation", defaultValue: false);
		RotSpeed = s.ReadOptionalFromPath(g, "RotSpeed", Angle.Zero);
	}

	/// <summary>
	/// Rotates the specified quad's UV coordinates by the specified number of 90-degree intervals.
	/// </summary>
	public static void RotateQuadUVsAndTangents(ref AtlasQuad quad, bool uMirror, bool vMirror, int rot)
	{
		if (uMirror)
		{
			Util.Swap(ref quad.V1.AnimTextureUV, ref quad.V2.AnimTextureUV);
			Util.Swap(ref quad.V3.AnimTextureUV, ref quad.V4.AnimTextureUV);
			quad.V1.Tangent.Z = 0f - quad.V1.Tangent.Z;
			quad.V2.Tangent.Z = 0f - quad.V2.Tangent.Z;
			quad.V3.Tangent.Z = 0f - quad.V3.Tangent.Z;
			quad.V4.Tangent.Z = 0f - quad.V4.Tangent.Z;
		}
		if (vMirror)
		{
			Util.Swap(ref quad.V1.AnimTextureUV, ref quad.V3.AnimTextureUV);
			Util.Swap(ref quad.V2.AnimTextureUV, ref quad.V4.AnimTextureUV);
			quad.V1.Tangent.W = 0f - quad.V1.Tangent.W;
			quad.V2.Tangent.W = 0f - quad.V2.Tangent.W;
			quad.V3.Tangent.W = 0f - quad.V3.Tangent.W;
			quad.V4.Tangent.W = 0f - quad.V4.Tangent.W;
		}
		switch (rot)
		{
		case 1:
		{
			Vector2 temp3 = quad.V1.AnimTextureUV;
			quad.V1.AnimTextureUV = quad.V3.AnimTextureUV;
			quad.V3.AnimTextureUV = quad.V4.AnimTextureUV;
			quad.V4.AnimTextureUV = quad.V2.AnimTextureUV;
			quad.V2.AnimTextureUV = temp3;
			quad.V1.Tangent.XY = new Vector2(0f - quad.V1.Tangent.Y, quad.V1.Tangent.X);
			quad.V2.Tangent.XY = new Vector2(0f - quad.V2.Tangent.Y, quad.V2.Tangent.X);
			quad.V3.Tangent.XY = new Vector2(0f - quad.V3.Tangent.Y, quad.V3.Tangent.X);
			quad.V4.Tangent.XY = new Vector2(0f - quad.V4.Tangent.Y, quad.V4.Tangent.X);
			break;
		}
		case 2:
		{
			Vector2 temp2 = quad.V1.AnimTextureUV;
			quad.V1.AnimTextureUV = quad.V4.AnimTextureUV;
			quad.V4.AnimTextureUV = temp2;
			temp2 = quad.V2.AnimTextureUV;
			quad.V2.AnimTextureUV = quad.V3.AnimTextureUV;
			quad.V3.AnimTextureUV = temp2;
			quad.V1.Tangent.XY = new Vector2(0f - quad.V1.Tangent.X, 0f - quad.V1.Tangent.Y);
			quad.V2.Tangent.XY = new Vector2(0f - quad.V2.Tangent.X, 0f - quad.V2.Tangent.Y);
			quad.V3.Tangent.XY = new Vector2(0f - quad.V3.Tangent.X, 0f - quad.V3.Tangent.Y);
			quad.V4.Tangent.XY = new Vector2(0f - quad.V4.Tangent.X, 0f - quad.V4.Tangent.Y);
			break;
		}
		case 3:
		{
			Vector2 temp = quad.V1.AnimTextureUV;
			quad.V1.AnimTextureUV = quad.V2.AnimTextureUV;
			quad.V2.AnimTextureUV = quad.V4.AnimTextureUV;
			quad.V4.AnimTextureUV = quad.V3.AnimTextureUV;
			quad.V3.AnimTextureUV = temp;
			quad.V1.Tangent.XY = new Vector2(quad.V1.Tangent.Y, 0f - quad.V1.Tangent.X);
			quad.V2.Tangent.XY = new Vector2(quad.V2.Tangent.Y, 0f - quad.V2.Tangent.X);
			quad.V3.Tangent.XY = new Vector2(quad.V3.Tangent.Y, 0f - quad.V3.Tangent.X);
			quad.V4.Tangent.XY = new Vector2(quad.V4.Tangent.Y, 0f - quad.V4.Tangent.X);
			break;
		}
		}
	}

	/// <summary>
	/// Rotates the specified quad's UV coordinates by the specified number of 90-degree intervals.
	/// </summary>
	public static void RotateQuadUVsAndTangents(ref CrewQuadStatic quad, bool uMirror, bool vMirror, int rot)
	{
		if (uMirror)
		{
			Util.Swap(ref quad.V1.AnimTextureUV, ref quad.V2.AnimTextureUV);
			Util.Swap(ref quad.V3.AnimTextureUV, ref quad.V4.AnimTextureUV);
			quad.V1.Tangent.Z = 0f - quad.V1.Tangent.Z;
			quad.V2.Tangent.Z = 0f - quad.V2.Tangent.Z;
			quad.V3.Tangent.Z = 0f - quad.V3.Tangent.Z;
			quad.V4.Tangent.Z = 0f - quad.V4.Tangent.Z;
		}
		if (vMirror)
		{
			Util.Swap(ref quad.V1.AnimTextureUV, ref quad.V3.AnimTextureUV);
			Util.Swap(ref quad.V2.AnimTextureUV, ref quad.V4.AnimTextureUV);
			quad.V1.Tangent.W = 0f - quad.V1.Tangent.W;
			quad.V2.Tangent.W = 0f - quad.V2.Tangent.W;
			quad.V3.Tangent.W = 0f - quad.V3.Tangent.W;
			quad.V4.Tangent.W = 0f - quad.V4.Tangent.W;
		}
		switch (rot)
		{
		case 1:
		{
			Vector2 temp3 = quad.V1.AnimTextureUV;
			quad.V1.AnimTextureUV = quad.V3.AnimTextureUV;
			quad.V3.AnimTextureUV = quad.V4.AnimTextureUV;
			quad.V4.AnimTextureUV = quad.V2.AnimTextureUV;
			quad.V2.AnimTextureUV = temp3;
			quad.V1.Tangent.XY = new Vector2(0f - quad.V1.Tangent.Y, quad.V1.Tangent.X);
			quad.V2.Tangent.XY = new Vector2(0f - quad.V2.Tangent.Y, quad.V2.Tangent.X);
			quad.V3.Tangent.XY = new Vector2(0f - quad.V3.Tangent.Y, quad.V3.Tangent.X);
			quad.V4.Tangent.XY = new Vector2(0f - quad.V4.Tangent.Y, quad.V4.Tangent.X);
			break;
		}
		case 2:
		{
			Vector2 temp2 = quad.V1.AnimTextureUV;
			quad.V1.AnimTextureUV = quad.V4.AnimTextureUV;
			quad.V4.AnimTextureUV = temp2;
			temp2 = quad.V2.AnimTextureUV;
			quad.V2.AnimTextureUV = quad.V3.AnimTextureUV;
			quad.V3.AnimTextureUV = temp2;
			quad.V1.Tangent.XY = new Vector2(0f - quad.V1.Tangent.X, 0f - quad.V1.Tangent.Y);
			quad.V2.Tangent.XY = new Vector2(0f - quad.V2.Tangent.X, 0f - quad.V2.Tangent.Y);
			quad.V3.Tangent.XY = new Vector2(0f - quad.V3.Tangent.X, 0f - quad.V3.Tangent.Y);
			quad.V4.Tangent.XY = new Vector2(0f - quad.V4.Tangent.X, 0f - quad.V4.Tangent.Y);
			break;
		}
		case 3:
		{
			Vector2 temp = quad.V1.AnimTextureUV;
			quad.V1.AnimTextureUV = quad.V2.AnimTextureUV;
			quad.V2.AnimTextureUV = quad.V4.AnimTextureUV;
			quad.V4.AnimTextureUV = quad.V3.AnimTextureUV;
			quad.V3.AnimTextureUV = temp;
			quad.V1.Tangent.XY = new Vector2(quad.V1.Tangent.Y, 0f - quad.V1.Tangent.X);
			quad.V2.Tangent.XY = new Vector2(quad.V2.Tangent.Y, 0f - quad.V2.Tangent.X);
			quad.V3.Tangent.XY = new Vector2(quad.V3.Tangent.Y, 0f - quad.V3.Tangent.X);
			quad.V4.Tangent.XY = new Vector2(quad.V4.Tangent.Y, 0f - quad.V4.Tangent.X);
			break;
		}
		}
	}

	/// <summary>
	/// Rotates the specified quad's UV coordinates by the specified number of 90-degree intervals.
	/// </summary>
	public static void RotateQuadUVsAndTangents(ref CrewQuadCombined quad, bool uMirror, bool vMirror, int rot)
	{
		if (uMirror)
		{
			Util.Swap(ref quad.V1.AnimTextureUV, ref quad.V2.AnimTextureUV);
			Util.Swap(ref quad.V3.AnimTextureUV, ref quad.V4.AnimTextureUV);
			quad.V1.Tangent.Z = 0f - quad.V1.Tangent.Z;
			quad.V2.Tangent.Z = 0f - quad.V2.Tangent.Z;
			quad.V3.Tangent.Z = 0f - quad.V3.Tangent.Z;
			quad.V4.Tangent.Z = 0f - quad.V4.Tangent.Z;
		}
		if (vMirror)
		{
			Util.Swap(ref quad.V1.AnimTextureUV, ref quad.V3.AnimTextureUV);
			Util.Swap(ref quad.V2.AnimTextureUV, ref quad.V4.AnimTextureUV);
			quad.V1.Tangent.W = 0f - quad.V1.Tangent.W;
			quad.V2.Tangent.W = 0f - quad.V2.Tangent.W;
			quad.V3.Tangent.W = 0f - quad.V3.Tangent.W;
			quad.V4.Tangent.W = 0f - quad.V4.Tangent.W;
		}
		switch (rot)
		{
		case 1:
		{
			Vector2 temp3 = quad.V1.AnimTextureUV;
			quad.V1.AnimTextureUV = quad.V3.AnimTextureUV;
			quad.V3.AnimTextureUV = quad.V4.AnimTextureUV;
			quad.V4.AnimTextureUV = quad.V2.AnimTextureUV;
			quad.V2.AnimTextureUV = temp3;
			quad.V1.Tangent.XY = new Vector2(0f - quad.V1.Tangent.Y, quad.V1.Tangent.X);
			quad.V2.Tangent.XY = new Vector2(0f - quad.V2.Tangent.Y, quad.V2.Tangent.X);
			quad.V3.Tangent.XY = new Vector2(0f - quad.V3.Tangent.Y, quad.V3.Tangent.X);
			quad.V4.Tangent.XY = new Vector2(0f - quad.V4.Tangent.Y, quad.V4.Tangent.X);
			break;
		}
		case 2:
		{
			Vector2 temp2 = quad.V1.AnimTextureUV;
			quad.V1.AnimTextureUV = quad.V4.AnimTextureUV;
			quad.V4.AnimTextureUV = temp2;
			temp2 = quad.V2.AnimTextureUV;
			quad.V2.AnimTextureUV = quad.V3.AnimTextureUV;
			quad.V3.AnimTextureUV = temp2;
			quad.V1.Tangent.XY = new Vector2(0f - quad.V1.Tangent.X, 0f - quad.V1.Tangent.Y);
			quad.V2.Tangent.XY = new Vector2(0f - quad.V2.Tangent.X, 0f - quad.V2.Tangent.Y);
			quad.V3.Tangent.XY = new Vector2(0f - quad.V3.Tangent.X, 0f - quad.V3.Tangent.Y);
			quad.V4.Tangent.XY = new Vector2(0f - quad.V4.Tangent.X, 0f - quad.V4.Tangent.Y);
			break;
		}
		case 3:
		{
			Vector2 temp = quad.V1.AnimTextureUV;
			quad.V1.AnimTextureUV = quad.V2.AnimTextureUV;
			quad.V2.AnimTextureUV = quad.V4.AnimTextureUV;
			quad.V4.AnimTextureUV = quad.V3.AnimTextureUV;
			quad.V3.AnimTextureUV = temp;
			quad.V1.Tangent.XY = new Vector2(quad.V1.Tangent.Y, 0f - quad.V1.Tangent.X);
			quad.V2.Tangent.XY = new Vector2(quad.V2.Tangent.Y, 0f - quad.V2.Tangent.X);
			quad.V3.Tangent.XY = new Vector2(quad.V3.Tangent.Y, 0f - quad.V3.Tangent.X);
			quad.V4.Tangent.XY = new Vector2(quad.V4.Tangent.Y, 0f - quad.V4.Tangent.X);
			break;
		}
		}
	}
}
