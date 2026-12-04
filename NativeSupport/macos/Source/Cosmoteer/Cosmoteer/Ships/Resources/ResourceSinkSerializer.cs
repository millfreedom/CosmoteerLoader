using System;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Resources;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Serializes and deserializes IResourceSink objects.
/// </summary>
[DefaultSerializer]
internal class ResourceSinkSerializer : IGenericSerializer, IGenericDeserializer
{
	private enum SinkType : byte
	{
		BaseResourceStorage,
		TypedResourceGridTile,
		FlexResourceGridTile,
		Airlock,
		PartConstructionSink,
		DoorConstructionSink,
		PartRepairSink,
		Null
	}

	public bool CanWrite(Type type)
	{
		return type == typeof(IResourceSink);
	}

	public void Write(GenericSerialWriter writer, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(obj is BaseResourceStorage storage))
		{
			if (!(obj is TypedResourceGrid.ResourceTile tTile))
			{
				if (!(obj is FlexResourceGrid.ResourceTile fTile))
				{
					if (!(obj is Airlock airlock))
					{
						if (obj is QueuedPartConstruction.PartConstructionSink pcs)
						{
							writer.WriteToPath("SinkType", SinkType.PartConstructionSink);
							writer.WriteToPath("Ship", pcs.Ship);
							writer.WriteToPath("Owner", pcs.Owner);
							writer.WriteToPath("ResourceType", pcs.ResourceType);
							return;
						}
						if (obj is QueuedDoorConstruction.DoorConstructionSink dcs)
						{
							writer.WriteToPath("SinkType", SinkType.DoorConstructionSink);
							writer.WriteToPath("Ship", dcs.Ship);
							writer.WriteToPath("Owner", dcs.Owner);
							writer.WriteToPath("ResourceType", dcs.ResourceType);
							return;
						}
						if (obj is QueuedPartRepair.PartRepairSink prs)
						{
							writer.WriteToPath("SinkType", SinkType.PartRepairSink);
							writer.WriteToPath("Ship", prs.Ship);
							writer.WriteToPath("Owner", prs.Owner);
							writer.WriteToPath("ResourceType", prs.ResourceType);
							return;
						}
						if (obj != null)
						{
							throw new NotSupportedException($"Cannot serialize IResourceSink type {obj.GetType()}.");
						}
					}
					else if (airlock.Part != null)
					{
						writer.WriteToPath("SinkType", SinkType.Airlock);
						if (airlock.Ship != null)
						{
							writer.WriteToPath("Ship", airlock.Ship);
						}
						writer.WriteToPath("Part", airlock.Part);
						writer.WriteToPath("ComponentID", airlock.Rules.ID);
						return;
					}
				}
				else if (fTile.Grid.Part != null)
				{
					writer.WriteToPath("SinkType", SinkType.FlexResourceGridTile);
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
				writer.WriteToPath("SinkType", SinkType.TypedResourceGridTile);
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
			writer.WriteToPath("SinkType", SinkType.BaseResourceStorage);
			if (storage.Ship != null)
			{
				writer.WriteToPath("Ship", storage.Ship);
			}
			writer.WriteToPath("Part", storage.Part);
			writer.WriteToPath("ComponentID", storage.Rules.ID);
			return;
		}
		writer.WriteToPath("SinkType", SinkType.Null);
	}

	public bool CanRead(Type type)
	{
		return type == typeof(IResourceSink);
	}

	public object? Read(GenericSerialReader reader, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Ship value;
		switch (reader.ReadFromPath<SinkType>("SinkType"))
		{
		case SinkType.BaseResourceStorage:
		{
			reader.TryReadFromPath<Ship>("Ship", out value);
			Part part4 = reader.ReadFromPath<Part>("Part");
			ID<PartComponentRules> id4 = reader.ReadFromPath<ID<PartComponentRules>>("ComponentID");
			return GetComponentOrNull<BaseResourceStorage>(part4, id4);
		}
		case SinkType.TypedResourceGridTile:
		{
			reader.TryReadFromPath<Ship>("Ship", out value);
			Part part3 = reader.ReadFromPath<Part>("Part");
			ID<PartComponentRules> id3 = reader.ReadFromPath<ID<PartComponentRules>>("ComponentID");
			IntVector2 cell2 = reader.ReadFromPath<IntVector2>("Cell");
			TypedResourceGrid trg = GetComponentOrNull<TypedResourceGrid>(part3, id3);
			if (trg == null || cell2.X < 0 || cell2.Y < 0 || cell2.X >= trg.GridWidth || cell2.Y >= trg.GridHeight)
			{
				return null;
			}
			return trg[cell2];
		}
		case SinkType.FlexResourceGridTile:
		{
			reader.TryReadFromPath<Ship>("Ship", out value);
			Part part2 = reader.ReadFromPath<Part>("Part");
			ID<PartComponentRules> id2 = reader.ReadFromPath<ID<PartComponentRules>>("ComponentID");
			IntVector2 cell = reader.ReadFromPath<IntVector2>("Cell");
			FlexResourceGrid frg = GetComponentOrNull<FlexResourceGrid>(part2, id2);
			if (frg == null || cell.X < 0 || cell.Y < 0 || cell.X >= frg.GridWidth || cell.Y >= frg.GridHeight)
			{
				return null;
			}
			return frg[cell];
		}
		case SinkType.Airlock:
		{
			reader.TryReadFromPath<Ship>("Ship", out value);
			Part part = reader.ReadFromPath<Part>("Part");
			ID<PartComponentRules> id = reader.ReadFromPath<ID<PartComponentRules>>("ComponentID");
			return GetComponentOrNull<Airlock>(part, id);
		}
		case SinkType.PartConstructionSink:
		{
			Ship ship3 = reader.ReadFromPath<Ship>("Ship");
			using (SerialState.BeginOperation())
			{
				SerialState.CurrentOperation.SetCustomObject(ship3);
				QueuedPartConstruction qpc2 = reader.ReadFromPath<QueuedPartConstruction>("Owner");
				ID<ResourceRules> resourceType3 = reader.ReadFromPath<ID<ResourceRules>>("ResourceType");
				return qpc2?.GetConstructionSink(resourceType3);
			}
		}
		case SinkType.DoorConstructionSink:
		{
			Ship ship2 = reader.ReadFromPath<Ship>("Ship");
			using (SerialState.BeginOperation())
			{
				SerialState.CurrentOperation.SetCustomObject(ship2);
				QueuedDoorConstruction qdc = reader.ReadFromPath<QueuedDoorConstruction>("Owner");
				ID<ResourceRules> resourceType2 = reader.ReadFromPath<ID<ResourceRules>>("ResourceType");
				return qdc?.GetConstructionSink(resourceType2);
			}
		}
		case SinkType.PartRepairSink:
		{
			Ship ship = reader.ReadFromPath<Ship>("Ship");
			using (SerialState.BeginOperation())
			{
				SerialState.CurrentOperation.SetCustomObject(ship);
				QueuedPartRepair qpc = reader.ReadFromPath<QueuedPartRepair>("Owner");
				ID<ResourceRules> resourceType = reader.ReadFromPath<ID<ResourceRules>>("ResourceType");
				return qpc?.GetRepairSink(resourceType);
			}
		}
		case SinkType.Null:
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
