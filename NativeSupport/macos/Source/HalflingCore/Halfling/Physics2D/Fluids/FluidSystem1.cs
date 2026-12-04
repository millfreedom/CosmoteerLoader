using System.Collections.Generic;
using System.Numerics;

namespace Halfling.Physics2D.Fluids;

public class FluidSystem1
{
	private float _influenceRadiusSquared;

	private HashGrid _hashGrid = new HashGrid();

	private Dictionary<SpringHash, Spring> _springs = new Dictionary<SpringHash, Spring>();

	private List<SpringHash> _springsToRemove = new List<SpringHash>();

	private Vector2 _totalForce;

	private const int MaxNeighbors = 25;

	private float _density;

	private float _densityNear;

	private float _pressure;

	private float _pressureNear;

	private float[] _distanceCache = new float[25];

	public FluidDefinition Definition { get; private set; }

	public List<FluidParticle> Particles { get; private set; }

	public int ParticlesCount => Particles.Count;

	public Vector2 Gravity { get; set; }

	public FluidSystem1(Vector2 gravity)
	{
		Gravity = gravity;
		Particles = new List<FluidParticle>();
		DefaultDefinition();
	}

	public void DefaultDefinition()
	{
		SetDefinition(FluidDefinition.Default);
	}

	public void SetDefinition(FluidDefinition def)
	{
		Definition = def;
		Definition.Check();
		_influenceRadiusSquared = Definition.InfluenceRadius * Definition.InfluenceRadius;
	}

	public FluidParticle AddParticle(Vector2 position)
	{
		FluidParticle particle = new FluidParticle(position)
		{
			Index = Particles.Count
		};
		Particles.Add(particle);
		return particle;
	}

	public void Clear()
	{
	}

	public void ApplyForce(Vector2 f)
	{
		_totalForce += f;
	}

	private void ApplyForces()
	{
		Vector2 f = Gravity + _totalForce;
		for (int i = 0; i < Particles.Count; i++)
		{
			Particles[i].ApplyForce(ref f);
		}
		_totalForce = Vector2.Zero;
	}

	private void ApplyViscosity(FluidParticle p, float timeStep)
	{
		for (int i = 0; i < p.Neighbours.Count; i++)
		{
			FluidParticle neighbour = p.Neighbours[i];
			if (p.Index >= neighbour.Index)
			{
				continue;
			}
			float q = Vector2.DistanceSquared(p.Position, neighbour.Position);
			if (q > _influenceRadiusSquared)
			{
				continue;
			}
			Vector2 direction = neighbour.Position - p.Position;
			if (!(direction.LengthSquared() < float.Epsilon))
			{
				direction = Vector2.Normalize(direction);
				Vector2 deltaVelocity = p.Velocity - neighbour.Velocity;
				float u = Vector2.Dot(deltaVelocity, direction);
				if (u > 0f)
				{
					q = 1f - Mathx.Sqrt(q) / Definition.InfluenceRadius;
					float impulseFactor = 0.5f * timeStep * q * (u * (Definition.ViscositySigma + Definition.ViscosityBeta * u));
					Vector2 impulse = direction * (0f - impulseFactor);
					p.ApplyImpulse(ref impulse);
					impulse = direction * impulseFactor;
					neighbour.ApplyImpulse(ref impulse);
				}
			}
		}
	}

	private void DoubleDensityRelaxation(FluidParticle particle, float deltaTime2)
	{
		_density = 0f;
		_densityNear = 0f;
		int neightborCount = particle.Neighbours.Count;
		if (neightborCount > 25)
		{
			neightborCount = 25;
		}
		for (int i = 0; i < neightborCount; i++)
		{
			FluidParticle neighbour = particle.Neighbours[i];
			if (particle.Index != neighbour.Index)
			{
				float q = Vector2.DistanceSquared(particle.Position, neighbour.Position);
				_distanceCache[i] = q;
				if (!(q > _influenceRadiusSquared))
				{
					q = 1f - Mathx.Sqrt(q) / Definition.InfluenceRadius;
					float densityDelta = q * q;
					_density += densityDelta;
					_densityNear += densityDelta * q;
				}
			}
		}
		_pressure = Definition.Stiffness * (_density - Definition.DensityRest);
		_pressureNear = Definition.StiffnessNear * _densityNear;
		particle.Density = _density + _densityNear;
		particle.Pressure = _pressure + _pressureNear;
		Vector2 delta = Vector2.Zero;
		for (int j = 0; j < neightborCount; j++)
		{
			FluidParticle neighbour2 = particle.Neighbours[j];
			if (particle.Index == neighbour2.Index)
			{
				continue;
			}
			float q2 = _distanceCache[j];
			if (!(q2 > _influenceRadiusSquared))
			{
				q2 = 1f - Mathx.Sqrt(q2) / Definition.InfluenceRadius;
				float dispFactor = deltaTime2 * (q2 * (_pressure + _pressureNear * q2));
				Vector2 direction = neighbour2.Position - particle.Position;
				if (!(direction.LengthSquared() < float.Epsilon))
				{
					direction = Vector2.Normalize(direction);
					Vector2 disp = direction * dispFactor;
					neighbour2.Position += disp;
					disp = direction * (0f - dispFactor);
					delta += disp;
				}
			}
		}
		particle.Position += delta;
	}

