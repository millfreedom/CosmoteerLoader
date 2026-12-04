using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Resources;

namespace HalflingCore.Properties;

internal sealed class InstalledResourceManager : ResourceManager
{
	private const string ResourceName = "HalflingCore.Properties.Resources.resources";
	private static readonly Lazy<Dictionary<string, byte[]>> Assets = new(ReadAssets);

	public override object? GetObject(string name, CultureInfo? culture) => Assets.Value.GetValueOrDefault(name);

	private static Dictionary<string, byte[]> ReadAssets()
	{
		string? installation = Environment.GetEnvironmentVariable("COSMOTEER_LOADER_GAME_INSTALLATION");
		if (string.IsNullOrEmpty(installation))
			throw new InvalidOperationException("Select a Cosmoteer installation in CosmoteerLoader to load the game's built-in graphics.");

		string assemblyPath = Path.Combine(installation, "Bin", "HalflingCore.dll");
		if (!File.Exists(assemblyPath))
			assemblyPath = Path.Combine(installation, "HalflingCore.dll");
		if (!File.Exists(assemblyPath))
			throw new FileNotFoundException("The selected Cosmoteer installation must contain its original HalflingCore.dll.", assemblyPath);

		using var pe = new PEReader(File.OpenRead(assemblyPath));
		var resources = pe.PEHeaders.CorHeader?.ResourcesDirectory
			?? throw new BadImageFormatException("The installed HalflingCore.dll has no managed resource directory.");
		var metadata = pe.GetMetadataReader();
		foreach (var handle in metadata.ManifestResources)
		{
			var resource = metadata.GetManifestResource(handle);
			if (!resource.Implementation.IsNil || !metadata.StringComparer.Equals(resource.Name, ResourceName))
				continue;

			var section = pe.GetSectionData(resources.RelativeVirtualAddress);
			int offset = checked((int)resource.Offset);
			var buffer = section.GetReader(offset, Math.Min(resources.Size, section.Length) - offset);
			using var stream = new MemoryStream(buffer.ReadBytes(buffer.ReadInt32()), writable: false);
			using var reader = new ResourceReader(stream);
			var assets = new Dictionary<string, byte[]>(StringComparer.Ordinal);
			var entries = reader.GetEnumerator();
			while (entries.MoveNext())
			{
				string name = (string)entries.Key;
				reader.GetResourceData(name, out string type, out byte[] data);
				if (type == "ResourceTypeCode.ByteArray" && data.Length >= sizeof(int)
					&& BinaryPrimitives.ReadInt32LittleEndian(data) == data.Length - sizeof(int))
					assets.Add(name, data[sizeof(int)..]);
			}
			return assets;
		}
		throw new MissingManifestResourceException($"The installed HalflingCore.dll does not contain {ResourceName}.");
	}
}
