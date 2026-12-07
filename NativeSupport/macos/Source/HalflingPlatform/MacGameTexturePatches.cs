#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Mac;
using Halfling.IO;
using Halfling.Platforms.Mac;
using Halfling.PortableHashing;
using Halfling.Serialization;
using HarmonyLib;

namespace Halfling.Platforms;

internal static class MacGameTexturePatches
{
    private static readonly ParallelOptions SpriteWorkers = new()
    {
        TaskScheduler = new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default,
            Math.Max(1, Environment.ProcessorCount - 1)).ConcurrentScheduler,
    };

    private static readonly Dictionary<MethodBase, CallReplacement[]> Replacements = new();
    private static MethodInfo getCombinedPaths = null!;
    private static MethodInfo createAnimation = null!;
    private static FieldInfo mipLevels = null!;
    private static Action<TextureData, TextureFormat> setTextureFormat = null!;

    [ThreadStatic]
    private static AtlasPreparation? currentAtlas;

    internal static void Install(Harmony harmony, Assembly game)
    {
        Type GameType(string name) => game.GetType("Cosmoteer." + name, throwOnError: true)!;

        mipLevels = AccessTools.DeclaredField(typeof(TextureData), "_mipLevels")
            ?? throw new MissingFieldException(typeof(TextureData).FullName, "_mipLevels");
        setTextureFormat = Method(typeof(TextureData), "set_Format", typeof(TextureFormat))
            .CreateDelegate<Action<TextureData, TextureFormat>>();
        harmony.Patch(Method(typeof(TextureData), nameof(TextureData.Compress), typeof(CompressionFormat)),
            prefix: new HarmonyMethod(Hook(nameof(CompressTexture))));

        Type sprite = GameType("Ships.Rendering.AtlasSprite");
        Type atlas = GameType("Ships.Rendering.AtlasTools");
        Type parameters = GameType("Ships.Rendering.AtlasTextureParams");
        Type spriteSequence = typeof(IEnumerable<>).MakeGenericType(sprite);
        getCombinedPaths = Method(sprite, "GetCombinedPaths");
        createAnimation = Method(sprite, "CreateAnimationTextureData", typeof(int), typeof(bool),
            typeof(TextureData).MakeByRefType(), typeof(TextureData).MakeByRefType(),
            typeof(Vector2).MakeByRefType(), typeof(int).MakeByRefType());

        var resolvedTimestamp = new CallReplacement(
            Method(typeof(File), nameof(File.GetLastWriteTimeUtc), typeof(string)),
            Hook(nameof(ResolvedTimestamp)), 2);
        var prepareAnimation = new CallReplacement(createAnimation, Hook(nameof(CreateAtlasAnimation)));
        PatchAtlas("BuildAtlas", typeof(Texture));
        PatchAtlas("BuildAtlases", typeof(Texture[]));

        Type roofRules = GameType("Ships.ShipRoofRules");
        var roofFiles = new CallReplacement(Method(typeof(Directory), nameof(Directory.GetFiles), typeof(string), typeof(string)),
            Hook(nameof(EnumerateAssetFiles)));
        var exists = new CallReplacement(Method(typeof(File), nameof(File.Exists), typeof(string)), Hook(nameof(AssetExists)));
        Register(Method(roofRules, "LoadRoofTextures"), [roofFiles]);
        Register(Method(roofRules, "BuildRoofDecalsAtlas"), [
            roofFiles,
            exists with { Count = 3 },
            new(Method(typeof(File), nameof(File.ReadAllLines), typeof(string)), Hook(nameof(ReadAssetLines))),
            resolvedTimestamp with { Count = 1 },
        ]);

        Type ship = GameType("Ships.Ship");
        Type shipFile = GameType("Ships.ShipFile");
        Type objectId = GameType("Game.ObjectID");
        Register(Method(ship, "Load", typeof(string), typeof(int), typeof(bool), typeof(bool), typeof(bool),
            typeof(bool), typeof(bool), typeof(ulong?), objectId), [
            new(Method(typeof(File), nameof(File.OpenRead), typeof(string)), Hook(nameof(OpenAsset))),
        ]);
        ConstructorInfo archiveConstructor = AccessTools.DeclaredConstructor(shipFile, [typeof(AbsolutePath)])
            ?? throw new MissingMethodException(shipFile.FullName, ".ctor");
        Register(archiveConstructor, [exists]);
        Register(Method(shipFile, "Halfling.PortableHashing.IPortableHashable.GetPortableHash",
            typeof(PortableHasher), typeof(MemberInfo)), [
            new(Method(typeof(FileInfo), "get_Length"), Hook(nameof(GetAssetLength))),
        ]);

        void PatchAtlas(string name, Type result)
        {
            Type output = result.MakeByRefType();
            MethodInfo method = Method(atlas, name, spriteSequence, parameters, typeof(bool), output, output, output);
            Register(method, [resolvedTimestamp, prepareAnimation], atlasPreparation: true);
        }

        void Register(MethodBase method, CallReplacement[] replacements, bool atlasPreparation = false)
        {
            Replacements[method] = replacements;
            try
            {
                harmony.Patch(method,
                    prefix: atlasPreparation ? new HarmonyMethod(Hook(nameof(BeginAtlas))) : null,
                    transpiler: new HarmonyMethod(Hook(nameof(ReplaceCalls))),
                    finalizer: atlasPreparation ? new HarmonyMethod(Hook(nameof(FinishAtlas))) : null);
            }
            catch (Exception error)
            {
                throw new InvalidOperationException($"{method.DeclaringType?.FullName}.{method.Name}", error);
            }
        }
    }

    private static MethodInfo Method(Type type, string name, params Type[] arguments) =>
        AccessTools.DeclaredMethod(type, name, arguments) ?? throw new MissingMethodException(type.FullName, name);

    private static MethodInfo Hook(string name) =>
        typeof(MacGameTexturePatches).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new MissingMethodException(typeof(MacGameTexturePatches).FullName, name);

    private static IEnumerable<CodeInstruction> ReplaceCalls(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        CallReplacement[] replacements = Replacements[__originalMethod];
        var matches = new int[replacements.Length];
        foreach (CodeInstruction instruction in instructions)
        {
            for (int i = 0; i < replacements.Length; i++)
            {
                if (!instruction.Calls(replacements[i].Original))
                    continue;

                instruction.opcode = OpCodes.Call;
                instruction.operand = replacements[i].Replacement;
                matches[i]++;
                break;
            }
            yield return instruction;
        }

        for (int i = 0; i < replacements.Length; i++)
        {
            if (matches[i] != replacements[i].Count)
                throw new InvalidOperationException($"Unexpected {replacements[i].Original.Name} calls in {__originalMethod.Name}.");
        }
    }

    private static void BeginAtlas(IEnumerable __0, out AtlasPreparation __state)
    {
        __state = new AtlasPreparation(currentAtlas, __0);
        currentAtlas = __state;
    }

    private static void FinishAtlas(AtlasPreparation? __state)
    {
        if (__state is null)
            return;

        currentAtlas = __state.Previous;
        __state.Dispose();
    }

    private static void CreateAtlasAnimation(object sprite, int sizeMultiple, bool loadNormals, out TextureData? texture,
        out TextureData? normals, out Vector2 uvSizeFactor, out int framesPerRow)
    {
        Animation animation = currentAtlas?.GetAnimation(sprite, sizeMultiple, loadNormals)
            ?? LoadAnimation(sprite, sizeMultiple, loadNormals);
        (texture, normals, uvSizeFactor, framesPerRow) = animation;
    }

    private static Animation LoadAnimation(object sprite, int sizeMultiple, bool loadNormals)
    {
        object?[] arguments = [sizeMultiple, loadNormals, null, null, null, null];
        try
        {
            createAnimation.Invoke(sprite, arguments);
            return new Animation((TextureData?)arguments[2], (TextureData?)arguments[3], (Vector2)arguments[4]!, (int)arguments[5]!);
        }
        catch (TargetInvocationException error) when (error.InnerException is { } inner)
        {
            (arguments[2] as TextureData)?.Dispose();
            (arguments[3] as TextureData)?.Dispose();
            ExceptionDispatchInfo.Throw(inner);
            throw;
        }
    }

    private static bool CompressTexture(TextureData __instance, CompressionFormat __0)
    {
        if (__instance.Format != TextureFormat.B8G8R8A8 || __0 == CompressionFormat.None)
            return true;

        using TextureData encoded = MacTextureCompression.Encode(__instance, __0);
        object? previous = mipLevels.GetValue(__instance);
        mipLevels.SetValue(__instance, mipLevels.GetValue(encoded));
        mipLevels.SetValue(encoded, previous);
        setTextureFormat(__instance, encoded.Format);
        return false;
    }

    private static DateTime ResolvedTimestamp(string path) => File.GetLastWriteTimeUtc(MacPlatform.ResolveAssetPath(path));

    private static bool AssetExists(string path) => File.Exists(MacPlatform.ResolveAssetPath(path));

    private static string[] ReadAssetLines(string path) => File.ReadAllLines(MacPlatform.ResolveAssetPath(path));

    private static FileStream OpenAsset(string path) => File.OpenRead(MacPlatform.ResolveAssetPath(path));

    private static long GetAssetLength(FileInfo info) => new FileInfo(MacPlatform.ResolveAssetPath(info.FullName)).Length;

    private static string[] EnumerateAssetFiles(string folder, string pattern)
    {
        string source = MacPlatform.ResolveAssetPath(folder);
        string[] files = Directory.GetFiles(source, pattern);
        if (!string.Equals(folder, source, StringComparison.Ordinal))
        {
            for (int i = 0; i < files.Length; i++)
                files[i] = Path.Combine(folder, Path.GetFileName(files[i]));
        }
        return files;
    }

    private readonly record struct CallReplacement(MethodInfo Original, MethodInfo Replacement, int Count = 1);

    private readonly record struct Animation(TextureData? Texture, TextureData? Normals, Vector2 UvSizeFactor, int FramesPerRow)
    {
        internal void Dispose()
        {
            Texture?.Dispose();
            Normals?.Dispose();
        }
    }

    private sealed class AtlasPreparation(AtlasPreparation? previous, IEnumerable sprites) : IDisposable
    {
        private Dictionary<object, Animation>? prepared;

        internal AtlasPreparation? Previous { get; } = previous;

        internal Animation GetAnimation(object sprite, int sizeMultiple, bool loadNormals)
        {
            prepared ??= PrepareAnimations(sizeMultiple, loadNormals);
            if (prepared.TryGetValue(sprite, out Animation animation))
                return animation;

            animation = LoadAnimation(sprite, sizeMultiple, loadNormals);
            prepared.Add(sprite, animation);
            return animation;
        }

        private Dictionary<object, Animation> PrepareAnimations(int sizeMultiple, bool loadNormals)
        {
            var animations = new Dictionary<object, Animation>(ReferenceEqualityComparer.Instance);
            if (!ParallelDeserializeAttribute.EnableParallelDeserialization || SpriteWorkers.TaskScheduler!.MaximumConcurrencyLevel <= 1)
                return animations;

            var uniquePaths = new HashSet<string>();
            var uniqueSprites = new List<object>();
            foreach (object sprite in sprites)
            {
                string path = (string)getCombinedPaths.Invoke(sprite, null)!;
                if (uniquePaths.Add(path))
                    uniqueSprites.Add(sprite);
            }
            if (uniqueSprites.Count <= 1)
                return animations;

            // The stock packing loop still consumes results in input order.
            var results = new Animation[uniqueSprites.Count];
            try
            {
                Parallel.For(0, uniqueSprites.Count, SpriteWorkers,
                    index => results[index] = LoadAnimation(uniqueSprites[index], sizeMultiple, loadNormals));
                for (int i = 0; i < uniqueSprites.Count; i++)
                    animations.Add(uniqueSprites[i], results[i]);
            }
            catch
            {
                foreach (Animation animation in results)
                    animation.Dispose();
                throw;
            }
            return animations;
        }

        public void Dispose()
        {
            if (prepared is null)
                return;

            foreach (Animation animation in prepared.Values)
                animation.Dispose();
        }
    }
}
