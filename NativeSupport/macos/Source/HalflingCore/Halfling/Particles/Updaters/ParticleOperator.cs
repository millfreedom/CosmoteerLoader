using System;
using System.Numerics;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Performs a mathematical operation on two sets of particle data, storing the result in a third set.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "Operator")]
public class ParticleOperator : BaseParticleDataUpdater
{
	public override string TypeName => "Operator";

	/// <summary>
	/// Gets or sets the type of data being operated on.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Type")]
	public ParticleDataType DataType { get; set; }

	/// <summary>
	/// Gets or sets the data that will be used as the "A" (left-hand) operand.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "A (In)")]
	public ParticleDataID AIn { get; set; } = ParticleDataID.Allocate("a");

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
		System.Numerics.Vector4* a = (System.Numerics.Vector4*)((byte*)state.GetParticleData(AIn, ParticleDataType.Vector2) + (nint)startIndex * (nint)sizeof(Halfling.Geometry.Vector2));
		System.Numerics.Vector4* b = (System.Numerics.Vector4*)((byte*)state.GetParticleData(BIn, ParticleDataType.Vector2) + (nint)startIndex * (nint)sizeof(Halfling.Geometry.Vector2));
		System.Numerics.Vector4* res = (System.Numerics.Vector4*)((byte*)state.GetParticleData(ResultOut, ParticleDataType.Vector2) + (nint)startIndex * (nint)sizeof(Halfling.Geometry.Vector2));
		int halfCount = count / 2;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num2 = 0; num2 < halfCount; num2++)
			{
				res[num2] = a[num2] + b[num2];
			}
			if (halfCount * 2 < count)
			{
				int i8 = count - 1;
				((System.Numerics.Vector2*)res)[i8] = ((System.Numerics.Vector2*)a)[i8] + ((System.Numerics.Vector2*)b)[i8];
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				for (int num5 = 0; num5 < halfCount; num5++)
				{
					res[num5] = a[num5] + b[num5] * udt2;
				}
				if (halfCount * 2 < count)
				{
					int i10 = count - 1;
					((System.Numerics.Vector2*)res)[i10] = ((System.Numerics.Vector2*)a)[i10] + ((System.Numerics.Vector2*)b)[i10] * udt2;
				}
			}
			else
			{
				for (int num6 = 0; num6 < count; num6++)
				{
					((System.Numerics.Vector2*)res)[num6] = ((System.Numerics.Vector2*)a)[num6] + ((System.Numerics.Vector2*)b)[num6] * dt[num6];
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int j = 0; j < halfCount; j++)
			{
				res[j] = a[j] - b[j];
			}
			if (halfCount * 2 < count)
			{
				int i3 = count - 1;
				((System.Numerics.Vector2*)res)[i3] = ((System.Numerics.Vector2*)a)[i3] - ((System.Numerics.Vector2*)b)[i3];
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				for (int l = 0; l < halfCount; l++)
				{
					res[l] = a[l] - b[l] * udt;
				}
				if (halfCount * 2 < count)
				{
					int i5 = count - 1;
					((System.Numerics.Vector2*)res)[i5] = ((System.Numerics.Vector2*)a)[i5] - ((System.Numerics.Vector2*)b)[i5] * udt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					((System.Numerics.Vector2*)res)[m] = ((System.Numerics.Vector2*)a)[m] - ((System.Numerics.Vector2*)b)[m] * dt[m];
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int k = 0; k < halfCount; k++)
			{
				res[k] = b[k] - a[k];
			}
			if (halfCount * 2 < count)
			{
				int i4 = count - 1;
				((System.Numerics.Vector2*)res)[i4] = ((System.Numerics.Vector2*)b)[i4] - ((System.Numerics.Vector2*)a)[i4];
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num3 = 0; num3 < halfCount; num3++)
			{
				res[num3] = a[num3] * b[num3];
			}
			if (halfCount * 2 < count)
			{
				int i9 = count - 1;
				((System.Numerics.Vector2*)res)[i9] = ((System.Numerics.Vector2*)a)[i9] * ((System.Numerics.Vector2*)b)[i9];
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num8 = 0; num8 < count * 2; num8++)
				{
					((float*)res)[num8] = ((float*)a)[num8] * Mathx.Pow(((float*)b)[num8], udt3);
				}
			}
			else
			{
				for (int num9 = 0; num9 < count * 2; num9++)
				{
					((float*)res)[num9] = ((float*)a)[num9] * Mathx.Pow(((float*)b)[num9], dt[num9]);
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num = 0; num < halfCount; num++)
			{
				res[num] = a[num] / b[num];
			}
			if (halfCount * 2 < count)
			{
				int i7 = count - 1;
				((System.Numerics.Vector2*)res)[i7] = ((System.Numerics.Vector2*)a)[i7] / ((System.Numerics.Vector2*)b)[i7];
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num10 = 0; num10 < halfCount; num10++)
			{
				res[num10] = b[num10] / a[num10];
			}
			if (halfCount * 2 < count)
			{
				int i11 = count - 1;
				((System.Numerics.Vector2*)res)[i11] = ((System.Numerics.Vector2*)b)[i11] / ((System.Numerics.Vector2*)a)[i11];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num7 = 0; num7 < count * 2; num7++)
			{
				((float*)res)[num7] = ((float*)a)[num7] % ((float*)b)[num7];
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int num4 = 0; num4 < count * 2; num4++)
			{
				((float*)res)[num4] = ((float*)b)[num4] % ((float*)a)[num4];
			}
			break;
		}
		case Operator.Min:
		{
			for (int n = 0; n < halfCount; n++)
			{
				res[n] = System.Numerics.Vector4.Min(a[n], b[n]);
			}
			if (halfCount * 2 < count)
			{
				int i6 = count - 1;
				((System.Numerics.Vector2*)res)[i6] = System.Numerics.Vector2.Min(((System.Numerics.Vector2*)a)[i6], ((System.Numerics.Vector2*)b)[i6]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < halfCount; i++)
			{
				res[i] = System.Numerics.Vector4.Max(a[i], b[i]);
			}
			if (halfCount * 2 < count)
			{
				int i2 = count - 1;
				((System.Numerics.Vector2*)res)[i2] = System.Numerics.Vector2.Max(((System.Numerics.Vector2*)a)[i2], ((System.Numerics.Vector2*)b)[i2]);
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
		System.Numerics.Vector3* a = (System.Numerics.Vector3*)state.GetParticleData(AIn, ParticleDataType.Vector3) + startIndex;
		System.Numerics.Vector3* b = (System.Numerics.Vector3*)state.GetParticleData(BIn, ParticleDataType.Vector3) + startIndex;
		System.Numerics.Vector3* res = (System.Numerics.Vector3*)state.GetParticleData(ResultOut, ParticleDataType.Vector3) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = a[num8] + b[num8];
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
					res[num3] = a[num3] + b[num3] * udt2;
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = a[num4] + b[num4] * dt[num4];
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = a[num] - b[num];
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
					res[l] = a[l] - b[l] * udt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = a[m] - b[m] * dt[m];
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - a[j];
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
					System.Numerics.Vector3 aa3 = a[num9];
					System.Numerics.Vector3 bb3 = b[num9];
					aa3.X *= Mathx.Pow(bb3.X, udt3);
					aa3.Y *= Mathx.Pow(bb3.Y, udt3);
					aa3.Z *= Mathx.Pow(bb3.Z, udt3);
					res[num9] = aa3;
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					System.Numerics.Vector3 aa4 = a[num10];
					System.Numerics.Vector3 bb4 = b[num10];
					float idt = dt[num10];
					aa4.X *= Mathx.Pow(bb4.X, idt);
					aa4.Y *= Mathx.Pow(bb4.Y, idt);
					aa4.Z *= Mathx.Pow(bb4.Z, idt);
					res[num10] = aa4;
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = a[num7] / b[num7];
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
				System.Numerics.Vector3 aa2 = a[num2];
				System.Numerics.Vector3 bb2 = b[num2];
				aa2.X %= bb2.X;
				aa2.Y %= bb2.Y;
				aa2.Z %= bb2.Z;
				res[num2] = aa2;
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				System.Numerics.Vector3 aa = a[n];
				System.Numerics.Vector3 bb = b[n];
				aa.X = bb.X % aa.X;
				aa.Y = bb.Y % aa.Y;
				aa.Z = bb.Z % aa.Z;
				res[n] = aa;
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = System.Numerics.Vector3.Min(a[k], b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = System.Numerics.Vector3.Max(a[i], b[i]);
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
		System.Numerics.Vector4* a = (System.Numerics.Vector4*)state.GetParticleData(AIn, ParticleDataType.Vector4) + startIndex;
		System.Numerics.Vector4* b = (System.Numerics.Vector4*)state.GetParticleData(BIn, ParticleDataType.Vector4) + startIndex;
		System.Numerics.Vector4* res = (System.Numerics.Vector4*)state.GetParticleData(ResultOut, ParticleDataType.Vector4) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = a[num8] + b[num8];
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
					res[num3] = a[num3] + b[num3] * udt2;
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = a[num4] + b[num4] * dt[num4];
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = a[num] - b[num];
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
					res[l] = a[l] - b[l] * udt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = a[m] - b[m] * dt[m];
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - a[j];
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
					System.Numerics.Vector4 aa3 = a[num9];
					System.Numerics.Vector4 bb3 = b[num9];
					aa3.X *= Mathx.Pow(bb3.X, udt3);
					aa3.Y *= Mathx.Pow(bb3.Y, udt3);
					aa3.Z *= Mathx.Pow(bb3.Z, udt3);
					aa3.W *= Mathx.Pow(bb3.W, udt3);
					res[num9] = aa3;
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					System.Numerics.Vector4 aa4 = a[num10];
					System.Numerics.Vector4 bb4 = b[num10];
					float idt = dt[num10];
					aa4.X *= Mathx.Pow(bb4.X, idt);
					aa4.Y *= Mathx.Pow(bb4.Y, idt);
					aa4.Z *= Mathx.Pow(bb4.Z, idt);
					aa4.W *= Mathx.Pow(bb4.W, idt);
					res[num10] = aa4;
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = a[num7] / b[num7];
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
				System.Numerics.Vector4 aa2 = a[num2];
				System.Numerics.Vector4 bb2 = b[num2];
				aa2.X %= bb2.X;
				aa2.Y %= bb2.Y;
				aa2.Z %= bb2.Z;
				aa2.W %= bb2.W;
				res[num2] = aa2;
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				System.Numerics.Vector4 aa = a[n];
				System.Numerics.Vector4 bb = b[n];
				aa.X = bb.X % aa.X;
				aa.Y = bb.Y % aa.Y;
				aa.Z = bb.Z % aa.Z;
				aa.W = bb.W % aa.W;
				res[n] = aa;
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = System.Numerics.Vector4.Min(a[k], b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = System.Numerics.Vector4.Max(a[i], b[i]);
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
		int* a = (int*)state.GetParticleData(AIn, ParticleDataType.Int) + startIndex;
		int* b = (int*)state.GetParticleData(BIn, ParticleDataType.Int) + startIndex;
		int* res = (int*)state.GetParticleData(ResultOut, ParticleDataType.Int) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = a[num8] + b[num8];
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
					res[num3] = a[num3] + (int)((float)b[num3] * udt2);
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = a[num4] + (int)((float)b[num4] * dt[num4]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = a[num] - b[num];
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
					res[l] = a[l] - (int)((float)b[l] * udt);
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = a[m] - (int)((float)b[m] * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - a[j];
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
					res[num9] = (int)((float)a[num9] * Mathx.Pow(b[num9], udt3));
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					res[num10] = (int)((float)a[num10] * Mathx.Pow(b[num10], dt[num10]));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = a[num7] / b[num7];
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
				res[num2] = a[num2] % b[num2];
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				res[n] = b[n] % a[n];
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = Mathx.Min(a[k], b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = Mathx.Max(a[i], b[i]);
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
		IntVector2* a = (IntVector2*)state.GetParticleData(AIn, ParticleDataType.IntVector2) + startIndex;
		IntVector2* b = (IntVector2*)state.GetParticleData(BIn, ParticleDataType.IntVector2) + startIndex;
		IntVector2* res = (IntVector2*)state.GetParticleData(ResultOut, ParticleDataType.IntVector2) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = a[num8] + b[num8];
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
					res[num3] = a[num3] + (IntVector2)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector2)b[num3] * udt2);
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = a[num4] + (IntVector2)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector2)b[num4] * dt[num4]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = a[num] - b[num];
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
					res[l] = a[l] - (IntVector2)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector2)b[l] * udt);
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = a[m] - (IntVector2)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector2)b[m] * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - a[j];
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
					res[num9] = new IntVector2((int)((float)a[num9].X * Mathx.Pow(b[num9].X, udt3)), (int)((float)a[num9].Y * Mathx.Pow(b[num9].Y, udt3)));
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					float idt = dt[num10];
					res[num10] = new IntVector2((int)((float)a[num10].X * Mathx.Pow(b[num10].X, idt)), (int)((float)a[num10].Y * Mathx.Pow(b[num10].Y, idt)));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = a[num7] / b[num7];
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
				res[num2] = a[num2] % b[num2];
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				res[n] = b[n] % a[n];
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = IntVector2.Min(in a[k], in b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = IntVector2.Max(in a[i], in b[i]);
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
		IntVector3* a = (IntVector3*)state.GetParticleData(AIn, ParticleDataType.IntVector3) + startIndex;
		IntVector3* b = (IntVector3*)state.GetParticleData(BIn, ParticleDataType.IntVector3) + startIndex;
		IntVector3* res = (IntVector3*)state.GetParticleData(ResultOut, ParticleDataType.IntVector3) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = a[num8] + b[num8];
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
					res[num3] = a[num3] + (IntVector3)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector3)b[num3] * udt2);
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = a[num4] + (IntVector3)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector3)b[num4] * dt[num4]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = a[num] - b[num];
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
					res[l] = a[l] - (IntVector3)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector3)b[l] * udt);
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = a[m] - (IntVector3)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector3)b[m] * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - a[j];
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
					res[num9] = new IntVector3((int)((float)a[num9].X * Mathx.Pow(b[num9].X, udt3)), (int)((float)a[num9].Y * Mathx.Pow(b[num9].Y, udt3)), (int)((float)a[num9].Z * Mathx.Pow(b[num9].Z, udt3)));
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					float idt = dt[num10];
					res[num10] = new IntVector3((int)((float)a[num10].X * Mathx.Pow(b[num10].X, idt)), (int)((float)a[num10].Y * Mathx.Pow(b[num10].Y, idt)), (int)((float)a[num10].Z * Mathx.Pow(b[num10].Z, idt)));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = a[num7] / b[num7];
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
				res[num2] = a[num2] % b[num2];
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				res[n] = b[n] % a[n];
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = IntVector3.Min(in a[k], in b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = IntVector3.Max(in a[i], in b[i]);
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
		IntVector4* a = (IntVector4*)state.GetParticleData(AIn, ParticleDataType.IntVector4) + startIndex;
		IntVector4* b = (IntVector4*)state.GetParticleData(BIn, ParticleDataType.IntVector4) + startIndex;
		IntVector4* res = (IntVector4*)state.GetParticleData(ResultOut, ParticleDataType.IntVector4) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = a[num8] + b[num8];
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
					res[num3] = a[num3] + (IntVector4)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector4)b[num3] * udt2);
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = a[num4] + (IntVector4)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector4)b[num4] * dt[num4]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = a[num] - b[num];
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
					res[l] = a[l] - (IntVector4)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector4)b[l] * udt);
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = a[m] - (IntVector4)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector4)b[m] * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b[j] - a[j];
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
					res[num9] = new IntVector4((int)((float)a[num9].X * Mathx.Pow(b[num9].X, udt3)), (int)((float)a[num9].Y * Mathx.Pow(b[num9].Y, udt3)), (int)((float)a[num9].Z * Mathx.Pow(b[num9].Z, udt3)), (int)((float)a[num9].W * Mathx.Pow(b[num9].W, udt3)));
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					float idt = dt[num10];
					res[num10] = new IntVector4((int)((float)a[num10].X * Mathx.Pow(b[num10].X, idt)), (int)((float)a[num10].Y * Mathx.Pow(b[num10].Y, idt)), (int)((float)a[num10].Z * Mathx.Pow(b[num10].Z, idt)), (int)((float)a[num10].W * Mathx.Pow(b[num10].W, idt)));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = a[num7] / b[num7];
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
				res[num2] = a[num2] % b[num2];
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				res[n] = b[n] % a[n];
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = IntVector4.Min(in a[k], in b[k]);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = IntVector4.Max(in a[i], in b[i]);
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
