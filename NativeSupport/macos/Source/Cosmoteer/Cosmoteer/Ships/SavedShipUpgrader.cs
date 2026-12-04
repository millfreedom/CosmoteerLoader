using System;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Doors;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.ObjectBits;
using Halfling.ObjectText;

namespace Cosmoteer.Ships;

/// <summary>
/// Performs operations necessary for upgrading saved ship data from an old version to the latest version.
/// </summary>
internal static class SavedShipUpgrader
{
	/// <summary>
	/// Converts a legaxy ObjectText saved ship to an ObjectBits saved ship.
	/// </summary>
	public static OBNode ConvertFromObjectText(IOTNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		OBNode ret = new OBNode();
		OTListNode parts = (OTListNode)node.FindAtPath("Parts");
		OBNode retParts = ret.GetOrMakeChild("Parts");
		foreach (IOTListedNode n in parts)
		{
			OTListedGroupNode part = (OTListedGroupNode)n;
			OBNode retPart = new OBNode();
			retParts.AddChild(retPart);
			string id = App.ObjectTextSerializer.ReadFromPath<string>(part, "IDString");
			App.ObjectBitsSerializer.Write(retPart.GetOrMakeChild("IDString"), id);
			IntVector2 loc = App.ObjectTextSerializer.ReadFromPath<IntVector2>(part, "Location");
			App.ObjectBitsSerializer.Write(retPart.GetOrMakeChild("Location"), loc);
			if (App.ObjectTextSerializer.TryReadFromPath<int>(part, "Rotation", out var rot))
			{
				App.ObjectBitsSerializer.Write(retPart.GetOrMakeChild("Rotation"), rot);
			}
		}
		if (node.ExistsAtPath("Doors"))
		{
			OTListNode doors = (OTListNode)node.FindAtPath("Doors");
			OBNode retDoors = ret.GetOrMakeChild("Doors");
			foreach (IOTListedNode n2 in doors)
			{
				OTListedGroupNode door = (OTListedGroupNode)n2;
				OBNode retDoor = new OBNode();
				retDoors.AddChild(retDoor);
				if (door.ExistsAtPath("IDString"))
				{
					string id2 = App.ObjectTextSerializer.ReadFromPath<string>(door, "IDString");
					App.ObjectBitsSerializer.Write(retDoor.GetOrMakeChild("IDString"), id2);
				}
				IntVector2 cell = App.ObjectTextSerializer.ReadFromPath<IntVector2>(door, "Cell");
				App.ObjectBitsSerializer.Write(retDoor.GetOrMakeChild("Cell"), cell);
				DoorOrientation orient = App.ObjectTextSerializer.ReadFromPath<DoorOrientation>(door, "Orientation");
				App.ObjectBitsSerializer.Write(retDoor.GetOrMakeChild("Orientation"), orient);
			}
		}
		if (node.ExistsAtPath("RoofBaseColor"))
		{
			Color roofBaseColor = App.ObjectTextSerializer.ReadFromPath<Color>(node, "RoofBaseColor");
			App.ObjectBitsSerializer.Write(ret.GetOrMakeChild("RoofBaseColor"), roofBaseColor);
		}
		if (node.ExistsAtPath("RoofBaseTexture"))
		{
			string roofBaseTexture = App.ObjectTextSerializer.ReadFromPath<string>(node, "RoofBaseTexture");
			App.ObjectBitsSerializer.Write(ret.GetOrMakeChild("RoofBaseTexture"), roofBaseTexture);
		}
		if (node.ExistsAtPath("RoofDecalColor1"))
		{
			Color roofDecalColor1 = App.ObjectTextSerializer.ReadFromPath<Color>(node, "RoofDecalColor1");
			App.ObjectBitsSerializer.Write(ret.GetOrMakeChild("RoofDecalColor1"), roofDecalColor1);
		}
		if (node.ExistsAtPath("RoofDecalColor2"))
		{
			Color roofDecalColor2 = App.ObjectTextSerializer.ReadFromPath<Color>(node, "RoofDecalColor2");
			App.ObjectBitsSerializer.Write(ret.GetOrMakeChild("RoofDecalColor2"), roofDecalColor2);
		}
		if (node.ExistsAtPath("CrewUniformColor"))
		{
			Color crewUniformColor = App.ObjectTextSerializer.ReadFromPath<Color>(node, "CrewUniformColor");
			App.ObjectBitsSerializer.Write(ret.GetOrMakeChild("CrewUniformColor"), crewUniformColor);
		}
		string[] array = new string[2] { "Decals1", "Decals2" };
		foreach (string name in array)
		{
			if (!node.ExistsAtPath(name))
			{
				continue;
			}
			OTListNode decals = (OTListNode)node.FindAtPath(name);
			OBNode retDecals = ret.GetOrMakeChild(name);
			foreach (IOTListedNode n3 in decals)
			{
				OTListedGroupNode decal = (OTListedGroupNode)n3;
				OBNode retDecal = new OBNode();
				retDecals.AddChild(retDecal);
				string id3 = App.ObjectTextSerializer.ReadFromPath<string>(decal, "ID");
				App.ObjectBitsSerializer.Write(retDecal.GetOrMakeChild("ID"), id3);
				IntVector2 loc2 = App.ObjectTextSerializer.ReadFromPath<IntVector2>(decal, "Location");
				App.ObjectBitsSerializer.Write(retDecal.GetOrMakeChild("Location"), loc2);
				if (App.ObjectTextSerializer.TryReadFromPath<int>(decal, "Rotation", out var rot2))
				{
					App.ObjectBitsSerializer.Write(retDecal.GetOrMakeChild("Rotation"), rot2);
				}
			}
		}
		App.ObjectBitsSerializer.Write(ret.GetOrMakeChild("Version"), 1);
		return ret;
	}

