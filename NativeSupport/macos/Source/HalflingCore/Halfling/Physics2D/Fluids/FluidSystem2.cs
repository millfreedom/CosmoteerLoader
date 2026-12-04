using System.Collections.Generic;
using System.Numerics;

namespace Halfling.Physics2D.Fluids;

public class FluidSystem2
{
	public const int MaxNeighbors = 25;

	public const int CellSize = 1;

	public const float InfluenceRadius = 20f;

	public const float InfluenceRadiusSquared = 400f;

	public const float Stiffness = 0.504f;

	public const float StiffnessFarNearRatio = 10f;

	public const float StiffnessNear = 5.04f;

	public const float ViscositySigma = 0f;

	public const float ViscosityBeta = 0.3f;

	public const float DensityRest = 10f;

	public const float KSpring = 0.3f;

	public const float RestLength = 5f;

	public const float RestLengthSquared = 25f;

	public const float YieldRatioStretch = 0.5f;

	public const float YieldRatioCompress = 0.5f;

	public const float Plasticity = 0.5f;

	public const int VelocityCap = 150;

	public const float DeformationFactor = 0f;

	public const float CollisionForce = 0.3f;

	private bool _isElasticityInitialized;

	private bool _elasticityEnabled;

	private bool _isPlasticityInitialized;

	private bool _plasticityEnabled;

	private float _deltaTime2;

	private Vector2 _dx = new Vector2(0f, 0f);

	private const int Wpadding = 20;

	private const int Hpadding = 20;

	public SpatialTable Particles;

	private Vector2 _rij = new Vector2(0f, 0f);

	private Vector2 _tempVect = new Vector2(0f, 0f);

	private Dictionary<int, List<int>> _springPresenceTable;

	private List<Spring2> _springs;

	private List<Particle> _tempParticles;

	private int _worldWidth;

	private int _worldHeight;

	public int ParticlesCount => Particles.Count;

	public Vector2 Gravity { get; set; }

	public int MaxParticleLimit { get; private set; }

	public bool ElasticityEnabled
	{
		get
		{
			return _elasticityEnabled;
		}
		set
		{
			if (!_isElasticityInitialized)
			{
				InitializeElasticity();
			}
			_elasticityEnabled = value;
		}
	}

	public bool PlasticityEnabled
	{
		get
		{
			return _plasticityEnabled;
		}
		set
		{
			if (!_isPlasticityInitialized)
			{
				InitializePlasticity();
			}
			_plasticityEnabled = value;
		}
	}

	public FluidSystem2(Vector2 gravity, int maxParticleLimit, int worldWidth, int worldHeight)
	{
		_worldHeight = worldHeight;
		_worldWidth = worldWidth;
		Particles = new SpatialTable(worldWidth, worldHeight, 1);
		MaxParticleLimit = maxParticleLimit;
		Gravity = gravity;
	}

	private void UpdateParticleVelocity(float deltaTime)
	{
		for (int i = 0; i < Particles.Count; i++)
		{
			Particle particle = Particles[i];
			particle.PreviousPosition = particle.Position;
			particle.Position = new Vector2(particle.Position.X + deltaTime * particle.Velocity.X, particle.Position.Y + deltaTime * particle.Velocity.Y);
		}
	}

	private void WallCollision(Particle pi)
	{
		float x = 0f;
		float y = 0f;
		if (pi.Position.X > (float)(_worldWidth / 2 - 20))
		{
			x -= (pi.Position.X - (float)(_worldWidth / 2 - 20)) / 0.3f;
		}
		else if (pi.Position.X < (float)(-_worldWidth / 2 + 20))
		{
			x += ((float)(-_worldWidth / 2 + 20) - pi.Position.X) / 0.3f;
		}
		if (pi.Position.Y > (float)(_worldHeight - 20))
		{
			y -= (pi.Position.Y - (float)(_worldHeight - 20)) / 0.3f;
		}
		else if (pi.Position.Y < 20f)
		{
			y += (20f - pi.Position.Y) / 0.3f;
		}
		pi.Velocity.X += x;
		pi.Velocity.Y += y;
	}

