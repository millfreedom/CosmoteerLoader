using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Collections;

namespace Halfling.PortableHashing;

/// <summary>
/// Controls the production of cross-platform hashes of objects.
/// </summary>
public class PortableHasher : IPortableHasher
{
	/// <summary>
	/// Stores the hashing info for a particular type.
	/// </summary>
	private class HashingInfo
	{
		public IPortableHasher? CustomHasher;

		public bool IsSelfHashable;

		public bool CanReflectiveHash;

		public FieldInfo[] HashableFields;

		public PropertyInfo[] HashableProperties;
	}

	private const BindingFlags BINDING_FLAGS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private readonly PortableHasher? _baseHasher;

	private readonly List<IPortableHasher> _customHashers = new List<IPortableHasher>();

	private readonly Dictionary<Type, HashingInfo> _hashingInfos = new Dictionary<Type, HashingInfo>();

	private int _nondeterministicCount;

	/// <summary>
	/// Gets whether this PortableHasher is currently computing a hash code within a nondeterministic order section.
	/// </summary>
	public bool IsInNondeterministicSection => _nondeterministicCount > 0;

	/// <summary>
	/// Invoked when a specific object has been hashed.
	/// </summary>
	public event Action<object, int>? ObjectHashed;

	/// <summary>
	/// Creates a new PortableHasher with no base and automatically registers the default custom hashers.
	/// </summary>
	public PortableHasher()
		: this(registerDefaults: true)
	{
	}

	/// <summary>
	/// Creates a new PortableHasher with the specified base PortableHasher.
	/// </summary>
	public PortableHasher(PortableHasher baseHasher)
	{
		if (baseHasher == null)
		{
			throw new ArgumentNullException("baseHasher");
		}
		_baseHasher = baseHasher;
	}

	/// <summary>
	/// Creates and returns a new PortableHasher without the default custom hashers.
	/// </summary>
	public static PortableHasher MakeWithoutDefaults()
	{
		return new PortableHasher(registerDefaults: false);
	}

	/// <summary>
	/// Creates a new PortableHasher with no bse.
	/// </summary>
	/// <param name="registerDefaults">Whether to register the default custom hashers.</param>
	protected PortableHasher(bool registerDefaults)
	{
		if (!registerDefaults)
		{
			return;
		}
		foreach (IPortableHasher hasher in DefaultPortableHasherAttribute.GetDefaultPortableHashers())
		{
			RegisterCustomHasher(hasher);
		}
	}

	/// <summary>
	/// Returns whether this PortableHasher can produce a hash value for the specified type and optional member.
	/// </summary>
	public bool CanPortableHash(Type type)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		HashingInfo hi = GetHashingInfo(type);
		if (hi.CustomHasher == null && !hi.IsSelfHashable && !hi.CanReflectiveHash)
		{
			if (_baseHasher != null)
			{
				return _baseHasher.CanPortableHash(type);
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether this PortableHasher can produce a hash value for the specified type.
	/// </summary>
	bool IPortableHasher.CanPortableHash(PortableHasher hasher, Type type)
	{
		return CanPortableHash(type);
	}

	/// <summary>
	/// Returns a hash value for the specified object.
	/// </summary>
	public int GetPortableHash(object? obj, MemberInfo? member = null)
	{
		return GetPortableHash(this, obj, obj?.GetType(), member, skipCustomHasher: false, skipSelfHasher: false);
	}

	/// <summary>
	/// Returns a hash value for the specified object of the specified type.
	/// </summary>
	public int GetPortableHash(object? obj, Type type, MemberInfo? member = null)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		return GetPortableHash(this, obj, type, member, skipCustomHasher: false, skipSelfHasher: false);
	}

	/// <summary>
	/// Returns a hash value for the specified object.
	/// </summary>
	/// <param name="skipCustomHasher">If true, the custom hasher (if any) for the specified object will not be used.</param>
	/// <param name="obj">If true, the specified object will not be used to hash itself even if it is capable of doing so.</param>
	public int GetPortableHash(object? obj, bool skipCustomHasher, bool skipSelfHasher, MemberInfo? member = null)
	{
		return GetPortableHash(this, obj, obj?.GetType(), member, skipCustomHasher, skipSelfHasher);
	}

	/// <summary>
	/// Returns a hash value for the specified object.
	/// </summary>
	/// <param name="skipCustomHasher">If true, the custom hasher (if any) for the specified object will not be used.</param>
	/// <param name="obj">If true, the specified object will not be used to hash itself even if it is capable of doing so.</param>
	public int GetPortableHash(object? obj, Type type, bool skipCustomHasher, bool skipSelfHasher, MemberInfo? member = null)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		return GetPortableHash(this, obj, type, member, skipCustomHasher, skipSelfHasher);
	}

	/// <summary>
	/// Returns a hash value of the specified object that is portable across platforms.
	/// </summary>
	int IPortableHasher.GetPortableHash(PortableHasher hasher, object? obj, Type type, MemberInfo? member)
	{
		return GetPortableHash(obj, type, member);
	}

