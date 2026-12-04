using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Adjusts a particle's UV coordinates based on a sprite index.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "UvSprites")]
public class ParticleUvSprites : BaseParticleDataUpdater
{
	public override string TypeName => "UV Sprites";

	/// <summary>
	/// Gets or sets the data that stores the particle's sprite index.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Sprite Index (In, Int)")]
	public ParticleDataID SpriteIndexIn { get; set; } = ParticleDataID.Allocate("index");

	/// <summary>
	/// Gets or sets the data that stores the particle's UV rect coordinates.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "UV Rect (Out, Float)")]
	public ParticleDataID UvRectOut { get; set; } = ParticleDataID.Allocate("uv_rect");

	/// <summary>
	/// Gets or sets the size of the texture containing the sprites.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Texture Size")]
	public IntVector2 TextureSize { get; set; }

	/// <summary>
	/// Gets or sets the size of an individual sprite in the texture.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Sprite Size")]
	public IntVector2 SpriteSize { get; set; }

	/// <summary>
	/// Gets or sets the number of sprites in the animation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Sprite Count")]
	public int SpriteCount { get; set; }

	/// <summary>
	/// Gets or sets the number of sprites in a single row in the texture.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Sprites Per Row")]
	public int SpritesPerRow { get; set; } = int.MaxValue;

	/// <summary>
	/// Gets or sets the offset in pixels of the sprites in the texture.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Pixel Offset")]
	public IntVector2 PixelOffset { get; set; }

	/// <summary>
	/// Gets or sets whether the index should loop after reaching the end.
	/// If false, the index will be clamped by the sprite count.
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
		int* indexData = (int*)state.GetParticleData(SpriteIndexIn, ParticleDataType.Int) + startIndex;
		Rect* uvRectData = (Rect*)state.GetParticleData(UvRectOut, ParticleDataType.Vector4) + startIndex;
		Vector2 spriteUvSize = new Vector2((float)SpriteSize.X / (float)TextureSize.X, (float)SpriteSize.Y / (float)TextureSize.Y);
		Vector2 uvOffset = new Vector2((float)PixelOffset.X / (float)TextureSize.X, (float)PixelOffset.Y / (float)TextureSize.Y);
		for (int i = 0; i < count; i++)
		{
			int index = ((!Looping) ? Mathx.Clamp(indexData[i], 0, SpriteCount - 1) : (indexData[i] % SpriteCount));
			int row = index / SpritesPerRow;
			int col = index % SpritesPerRow;
			ref Rect r = ref uvRectData[i];
			r.X = spriteUvSize.X * (float)col + uvOffset.X;
			r.Y = spriteUvSize.Y * (float)row + uvOffset.Y;
			r.Width = spriteUvSize.X;
			r.Height = spriteUvSize.Y;
		}
	}
}
