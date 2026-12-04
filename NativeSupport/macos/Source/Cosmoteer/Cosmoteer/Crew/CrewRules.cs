using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Generators.Names;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Crew;

/// <summary>
/// Stores rules about the crew on ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class CrewRules
{
	/// <summary>
	/// Stores information about a type of crew body.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class BodyType
	{
		[Serialize]
		public AtlasSprite WalkSprite;

		[Serialize]
		public AtlasSprite CarrySprite;

		[Serialize]
		public AtlasSprite OperateSprite;

		[Serialize]
		public AtlasSprite IdleSprite;

		[Serialize]
		public Color[] SkinColors;

		[Serialize]
		public Color[] HairColors;

		public CrewQuadStatic WalkQuadStatic;

		public CrewQuadStatic CarryQuadStatic;

		public CrewQuadStatic OperateQuadStatic;

		public CrewQuadStatic IdleQuadStatic;

		public Sprite IconSprite;
	}

	/// <summary>
	/// Stores information about a type of crew spacesuit.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class SuitType
	{
		[Serialize]
		public AtlasSprite FlySprite;

		public CrewQuadCombined FlyQuad;
	}

	/// <summary>
	/// Stores rules for a crew thruster jet.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class JetRules
	{
		[Serialize]
		public Vector2 Location;

		[Serialize]
		public Direction Rotation;

		[Serialize]
		public MultiMediaEffectRules MediaEffects;
	}

	/// <summary>
	/// Stores rules for a crew salvage beam.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class CrewBeamRules
	{
		[Serialize(Optional = true)]
		public Vector2 Location;

		[Serialize(Optional = true)]
		public Direction Rotation;

		[Serialize(Optional = true)]
		public float Length;

		[Serialize(Optional = true)]
		public float LengthOscillationAmount;

		[Serialize(Optional = true)]
		public Time LengthOscillationInterval = 1f;

		[Serialize(Optional = true)]
		public Angle OscillationAmount;

		[Serialize(Optional = true)]
		public Time OscillationInterval = 1f;

		[Serialize]
		public MultiMediaEffectRules BeamMediaEffects;

		[Serialize(Optional = true)]
		public MultiMediaEffectRules? HitMediaEffects;
	}

	[Serialize]
	[PortableHash]
	public int CostPerCrew;

	[Serialize]
	[PortableHash]
	public int MaxHealth;

	[Serialize]
	[PortableHash]
	public float BaseSpeed;

	[Serialize]
	[PortableHash]
	public float DoorOpenDistance;

	[Serialize]
	[PortableHash]
	public float DoorCloseDistance;

	[Serialize]
	[PortableHash]
	public float JobAssignmentsPerSecond;

	[Serialize]
	[PortableHash]
	public float LowPriorityJobAssignmentsPerSecond;

	[Serialize]
	[PortableHash]
	public float ResourceSearchesPerSecond;

	[Serialize]
	[PortableHash]
	public float ManualTransferJobExpensiveCheckInterval;

	[Serialize]
	[PortableHash]
	public float SalvageJobExpensiveCheckInterval;

	[Serialize]
	[PortableHash]
	public int MaxCrewSearchIterations;

	[Serialize]
	[PortableHash]
	public float EqualPriorityJobDistanceThreshold;

	[Serialize]
	[PortableHash]
	public float OffShipEqualPriorityJobDistanceThreshold;

	[Serialize]
	[PortableHash]
	public float TotalPathTrafficIncrease;

	[Serialize]
	[PortableHash]
	public int CrewUpdatesPerSecond;

	[Serialize]
	[PortableHash]
	public int SourceRefreshesPerTick;

	[Serialize]
	[PortableHash]
	public float HomelessWanderDistance;

	[Serialize]
	[PortableHash]
	public float FollowShipDistance;

	[Serialize]
	[PortableHash]
	public float NewHomeSearchDistance;

	[Serialize]
	[PortableHash]
	public Range<Time> NewHomeSearchInterval;

	[Serialize]
	[PortableHash]
	public float LoseHomeShipDistance;

	[Serialize]
	[PortableHash]
	public float LoseHomeShipWarningDistance;

	[Serialize]
	[PortableHash]
	public float ExtraNuggetCollectDistance;

	[Serialize]
	[PortableHash]
	public float MaxNuggetCollectSpeed;

	[Serialize]
	[PortableHash]
	public float Radius;

	[Serialize]
	[PortableHash]
	public float PathfindRadius;

	[Serialize]
	[PortableHash]
	public float CollisionRadius;

	[Serialize]
	[PortableHash]
	public float Density;

	[Serialize]
	[PortableHash]
	public Range<float> AccelerationOverDistance;

	[Serialize]
	[PortableHash]
	public Range<float> DecelerationOverDistance;

	[Serialize]
	[PortableHash]
	public Range<float> AccelerationOverDistanceRange;

	[Serialize]
	[PortableHash]
	public Range<float> DecelerationOverDistanceRange;

	[Serialize]
	[PortableHash]
	public float RotSpeed;

	[Serialize]
	[PortableHash]
	public float LinearDamping;

	[Serialize]
	[PortableHash]
	public float AngularDamping;

	[Serialize]
	[PortableHash]
	public float DesiredVelocityPerDistance;

	[Serialize]
	[PortableHash]
	public float MinDesiredVelocity;

	[Serialize]
	[PortableHash]
	public float MinDesiredVelocityEnteringAirlock;

	[Serialize]
	[PortableHash]
	public float MinDesiredVelocityGrabbingNugget;

	[Serialize]
	[PortableHash]
	public float SpaceDestinationArriveDistance;

	[Serialize]
	[PortableHash]
	public Angle SpaceDestinationArriveAngle;

	[Serialize]
	[PortableHash]
	public float AirlockArriveDistance;

	[Serialize]
	[PortableHash]
	public Time AirlockExitOpenTime;

	[Serialize]
	[PortableHash]
	public Time AirlockEnterOpenTime;

	[Serialize]
	[PortableHash]
	public Time AirlockExitTime;

	[Serialize]
	[PortableHash]
	public Time OxygenSupply;

	[Serialize]
	[PortableHash]
	public float OxygenWarningLevel;

	[Serialize]
	[PortableHash]
	public float SalvageDistance;

	[Serialize]
	[PortableHash]
	public float ConstructDistance;

	[Serialize]
	[PortableHash]
	public float WorkPerSecond;

	[Serialize]
	[PortableHash]
	public float ManipulatorBeamDistToAsteroid;

	[Serialize]
	[PortableHash]
	public float ManipulatorBeamVelocityToAsteroid;

	[Serialize]
	[PortableHash]
	public HashSet<ID<SimObjectSpawner>> AvoidableDoodadTags;

	[Serialize]
	[PortableHash]
	public MultiHitEffectRules SalvageHitEffects;

	[Serialize]
	[PortableHash]
	public Time SalvageHitEffectsInterval;

	[Serialize]
	public ISprite OxygenWarningSprite;

	[Serialize]
	public ISprite DistanceWarningSprite;

	[Serialize]
	public AtlasTextureParams AtlasTextureParams;

	[Serialize]
	public Material ShipCrewAtlasMaterial;

	[Serialize]
	public Material SpaceCrewAtlasMaterial;

	[Serialize]
	public Material SpaceCrewNormalsAtlasMaterial;

	[Serialize]
	public Material SpaceCrewDiffuseAtlasMaterial;

	[Serialize]
	public BodyType[] BodyTypes;

	[Serialize]
	public SuitType[] SuitTypes;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? LostInSpaceDeathMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? FireDeathMediaEffects;

	[Serialize]
	public List<JetRules> Jets;

	[Serialize]
	public List<CrewBeamRules> ConstructionBeams;

	[Serialize]
	public List<CrewBeamRules> SalvageBeams;

	[Serialize]
	public Shader CrewIconShader;

	[Serialize]
	public NameGenerator NameGenerator;

	/// <summary>
	/// Gets the maximum health of a crew.
	/// </summary>
	public int Health => 1;

	/// <summary>
	/// Reads a new CrewRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected CrewRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		AtlasTools.BuildAtlas(GetAtlasSprites(), AtlasTextureParams, loadNormals: true, out Texture baseAtlas, out Texture normalsXYAtlas, out Texture normalsZAAtlas);
		ShipCrewAtlasMaterial.Texture = baseAtlas;
		SpaceCrewAtlasMaterial.Texture = baseAtlas;
		Material spaceCrewAtlasMaterial = SpaceCrewAtlasMaterial;
		if (spaceCrewAtlasMaterial.ShaderConstants == null)
		{
			ShaderConstantCollection shaderConstantCollection = (spaceCrewAtlasMaterial.ShaderConstants = new ShaderConstantCollection());
		}
		SpaceCrewAtlasMaterial.ShaderConstants.Add(ShaderConstantIDs.NormalsXYTexture, ShaderConstantType.Texture, normalsXYAtlas);
		SpaceCrewAtlasMaterial.ShaderConstants.Add(ShaderConstantIDs.NormalsZATexture, ShaderConstantType.Texture, normalsZAAtlas);
		spaceCrewAtlasMaterial = SpaceCrewNormalsAtlasMaterial;
		if (spaceCrewAtlasMaterial.ShaderConstants == null)
		{
			ShaderConstantCollection shaderConstantCollection = (spaceCrewAtlasMaterial.ShaderConstants = new ShaderConstantCollection());
		}
		SpaceCrewNormalsAtlasMaterial.ShaderConstants.Add(ShaderConstantIDs.NormalsXYTexture, ShaderConstantType.Texture, normalsXYAtlas);
		SpaceCrewNormalsAtlasMaterial.ShaderConstants.Add(ShaderConstantIDs.NormalsZATexture, ShaderConstantType.Texture, normalsZAAtlas);
		SpaceCrewDiffuseAtlasMaterial.Texture = baseAtlas;
		if (baseAtlas != null)
		{
			baseAtlas.DebugName = "crew (RGB)";
		}
		if (normalsXYAtlas != null)
		{
			normalsXYAtlas.DebugName = "crew (normals XY)";
		}
		if (normalsZAAtlas != null)
		{
			normalsZAAtlas.DebugName = "crew (normals ZA)";
		}
		BodyType[] bodyTypes = BodyTypes;
		foreach (BodyType bt in bodyTypes)
		{
			bt.WalkQuadStatic = new CrewQuadStatic(bt.WalkSprite);
			bt.CarryQuadStatic = new CrewQuadStatic(bt.CarrySprite);
			bt.OperateQuadStatic = new CrewQuadStatic(bt.OperateSprite);
			bt.IdleQuadStatic = new CrewQuadStatic(bt.IdleSprite);
			AtlasSprite s = bt.WalkSprite;
			bt.IconSprite = new Sprite(ShipCrewAtlasMaterial);
			bt.IconSprite.Shader = CrewIconShader;
			Rect uv = s.UVRect;
			uv.X += s.UVOffsetPerFrame.X * 3f;
			bt.IconSprite.UVRect = uv;
			bt.IconSprite.Size = s.Size;
			bt.IconSprite.ShaderConstants = new ShaderConstantCollection();
			bt.IconSprite.ShaderConstants[ShaderConstantIDs.ShirtColor, ShaderConstantType.Color] = Color.White;
			bt.IconSprite.ShaderConstants[ShaderConstantIDs.SkinColor, ShaderConstantType.Color] = Color.White;
			bt.IconSprite.ShaderConstants[ShaderConstantIDs.HairColor, ShaderConstantType.Color] = Color.White;
		}
		SuitType[] suitTypes = SuitTypes;
		foreach (SuitType st in suitTypes)
		{
			st.FlyQuad = new CrewQuadCombined(Vector2.Zero, 0f, Vector2.Zero, 0f, 0f, Vector3.Zero, st.FlySprite);
		}
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules resource in resources)
		{
			if (resource.NuggetSprites == null)
			{
				continue;
			}
			resource.BaseResourceQuads = new CrewQuadStatic[resource.NuggetSprites.Length][];
			for (int l = 0; l < resource.NuggetSprites.Length; l++)
			{
				resource.BaseResourceQuads[l] = new CrewQuadStatic[resource.NuggetSprites[l].Length];
				for (int m = 0; m < resource.NuggetSprites[l].Length; m++)
				{
					resource.BaseResourceQuads[l][m] = new CrewQuadStatic(resource.NuggetSprites[l][m]);
				}
			}
		}
	}

	/// <summary>
	/// Returns all of the atlas sprites for crews.
	/// </summary>
	private IEnumerable<AtlasSprite> GetAtlasSprites()
	{
		BodyType[] bodyTypes = BodyTypes;
		foreach (BodyType bt in bodyTypes)
		{
			yield return bt.WalkSprite;
			yield return bt.CarrySprite;
			yield return bt.OperateSprite;
			yield return bt.IdleSprite;
		}
		SuitType[] suitTypes = SuitTypes;
		foreach (SuitType st in suitTypes)
		{
			yield return st.FlySprite;
		}
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules resource in resources)
		{
			if (resource.NuggetSprites == null)
			{
				continue;
			}
			AtlasSprite[][] nuggetSprites = resource.NuggetSprites;
			foreach (AtlasSprite[] sprites in nuggetSprites)
			{
				AtlasSprite[] array = sprites;
				for (int k = 0; k < array.Length; k++)
				{
					yield return array[k];
				}
			}
		}
	}
}
