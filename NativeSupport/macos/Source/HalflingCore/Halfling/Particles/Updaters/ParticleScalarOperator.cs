using System;
using System.Numerics;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Performs a mathematical operation on two sets of particle data where the first set is always a scalar, storing the result in a third set.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "ScalarOperator")]
public class ParticleScalarOperator : BaseParticleDataUpdater
{
	public override string TypeName => "Scalar Operator";

	/// <summary>
	/// Gets or sets the data that will be used as the "A" (left-hand) operand.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "A (In, Float)")]
	public ParticleDataID AIn { get; set; } = ParticleDataID.Allocate("a");

	/// <summary>
	/// Gets or sets the type of data being operated on.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Type")]
	public ParticleDataType DataType { get; set; }

	/// <summary>
	/// Gets or sets the data that will be used as the "B" (right-hand) operand.
	/// This data will not be modified.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "B (In)")]
	public ParticleDataID BIn { get; set; } = ParticleDataID.Allocate("b");

	/// <summary>
	/// Gets or sets the data that will be set to the result of the operation.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Result (Out)")]
	public ParticleDataID ResultOut { get; set; } = ParticleDataID.Allocate("a");

	/// <summary>
	/// Gets or sets the mathematical operator used on DataAInOut and DataBIn.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public Operator Operator { get; set; } = Operator.AddDt;

