using System;
using System.Reflection;
using Cosmoteer.Bullets;
using Cosmoteer.Crew;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation;

/// <summary>
/// Serializes and deserializes ITarget objects.
/// </summary>
[DefaultSerializer]
internal class TargetSerializer : IGenericSerializer, IGenericDeserializer
{
	private enum TargetType : byte
	{
		Ship,
		Part,
		Bullet,
		None,
		ShipRelativeTarget,
		SpaceCrew,
		SalvageJob,
		CollectNuggetTarget,
		MoveCrewTarget
	}

	public bool CanWrite(Type type)
	{
		return type == typeof(ITarget);
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(obj is Ship ship))
		{
			if (!(obj is Part part))
			{
				if (!(obj is Bullet bullet))
				{
					if (!(obj is SpaceCrew sc))
					{
						if (!(obj is SalvageJob sj))
						{
							if (!(obj is CollectNuggetTarget cnt))
							{
								if (!(obj is MoveCrewTarget mct))
								{
									if (obj != null)
									{
										throw new NotSupportedException($"Cannot serialize ITarget type {obj.GetType()}.");
									}
									writer.WriteToPath("TargetType", TargetType.None);
								}
								else
								{
									writer.WriteToPath("TargetType", TargetType.MoveCrewTarget);
									writer.WriteToPath("Target", mct, typeof(MoveCrewTarget));
								}
							}
							else
							{
								writer.WriteToPath("TargetType", TargetType.CollectNuggetTarget);
								writer.WriteToPath("Target", cnt, typeof(CollectNuggetTarget));
							}
						}
						else
						{
							writer.WriteToPath("TargetType", TargetType.SalvageJob);
							writer.WriteToPath("Target", sj, typeof(SalvageJob));
						}
					}
					else
					{
						writer.WriteToPath("TargetType", TargetType.SpaceCrew);
						writer.WriteToPath("Target", sc.Soul, typeof(CrewSoul));
					}
				}
				else if (bullet.IsMarkedForDestruction)
				{
					writer.WriteToPath("TargetType", TargetType.None);
				}
				else
				{
					writer.WriteToPath("TargetType", TargetType.Bullet);
					writer.WriteToPath("Target", bullet, typeof(Bullet));
				}
			}
			else
			{
				writer.WriteToPath("TargetType", TargetType.Part);
				writer.WriteToPath("Target", part, typeof(Part));
			}
		}
		else
		{
			writer.WriteToPath("TargetType", TargetType.Ship);
			writer.WriteToPath("Target", ship, typeof(Ship));
		}
	}

	public bool CanRead(Type type)
	{
		return type == typeof(ITarget);
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (reader.TryReadFromPath<TargetType>("TargetType", out var tt))
		{
			switch (tt)
			{
			case TargetType.Ship:
				return reader.ReadFromPath<Ship>("Target");
			case TargetType.Part:
				return reader.ReadFromPath<Part>("Target");
			case TargetType.Bullet:
				return reader.ReadFromPath<Bullet>("Target");
			case TargetType.SpaceCrew:
				return reader.ReadFromPath<CrewSoul>("Target").Form as SpaceCrew;
			case TargetType.SalvageJob:
				return reader.ReadFromPath<SalvageJob>("Target");
			case TargetType.CollectNuggetTarget:
				return reader.ReadFromPath<CollectNuggetTarget>("Target");
			case TargetType.MoveCrewTarget:
				return reader.ReadFromPath<MoveCrewTarget>("Target");
			case TargetType.None:
			case TargetType.ShipRelativeTarget:
				return null;
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
		return reader.Read<Part>();
	}
}