	/// <summary>
	/// Returns a hash value for the specified object by hashing its hashable fields and properties.
	/// </summary>
	public int AutoHash(object obj)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		return AutoHash(this, obj, GetHashingInfo(obj.GetType()));
	}

	/// <summary>
	/// Registers a custom hasher that will be invoked instead of the normal hashing process.
	/// </summary>
	public void RegisterCustomHasher(IPortableHasher customHasher)
	{
		if (customHasher == null)
		{
			throw new ArgumentNullException("customHasher");
		}
		_customHashers.Add(customHasher);
		foreach (Type t in _hashingInfos.Keys)
		{
			HashingInfo hi = _hashingInfos[t];
			if (hi.CustomHasher == null && customHasher.CanPortableHash(this, t))
			{
				hi.CustomHasher = customHasher;
			}
		}
	}

	/// <summary>
	/// Should be called to notify that a hash code is being computed in a non-deterministic order.
	/// </summary>
	public void StartedNondeterministicSection()
	{
		_nondeterministicCount++;
	}

	/// <summary>
	/// Should be called to notify that a hash code is finished being computed in a non-deterministic order.
	/// </summary>
	public void FinishedNondeterministicSection()
	{
		_nondeterministicCount--;
		if (_nondeterministicCount < 0)
		{
			throw new InvalidOperationException("StopNondeterministicSection() called too many times.");
		}
	}

	/// <summary>
	/// Returns a hash value for the specified object.
	/// </summary>
	private int GetPortableHash(PortableHasher h, object? obj, Type? type, MemberInfo? member, bool skipCustomHasher, bool skipSelfHasher)
	{
		if (obj == null)
		{
			return 0;
		}
		HashingInfo hi = GetHashingInfo(type);
		using (PortableHashState.EnsureStateCreated())
		{
			using IDisposable opHandle = PortableHashState.Current.TryStartOperation(obj);
			if (opHandle == null)
			{
				return 17;
			}
			if (!(obj is ValueType) && PortableHashState.Current.TryGetCachedHash(obj, out var cached))
			{
				return cached;
			}
			try
			{
				int hash;
				if (hi.CustomHasher != null && !skipCustomHasher)
				{
					hash = hi.CustomHasher.GetPortableHash(h, obj, type, member);
				}
				else if (_baseHasher != null)
				{
					hash = _baseHasher.GetPortableHash(h, obj, type, member, skipCustomHasher, skipSelfHasher);
				}
				else if (hi.IsSelfHashable && !skipSelfHasher)
				{
					hash = ((IPortableHashable)obj).GetPortableHash(h, member);
				}
				else
				{
					if (!hi.CanReflectiveHash)
					{
						throw new PortableHashException("Hashing of objects of type " + type.FullName + " is not supported.");
					}
					hash = AutoHash(h, obj, hi);
				}
				if (!(obj is ValueType))
				{
					PortableHashState.Current.CacheObjectHash(obj, hash);
				}
				ObjectHashed?.Invoke(obj, hash);
				return hash;
			}
			catch (PortableHashException)
			{
				throw;
			}
			catch (Exception innerException)
			{
				throw new PortableHashException("Hashing failed.", innerException);
			}
		}
	}

	/// <summary>
	/// Produces a hash value for the specified object by hashing its hashable fields and properties.
	/// </summary>
	private static int AutoHash(PortableHasher h, object obj, HashingInfo hi)
	{
		try
		{
			int hash = 17;
			FieldInfo[] hashableFields = hi.HashableFields;
			foreach (FieldInfo field in hashableFields)
			{
				object val = field.GetValue(obj);
				hash = hash * 23 + h.GetPortableHash(h, val, val?.GetType(), field, skipCustomHasher: false, skipSelfHasher: false);
			}
			PropertyInfo[] hashableProperties = hi.HashableProperties;
			foreach (PropertyInfo property in hashableProperties)
			{
				object val2 = property.GetValue(obj);
				hash = hash * 23 + h.GetPortableHash(h, val2, val2?.GetType(), property, skipCustomHasher: false, skipSelfHasher: false);
			}
			return hash;
		}
		catch (PortableHashException)
		{
			throw;
		}
		catch (Exception innerException)
		{
			throw new PortableHashException("Hashing failed.", innerException);
		}
	}

	/// <summary>
	/// Returns the hashing info for the specified type.
	/// </summary>
	private HashingInfo GetHashingInfo(Type type)
	{
		if (_hashingInfos.TryGetValue(type, out HashingInfo info))
		{
			return info;
		}
		ReflectivePortableHashingAttribute attr = type.GetCustomAttribute<ReflectivePortableHashingAttribute>();
		bool explicitHash = attr?.Explicit ?? false;
		HashingInfo hashingInfo = new HashingInfo();
		hashingInfo.CustomHasher = GetCustomHasher(type);
		hashingInfo.IsSelfHashable = typeof(IPortableHashable).IsAssignableFrom(type);
		HashingInfo hi = hashingInfo;
		List<FieldInfo> fields = new List<FieldInfo>();
		FieldInfo[] fields2 = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fi in fields2)
		{
			if (explicitHash)
			{
				if (Attribute.IsDefined(fi, typeof(PortableHashAttribute)))
				{
					fields.Add(fi);
				}
			}
			else if (fi.IsPublic)
			{
				fields.Add(fi);
			}
		}
		hi.HashableFields = fields.ToArray();
		List<PropertyInfo> properties = new List<PropertyInfo>();
		PropertyInfo[] properties2 = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (PropertyInfo pi in properties2)
		{
			if (!pi.CanRead)
			{
				continue;
			}
			if (explicitHash)
			{
				if (Attribute.IsDefined(pi, typeof(PortableHashAttribute)))
				{
					properties.Add(pi);
				}
			}
			else if (pi.GetMethod.IsPublic)
			{
				properties.Add(pi);
			}
		}
		hi.HashableProperties = properties.ToArray();
		hi.CanReflectiveHash = hi.HashableFields.Length != 0 || hi.HashableProperties.Length != 0 || attr != null;
		_hashingInfos.Add(type, hi);
		return hi;
	}

	/// <summary>
	/// Returns the custom hasher that can hash the specified type.
	/// </summary>
	private IPortableHasher? GetCustomHasher(Type type)
	{
		_customHashers.TryFind((IPortableHasher h) => h.CanPortableHash(this, type), out var ret);
		return ret;
	}
}