	/// <summary>
	/// Updates the data for a number of particles.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data to be updated.</param>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="startIndex">The index of the first particle to update.</param>
	/// <param name="count">The number of particles to update.</param>
	/// <param name="rand">A thread-safe random number generator that can be used to generate random numbers as-needed.</param>
	protected override void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand)
	{
		switch (DataType)
		{
		case ParticleDataType.Float:
		case ParticleDataType.Angle:
			DoFloat(state, in dt, startIndex, count);
			break;
		case ParticleDataType.Vector2:
			DoVector2(state, in dt, startIndex, count);
			break;
		case ParticleDataType.Vector3:
			DoVector3(state, in dt, startIndex, count);
			break;
		case ParticleDataType.Vector4:
		case ParticleDataType.Color:
			DoVector4Color(state, in dt, startIndex, count);
			break;
		case ParticleDataType.Int:
			DoInt(state, in dt, startIndex, count);
			break;
		case ParticleDataType.IntVector2:
			DoIntVector2(state, in dt, startIndex, count);
			break;
		case ParticleDataType.IntVector3:
			DoIntVector3(state, in dt, startIndex, count);
			break;
		case ParticleDataType.IntVector4:
			DoIntVector4(state, in dt, startIndex, count);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Applies the operator to float data.
	/// </summary>
	private unsafe void DoFloat(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count)
	{
		System.Numerics.Vector4* a = (System.Numerics.Vector4*)((byte*)state.GetParticleData(AIn, ParticleDataType.Float) + (nint)startIndex * (nint)4);
		System.Numerics.Vector4* b = (System.Numerics.Vector4*)((byte*)state.GetParticleData(BIn, ParticleDataType.Float) + (nint)startIndex * (nint)4);
		System.Numerics.Vector4* res = (System.Numerics.Vector4*)((byte*)state.GetParticleData(ResultOut, ParticleDataType.Float) + (nint)startIndex * (nint)4);
		int quarterCount = count / 4;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int k = 0; k < quarterCount; k++)
			{
				res[k] = a[k] + b[k];
			}
			for (int l = quarterCount * 4; l < count; l++)
			{
				((float*)res)[l] = ((float*)a)[l] + ((float*)b)[l];
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				for (int num9 = 0; num9 < quarterCount; num9++)
				{
					res[num9] = a[num9] + b[num9] * udt2;
				}
				for (int num10 = quarterCount * 4; num10 < count; num10++)
				{
					((float*)res)[num10] = ((float*)a)[num10] + ((float*)b)[num10] * udt2;
				}
			}
			else
			{
				for (int num11 = 0; num11 < quarterCount; num11++)
				{
					res[num11] = a[num11] + b[num11] * dt.GetVector4(num11 * 4);
				}
				for (int num12 = quarterCount * 4; num12 < count; num12++)
				{
					((float*)res)[num12] = ((float*)a)[num12] + ((float*)b)[num12] * dt[num12];
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num16 = 0; num16 < quarterCount; num16++)
			{
				res[num16] = a[num16] - b[num16];
			}
			for (int num17 = quarterCount * 4; num17 < count; num17++)
			{
				((float*)res)[num17] = ((float*)a)[num17] - ((float*)b)[num17];
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				for (int num = 0; num < quarterCount; num++)
				{
					res[num] = a[num] - b[num] * udt;
				}
				for (int num2 = quarterCount * 4; num2 < count; num2++)
				{
					((float*)res)[num2] = ((float*)a)[num2] - ((float*)b)[num2] * udt;
				}
			}
			else
			{
				for (int num3 = 0; num3 < quarterCount; num3++)
				{
					res[num3] = a[num3] - b[num3] * dt.GetVector4(num3 * 4);
				}
				for (int num4 = quarterCount * 4; num4 < count; num4++)
				{
					((float*)res)[num4] = ((float*)a)[num4] - ((float*)b)[num4] * dt[num4];
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int m = 0; m < quarterCount; m++)
			{
				res[m] = b[m] - a[m];
			}
			for (int n = quarterCount * 4; n < count; n++)
			{
				((float*)res)[n] = ((float*)b)[n] - ((float*)a)[n];
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num13 = 0; num13 < quarterCount; num13++)
			{
				res[num13] = a[num13] * b[num13];
			}
			for (int num14 = quarterCount * 4; num14 < count; num14++)
			{
				((float*)res)[num14] = ((float*)a)[num14] * ((float*)b)[num14];
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num19 = 0; num19 < count; num19++)
				{
					((float*)res)[num19] = ((float*)a)[num19] * Mathx.Pow(((float*)b)[num19], udt3);
				}
			}
			else
			{
				for (int num20 = 0; num20 < count; num20++)
				{
					((float*)res)[num20] = ((float*)a)[num20] * Mathx.Pow(((float*)b)[num20], dt[num20]);
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < quarterCount; num7++)
			{
				res[num7] = a[num7] / b[num7];
			}
			for (int num8 = quarterCount * 4; num8 < count; num8++)
			{
				((float*)res)[num8] = ((float*)a)[num8] / ((float*)b)[num8];
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num21 = 0; num21 < quarterCount; num21++)
			{
				res[num21] = b[num21] / a[num21];
			}
			for (int num22 = quarterCount * 4; num22 < count; num22++)
			{
				((float*)res)[num22] = ((float*)b)[num22] / ((float*)a)[num22];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num18 = 0; num18 < count; num18++)
			{
				((float*)res)[num18] = ((float*)a)[num18] % ((float*)b)[num18];
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int num15 = 0; num15 < count; num15++)
			{
				((float*)res)[num15] = ((float*)b)[num15] % ((float*)a)[num15];
			}
			break;
		}
		case Operator.Min:
		{
			for (int num5 = 0; num5 < quarterCount; num5++)
			{
				res[num5] = System.Numerics.Vector4.Min(a[num5], b[num5]);
			}
			for (int num6 = quarterCount * 4; num6 < count; num6++)
			{
				((float*)res)[num6] = Mathx.Min(((float*)a)[num6], ((float*)b)[num6]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < quarterCount; i++)
			{
				res[i] = System.Numerics.Vector4.Max(a[i], b[i]);
			}
			for (int j = quarterCount * 4; j < count; j++)
			{
				((float*)res)[j] = Mathx.Max(((float*)a)[j], ((float*)b)[j]);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Applies the operator to Vector2 data.
	/// </summary>
	private unsafe void DoVector2(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count)
	{
		float* a = (float*)state.GetParticleData(AIn, ParticleDataType.Float) + startIndex;
		System.Numerics.Vector2* b = (System.Numerics.Vector2*)state.GetParticleData(BIn, ParticleDataType.Vector2) + startIndex;
		System.Numerics.Vector2* res = (System.Numerics.Vector2*)state.GetParticleData(ResultOut, ParticleDataType.Vector2) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = new System.Numerics.Vector2(a[num8]) + b[num8];
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				for (int num3 = 0; num3 < count; num3++)
				{
					res[num3] = new System.Numerics.Vector2(a[num3]) + b[num3] * udt2;
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = new System.Numerics.Vector2(a[num4]) + b[num4] * dt[num4];
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = new System.Numerics.Vector2(a[num]) - b[num];
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				for (int l = 0; l < count; l++)
				{
					res[l] = new System.Numerics.Vector2(a[l]) - b[l] * udt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = new System.Numerics.Vector2(a[m]) - b[m] * dt[m];
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - new System.Numerics.Vector2(a[j]);
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num6 = 0; num6 < count; num6++)
			{
				res[num6] = a[num6] * b[num6];
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num9 = 0; num9 < count; num9++)
				{
					((float*)res)[num9] = a[num9] * Mathx.Pow(((float*)b)[num9], udt3);
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					((float*)res)[num10] = a[num10] * Mathx.Pow(((float*)b)[num10], dt[num10]);
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = new System.Numerics.Vector2(a[num7]) / b[num7];
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num5 = 0; num5 < count; num5++)
			{
				res[num5] = b[num5] / a[num5];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num2 = 0; num2 < count; num2++)
			{
				((float*)res)[num2] = a[num2] % ((float*)b)[num2];
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				((float*)res)[n] = ((float*)b)[n] % a[n];
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = System.Numerics.Vector2.Min(new System.Numerics.Vector2(a[k]), b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = System.Numerics.Vector2.Max(new System.Numerics.Vector2(a[i]), b[i]);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Applies the operator to Vector3 data.
	/// </summary>
	private unsafe void DoVector3(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count)
	{
		float* a = (float*)state.GetParticleData(AIn, ParticleDataType.Float) + startIndex;
		System.Numerics.Vector3* b = (System.Numerics.Vector3*)state.GetParticleData(BIn, ParticleDataType.Vector3) + startIndex;
		System.Numerics.Vector3* res = (System.Numerics.Vector3*)state.GetParticleData(ResultOut, ParticleDataType.Vector3) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = new System.Numerics.Vector3(a[num8]) + b[num8];
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				for (int num3 = 0; num3 < count; num3++)
				{
					res[num3] = new System.Numerics.Vector3(a[num3]) + b[num3] * udt2;
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = new System.Numerics.Vector3(a[num4]) + b[num4] * dt[num4];
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = new System.Numerics.Vector3(a[num]) - b[num];
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				for (int l = 0; l < count; l++)
				{
					res[l] = new System.Numerics.Vector3(a[l]) - b[l] * udt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = new System.Numerics.Vector3(a[m]) - b[m] * dt[m];
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - new System.Numerics.Vector3(a[j]);
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num6 = 0; num6 < count; num6++)
			{
				res[num6] = a[num6] * b[num6];
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num9 = 0; num9 < count; num9++)
				{
					System.Numerics.Vector3 bb3 = b[num9];
					res[num9] = a[num9] * new System.Numerics.Vector3(Mathx.Pow(bb3.X, udt3), Mathx.Pow(bb3.Y, udt3), Mathx.Pow(bb3.Z, udt3));
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					System.Numerics.Vector3 bb4 = b[num10];
					float idt = dt[num10];
					res[num10] = a[num10] * new System.Numerics.Vector3(Mathx.Pow(bb4.X, idt), Mathx.Pow(bb4.Y, idt), Mathx.Pow(bb4.Z, idt));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = new System.Numerics.Vector3(a[num7]) / b[num7];
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num5 = 0; num5 < count; num5++)
			{
				res[num5] = b[num5] / a[num5];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num2 = 0; num2 < count; num2++)
			{
				float af2 = a[num2];
				System.Numerics.Vector3 bb2 = b[num2];
				res[num2] = new System.Numerics.Vector3(af2 % bb2.X, af2 % bb2.Y, af2 % bb2.Z);
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				float af = a[n];
				System.Numerics.Vector3 bb = b[n];
				res[n] = new System.Numerics.Vector3(bb.X % af, bb.Y % af, bb.Z % af);
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = System.Numerics.Vector3.Min(new System.Numerics.Vector3(a[k]), b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = System.Numerics.Vector3.Max(new System.Numerics.Vector3(a[i]), b[i]);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Applies the operator to Vector4/Color data.
	/// </summary>
	private unsafe void DoVector4Color(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count)
	{
		float* a = (float*)state.GetParticleData(AIn, ParticleDataType.Float) + startIndex;
		System.Numerics.Vector4* b = (System.Numerics.Vector4*)state.GetParticleData(BIn, ParticleDataType.Vector4) + startIndex;
		System.Numerics.Vector4* res = (System.Numerics.Vector4*)state.GetParticleData(ResultOut, ParticleDataType.Vector4) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = new System.Numerics.Vector4(a[num8]) + b[num8];
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				for (int num3 = 0; num3 < count; num3++)
				{
					res[num3] = new System.Numerics.Vector4(a[num3]) + b[num3] * udt2;
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = new System.Numerics.Vector4(a[num4]) + b[num4] * dt[num4];
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = new System.Numerics.Vector4(a[num]) - b[num];
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				for (int l = 0; l < count; l++)
				{
					res[l] = new System.Numerics.Vector4(a[l]) - b[l] * udt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = new System.Numerics.Vector4(a[m]) - b[m] * dt[m];
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - new System.Numerics.Vector4(a[j]);
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num6 = 0; num6 < count; num6++)
			{
				res[num6] = a[num6] * b[num6];
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num9 = 0; num9 < count; num9++)
				{
					System.Numerics.Vector4 bb3 = b[num9];
					res[num9] = a[num9] * new System.Numerics.Vector4(Mathx.Pow(bb3.X, udt3), Mathx.Pow(bb3.Y, udt3), Mathx.Pow(bb3.Z, udt3), Mathx.Pow(bb3.W, udt3));
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					System.Numerics.Vector4 bb4 = b[num10];
					float idt = dt[num10];
					res[num10] = a[num10] * new System.Numerics.Vector4(Mathx.Pow(bb4.X, idt), Mathx.Pow(bb4.Y, idt), Mathx.Pow(bb4.Z, idt), Mathx.Pow(bb4.W, idt));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = new System.Numerics.Vector4(a[num7]) / b[num7];
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num5 = 0; num5 < count; num5++)
			{
				res[num5] = b[num5] / a[num5];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num2 = 0; num2 < count; num2++)
			{
				float af2 = a[num2];
				System.Numerics.Vector4 bb2 = b[num2];
				res[num2] = new System.Numerics.Vector4(af2 % bb2.X, af2 % bb2.Y, af2 % bb2.Z, af2 % bb2.W);
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				float af = a[n];
				System.Numerics.Vector4 bb = b[n];
				res[n] = new System.Numerics.Vector4(bb.X % af, bb.Y % af, bb.Z % af, bb.W % af);
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = System.Numerics.Vector4.Min(new System.Numerics.Vector4(a[k]), b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = System.Numerics.Vector4.Max(new System.Numerics.Vector4(a[i]), b[i]);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Applies the operator to int data.
	/// </summary>
	private unsafe void DoInt(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count)
	{
		float* a = (float*)state.GetParticleData(AIn, ParticleDataType.Float) + startIndex;
		int* b = (int*)state.GetParticleData(BIn, ParticleDataType.Int) + startIndex;
		int* res = (int*)state.GetParticleData(ResultOut, ParticleDataType.Int) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = (int)(a[num8] + (float)b[num8]);
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				for (int num3 = 0; num3 < count; num3++)
				{
					res[num3] = (int)(a[num3] + (float)b[num3] * udt2);
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = (int)(a[num4] + (float)b[num4] * dt[num4]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = (int)(a[num] - (float)b[num]);
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				for (int l = 0; l < count; l++)
				{
					res[l] = (int)(a[l] - (float)b[l] * udt);
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = (int)(a[m] - (float)b[m] * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = (int)((float)b[j] - a[j]);
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num6 = 0; num6 < count; num6++)
			{
				res[num6] = (int)(a[num6] * (float)b[num6]);
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num9 = 0; num9 < count; num9++)
				{
					res[num9] = (int)(a[num9] * Mathx.Pow(b[num9], udt3));
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					res[num10] = (int)(a[num10] * Mathx.Pow(b[num10], dt[num10]));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = (int)(a[num7] / (float)b[num7]);
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num5 = 0; num5 < count; num5++)
			{
				res[num5] = (int)((float)b[num5] / a[num5]);
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num2 = 0; num2 < count; num2++)
			{
				res[num2] = (int)(a[num2] % (float)b[num2]);
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				res[n] = (int)((float)b[n] % a[n]);
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = Mathx.Min((int)a[k], b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = Mathx.Max((int)a[i], b[i]);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Applies the operator to IntVector2 data.
	/// </summary>
	private unsafe void DoIntVector2(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count)
	{
		float* a = (float*)state.GetParticleData(AIn, ParticleDataType.Float) + startIndex;
		IntVector2* b = (IntVector2*)state.GetParticleData(BIn, ParticleDataType.IntVector2) + startIndex;
		IntVector2* res = (IntVector2*)state.GetParticleData(ResultOut, ParticleDataType.IntVector2) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = new IntVector2((int)a[num8]) + b[num8];
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				for (int num3 = 0; num3 < count; num3++)
				{
					res[num3] = (IntVector2)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector2((int)a[num3]) + (Halfling.Geometry.Vector2)b[num3] * udt2);
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = (IntVector2)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector2((int)a[num4]) + (Halfling.Geometry.Vector2)b[num4] * dt[num4]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = new IntVector2((int)a[num]) - b[num];
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				for (int l = 0; l < count; l++)
				{
					res[l] = (IntVector2)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector2((int)a[l]) - (Halfling.Geometry.Vector2)b[l] * udt);
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = (IntVector2)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector2((int)a[m]) - (Halfling.Geometry.Vector2)b[m] * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - new IntVector2((int)a[j]);
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num6 = 0; num6 < count; num6++)
			{
				res[num6] = (IntVector2)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector2(a[num6]) * (Halfling.Geometry.Vector2)b[num6]);
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num9 = 0; num9 < count; num9++)
				{
					float af = a[num9];
					res[num9] = new IntVector2((int)(af * Mathx.Pow(b[num9].X, udt3)), (int)(af * Mathx.Pow(b[num9].Y, udt3)));
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					float af2 = a[num10];
					float idt = dt[num10];
					res[num10] = new IntVector2((int)(af2 * Mathx.Pow(b[num10].X, idt)), (int)(af2 * Mathx.Pow(b[num10].Y, idt)));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = (IntVector2)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector2((int)a[num7]) / (Halfling.Geometry.Vector2)b[num7]);
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num5 = 0; num5 < count; num5++)
			{
				res[num5] = (IntVector2)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector2)b[num5] / new Halfling.Geometry.Vector2((int)a[num5]));
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num2 = 0; num2 < count; num2++)
			{
				res[num2] = (IntVector2)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector2((int)a[num2]) % (Halfling.Geometry.Vector2)b[num2]);
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				res[n] = (IntVector2)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector2)b[n] % new Halfling.Geometry.Vector2((int)a[n]));
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = IntVector2.Min(new IntVector2((int)a[k]), in b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = IntVector2.Max(new IntVector2((int)a[i]), in b[i]);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Applies the operator to IntVector3 data.
	/// </summary>
	private unsafe void DoIntVector3(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count)
	{
		float* a = (float*)state.GetParticleData(AIn, ParticleDataType.Float) + startIndex;
		IntVector3* b = (IntVector3*)state.GetParticleData(BIn, ParticleDataType.IntVector3) + startIndex;
		IntVector3* res = (IntVector3*)state.GetParticleData(ResultOut, ParticleDataType.IntVector3) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = new IntVector3((int)a[num8]) + b[num8];
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				for (int num3 = 0; num3 < count; num3++)
				{
					res[num3] = (IntVector3)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector3(a[num3]) + (Halfling.Geometry.Vector3)b[num3] * udt2);
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = (IntVector3)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector3(a[num4]) + (Halfling.Geometry.Vector3)b[num4] * dt[num4]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = new IntVector3((int)a[num]) - b[num];
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				for (int l = 0; l < count; l++)
				{
					res[l] = (IntVector3)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector3(a[l]) - (Halfling.Geometry.Vector3)b[l] * udt);
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = (IntVector3)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector3(a[m]) - (Halfling.Geometry.Vector3)b[m] * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - new IntVector3((int)a[j]);
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num6 = 0; num6 < count; num6++)
			{
				res[num6] = (IntVector3)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector3(a[num6]) * (Halfling.Geometry.Vector3)b[num6]);
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num9 = 0; num9 < count; num9++)
				{
					float af = a[num9];
					res[num9] = new IntVector3((int)(af * Mathx.Pow(b[num9].X, udt3)), (int)(af * Mathx.Pow(b[num9].Y, udt3)), (int)(af * Mathx.Pow(b[num9].Z, udt3)));
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					float af2 = a[num10];
					float idt = dt[num10];
					res[num10] = new IntVector3((int)(af2 * Mathx.Pow(b[num10].X, idt)), (int)(af2 * Mathx.Pow(b[num10].Y, idt)), (int)(af2 * Mathx.Pow(b[num10].Z, idt)));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = (IntVector3)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector3(a[num7]) / (Halfling.Geometry.Vector3)b[num7]);
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num5 = 0; num5 < count; num5++)
			{
				res[num5] = (IntVector3)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector3)b[num5] / new Halfling.Geometry.Vector3(a[num5]));
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num2 = 0; num2 < count; num2++)
			{
				res[num2] = (IntVector3)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector3(a[num2]) % (Halfling.Geometry.Vector3)b[num2]);
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				res[n] = (IntVector3)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector3)b[n] % new Halfling.Geometry.Vector3(a[n]));
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = IntVector3.Min(new IntVector3((int)a[k]), in b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = IntVector3.Max(new IntVector3((int)a[i]), in b[i]);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Applies the operator to IntVector4 data.
	/// </summary>
	private unsafe void DoIntVector4(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count)
	{
		float* a = (float*)state.GetParticleData(AIn, ParticleDataType.Float) + startIndex;
		IntVector4* b = (IntVector4*)state.GetParticleData(BIn, ParticleDataType.IntVector4) + startIndex;
		IntVector4* res = (IntVector4*)state.GetParticleData(ResultOut, ParticleDataType.IntVector4) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = new IntVector4((int)a[num8]) + b[num8];
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				for (int num3 = 0; num3 < count; num3++)
				{
					res[num3] = (IntVector4)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector4(a[num3]) + (Halfling.Geometry.Vector4)b[num3] * udt2);
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = (IntVector4)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector4(a[num4]) + (Halfling.Geometry.Vector4)b[num4] * dt[num4]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = new IntVector4((int)a[num]) - b[num];
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				for (int l = 0; l < count; l++)
				{
					res[l] = (IntVector4)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector4(a[l]) - (Halfling.Geometry.Vector4)b[l] * udt);
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = (IntVector4)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector4(a[m]) - (Halfling.Geometry.Vector4)b[m] * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - new IntVector4((int)a[j]);
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num6 = 0; num6 < count; num6++)
			{
				res[num6] = (IntVector4)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector4(a[num6]) * (Halfling.Geometry.Vector4)b[num6]);
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num9 = 0; num9 < count; num9++)
				{
					float af = a[num9];
					res[num9] = new IntVector4((int)(af * Mathx.Pow(b[num9].X, udt3)), (int)(af * Mathx.Pow(b[num9].Y, udt3)), (int)(af * Mathx.Pow(b[num9].Z, udt3)), (int)(af * Mathx.Pow(b[num9].W, udt3)));
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					float af2 = a[num10];
					float idt = dt[num10];
					res[num10] = new IntVector4((int)(af2 * Mathx.Pow(b[num10].X, idt)), (int)(af2 * Mathx.Pow(b[num10].Y, idt)), (int)(af2 * Mathx.Pow(b[num10].Z, idt)), (int)(af2 * Mathx.Pow(b[num10].W, idt)));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = (IntVector4)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector4(a[num7]) / (Halfling.Geometry.Vector4)b[num7]);
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num5 = 0; num5 < count; num5++)
			{
				res[num5] = (IntVector4)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector4)b[num5] / new Halfling.Geometry.Vector4(a[num5]));
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num2 = 0; num2 < count; num2++)
			{
				res[num2] = (IntVector4)ILSpyHelper_AsRefReadOnly(new Halfling.Geometry.Vector4(a[num2]) % (Halfling.Geometry.Vector4)b[num2]);
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				res[n] = (IntVector4)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector4)b[n] % new Halfling.Geometry.Vector4(a[n]));
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = IntVector4.Min(new IntVector4((int)a[k]), in b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = IntVector4.Max(new IntVector4((int)a[i]), in b[i]);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}
}