	private void CreateSprings(FluidParticle p)
	{
		for (int i = 0; i < p.Neighbours.Count; i++)
		{
			FluidParticle neighbour = p.Neighbours[i];
			if (p.Index >= neighbour.Index)
			{
				continue;
			}
			float q = Vector2.DistanceSquared(p.Position, neighbour.Position);
			if (!(q > _influenceRadiusSquared))
			{
				SpringHash hash = new SpringHash
				{
					P0 = p,
					P1 = neighbour
				};
				if (!_springs.ContainsKey(hash))
				{
					Spring spring = new Spring(p, neighbour)
					{
						RestLength = Mathx.Sqrt(q)
					};
					_springs.Add(hash, spring);
				}
			}
		}
	}

	private void AdjustSprings(float timeStep)
	{
		foreach (KeyValuePair<SpringHash, Spring> pair in _springs)
		{
			Spring spring = pair.Value;
			spring.Update(timeStep, Definition.KSpring, Definition.InfluenceRadius);
			if (spring.Active)
			{
				float L = spring.RestLength;
				float distance = Vector2.Distance(spring.P0.Position, spring.P1.Position);
				if (distance > L + Definition.YieldRatioStretch * L)
				{
					spring.RestLength += timeStep * Definition.Plasticity * (distance - L - Definition.YieldRatioStretch * L);
				}
				else if (distance < L - Definition.YieldRatioCompress * L)
				{
					spring.RestLength -= timeStep * Definition.Plasticity * (L - Definition.YieldRatioCompress * L - distance);
				}
			}
			else
			{
				_springsToRemove.Add(pair.Key);
			}
		}
		for (int i = 0; i < _springsToRemove.Count; i++)
		{
			_springs.Remove(_springsToRemove[i]);
		}
	}

	private void ComputeNeighbours()
	{
		_hashGrid.GridSize = Definition.InfluenceRadius;
		_hashGrid.Clear();
		for (int i = 0; i < Particles.Count; i++)
		{
			FluidParticle p = Particles[i];
			if (p.IsActive)
			{
				_hashGrid.Add(p);
			}
		}
		for (int j = 0; j < Particles.Count; j++)
		{
			FluidParticle p2 = Particles[j];
			p2.Neighbours.Clear();
			_hashGrid.Find(ref p2.Position, p2.Neighbours);
		}
	}

	public void Update(float deltaTime)
	{
		if (deltaTime == 0f)
		{
			return;
		}
		float deltaTime2 = 0.5f * deltaTime * deltaTime;
		ComputeNeighbours();
		ApplyForces();
		if (Definition.UseViscosity)
		{
			for (int i = 0; i < Particles.Count; i++)
			{
				FluidParticle p = Particles[i];
				if (p.IsActive)
				{
					ApplyViscosity(p, deltaTime);
				}
			}
		}
		for (int j = 0; j < Particles.Count; j++)
		{
			FluidParticle p2 = Particles[j];
			if (p2.IsActive)
			{
				p2.Update(deltaTime);
			}
		}
		for (int k = 0; k < Particles.Count; k++)
		{
			FluidParticle p3 = Particles[k];
			if (p3.IsActive)
			{
				DoubleDensityRelaxation(p3, deltaTime2);
			}
		}
		if (Definition.UsePlasticity)
		{
			for (int l = 0; l < Particles.Count; l++)
			{
				FluidParticle p4 = Particles[l];
				if (p4.IsActive)
				{
					CreateSprings(p4);
				}
			}
		}
		AdjustSprings(deltaTime);
		UpdateVelocities(deltaTime);
	}

	internal void UpdateVelocities(float timeStep)
	{
		for (int i = 0; i < Particles.Count; i++)
		{
			Particles[i].UpdateVelocity(timeStep);
		}
	}
}