	private void CapVelocity(Vector2 v)
	{
		if (v.X > 150f)
		{
			v.X = 150f;
		}
		else if (v.X < -150f)
		{
			v.X = -150f;
		}
		if (v.Y > 150f)
		{
			v.Y = 150f;
		}
		else if (v.Y < -150f)
		{
			v.Y = -150f;
		}
	}

	private void InitializePlasticity()
	{
		_isPlasticityInitialized = true;
		_springs.Clear();
		foreach (Particle pa in Particles)
		{
			foreach (Particle pb in Particles)
			{
				if (pa.GetHashCode() != pb.GetHashCode())
				{
					float q = Vector2.Distance(pa.Position, pb.Position);
					_rij = pb.Position - pa.Position;
					_rij /= q;
					if (q < 5f)
					{
						_springs.Add(new Spring2(pa, pb, q));
					}
				}
			}
			pa.Velocity = Vector2.Zero;
		}
	}

	private void CalculatePlasticity(float deltaTime)
	{
		foreach (Spring2 spring in _springs)
		{
			spring.Update();
			if (spring.CurrentDistance != 0f)
			{
				_rij = spring.PB.Position - spring.PA.Position;
				_rij /= spring.CurrentDistance;
				float D = deltaTime * 0.3f * (spring.RestLength - spring.CurrentDistance);
				_rij *= D * 0.5f;
				spring.PA.Position = new Vector2(spring.PA.Position.X - _rij.X, spring.PA.Position.Y - _rij.Y);
				spring.PB.Position = new Vector2(spring.PB.Position.X + _rij.X, spring.PB.Position.Y + _rij.Y);
			}
		}
	}

	private void InitializeElasticity()
	{
		_isElasticityInitialized = true;
		foreach (Particle particle in Particles)
		{
			_springPresenceTable.Add(particle.GetHashCode(), new List<int>(MaxParticleLimit));
			particle.Velocity = Vector2.Zero;
		}
	}

	private void CalculateElasticity(float deltaTime)
	{
		for (int i = 0; i < Particles.Count; i++)
		{
			Particle pa = Particles[i];
			if (Particles.CountNearBy(pa) <= 1)
			{
				continue;
			}
			_tempParticles = Particles.GetNearby(pa);
			int len2 = _tempParticles.Count;
			if (len2 > 25)
			{
				len2 = 25;
			}
			for (int j = 0; j < len2; j++)
			{
				Particle pb = Particles[j];
				float sqDist = Vector2.DistanceSquared(pa.Position, pb.Position);
				if (!(sqDist > 25f) && pa.GetHashCode() != pb.GetHashCode() && !_springPresenceTable[pa.GetHashCode()].Contains(pb.GetHashCode()))
				{
					_springs.Add(new Spring2(pa, pb, 5f));
					_springPresenceTable[pa.GetHashCode()].Add(pb.GetHashCode());
				}
			}
		}
		for (int i2 = _springs.Count - 1; i2 >= 0; i2--)
		{
			Spring2 spring = _springs[i2];
			spring.Update();
			if (spring.CurrentDistance > spring.RestLength + 0f)
			{
				spring.RestLength += deltaTime * 0.5f * (spring.CurrentDistance - spring.RestLength - 0.5f * spring.RestLength);
			}
			else if (spring.CurrentDistance < spring.RestLength - 0f)
			{
				spring.RestLength -= deltaTime * 0.5f * (spring.RestLength - 0.5f * spring.RestLength - spring.CurrentDistance);
			}
			if (spring.RestLength > 5f)
			{
				_springs.RemoveAt(i2);
				_springPresenceTable[spring.PA.GetHashCode()].Remove(spring.PB.GetHashCode());
			}
			else if (spring.CurrentDistance != 0f)
			{
				_rij = spring.PB.Position - spring.PA.Position;
				_rij /= spring.CurrentDistance;
				float D = deltaTime * 0.3f * (spring.RestLength - spring.CurrentDistance);
				_rij *= D * 0.5f;
				spring.PA.Position = new Vector2(spring.PA.Position.X - _rij.X, spring.PA.Position.Y - _rij.Y);
				spring.PB.Position = new Vector2(spring.PB.Position.X + _rij.X, spring.PB.Position.Y + _rij.Y);
			}
		}
	}

