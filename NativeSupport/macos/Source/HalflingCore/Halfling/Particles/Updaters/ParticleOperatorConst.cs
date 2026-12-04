using System;
using System.Numerics;
using System.Reflection;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Performs a mathematical operation on a set of particle data and a constant value, storing the result in the set.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "OperatorConst")]
public class ParticleOperatorConst : BaseParticleDataUpdater, IEditable
{
	public override string TypeName => "Operator Const";

	/// <summary>
	/// Gets or sets the data that will be used as the "A" (left-hand) operand.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "A (In)")]
	public ParticleDataID AIn { get; set; } = ParticleDataID.Allocate("a");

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
	/// Gets or sets the constant value that will be used at the "B" (right-hand) operand.
	/// </summary>
	[Serialize(Alias = "", Optional = true)]
	public FlexValue Value { get; set; }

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
		switch (Value.Type)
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
		System.Numerics.Vector4* res = (System.Numerics.Vector4*)((byte*)state.GetParticleData(ResultOut, ParticleDataType.Float) + (nint)startIndex * (nint)4);
		System.Numerics.Vector4 b = new System.Numerics.Vector4(Value.FloatValue, Value.FloatValue, Value.FloatValue, Value.FloatValue);
		int quarterCount = count / 4;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int k = 0; k < quarterCount; k++)
			{
				res[k] = a[k] + b;
			}
			for (int l = quarterCount * 4; l < count; l++)
			{
				((float*)res)[l] = ((float*)a)[l] + Value.FloatValue;
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				System.Numerics.Vector4 bDt2 = b * udt2;
				for (int num9 = 0; num9 < quarterCount; num9++)
				{
					res[num9] = a[num9] + bDt2;
				}
				float valDt2 = Value.FloatValue * udt2;
				for (int num10 = quarterCount * 4; num10 < count; num10++)
				{
					((float*)res)[num10] = ((float*)a)[num10] + valDt2;
				}
			}
			else
			{
				for (int num11 = 0; num11 < quarterCount; num11++)
				{
					res[num11] = a[num11] + b * dt.GetVector4(num11 * 4);
				}
				for (int num12 = quarterCount * 4; num12 < count; num12++)
				{
					((float*)res)[num12] = ((float*)a)[num12] + Value.FloatValue * dt[num12];
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num16 = 0; num16 < quarterCount; num16++)
			{
				res[num16] = a[num16] - b;
			}
			for (int num17 = quarterCount * 4; num17 < count; num17++)
			{
				((float*)res)[num17] = ((float*)a)[num17] - Value.FloatValue;
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				System.Numerics.Vector4 bDt = b * udt;
				for (int num = 0; num < quarterCount; num++)
				{
					res[num] = a[num] - bDt;
				}
				float valDt = Value.FloatValue * udt;
				for (int num2 = quarterCount * 4; num2 < count; num2++)
				{
					((float*)res)[num2] = ((float*)a)[num2] - valDt;
				}
			}
			else
			{
				for (int num3 = 0; num3 < quarterCount; num3++)
				{
					res[num3] = a[num3] - b * dt.GetVector4(num3 * 4);
				}
				for (int num4 = quarterCount * 4; num4 < count; num4++)
				{
					((float*)res)[num4] = ((float*)a)[num4] - Value.FloatValue * dt[num4];
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int m = 0; m < quarterCount; m++)
			{
				res[m] = b - a[m];
			}
			for (int n = quarterCount * 4; n < count; n++)
			{
				((float*)res)[n] = Value.FloatValue - ((float*)a)[n];
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num13 = 0; num13 < quarterCount; num13++)
			{
				res[num13] = a[num13] * b;
			}
			for (int num14 = quarterCount * 4; num14 < count; num14++)
			{
				((float*)res)[num14] = ((float*)a)[num14] * Value.FloatValue;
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
					((float*)res)[num19] = ((float*)a)[num19] * Mathx.Pow(Value.FloatValue, udt3);
				}
			}
			else
			{
				for (int num20 = 0; num20 < count; num20++)
				{
					((float*)res)[num20] = ((float*)a)[num20] * Mathx.Pow(Value.FloatValue, dt[num20]);
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < quarterCount; num7++)
			{
				res[num7] = a[num7] / b;
			}
			for (int num8 = quarterCount * 4; num8 < count; num8++)
			{
				((float*)res)[num8] = ((float*)a)[num8] / Value.FloatValue;
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num21 = 0; num21 < quarterCount; num21++)
			{
				res[num21] = b / a[num21];
			}
			for (int num22 = quarterCount * 4; num22 < count; num22++)
			{
				((float*)res)[num22] = Value.FloatValue / ((float*)a)[num22];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num18 = 0; num18 < count; num18++)
			{
				((float*)res)[num18] = ((float*)a)[num18] % Value.FloatValue;
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int num15 = 0; num15 < count; num15++)
			{
				((float*)res)[num15] = Value.FloatValue % ((float*)a)[num15];
			}
			break;
		}
		case Operator.Min:
		{
			for (int num5 = 0; num5 < quarterCount; num5++)
			{
				res[num5] = System.Numerics.Vector4.Min(a[num5], b);
			}
			for (int num6 = quarterCount * 4; num6 < count; num6++)
			{
				((float*)res)[num6] = Mathx.Min(((float*)a)[num6], Value.FloatValue);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < quarterCount; i++)
			{
				res[i] = System.Numerics.Vector4.Max(a[i], b);
			}
			for (int j = quarterCount * 4; j < count; j++)
			{
				((float*)res)[j] = Mathx.Max(((float*)a)[j], Value.FloatValue);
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
		System.Numerics.Vector4* res = (System.Numerics.Vector4*)((byte*)state.GetParticleData(ResultOut, ParticleDataType.Vector2) + (nint)startIndex * (nint)sizeof(Halfling.Geometry.Vector2));
		System.Numerics.Vector4 b = new System.Numerics.Vector4(Value.Vector2Value.X, Value.Vector2Value.Y, Value.Vector2Value.X, Value.Vector2Value.Y);
		FlexValue value = Value;
		System.Numerics.Vector2 val = value.Vector2Value;
		int halfCount = count / 2;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num2 = 0; num2 < halfCount; num2++)
			{
				res[num2] = a[num2] + b;
			}
			if (halfCount * 2 < count)
			{
				int i8 = count - 1;
				((System.Numerics.Vector2*)res)[i8] = ((System.Numerics.Vector2*)a)[i8] + val;
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				System.Numerics.Vector4 bDt2 = b * udt2;
				for (int num5 = 0; num5 < halfCount; num5++)
				{
					res[num5] = a[num5] + bDt2;
				}
				if (halfCount * 2 < count)
				{
					int i10 = count - 1;
					((System.Numerics.Vector2*)res)[i10] = ((System.Numerics.Vector2*)a)[i10] + val * udt2;
				}
			}
			else
			{
				for (int num6 = 0; num6 < count; num6++)
				{
					((System.Numerics.Vector2*)res)[num6] = ((System.Numerics.Vector2*)a)[num6] + val * dt[num6];
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int j = 0; j < halfCount; j++)
			{
				res[j] = a[j] - b;
			}
			if (halfCount * 2 < count)
			{
				int i3 = count - 1;
				((System.Numerics.Vector2*)res)[i3] = ((System.Numerics.Vector2*)a)[i3] - val;
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				System.Numerics.Vector4 bDt = b * udt;
				for (int l = 0; l < halfCount; l++)
				{
					res[l] = a[l] - bDt;
				}
				if (halfCount * 2 < count)
				{
					int i5 = count - 1;
					((System.Numerics.Vector2*)res)[i5] = ((System.Numerics.Vector2*)a)[i5] - val * udt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					((System.Numerics.Vector2*)res)[m] = ((System.Numerics.Vector2*)a)[m] - val * dt[m];
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int k = 0; k < halfCount; k++)
			{
				res[k] = b - a[k];
			}
			if (halfCount * 2 < count)
			{
				int i4 = count - 1;
				((System.Numerics.Vector2*)res)[i4] = val - ((System.Numerics.Vector2*)a)[i4];
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num3 = 0; num3 < halfCount; num3++)
			{
				res[num3] = a[num3] * b;
			}
			if (halfCount * 2 < count)
			{
				int i9 = count - 1;
				((System.Numerics.Vector2*)res)[i9] = ((System.Numerics.Vector2*)a)[i9] * val;
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num8 = 0; num8 < count; num8++)
				{
					((Halfling.Geometry.Vector2*)((byte*)res + (nint)num8 * (nint)sizeof(Halfling.Geometry.Vector2)))->X = ((Halfling.Geometry.Vector2*)((byte*)a + (nint)num8 * (nint)sizeof(Halfling.Geometry.Vector2)))->X * Mathx.Pow(val.X, udt3);
					((Halfling.Geometry.Vector2*)((byte*)res + (nint)num8 * (nint)sizeof(Halfling.Geometry.Vector2)))->Y = ((Halfling.Geometry.Vector2*)((byte*)a + (nint)num8 * (nint)sizeof(Halfling.Geometry.Vector2)))->Y * Mathx.Pow(val.Y, udt3);
				}
			}
			else
			{
				for (int num9 = 0; num9 < count; num9++)
				{
					float idt = dt[num9];
					((Halfling.Geometry.Vector2*)((byte*)res + (nint)num9 * (nint)sizeof(Halfling.Geometry.Vector2)))->X = ((Halfling.Geometry.Vector2*)((byte*)a + (nint)num9 * (nint)sizeof(Halfling.Geometry.Vector2)))->X * Mathx.Pow(val.X, idt);
					((Halfling.Geometry.Vector2*)((byte*)res + (nint)num9 * (nint)sizeof(Halfling.Geometry.Vector2)))->Y = ((Halfling.Geometry.Vector2*)((byte*)a + (nint)num9 * (nint)sizeof(Halfling.Geometry.Vector2)))->Y * Mathx.Pow(val.Y, idt);
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num = 0; num < halfCount; num++)
			{
				res[num] = a[num] / b;
			}
			if (halfCount * 2 < count)
			{
				int i7 = count - 1;
				((System.Numerics.Vector2*)res)[i7] = ((System.Numerics.Vector2*)a)[i7] / val;
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num10 = 0; num10 < halfCount; num10++)
			{
				res[num10] = b / a[num10];
			}
			if (halfCount * 2 < count)
			{
				int i11 = count - 1;
				((System.Numerics.Vector2*)res)[i11] = val / ((System.Numerics.Vector2*)a)[i11];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				((Halfling.Geometry.Vector2*)((byte*)res + (nint)num7 * (nint)sizeof(Halfling.Geometry.Vector2)))->X = ((Halfling.Geometry.Vector2*)((byte*)a + (nint)num7 * (nint)sizeof(Halfling.Geometry.Vector2)))->X % val.X;
				((Halfling.Geometry.Vector2*)((byte*)res + (nint)num7 * (nint)sizeof(Halfling.Geometry.Vector2)))->Y = ((Halfling.Geometry.Vector2*)((byte*)a + (nint)num7 * (nint)sizeof(Halfling.Geometry.Vector2)))->Y % val.Y;
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int num4 = 0; num4 < count; num4++)
			{
				((Halfling.Geometry.Vector2*)((byte*)res + (nint)num4 * (nint)sizeof(Halfling.Geometry.Vector2)))->X = val.X % ((Halfling.Geometry.Vector2*)((byte*)a + (nint)num4 * (nint)sizeof(Halfling.Geometry.Vector2)))->X;
				((Halfling.Geometry.Vector2*)((byte*)res + (nint)num4 * (nint)sizeof(Halfling.Geometry.Vector2)))->Y = val.Y % ((Halfling.Geometry.Vector2*)((byte*)a + (nint)num4 * (nint)sizeof(Halfling.Geometry.Vector2)))->Y;
			}
			break;
		}
		case Operator.Min:
		{
			for (int n = 0; n < halfCount; n++)
			{
				res[n] = System.Numerics.Vector4.Min(a[n], b);
			}
			if (halfCount * 2 < count)
			{
				int i6 = count - 1;
				((System.Numerics.Vector2*)res)[i6] = System.Numerics.Vector2.Min(((System.Numerics.Vector2*)a)[i6], val);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < halfCount; i++)
			{
				res[i] = System.Numerics.Vector4.Max(a[i], b);
			}
			if (halfCount * 2 < count)
			{
				int i2 = count - 1;
				((System.Numerics.Vector2*)res)[i2] = System.Numerics.Vector2.Max(((System.Numerics.Vector2*)a)[i2], val);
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
		System.Numerics.Vector3* res = (System.Numerics.Vector3*)state.GetParticleData(ResultOut, ParticleDataType.Vector3) + startIndex;
		FlexValue value = Value;
		System.Numerics.Vector3 b = value.Vector3Value;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = a[num8] + b;
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				System.Numerics.Vector3 bDt2 = b * udt2;
				for (int num3 = 0; num3 < count; num3++)
				{
					res[num3] = a[num3] + bDt2;
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = a[num4] + b * dt[num4];
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = a[num] - b;
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				System.Numerics.Vector3 bDt = b * udt;
				for (int l = 0; l < count; l++)
				{
					res[l] = a[l] - bDt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = a[m] - b * dt[m];
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b - a[j];
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num6 = 0; num6 < count; num6++)
			{
				res[num6] = a[num6] * b;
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
					aa3.X *= Mathx.Pow(Value.Vector3Value.X, udt3);
					aa3.Y *= Mathx.Pow(Value.Vector3Value.Y, udt3);
					aa3.Z *= Mathx.Pow(Value.Vector3Value.Z, udt3);
					res[num9] = aa3;
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					System.Numerics.Vector3 aa4 = a[num10];
					float idt = dt[num10];
					aa4.X *= Mathx.Pow(Value.Vector3Value.X, idt);
					aa4.Y *= Mathx.Pow(Value.Vector3Value.Y, idt);
					aa4.Z *= Mathx.Pow(Value.Vector3Value.Z, idt);
					res[num10] = aa4;
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = a[num7] / b;
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num5 = 0; num5 < count; num5++)
			{
				res[num5] = b / a[num5];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num2 = 0; num2 < count; num2++)
			{
				System.Numerics.Vector3 aa2 = a[num2];
				aa2.X %= Value.Vector3Value.X;
				aa2.Y %= Value.Vector3Value.Y;
				aa2.Z %= Value.Vector3Value.Z;
				res[num2] = aa2;
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				System.Numerics.Vector3 aa = a[n];
				aa.X = Value.Vector3Value.X % aa.X;
				aa.Y = Value.Vector3Value.Y % aa.Y;
				aa.Z = Value.Vector3Value.Z % aa.Z;
				res[n] = aa;
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = System.Numerics.Vector3.Min(a[k], b);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = System.Numerics.Vector3.Max(a[i], b);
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
		System.Numerics.Vector4* res = (System.Numerics.Vector4*)state.GetParticleData(ResultOut, ParticleDataType.Vector4) + startIndex;
		FlexValue value = Value;
		System.Numerics.Vector4 b = value.Vector4Value;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = a[num8] + b;
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				System.Numerics.Vector4 bDt2 = b * udt2;
				for (int num3 = 0; num3 < count; num3++)
				{
					res[num3] = a[num3] + bDt2;
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = a[num4] + b * dt[num4];
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = a[num] - b;
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				System.Numerics.Vector4 bDt = b * udt;
				for (int l = 0; l < count; l++)
				{
					res[l] = a[l] - bDt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = a[m] - b * dt[m];
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = b - a[j];
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num6 = 0; num6 < count; num6++)
			{
				res[num6] = a[num6] * b;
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
					aa3.X *= Mathx.Pow(Value.Vector4Value.X, udt3);
					aa3.Y *= Mathx.Pow(Value.Vector4Value.Y, udt3);
					aa3.Z *= Mathx.Pow(Value.Vector4Value.Z, udt3);
					aa3.W *= Mathx.Pow(Value.Vector4Value.W, udt3);
					res[num9] = aa3;
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					System.Numerics.Vector4 aa4 = a[num10];
					float idt = dt[num10];
					aa4.X *= Mathx.Pow(Value.Vector4Value.X, idt);
					aa4.Y *= Mathx.Pow(Value.Vector4Value.Y, idt);
					aa4.Z *= Mathx.Pow(Value.Vector4Value.Z, idt);
					aa4.W *= Mathx.Pow(Value.Vector4Value.W, idt);
					res[num10] = aa4;
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = a[num7] / b;
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num5 = 0; num5 < count; num5++)
			{
				res[num5] = b / a[num5];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num2 = 0; num2 < count; num2++)
			{
				System.Numerics.Vector4 aa2 = a[num2];
				aa2.X %= Value.Vector4Value.X;
				aa2.Y %= Value.Vector4Value.Y;
				aa2.Z %= Value.Vector4Value.Z;
				aa2.W %= Value.Vector4Value.W;
				res[num2] = aa2;
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				System.Numerics.Vector4 aa = a[n];
				aa.X = Value.Vector4Value.X % aa.X;
				aa.Y = Value.Vector4Value.Y % aa.Y;
				aa.Z = Value.Vector4Value.Z % aa.Z;
				aa.W = Value.Vector4Value.W % aa.W;
				res[n] = aa;
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = System.Numerics.Vector4.Min(a[k], b);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = System.Numerics.Vector4.Max(a[i], b);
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
		int* res = (int*)state.GetParticleData(ResultOut, ParticleDataType.Int) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num8 = 0; num8 < count; num8++)
			{
				res[num8] = a[num8] + Value.IntValue;
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				int valDt2 = (int)((float)Value.IntValue * udt2);
				for (int num3 = 0; num3 < count; num3++)
				{
					res[num3] = a[num3] + valDt2;
				}
			}
			else
			{
				for (int num4 = 0; num4 < count; num4++)
				{
					res[num4] = a[num4] + (int)((float)Value.IntValue * dt[num4]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num = 0; num < count; num++)
			{
				res[num] = a[num] - Value.IntValue;
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				int valDt = (int)((float)Value.IntValue * udt);
				for (int l = 0; l < count; l++)
				{
					res[l] = a[l] - valDt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					res[m] = a[m] - (int)((float)Value.IntValue * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				res[j] = Value.IntValue - a[j];
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num6 = 0; num6 < count; num6++)
			{
				res[num6] = a[num6] * Value.IntValue;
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
					res[num9] = (int)((float)a[num9] * Mathx.Pow(Value.IntValue, udt3));
				}
			}
			else
			{
				for (int num10 = 0; num10 < count; num10++)
				{
					res[num10] = (int)((float)a[num10] * Mathx.Pow(Value.IntValue, dt[num10]));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num7 = 0; num7 < count; num7++)
			{
				res[num7] = a[num7] / Value.IntValue;
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num5 = 0; num5 < count; num5++)
			{
				res[num5] = Value.IntValue / a[num5];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num2 = 0; num2 < count; num2++)
			{
				res[num2] = a[num2] % Value.IntValue;
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				res[n] = Value.IntValue % a[n];
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				res[k] = Mathx.Min(a[k], Value.IntValue);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				res[i] = Mathx.Max(a[i], Value.IntValue);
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
		IntVector2* res = (IntVector2*)state.GetParticleData(ResultOut, ParticleDataType.IntVector2) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num27 = 0; num27 < count; num27++)
			{
				IntVector2* num28 = res + num27;
				IntVector2* num29 = a + num27;
				FlexValue value = Value;
				*num28 = *num29 + value.IntVector2Value;
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				FlexValue value = Value;
				IntVector2 valDt2 = (IntVector2)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector2)value.IntVector2Value * udt2);
				for (int num15 = 0; num15 < count; num15++)
				{
					res[num15] = a[num15] + valDt2;
				}
			}
			else
			{
				for (int num16 = 0; num16 < count; num16++)
				{
					IntVector2* num17 = res + num16;
					IntVector2* num18 = a + num16;
					FlexValue value = Value;
					*num17 = *num18 + (IntVector2)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector2)value.IntVector2Value * dt[num16]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num9 = 0; num9 < count; num9++)
			{
				IntVector2* num10 = res + num9;
				IntVector2* num11 = a + num9;
				FlexValue value = Value;
				*num10 = *num11 - value.IntVector2Value;
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				FlexValue value = Value;
				IntVector2 valDt = (IntVector2)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector2)value.IntVector2Value * udt);
				for (int l = 0; l < count; l++)
				{
					res[l] = a[l] - valDt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					IntVector2* num6 = res + m;
					IntVector2* num7 = a + m;
					FlexValue value = Value;
					*num6 = *num7 - (IntVector2)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector2)value.IntVector2Value * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				IntVector2* num3 = res + j;
				FlexValue value = Value;
				*num3 = value.IntVector2Value - a[j];
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num21 = 0; num21 < count; num21++)
			{
				IntVector2* num22 = res + num21;
				IntVector2* num23 = a + num21;
				FlexValue value = Value;
				*num22 = *num23 * value.IntVector2Value;
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num30 = 0; num30 < count; num30++)
				{
					res[num30] = new IntVector2((int)((float)a[num30].X * Mathx.Pow(Value.IntVector2Value.X, udt3)), (int)((float)a[num30].Y * Mathx.Pow(Value.IntVector2Value.Y, udt3)));
				}
			}
			else
			{
				for (int num31 = 0; num31 < count; num31++)
				{
					float idt = dt[num31];
					res[num31] = new IntVector2((int)((float)a[num31].X * Mathx.Pow(Value.IntVector2Value.X, idt)), (int)((float)a[num31].Y * Mathx.Pow(Value.IntVector2Value.Y, idt)));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num24 = 0; num24 < count; num24++)
			{
				IntVector2* num25 = res + num24;
				IntVector2* num26 = a + num24;
				FlexValue value = Value;
				*num25 = *num26 / value.IntVector2Value;
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num19 = 0; num19 < count; num19++)
			{
				IntVector2* num20 = res + num19;
				FlexValue value = Value;
				*num20 = value.IntVector2Value / a[num19];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num12 = 0; num12 < count; num12++)
			{
				IntVector2* num13 = res + num12;
				IntVector2* num14 = a + num12;
				FlexValue value = Value;
				*num13 = *num14 % value.IntVector2Value;
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				IntVector2* num8 = res + n;
				FlexValue value = Value;
				*num8 = value.IntVector2Value % a[n];
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				IntVector2* num4 = res + k;
				IntVector2* num5 = a + k;
				FlexValue value = Value;
				*num4 = IntVector2.Min(in *num5, in value.IntVector2Value);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				IntVector2* num = res + i;
				IntVector2* num2 = a + i;
				FlexValue value = Value;
				*num = IntVector2.Max(in *num2, in value.IntVector2Value);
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
		IntVector3* res = (IntVector3*)state.GetParticleData(ResultOut, ParticleDataType.IntVector3) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num27 = 0; num27 < count; num27++)
			{
				IntVector3* num28 = res + num27;
				IntVector3* num29 = a + num27;
				FlexValue value = Value;
				*num28 = *num29 + value.IntVector3Value;
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				FlexValue value = Value;
				IntVector3 valDt2 = (IntVector3)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector3)value.IntVector3Value * udt2);
				for (int num15 = 0; num15 < count; num15++)
				{
					res[num15] = a[num15] + valDt2;
				}
			}
			else
			{
				for (int num16 = 0; num16 < count; num16++)
				{
					IntVector3* num17 = res + num16;
					IntVector3* num18 = a + num16;
					FlexValue value = Value;
					*num17 = *num18 + (IntVector3)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector3)value.IntVector3Value * dt[num16]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num9 = 0; num9 < count; num9++)
			{
				IntVector3* num10 = res + num9;
				IntVector3* num11 = a + num9;
				FlexValue value = Value;
				*num10 = *num11 - value.IntVector3Value;
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				FlexValue value = Value;
				IntVector3 valDt = (IntVector3)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector3)value.IntVector3Value * udt);
				for (int l = 0; l < count; l++)
				{
					res[l] = a[l] - valDt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					IntVector3* num6 = res + m;
					IntVector3* num7 = a + m;
					FlexValue value = Value;
					*num6 = *num7 - (IntVector3)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector3)value.IntVector3Value * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				IntVector3* num3 = res + j;
				FlexValue value = Value;
				*num3 = value.IntVector3Value - a[j];
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num21 = 0; num21 < count; num21++)
			{
				IntVector3* num22 = res + num21;
				IntVector3* num23 = a + num21;
				FlexValue value = Value;
				*num22 = *num23 * value.IntVector3Value;
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num30 = 0; num30 < count; num30++)
				{
					res[num30] = new IntVector3((int)((float)a[num30].X * Mathx.Pow(Value.IntVector3Value.X, udt3)), (int)((float)a[num30].Y * Mathx.Pow(Value.IntVector3Value.Y, udt3)), (int)((float)a[num30].Z * Mathx.Pow(Value.IntVector3Value.Z, udt3)));
				}
			}
			else
			{
				for (int num31 = 0; num31 < count; num31++)
				{
					float idt = dt[num31];
					res[num31] = new IntVector3((int)((float)a[num31].X * Mathx.Pow(Value.IntVector3Value.X, idt)), (int)((float)a[num31].Y * Mathx.Pow(Value.IntVector3Value.Y, idt)), (int)((float)a[num31].Z * Mathx.Pow(Value.IntVector3Value.Z, idt)));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num24 = 0; num24 < count; num24++)
			{
				IntVector3* num25 = res + num24;
				IntVector3* num26 = a + num24;
				FlexValue value = Value;
				*num25 = *num26 / value.IntVector3Value;
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num19 = 0; num19 < count; num19++)
			{
				IntVector3* num20 = res + num19;
				FlexValue value = Value;
				*num20 = value.IntVector3Value / a[num19];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num12 = 0; num12 < count; num12++)
			{
				IntVector3* num13 = res + num12;
				IntVector3* num14 = a + num12;
				FlexValue value = Value;
				*num13 = *num14 % value.IntVector3Value;
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				IntVector3* num8 = res + n;
				FlexValue value = Value;
				*num8 = value.IntVector3Value % a[n];
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				IntVector3* num4 = res + k;
				IntVector3* num5 = a + k;
				FlexValue value = Value;
				*num4 = IntVector3.Min(in *num5, in value.IntVector3Value);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				IntVector3* num = res + i;
				IntVector3* num2 = a + i;
				FlexValue value = Value;
				*num = IntVector3.Max(in *num2, in value.IntVector3Value);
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
		IntVector4* res = (IntVector4*)state.GetParticleData(ResultOut, ParticleDataType.IntVector4) + startIndex;
		switch (Operator)
		{
		case Operator.Add:
		{
			for (int num27 = 0; num27 < count; num27++)
			{
				IntVector4* num28 = res + num27;
				IntVector4* num29 = a + num27;
				FlexValue value = Value;
				*num28 = *num29 + value.IntVector4Value;
			}
			break;
		}
		case Operator.AddDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt2 = uniformDT.GetValueOrDefault();
				FlexValue value = Value;
				IntVector4 valDt2 = (IntVector4)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector4)value.IntVector4Value * udt2);
				for (int num15 = 0; num15 < count; num15++)
				{
					res[num15] = a[num15] + valDt2;
				}
			}
			else
			{
				for (int num16 = 0; num16 < count; num16++)
				{
					IntVector4* num17 = res + num16;
					IntVector4* num18 = a + num16;
					FlexValue value = Value;
					*num17 = *num18 + (IntVector4)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector4)value.IntVector4Value * dt[num16]);
				}
			}
			break;
		}
		case Operator.Subtract:
		{
			for (int num9 = 0; num9 < count; num9++)
			{
				IntVector4* num10 = res + num9;
				IntVector4* num11 = a + num9;
				FlexValue value = Value;
				*num10 = *num11 - value.IntVector4Value;
			}
			break;
		}
		case Operator.SubtractDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt = uniformDT.GetValueOrDefault();
				FlexValue value = Value;
				IntVector4 valDt = (IntVector4)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector4)value.IntVector4Value * udt);
				for (int l = 0; l < count; l++)
				{
					res[l] = a[l] - valDt;
				}
			}
			else
			{
				for (int m = 0; m < count; m++)
				{
					IntVector4* num6 = res + m;
					IntVector4* num7 = a + m;
					FlexValue value = Value;
					*num6 = *num7 - (IntVector4)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector4)value.IntVector4Value * dt[m]);
				}
			}
			break;
		}
		case Operator.InvSubtract:
		{
			for (int j = 0; j < count; j++)
			{
				IntVector4* num3 = res + j;
				FlexValue value = Value;
				*num3 = value.IntVector4Value - a[j];
			}
			break;
		}
		case Operator.Multiply:
		{
			for (int num21 = 0; num21 < count; num21++)
			{
				IntVector4* num22 = res + num21;
				IntVector4* num23 = a + num21;
				FlexValue value = Value;
				*num22 = *num23 * value.IntVector4Value;
			}
			break;
		}
		case Operator.MultiplyPowDt:
		{
			float? uniformDT = dt.UniformDT;
			if (uniformDT.HasValue)
			{
				float udt3 = uniformDT.GetValueOrDefault();
				for (int num30 = 0; num30 < count; num30++)
				{
					res[num30] = new IntVector4((int)((float)a[num30].X * Mathx.Pow(Value.IntVector4Value.X, udt3)), (int)((float)a[num30].Y * Mathx.Pow(Value.IntVector4Value.Y, udt3)), (int)((float)a[num30].Z * Mathx.Pow(Value.IntVector4Value.Z, udt3)), (int)((float)a[num30].W * Mathx.Pow(Value.IntVector4Value.W, udt3)));
				}
			}
			else
			{
				for (int num31 = 0; num31 < count; num31++)
				{
					float idt = dt[num31];
					res[num31] = new IntVector4((int)((float)a[num31].X * Mathx.Pow(Value.IntVector4Value.X, idt)), (int)((float)a[num31].Y * Mathx.Pow(Value.IntVector4Value.Y, idt)), (int)((float)a[num31].Z * Mathx.Pow(Value.IntVector4Value.Z, idt)), (int)((float)a[num31].W * Mathx.Pow(Value.IntVector4Value.W, idt)));
				}
			}
			break;
		}
		case Operator.Divide:
		{
			for (int num24 = 0; num24 < count; num24++)
			{
				IntVector4* num25 = res + num24;
				IntVector4* num26 = a + num24;
				FlexValue value = Value;
				*num25 = *num26 / value.IntVector4Value;
			}
			break;
		}
		case Operator.InvDivide:
		{
			for (int num19 = 0; num19 < count; num19++)
			{
				IntVector4* num20 = res + num19;
				FlexValue value = Value;
				*num20 = value.IntVector4Value / a[num19];
			}
			break;
		}
		case Operator.Modulus:
		{
			for (int num12 = 0; num12 < count; num12++)
			{
				IntVector4* num13 = res + num12;
				IntVector4* num14 = a + num12;
				FlexValue value = Value;
				*num13 = *num14 % value.IntVector4Value;
			}
			break;
		}
		case Operator.InvModulus:
		{
			for (int n = 0; n < count; n++)
			{
				IntVector4* num8 = res + n;
				FlexValue value = Value;
				*num8 = value.IntVector4Value % a[n];
			}
			break;
		}
		case Operator.Min:
		{
			for (int k = 0; k < count; k++)
			{
				IntVector4* num4 = res + k;
				IntVector4* num5 = a + k;
				FlexValue value = Value;
				*num4 = IntVector4.Min(in *num5, in value.IntVector4Value);
			}
			break;
		}
		case Operator.Max:
		{
			for (int i = 0; i < count; i++)
			{
				IntVector4* num = res + i;
				IntVector4* num2 = a + i;
				FlexValue value = Value;
				*num = IntVector4.Max(in *num2, in value.IntVector4Value);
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
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return ef.GetEditorFormFactor(GetType(), member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for this object.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new object value as edited by the user.</returns>
	object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		Value = (FlexValue)ef.OnEditorGui(gui, typeof(FlexValue), null, Value, curPath + "/Value", flags);
		ef.OnEditorGui(gui, GetType(), member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
		return this;
	}
}
