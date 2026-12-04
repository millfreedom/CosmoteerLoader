using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Adjusts a particle's UV coordinates to create a sprite frame animation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "UvAnimation")]
public class ParticleUvAnimation : BaseParticleDataUpdater
{
	public override string TypeName => "UV Animation";

	/// <summary>
	/// Gets or sets the data that stores the particle's elapsed time.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Time (In, Float)")]
	public ParticleDataID TimeIn { get; set; } = ParticleDataID.Allocate("time");

	/// <summary>
	/// Gets or sets the data that stores the particle's UV rect coordinates.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "UV Rect (Out, Float)")]
	public ParticleDataID UvRectOut { get; set; } = ParticleDataID.Allocate("uv_rect");

	/// <summary>
	/// Gets or sets the number of frames displayed every second.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public float Framerate { get; set; }

	/// <summary>
	/// Gets or sets the size of the texture containing the frames of animation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Texture Size")]
	public IntVector2 TextureSize { get; set; }

	/// <summary>
	/// Gets or sets the size of an individual sprite frame in the texture.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Frame Size")]
	public IntVector2 FrameSize { get; set; }

	/// <summary>
	/// Gets or sets the number of sprite frames in the animation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Frame Count")]
	public int FrameCount { get; set; }

	/// <summary>
	/// Gets or sets the number of sprite frames in a single row in the texture.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Frames Per Row")]
	public int FramesPerRow { get; set; } = int.MaxValue;

	/// <summary>
	/// Gets or sets the offset in pixels of the animation frames in the texture.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Pixel Offset")]
	public IntVector2 PixelOffset { get; set; }

	/// <summary>
	/// Gets or sets whether the animation should loop after reaching the end.
	/// If false, the last frame of animation will be held.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool Looping { get; set; }

	/// <summary>
	/// Updates the data for a number of particles.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data to be updated.</param>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="startIndex">The index of the first particle to update.</param>
	/// <param name="count">The number of particles to update.</param>
	/// <param name="rand">A thread-safe random number generator that can be used to generate random numbers as-needed.</param>
	protected unsafe override void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand)
	{
		float* timeData = (float*)state.GetParticleData(TimeIn, ParticleDataType.Float) + startIndex;
		Rect* uvRectData = (Rect*)state.GetParticleData(UvRectOut, ParticleDataType.Vector4) + startIndex;
		Vector2 frameUvSize = new Vector2((float)FrameSize.X / (float)TextureSize.X, (float)FrameSize.Y / (float)TextureSize.Y);
		Vector2 uvOffset = new Vector2((float)PixelOffset.X / (float)TextureSize.X, (float)PixelOffset.Y / (float)TextureSize.Y);
		if (Looping)
		{
			for (int i = 0; i < count; i++)
			{
				int frame = (int)(timeData[i] * Framerate) % FrameCount;
				int row = frame / FramesPerRow;
				int col = frame % FramesPerRow;
				ref Rect r = ref uvRectData[i];
				r.X = frameUvSize.X * (float)col + uvOffset.X;
				r.Y = frameUvSize.Y * (float)row + uvOffset.Y;
				r.Width = frameUvSize.X;
				r.Height = frameUvSize.Y;
			}
		}
		else
		{
			for (int j = 0; j < count; j++)
			{
				int frame2 = Mathx.Min((int)(timeData[j] * Framerate), FrameCount - 1);
				int row2 = frame2 / FramesPerRow;
				int col2 = frame2 % FramesPerRow;
				ref Rect r2 = ref uvRectData[j];
				r2.X = frameUvSize.X * (float)col2 + uvOffset.X;
				r2.Y = frameUvSize.Y * (float)row2 + uvOffset.Y;
				r2.Width = frameUvSize.X;
				r2.Height = frameUvSize.Y;
			}
		}
	}
}
