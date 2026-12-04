namespace Halfling.Network.Rpc;

public delegate void RpcAction(RpcInfo info);
public delegate void RpcAction<in T>(T arg, RpcInfo info);
public delegate void RpcAction<in T1, in T2>(T1 arg1, T2 arg2, RpcInfo info);
public delegate void RpcAction<in T1, in T2, in T3>(T1 arg1, T2 arg2, T3 arg3, RpcInfo info);
public delegate void RpcAction<in T1, in T2, in T3, in T4>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, RpcInfo info);
public delegate void RpcAction<in T1, in T2, in T3, in T4, in T5>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, RpcInfo info);
public delegate void RpcAction<in T1, in T2, in T3, in T4, in T5, in T6>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, RpcInfo info);
public delegate void RpcAction<in T1, in T2, in T3, in T4, in T5, in T6, in T7>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, RpcInfo info);
public delegate void RpcAction<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, RpcInfo info);
public delegate void RpcAction<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, RpcInfo info);
public delegate void RpcAction<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, RpcInfo info);
