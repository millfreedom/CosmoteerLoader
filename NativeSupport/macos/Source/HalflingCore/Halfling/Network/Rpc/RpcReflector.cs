using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using Halfling.Serialization.Binary;

namespace Halfling.Network.Rpc;

/// <summary>
/// Automatically generates remote procedure calls for an object based on its methods marked with RpcAttribute.
/// </summary>
public class RpcReflector
{
	/// <summary>
	/// Stores information about the RPC methods of a particular type.
	/// </summary>
	private class RpcTypeInfo
	{
		private readonly List<RpcMethodInfo> _methods = new List<RpcMethodInfo>();

		private readonly List<RpcFieldInfo> _fields = new List<RpcFieldInfo>();

		private readonly List<RpcPropertyInfo> _properties = new List<RpcPropertyInfo>();

		private readonly List<InvokerFieldInfo> _invokerFields = new List<InvokerFieldInfo>();

		private readonly List<InvokerPropertyInfo> _invokerProperties = new List<InvokerPropertyInfo>();

		public ReadOnlyCollection<RpcMethodInfo> Methods { get; }

		public ReadOnlyCollection<RpcFieldInfo> Fields { get; }

		public ReadOnlyCollection<RpcPropertyInfo> Properties { get; }

		public ReadOnlyCollection<InvokerFieldInfo> InvokerFields { get; }

		public ReadOnlyCollection<InvokerPropertyInfo> InvokerProperties { get; }

