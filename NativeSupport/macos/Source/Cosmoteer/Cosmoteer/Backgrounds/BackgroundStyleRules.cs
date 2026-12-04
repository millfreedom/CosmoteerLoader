using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Generators.Textures;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// Stores rules for a particular style of procedural background.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
internal class BackgroundStyleRules
{
	[Serialize]
	public ID<BackgroundStyleRules> ID;

	[Serialize]
	public KeyString NameKey;

	[Serialize]
	[Editable]
	public bool InGameBackground;

	[Serialize(Optional = true)]
	[Editable]
	public bool IsDefault;

	[Serialize(Optional = true)]
	[Editable(Nullable = true)]
	public Color? BaseColor;

	[Serialize(Optional = true)]
	[Editable(Nullable = true)]
	public TextureGenerator? StaticBackgroundTexture;

	[Serialize]
	public Color GlobalAmbientLight;

	[Serialize]
	public Color GlobalDiffuseLight;

	[Serialize]
	public Color GlobalMinDiffuseLight;

	[Serialize]
	public Color GlobalSpecularLight;

	[Serialize]
	[Editable]
	public Vector2 RegionSize;

	[Serialize]
	[Editable]
	public float NearPlaneDistance;

	[Serialize]
	[Editable]
	public float FarPlaneDistance;

	[Serialize]
	[Editable]
	public Material Material;

	[Serialize]
	[ParallelDeserialize]
	[Editable]
	public BackgroundObjectRules[] Objects;

	/// <summary>
	/// Reads a BackgroundStyleRules from a GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private BackgroundStyleRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		using SerialState state = SerialState.BeginOperation();
		state.SetCustomObject(this);
		reader.ReflectiveRead(this, forceNoOption: false, pt);
	}

	/// <summary>
	/// Reloads this background.
	/// </summary>
	[Invokable]
	public void Reload()
	{
		if (App.Director.PeekState() is GameRoot game)
		{
			game.Sim.Rendering.SetBackground(this, null);
		}
	}
}