	private void ApplyGravity(Particle particle)
	{
		particle.Velocity = new Vector2(particle.Velocity.X + Gravity.X, particle.Velocity.Y + Gravity.Y);
	}

	private void ApplyViscosity(float deltaTime)
	{
		for (int i = 0; i < Particles.Count; i++)
		{
			Particle particle = Particles[i];
			_tempParticles = Particles.GetNearby(particle);
			int len2 = _tempParticles.Count;
			if (len2 > 25)
			{
				len2 = 25;
			}
			for (int j = 0; j < len2; j++)
			{
				Particle tempParticle = _tempParticles[j];
				float q = Vector2.DistanceSquared(particle.Position, tempParticle.Position);
				if (q < 400f && q != 0f)
				{
					q = Mathx.Sqrt(q);
					_rij = tempParticle.Position - particle.Position;
					_rij /= q;
					_tempVect = particle.Velocity - tempParticle.Velocity;
					float u = Vector2.Dot(_tempVect, _rij);
					if (!(u <= 0f))
					{
						q /= 20f;
						float I = deltaTime * (1f - q) * (0f * u + 0.3f * u * u);
						_rij *= I * 0.5f;
						_tempVect = particle.Velocity - _rij;
						particle.Velocity = _tempVect;
						_tempVect = tempParticle.Velocity;
						_tempVect += _rij;
						tempParticle.Velocity = _tempVect;
					}
				}
			}
		}
	}

	private void DoubleDensityRelaxation()
	{
		for (int i = 0; i < Particles.Count; i++)
		{
			Particle particle = Particles[i];
			particle.Density = 0f;
			particle.NearDensity = 0f;
			_tempParticles = Particles.GetNearby(particle);
			int len2 = _tempParticles.Count;
			if (len2 > 25)
			{
				len2 = 25;
			}
			for (int j = 0; j < len2; j++)
			{
				Particle tempParticle = _tempParticles[j];
				float q = Vector2.DistanceSquared(particle.Position, tempParticle.Position);
				if (q < 400f && q != 0f)
				{
					q = Mathx.Sqrt(q);
					q /= 20f;
					float qq = (1f - q) * (1f - q);
					particle.Density += qq;
					particle.NearDensity += qq * (1f - q);
				}
			}
			particle.Pressure = 0.504f * (particle.Density - 10f);
			particle.NearPressure = 5.04f * particle.NearDensity;
			_dx = Vector2.Zero;
			for (int k = 0; k < len2; k++)
			{
				Particle tempParticle2 = _tempParticles[k];
				float q = Vector2.DistanceSquared(particle.Position, tempParticle2.Position);
				if (q < 400f && q != 0f)
				{
					q = Mathx.Sqrt(q);
					_rij = tempParticle2.Position - particle.Position;
					_rij /= q;
					q /= 20f;
					float D = _deltaTime2 * (particle.Pressure * (1f - q) + particle.NearPressure * (1f - q) * (1f - q));
					_rij *= D * 0.5f;
					tempParticle2.Position = new Vector2(tempParticle2.Position.X + _rij.X, tempParticle2.Position.Y + _rij.Y);
					_dx -= _rij;
				}
			}
			particle.Position += _dx;
		}
	}

	public void Update(float deltaTime)
	{
		if (deltaTime != 0f)
		{
			_deltaTime2 = deltaTime * deltaTime;
			ApplyViscosity(deltaTime);
			UpdateParticleVelocity(deltaTime);
			Particles.Rehash();
			if (_elasticityEnabled)
			{
				CalculateElasticity(deltaTime);
			}
			if (_plasticityEnabled)
			{
				CalculatePlasticity(deltaTime);
			}
			DoubleDensityRelaxation();
			for (int i = 0; i < Particles.Count; i++)
			{
				Particle particle = Particles[i];
				particle.Velocity = new Vector2((particle.Position.X - particle.PreviousPosition.X) / deltaTime, (particle.Position.Y - particle.PreviousPosition.Y) / deltaTime);
				ApplyGravity(particle);
				WallCollision(particle);
				CapVelocity(particle.Velocity);
			}
		}
	}

	public void AddParticle(Vector2 position)
	{
		Particles.Add(new Particle(position.X, position.Y));
	}
}
