using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Cosmoteer.Data;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Stores the lists of media effect buckets.
/// </summary>
internal class MediaEffectBucketsRules
{
	private readonly Dictionary<ID<MediaEffectBucketsRules>, int> _buckets = new Dictionary<ID<MediaEffectBucketsRules>, int>();

	/// <summary>
	/// Gets a list of all effect buckets in the order in which they are rendered.
	/// </summary>
	public ReadOnlyCollection<ID<MediaEffectBucketsRules>> BucketsInOrder { get; }

	/// <summary>
	/// Gets a list of all effect bucket names in the order in which they are rendered.
	/// </summary>
	public ReadOnlyCollection<string> BucketNamesInOrder { get; }

	/// <summary>
	/// Reads the MediaEffectBucketsRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public MediaEffectBucketsRules(GenericSerialReader reader)
	{
		List<ID<MediaEffectBucketsRules>> bucketsInOrder = new List<ID<MediaEffectBucketsRules>>();
		BucketsInOrder = bucketsInOrder.AsReadOnly();
		List<string> bucketNamesInOrder = new List<string>();
		BucketNamesInOrder = bucketNamesInOrder.AsReadOnly();
		if (reader.TryReadFromPath<List<ID<MediaEffectBucketsRules>>>("LowerBuckets", out var lowerBuckets))
		{
			for (int i = 0; i < lowerBuckets.Count; i++)
			{
				int bucket = i + -1000;
				if (bucket > -1)
				{
					throw new DeserializeException("Too many LowerBuckets buckets!");
				}
				ID<MediaEffectBucketsRules> id = lowerBuckets[i];
				if (!_buckets.TryAdd(id, bucket))
				{
					throw new DeserializeException($"Effect bucket {id} is already defined.");
				}
				bucketsInOrder.Add(id);
				bucketNamesInOrder.Add(id.ToString());
			}
		}
		if (reader.TryReadFromPath<List<ID<MediaEffectBucketsRules>>>("InteriorSurfaceBuckets", out var interiorSurfaceBuckets))
		{
			for (int j = 0; j < interiorSurfaceBuckets.Count; j++)
			{
				int bucket2 = j + 1;
				if (bucket2 > 97)
				{
					throw new DeserializeException("Too many InteriorSurfaceBuckets buckets!");
				}
				ID<MediaEffectBucketsRules> id2 = interiorSurfaceBuckets[j];
				if (!_buckets.TryAdd(id2, bucket2))
				{
					throw new DeserializeException($"Effect bucket {id2} is already defined.");
				}
				bucketsInOrder.Add(id2);
				bucketNamesInOrder.Add(id2.ToString());
			}
		}
		if (reader.TryReadFromPath<List<ID<MediaEffectBucketsRules>>>("MiddleBuckets", out var middleBuckets))
		{
			for (int k = 0; k < middleBuckets.Count; k++)
			{
				int bucket3 = k + 100;
				if (bucket3 > 1099)
				{
					throw new DeserializeException("Too many MiddleBuckets buckets!");
				}
				ID<MediaEffectBucketsRules> id3 = middleBuckets[k];
				if (!_buckets.TryAdd(id3, bucket3))
				{
					throw new DeserializeException($"Effect bucket {id3} is already defined.");
				}
				bucketsInOrder.Add(id3);
				bucketNamesInOrder.Add(id3.ToString());
			}
		}
		if (reader.TryReadFromPath<List<ID<MediaEffectBucketsRules>>>("SurfaceBuckets", out var surfaceBuckets))
		{
			for (int l = 0; l < surfaceBuckets.Count; l++)
			{
				int bucket4 = l + 2000;
				if (bucket4 > 2999)
				{
					throw new DeserializeException("Too many SurfaceBuckets buckets!");
				}
				ID<MediaEffectBucketsRules> id4 = surfaceBuckets[l];
				if (!_buckets.TryAdd(id4, bucket4))
				{
					throw new DeserializeException($"Effect bucket {id4} is already defined.");
				}
				bucketsInOrder.Add(id4);
				bucketNamesInOrder.Add(id4.ToString());
			}
		}
		if (!reader.TryReadFromPath<List<ID<MediaEffectBucketsRules>>>("UpperBuckets", out var upperBuckets))
		{
			return;
		}
		for (int m = 0; m < upperBuckets.Count; m++)
		{
			int bucket5 = m + 4000;
			if (bucket5 > 4999)
			{
				throw new DeserializeException("Too many UpperBuckets buckets!");
			}
			ID<MediaEffectBucketsRules> id5 = upperBuckets[m];
			if (!_buckets.TryAdd(id5, bucket5))
			{
				throw new DeserializeException($"Effect bucket {id5} is already defined.");
			}
			bucketsInOrder.Add(id5);
			bucketNamesInOrder.Add(id5.ToString());
		}
	}

	/// <summary>
	/// Returns the render bucket to use for the specified effect bucket ID.
	/// </summary>
	public int GetBucket(ID<MediaEffectBucketsRules> bucketID)
	{
		if (_buckets.TryGetValue(bucketID, out var bucket))
		{
			return bucket;
		}
		throw new InvalidOperationException($"Unknown effect bucket {bucketID}.");
	}
}
