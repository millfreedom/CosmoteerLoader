namespace Halfling.Network.Rpc;

public delegate TResult RpcFunc<out TResult>(RpcInfo info);
public delegate TResult RpcFunc<in T, out TResult>(T arg, RpcInfo info);
public delegate TResult RpcFunc<in T1, in T2, out TResult>(T1 arg1, T2 arg2, RpcInfo info);
public delegate TResult RpcFunc<in T1, in T2, in T3, out TResult>(T1 arg1, T2 arg2, T3 arg3, RpcInfo info);
public delegate TResult RpcFunc<in T1, in T2, in T3, in T4, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, RpcInfo info);
public delegate TResult RpcFunc<in T1, in T2, in T3, in T4, in T5, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, RpcInfo info);
public delegate TResult RpcFunc<in T1, in T2, in T3, in T4, in T5, in T6, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, RpcInfo info);
public delegate TResult RpcFunc<in T1, in T2, in T3, in T4, in T5, in T6, in T7, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, RpcInfo info);
public delegate TResult RpcFunc<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, RpcInfo info);
public delegate TResult RpcFunc<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, RpcInfo info);
public delegate TResult RpcFunc<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, RpcInfo info);
