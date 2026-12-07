#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Reflection.Emit;
using Halfling.Logging;
using Halfling.Network;
using HarmonyLib;

namespace Halfling.Platforms;

internal static partial class MacCorePatches
{
    private static void InstallNetworking(Harmony harmony)
    {
        var messenger = typeof(NetworkMessenger);
        Type wrapper = typeof(Func<IVirtualSocket, IVirtualSocket>);
        Patch(harmony, Method(messenger, nameof(NetworkMessenger.InitializeNetworking), typeof(int), typeof(int), typeof(int), wrapper, wrapper, typeof(bool)),
            transpiler: nameof(SkipDuplicateBroadcastListener));
    }

    private static IEnumerable<CodeInstruction> SkipDuplicateBroadcastListener(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        ConstructorInfo udp = Constructor(typeof(UdpClient));
        int bind = code.FindIndex(instruction => instruction.opcode == OpCodes.Newobj && Equals(instruction.operand, udp));
        if (bind < 2 || code[bind - 2].opcode != OpCodes.Ldarg_3 ||
            (code[bind - 1].opcode != OpCodes.Brfalse_S && code[bind - 1].opcode != OpCodes.Brfalse))
            throw new InvalidOperationException("Could not find the LAN broadcast socket guard.");

        InsertBefore(code, code[bind - 1], [new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Call, HookMethod(nameof(NeedsBroadcastListener)))]);

        CodeInstruction[] openSocket = code.Where(instruction => instruction.operand is MethodInfo method &&
            method.Name.StartsWith("<InitializeNetworking>g___CreateUdpClient|", StringComparison.Ordinal)).ToArray();
        if (openSocket.Length != 2)
            throw new InvalidOperationException("Could not find the IPv4 and IPv6 listener setup calls.");

        foreach (CodeInstruction open in openSocket)
        {
            CodeInstruction argument = code[code.IndexOf(open) - 1];
            if (argument.opcode != OpCodes.Ldloca && argument.opcode != OpCodes.Ldloca_S)
                throw new InvalidOperationException("Could not find the original socket closure.");
            argument.opcode = OpCodes.Ldarg_2;
            argument.operand = null;
            InsertBefore(code, open, [new CodeInstruction(OpCodes.Ldarg_S, (byte)6)]);
            open.operand = HookMethod(nameof(OpenLocalUdpClient));
        }

        return code;
    }

    private static bool NeedsBroadcastListener(int port, NetworkMessenger messenger) => port != 0 && port != messenger.IPV4Port;

    private static UdpClient? OpenLocalUdpClient(AddressFamily family, int port, bool throwOnBindError)
    {
        UdpClient? socket = null;
        try
        {
            socket = new UdpClient(family);
            IPAddress address = family == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any;
            socket.Client.Bind(new IPEndPoint(address, port));
            return socket;
        }
        catch (Exception error)
        {
            socket?.Dispose();
            if (throwOnBindError)
                throw;
            Logger.Log(error.ToString());
            return null;
        }
    }
}