		public RpcTypeInfo(Type type)
		{
			Methods = _methods.AsReadOnly();
			Fields = _fields.AsReadOnly();
			Properties = _properties.AsReadOnly();
			InvokerFields = _invokerFields.AsReadOnly();
			InvokerProperties = _invokerProperties.AsReadOnly();
			List<Type> allTypes = new List<Type>();
			while (type != typeof(object))
			{
				allTypes.Add(type);
				type = type.BaseType;
			}
			foreach (MethodInfo mi in allTypes.SelectMany((Type t) => t.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)))
			{
				RpcAttribute rpca = mi.GetCustomAttribute<RpcAttribute>(inherit: false);
				if (rpca != null)
				{
					_methods.Add(new RpcMethodInfo(mi, rpca));
				}
			}
			foreach (FieldInfo fi in allTypes.SelectMany((Type t) => t.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)))
			{
				RpcObjectAttribute rpcoa = fi.GetCustomAttribute<RpcObjectAttribute>();
				if (rpcoa != null)
				{
					_fields.Add(new RpcFieldInfo(fi, rpcoa));
				}
				RpcInvokerAttribute rpcia = fi.GetCustomAttribute<RpcInvokerAttribute>();
				if (rpcia != null)
				{
					_invokerFields.Add(new InvokerFieldInfo(fi, rpcia));
				}
			}
			foreach (PropertyInfo pi in allTypes.SelectMany((Type t) => t.GetProperties(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)))
			{
				RpcObjectAttribute rpcoa2 = pi.GetCustomAttribute<RpcObjectAttribute>(inherit: false);
				if (rpcoa2 != null)
				{
					_properties.Add(new RpcPropertyInfo(pi, rpcoa2));
				}
				RpcInvokerAttribute rpcia2 = pi.GetCustomAttribute<RpcInvokerAttribute>(inherit: false);
				if (rpcia2 != null)
				{
					_invokerProperties.Add(new InvokerPropertyInfo(pi, rpcia2));
				}
			}
		}
	}

	/// <summary>
	/// Stores information about a particular RPC method.
	/// </summary>
	private class RpcMethodInfo
	{
		public readonly MethodInfo Method;

		public readonly RpcAttribute RpcAttribute;

		public readonly string Name;

		public readonly Type HandlerDelegateType;

		public readonly MethodInfo RegisterRpcMethod;

		/// <summary>
		/// Creates a new RpcMethodInfo.
		/// </summary>
		public RpcMethodInfo(MethodInfo method, RpcAttribute attr)
		{
			Method = method;
			RpcAttribute = attr;
			Name = attr.Alias ?? method.Name;
			HandlerDelegateType = GetHandlerDelegateType(method, out Type[] argTypes);
			RegisterRpcMethod = typeof(RpcManager).GetGenericMethod("RegisterRpc", BindingFlags.Instance | BindingFlags.Public, argTypes, new Type[5]
			{
				HandlerDelegateType,
				typeof(string),
				typeof(TransmitMode),
				typeof(byte),
				typeof(RpcAccessibility)
			});
		}

		/// <summary>
		/// Returns the delegate type for the specified handler method.
		/// </summary>
		private static Type GetHandlerDelegateType(MethodInfo method, out Type[] genericArgTypes)
		{
			Type returnType = method.ReturnType;
			ParameterInfo[] parameters = method.GetParameters();
			bool hasRpcInfo = parameters.Length != 0 && parameters[^1].ParameterType == typeof(RpcInfo);
			int argCount = (hasRpcInfo ? (parameters.Length - 1) : parameters.Length);
			Type[] argTypes = new Type[argCount];
			for (int i = 0; i < argCount; i++)
			{
				argTypes[i] = parameters[i].ParameterType;
			}
			if (hasRpcInfo)
			{
				if (returnType == typeof(void))
				{
					return GetRpcActionDelegateType(argTypes, out genericArgTypes);
				}
				return GetRpcFuncDelegateType(argTypes, returnType, out genericArgTypes);
			}
			if (returnType == typeof(void))
			{
				return GetActionDelegateType(argTypes, out genericArgTypes);
			}
			return GetFuncDelegateType(argTypes, returnType, out genericArgTypes);
		}

		/// <summary>
		/// Returns a fully-defined RpcAction delegate type given the specified argument types.
		/// </summary>
		private static Type GetRpcActionDelegateType(Type[] argTypes, out Type[] genericArgTypes)
		{
			genericArgTypes = argTypes;
			return argTypes.Length switch
			{
				0 => typeof(RpcAction), 
				1 => typeof(RpcAction<>).MakeGenericType(genericArgTypes), 
				2 => typeof(RpcAction<, >).MakeGenericType(genericArgTypes), 
				3 => typeof(RpcAction<, , >).MakeGenericType(genericArgTypes), 
				4 => typeof(RpcAction<, , , >).MakeGenericType(genericArgTypes), 
				5 => typeof(RpcAction<, , , , >).MakeGenericType(genericArgTypes), 
				6 => typeof(RpcAction<, , , , , >).MakeGenericType(genericArgTypes), 
				7 => typeof(RpcAction<, , , , , , >).MakeGenericType(genericArgTypes), 
				8 => typeof(RpcAction<, , , , , , , >).MakeGenericType(genericArgTypes), 
				9 => typeof(RpcAction<, , , , , , , , >).MakeGenericType(genericArgTypes), 
				10 => typeof(RpcAction<, , , , , , , , , >).MakeGenericType(genericArgTypes), 
				_ => throw new InvalidOperationException($"Cannot create RpcAction for method with {argTypes.Length} parameters."), 
			};
		}

		/// <summary>
		/// Returns a fully-defined RpcFunc delegate type given the specified argument types.
		/// </summary>
		private static Type GetRpcFuncDelegateType(Type[] argTypes, Type returnType, out Type[] genericArgTypes)
		{
			genericArgTypes = new Type[argTypes.Length + 1];
			argTypes.CopyTo(genericArgTypes, 0);
			genericArgTypes[argTypes.Length] = returnType;
			return argTypes.Length switch
			{
				0 => typeof(RpcFunc<>).MakeGenericType(genericArgTypes), 
				1 => typeof(RpcFunc<, >).MakeGenericType(genericArgTypes), 
				2 => typeof(RpcFunc<, , >).MakeGenericType(genericArgTypes), 
				3 => typeof(RpcFunc<, , , >).MakeGenericType(genericArgTypes), 
				4 => typeof(RpcFunc<, , , , >).MakeGenericType(genericArgTypes), 
				5 => typeof(RpcFunc<, , , , , >).MakeGenericType(genericArgTypes), 
				6 => typeof(RpcFunc<, , , , , , >).MakeGenericType(genericArgTypes), 
				7 => typeof(RpcFunc<, , , , , , , >).MakeGenericType(genericArgTypes), 
				8 => typeof(RpcFunc<, , , , , , , , >).MakeGenericType(genericArgTypes), 
				9 => typeof(RpcFunc<, , , , , , , , , >).MakeGenericType(genericArgTypes), 
				10 => typeof(RpcFunc<, , , , , , , , , , >).MakeGenericType(genericArgTypes), 
				_ => throw new InvalidOperationException($"Cannot create RpcFunc for method with {argTypes.Length} parameters."), 
			};
		}

		/// <summary>
		/// Returns a fully-defined Action delegate type given the specified argument types.
		/// </summary>
		private static Type GetActionDelegateType(Type[] argTypes, out Type[] genericArgTypes)
		{
			genericArgTypes = argTypes;
			return argTypes.Length switch
			{
				0 => typeof(Action), 
				1 => typeof(Action<>).MakeGenericType(genericArgTypes), 
				2 => typeof(Action<, >).MakeGenericType(genericArgTypes), 
				3 => typeof(Action<, , >).MakeGenericType(genericArgTypes), 
				4 => typeof(Action<, , , >).MakeGenericType(genericArgTypes), 
				5 => typeof(Action<, , , , >).MakeGenericType(genericArgTypes), 
				6 => typeof(Action<, , , , , >).MakeGenericType(genericArgTypes), 
				7 => typeof(Action<, , , , , , >).MakeGenericType(genericArgTypes), 
				8 => typeof(Action<, , , , , , , >).MakeGenericType(genericArgTypes), 
				9 => typeof(Action<, , , , , , , , >).MakeGenericType(genericArgTypes), 
				10 => typeof(Action<, , , , , , , , , >).MakeGenericType(genericArgTypes), 
				_ => throw new InvalidOperationException($"Cannot create Action for method with {argTypes.Length} parameters."), 
			};
		}

		/// <summary>
		/// Returns a fully-defined Func delegate type given the specified argument types.
		/// </summary>
		private static Type GetFuncDelegateType(Type[] argTypes, Type returnType, out Type[] genericArgTypes)
		{
			genericArgTypes = new Type[argTypes.Length + 1];
			argTypes.CopyTo(genericArgTypes, 0);
			genericArgTypes[argTypes.Length] = returnType;
			return argTypes.Length switch
			{
				0 => typeof(Func<>).MakeGenericType(genericArgTypes), 
				1 => typeof(Func<, >).MakeGenericType(genericArgTypes), 
				2 => typeof(Func<, , >).MakeGenericType(genericArgTypes), 
				3 => typeof(Func<, , , >).MakeGenericType(genericArgTypes), 
				4 => typeof(Func<, , , , >).MakeGenericType(genericArgTypes), 
				5 => typeof(Func<, , , , , >).MakeGenericType(genericArgTypes), 
				6 => typeof(Func<, , , , , , >).MakeGenericType(genericArgTypes), 
				7 => typeof(Func<, , , , , , , >).MakeGenericType(genericArgTypes), 
				8 => typeof(Func<, , , , , , , , >).MakeGenericType(genericArgTypes), 
				9 => typeof(Func<, , , , , , , , , >).MakeGenericType(genericArgTypes), 
				10 => typeof(Func<, , , , , , , , , , >).MakeGenericType(genericArgTypes), 
				_ => throw new InvalidOperationException($"Cannot create Func for method with {argTypes.Length} parameters."), 
			};
		}
	}

	/// <summary>
	/// Stores information about a particular RPC field.
	/// </summary>
	private class RpcFieldInfo
	{
		public readonly FieldInfo Field;

		public readonly string Prefix;

		public RpcFieldInfo(FieldInfo field, RpcObjectAttribute attr)
		{
			Field = field;
			Prefix = attr.Prefix ?? field.Name;
		}
	}

	/// <summary>
	/// Stores information about a particular RPC property.
	/// </summary>
	private class RpcPropertyInfo
	{
		public readonly PropertyInfo Property;

		public readonly string Prefix;

		public RpcPropertyInfo(PropertyInfo property, RpcObjectAttribute attr)
		{
			Property = property;
			Prefix = attr.Prefix ?? property.Name;
		}
	}

	/// <summary>
	/// Stores information about a particular invoker field.
	/// </summary>
	private class InvokerFieldInfo
	{
		public readonly FieldInfo Field;

		public readonly string RpcName;

		public InvokerFieldInfo(FieldInfo field, RpcInvokerAttribute attr)
		{
			Field = field;
			RpcName = attr.RpcName;
		}
	}

	/// <summary>
	/// Stores information about a particular invoker property.
	/// </summary>
	private class InvokerPropertyInfo
	{
		public readonly PropertyInfo Property;

		public readonly string RpcName;

		public InvokerPropertyInfo(PropertyInfo property, RpcInvokerAttribute attr)
		{
			Property = property;
			RpcName = attr.RpcName;
		}
	}

	private static readonly Dictionary<Type, RpcTypeInfo> _rpcTypeInfos = new Dictionary<Type, RpcTypeInfo>();

	/// <summary>
	/// Gets the RpcManager used to register and unregister the remote procedure calls in this ReflectiveRpcLibrary.
	/// </summary>
	public RpcManager Manager { get; }

	/// <summary>
	/// Creates a new RpcReflector.
	/// </summary>
	/// <param name="manager">The underlying RpcManager object.</param>
	public RpcReflector(RpcManager manager)
	{
		if (manager == null)
		{
			throw new ArgumentNullException("manager");
		}
		Manager = manager;
	}

	/// <summary>
	/// Creates a new RpcReflector based on the methods marked with RpcAttribute of the specified object.
	/// </summary>
	/// <param name="manager">The underlying RpcManager object.</param>
	public RpcReflector(RpcManager manager, object obj)
		: this(manager)
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		RegisterRpcsFor(obj);
	}

	/// <summary>
	/// Creates a new RpcReflector.
	/// </summary>
	/// <param name="messenger">The local Messenger object.</param>
	/// <param name="channel">
	/// The channel through which serialized remote procedure calls are sent and received.
	/// Automatic forwarding should not be enabled for the specified channel or any connected channels.
	/// Forwarding logic will be handled directly by this RpcManager.
	/// </param>
	/// <param name="serializer">The BinarySerializer used to serialze RPC arguments.</param>
	/// <param name="isServer">Whether this RpcManager should act as a server and forward RPC calls to connected clients.</param>
	/// <param name="ownerID">The Messenger ID of the "owner" of the object state, or null to assume that the owner is hte server.</param>
	/// <param name="aliasSize">The size of the alias to use when aliasing RPC message headers. Smaller values will use fewer bytes per call, but will allow for less calls to be aliased.</param>
	public RpcReflector(Messenger messenger, IChannel channel, BinarySerializer serializer, bool isServer, MessengerID? ownerID = null, AliasSize aliasSize = AliasSize.None)
		: this(new RpcManager(messenger, channel, serializer, isServer, ownerID, aliasSize))
	{
	}

	/// <summary>
	/// Creates a new ReflectiveRpcLibrary based on the methods marked with RpcAttribute of the specified object.
	/// </summary>
	/// <param name="messenger">The local Messenger object.</param>
	/// <param name="channel">
	/// The channel through which serialized remote procedure calls are sent and received.
	/// Automatic forwarding should not be enabled for the specified channel or any connected channels.
	/// Forwarding logic will be handled directly by this RpcManager.
	/// </param>
	/// <param name="serializer">The BinarySerializer used to serialze RPC arguments.</param>
	/// <param name="isServer">Whether this RpcManager should act as a server and forward RPC calls to connected clients.</param>
	/// <param name="ownerID">The Messenger ID of the "owner" of the object state, or null to assume that the owner is hte server.</param>
	/// <param name="aliasSize">The size of the alias to use when aliasing RPC message headers. Smaller values will use fewer bytes per call, but will allow for less calls to be aliased.</param>
	public RpcReflector(Messenger messenger, IChannel channel, BinarySerializer serializer, bool isServer, object obj, MessengerID? ownerID = null, AliasSize aliasSize = AliasSize.None)
		: this(new RpcManager(messenger, channel, serializer, isServer, ownerID, aliasSize), obj)
	{
	}

	/// <summary>
	/// Registers remote procedure calls for the methods of the specified object that are marked with the RpcAttribute.
	/// If the specified object implements IAfterRegisterRpcs, then its AfterRegisterRpcs method will be invoke before this method returns.
	/// </summary>
	public void RegisterRpcsFor(object obj, string? methodNamePrefix = null)
	{
		Type type = obj.GetType();
		RpcTypeInfo typeInfo = GetRpcTypeInfo(type);
		foreach (RpcMethodInfo method in typeInfo.Methods)
		{
			string rpcID = ((methodNamePrefix != null) ? (methodNamePrefix + method.Name) : method.Name);
			Delegate handler = Delegate.CreateDelegate(method.HandlerDelegateType, obj, method.Method);
			method.RegisterRpcMethod.Invoke(Manager, new object[5]
			{
				handler,
				rpcID,
				method.RpcAttribute.Mode,
				method.RpcAttribute.StreamIndex,
				method.RpcAttribute.Accessibility
			});
		}
		foreach (InvokerFieldInfo field in typeInfo.InvokerFields)
		{
			string rpcID2 = ((methodNamePrefix != null) ? (methodNamePrefix + field.RpcName) : field.RpcName);
			Delegate invoker = Manager.GetRpcInvoker(rpcID2);
			field.Field.SetValue(obj, invoker);
		}
		foreach (InvokerPropertyInfo property in typeInfo.InvokerProperties)
		{
			string rpcID3 = ((methodNamePrefix != null) ? (methodNamePrefix + property.RpcName) : property.RpcName);
			Delegate invoker2 = Manager.GetRpcInvoker(rpcID3);
			property.Property.SetValue(obj, invoker2, null);
		}
		foreach (RpcFieldInfo field2 in typeInfo.Fields)
		{
			object value = field2.Field.GetValue(obj);
			if (value == null)
			{
				throw new InvalidOperationException("The field '" + field2.Field.Name + "' was marked as RpcObject but is null.");
			}
			string prefix = ((methodNamePrefix != null) ? (methodNamePrefix + field2.Prefix + ".") : (field2.Prefix + "."));
			RegisterRpcsFor(value, prefix);
		}
		foreach (RpcPropertyInfo property2 in typeInfo.Properties)
		{
			object value2 = property2.Property.GetValue(obj);
			if (value2 == null)
			{
				throw new InvalidOperationException("The property '" + property2.Property.Name + "' was marked as RpcObject but is null.");
			}
			string prefix2 = ((methodNamePrefix != null) ? (methodNamePrefix + property2.Prefix + ".") : (property2.Prefix + "."));
			RegisterRpcsFor(value2, prefix2);
		}
		if (obj is IAfterRegisterRpcs iarr)
		{
			iarr.AfterRegisterRpcs(this);
		}
	}

	/// <summary>
	/// Returns the RpcTypeInfo object for the specified type.
	/// </summary>
	private static RpcTypeInfo GetRpcTypeInfo(Type type)
	{
		lock (_rpcTypeInfos)
		{
			if (!_rpcTypeInfos.TryGetValue(type, out RpcTypeInfo info))
			{
				_rpcTypeInfos.Add(type, info = new RpcTypeInfo(type));
			}
			return info;
		}
	}
}
