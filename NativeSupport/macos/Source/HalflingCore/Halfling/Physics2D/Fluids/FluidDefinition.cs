namespace Halfling.Physics2D.Fluids;

/// <summary>
/// Fluid parameters, see pvfs.pdf for a detailed explanation
/// </summary>
public struct FluidDefinition
{
	/// <summary>
	/// Distance of influence between the particles
	/// </summary>
	public float InfluenceRadius;

	/// <summary>
	/// Density of the fluid
	/// </summary>
	public float DensityRest;

	/// <summary>
	/// Stiffness of the fluid (when particles are far)
	/// </summary>
	public float Stiffness;

	/// <summary>
	/// Stiffness of the fluid (when particles are near)
	/// Set by Check()
	/// </summary>
	public float StiffnessNear;

	/// <summary>
	/// Toggles viscosity forces
	/// </summary>
	public bool UseViscosity;

	/// <summary>
	/// See pvfs.pdf for more information
	/// </summary>
	public float ViscositySigma;

	/// <summary>
	/// See pvfs.pdf for more information
	/// </summary>
	public float ViscosityBeta;

	/// <summary>
	/// Toggles plasticity computation (springs etc.)
	/// </summary>
	public bool UsePlasticity;

	/// <summary>
	/// Plasticity, amount of memory of the shape
	/// See pvfs.pdf for more information
	/// </summary>
	public float Plasticity;

	/// <summary>
	/// K of the springs used for plasticity
	/// </summary>
	public float KSpring;

	/// <summary>
	/// Amount of change of the rest length of the springs (when compressed)
	/// </summary>
	public float YieldRatioCompress;

	/// <summary>
	/// Amount of change of the rest length of the springs (when stretched)
	/// </summary>
	public float YieldRatioStretch;

	public static FluidDefinition Default
	{
		get
		{
			FluidDefinition def = new FluidDefinition
			{
				InfluenceRadius = 1f,
				DensityRest = 10f,
				Stiffness = 10f,
				StiffnessNear = 0f,
				UseViscosity = false,
				ViscositySigma = 10f,
				ViscosityBeta = 0f,
				UsePlasticity = false,
				Plasticity = 0.3f,
				KSpring = 2f,
				YieldRatioCompress = 0.1f,
				YieldRatioStretch = 0.1f
			};
			def.Check();
			return def;
		}
	}

	public void Check()
	{
		InfluenceRadius = Mathx.Clamp(InfluenceRadius, 0.1f, 10f);
		DensityRest = Mathx.Clamp(DensityRest, 1f, 100f);
		Stiffness = Mathx.Clamp(Stiffness, 0.1f, 10f);
		StiffnessNear = Stiffness * 100f;
		ViscositySigma = Mathx.Max(ViscositySigma, 0f);
		ViscosityBeta = Mathx.Max(ViscosityBeta, 0f);
		Plasticity = Mathx.Max(Plasticity, 0f);
		KSpring = Mathx.Max(KSpring, 0f);
		YieldRatioCompress = Mathx.Max(YieldRatioCompress, 0f);
		YieldRatioStretch = Mathx.Max(YieldRatioStretch, 0f);
	}
}