	/// <summary>
	/// Upgrades the specified ObjectBits saved ship to the latest version,
	/// or throws an IncompatibleSavedShipVersionException if it cannot be upgraded.
	/// </summary>
	public static void Upgrade(OBNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		int version = App.ObjectBitsSerializer.Read<int>(node["Version"]);
		while (true)
		{
			switch (version)
			{
			case 1:
				version = UpdateDataFromVersion1(node);
				break;
			case 2:
				version = UpdateDataFromVersion2(node);
				break;
			default:
				throw new IncompatibleSavedShipVersionException();
			case 3:
				return;
			}
			App.ObjectBitsSerializer.Write(node.GetOrMakeChild("Version"), version);
		}
	}

	/// <summary>
	/// Updates the specified saved game from version 1 to version 2.
	/// </summary>
	/// <returns>The new version of the saved game data.</returns>
	private static int UpdateDataFromVersion1(OBNode node)
	{
		if (node.ContainsChild("CrewUniformColor") && !node.ContainsChild("Roles"))
		{
			OBNode colorNode = node["CrewUniformColor"];
			node.RemoveChild(colorNode);
			OBNode roles = node.GetOrMakeChild("Roles");
			OBNode role = new OBNode();
			roles.AddChild(role);
			App.ObjectBitsSerializer.WriteToPath(role, "ID", int.MinValue);
			App.ObjectBitsSerializer.WriteToPath(role, "Name", Strings.GetText("Roles/DefaultExistingShipRoleName"));
			role.AddChild("Color", colorNode);
		}
		return 2;
	}

	/// <summary>
	/// Updates the specified saved game from version 2 to version 3.
	/// </summary>
	/// <returns>The new version of the saved game data.</returns>
	private static int UpdateDataFromVersion2(OBNode node)
	{
		if (node.ContainsChild("AmmoSupplierTargets"))
		{
			OBNode n = node["AmmoSupplierTargets"];
			node.RemoveChild(n);
			node.AddChild("ResourceSupplierTargets", n);
		}
		return 3;
	}
}
