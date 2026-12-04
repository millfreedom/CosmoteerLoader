using System;
using System.Reflection;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Serializes and deserializes IResourceSource objects.
/// </summary>
[DefaultSerializer]
internal class ResourceSourceSerializer : IGenericSerializer, IGenericDeserializer
{
	private enum SourceType : byte
	{
		BaseResourceStorage,
		TypedResourceGridTile,
		FlexResourceGridTile,
		Nugget,
		CrewSoul,
		Null
	}

	public bool CanWrite(Type type)
	{
		return type == typeof(IResourceSource);
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(obj is BaseResourceStorage storage))
		{
			if (!(obj is TypedResourceGrid.ResourceTile tTile))
			{
				if (!(obj is FlexResourceGrid.ResourceTile fTile))
				{
					if (obj is Nugget nugget)
					{
						writer.WriteToPath("SourceType", SourceType.Nugget);
						writer.WriteToPath("Nugget", nugget);
						return;
					}
					if (obj is CrewSoul soul)
					{
						writer.WriteToPath("SourceType", SourceType.CrewSoul);
						writer.WriteToPath("CrewSoul", soul);
						return;
					}
					if (obj != null)
					{
						throw new NotSupportedException($"Cannot serialize IResourceSource type {obj.GetType()}.");
					}
				}
				else if (fTile.Grid.Part != null)
				{
					writer.WriteToPath("SourceType", SourceType.FlexResourceGridTile);
					if (fTile.Grid.Ship != null)
					{
						writer.WriteToPath("Ship", fTile.Grid.Ship);
					}
					writer.WriteToPath("Part", fTile.Grid.Part);
					writer.WriteToPath("ComponentID", fTile.Grid.Rules.ID);
					writer.WriteToPath("Cell", fTile.GridCell);
					return;
				}
			}
			else if (tTile.Grid.Part != null)
			{
				writer.WriteToPath("SourceType", SourceType.TypedResourceGridTile);
				if (tTile.Grid.Ship != null)
				{
					writer.WriteToPath("Ship", tTile.Grid.Ship);
				}
				writer.WriteToPath("Part", tTile.Grid.Part);
				writer.WriteToPath("ComponentID", tTile.Grid.Rules.ID);
				writer.WriteToPath("Cell", tTile.GridCell);
				return;
			}
		}
		else if (storage.Part != null)
		{
			writer.WriteToPath("SourceType", SourceType.BaseResourceStorage);
			if (storage.Ship != null)
			{
				writer.WriteToPath("Ship", storage.Ship);
			}
			writer.WriteToPath("Part", storage.Part);
			writer.WriteToPath("ComponentID", storage.Rules.ID);
			return;
		}
		writer.WriteToPath("SourceType", SourceType.Null);
	}

	public bool CanRead(Type type)
	{
		return type == typeof(IResourceSource);
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Ship value;
		switch (reader.ReadFromPath<SourceType>("SourceType"))
		{
		case SourceType.BaseResourceStorage:
		{
			reader.TryReadFromPath<Ship>("Ship", out value);
			Part part3 = reader.ReadFromPath<Part>("Part");
			ID<PartComponentRules> id3 = reader.ReadFromPath<ID<PartComponentRules>>("ComponentID");
			return GetComponentOrNull<BaseResourceStorage>(part3, id3);
		}
		case SourceType.TypedResourceGridTile:
		{
			reader.TryReadFromPath<Ship>("Ship", out value);
			Part part2 = reader.ReadFromPath<Part>("Part");
			ID<PartComponentRules> id2 = reader.ReadFromPath<ID<PartComponentRules>>("ComponentID");
			IntVector2 cell2 = reader.ReadFromPath<IntVector2>("Cell");
			TypedResourceGrid trg = GetComponentOrNull<TypedResourceGrid>(part2, id2);
			if (trg == null || cell2.X < 0 || cell2.Y < 0 || cell2.X >= trg.GridWidth || cell2.Y >= trg.GridHeight)
			{
				return null;
			}
			return trg[cell2];
		}
		case SourceType.FlexResourceGridTile:
		{
			reader.TryReadFromPath<Ship>("Ship", out value);
			Part part = reader.ReadFromPath<Part>("Part");
			ID<PartComponentRules> id = reader.ReadFromPath<ID<PartComponentRules>>("ComponentID");
			IntVector2 cell = reader.ReadFromPath<IntVector2>("Cell");
			FlexResourceGrid frg = GetComponentOrNull<FlexResourceGrid>(part, id);
			if (frg == null || cell.X < 0 || cell.Y < 0 || cell.X >= frg.GridWidth || cell.Y >= frg.GridHeight)
			{
				return null;
			}
			return frg[cell];
		}
		case SourceType.Nugget:
			return reader.ReadFromPath<Nugget>("Nugget");
		case SourceType.CrewSoul:
			return reader.ReadFromPath<CrewSoul>("CrewSoul");
		case SourceType.Null:
			return null;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	private static T? GetComponentOrNull<T>(Part? part, ID<PartComponentRules> id) where T : class
	{
		if (part == null || !part.TryGetComponent<T>(id, out T component))
		{
			return null;
		}
		return component;
	}
}
