// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using JBooth.MicroSplat;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace POMSix
{
    // Engine calls the shared code makes that need another way in one of the SPT versions: SPT41 has the same methods, there Unity's
    // own calls. In this one the game's code is native and a plugin sees its objects through wrappers.
    internal static class EngineCalls
    {
        //--- what the build puts in place of plain C# (FitToGame.targets) ---------------------------
        // "is" and "as": C#'s own only know the wrapper's declared type, this asks the game's object itself.
        public static T AsGame<T>(object thing) where T : Il2CppObjectBase => thing is Il2CppObjectBase known ? known.TryCast<T>() : null;
        // new Dictionary / HashSet with the game's objects as keys
        public static Dictionary<TKey, TValue> Table<TKey, TValue>() where TKey : Il2CppObjectBase => new Dictionary<TKey, TValue>(SameObject<TKey>.Test);
        public static HashSet<T> Set<T>() where T : Il2CppObjectBase => new HashSet<T>(SameObject<T>.Test);

        //--- objects --------------------------------------------------------------------------------
        // Every object of a type that is loaded, switched off ones and assets included
        public static T[] FindAll<T>() where T : Object => Typed<T>(Resources.FindObjectsOfTypeAll(Il2CppType.Of<T>()));

        public static T[] LoadAll<T>(AssetBundle bundle) where T : Object
        {
            T[] loaded = Typed<T>(bundle.LoadAllAssets(Il2CppType.Of<T>()));
            foreach (T thing in loaded) Keep(thing);
            return loaded;
        }

        // The grounds that are switched on: MicroSplat keeps a list of each kind
        public static List<MicroSplatObject> Grounds()
        {
            var grounds = new List<MicroSplatObject>();
            var terrains = MicroSplatTerrain.sInstances;
            for (int i = 0; terrains != null && i < terrains.Count; i++) grounds.Add(terrains[i]);
            var meshes = MicroSplatMeshTerrain.sInstances;
            for (int i = 0; meshes != null && i < meshes.Count; i++) grounds.Add(meshes[i]);
            return grounds;
        }

        // Every mesh renderer on this object and under it, switched off ones too. Each gets its wrapper when it is its turn.
        public static IEnumerable<MeshRenderer> RenderersUnder(Transform at)
        {
            Il2CppReferenceArray<Component> found = at.GetComponentsInChildren(Il2CppType.Of<MeshRenderer>(), true);
            if (found.Length == 0) yield break;
            var renderers = new Il2CppReferenceArray<MeshRenderer>(found.Pointer);
            for (int i = 0; i < renderers.Length; i++) yield return renderers[i];
        }

        // What the mod makes, loads or puts back later: Unity does not see that a plugin still uses it and frees it as a map changes.
        [Conditional("SPT50")]
        public static void Keep(Object thing)
        {
            if (thing != null) thing.hideFlags |= HideFlags.DontUnloadUnusedAsset;
        }

        public static bool Contains<T>(List<T> list, T thing) where T : Il2CppObjectBase
        {
            foreach (T item in list) if (SameObject<T>.Test.Equals(item, thing)) return true;
            return false;
        }

        // For the log: its own class (GetType() gives the wrapper's), and a list of texts
        public static string Class(Il2CppSystem.Object thing) => thing.GetIl2CppType().Name;
        public static string[] Texts(Il2CppSystem.Collections.Generic.List<string> texts) => texts.ToArray();

        private static T[] Typed<T>(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Object> from) where T : Object
        {
            var typed = new T[from.Length];
            for (int i = 0; i < typed.Length; i++) typed[i] = from[i]?.TryCast<T>();
            return typed;
        }

        //--- textures -------------------------------------------------------------------------------
        // One slice of a texture array into a plain target
        public static void BlitSlice(Texture from, RenderTexture to, int slice)
        {
            CommandBuffer buffer = new CommandBuffer { name = "POMSix read" };
            buffer.Blit(new RenderTargetIdentifier(from), new RenderTargetIdentifier(to), slice, 0);
            Graphics.ExecuteCommandBuffer(buffer);
            buffer.Release();
        }

        // SetPixelData itself is generic and has no compiled version for ushort in the game; this is what it calls.
        // (The bool it returns can't be trusted here.)
        public static unsafe void SetHeights(Texture2DArray array, ushort[] heights, int mip, int slice)
        {
            fixed (ushort* first = heights)
                array.SetPixelDataImpl((IntPtr)first, mip, slice, sizeof(ushort), heights.Length, 0);
        }

        // Grey (a byte a pixel) or RGBA8, for the debug pictures
        public static void SetPixels(Texture2D texture, byte[] pixels)
        {
            var colors = new Color32[texture.width * texture.height];
            if (pixels.Length == colors.Length)
                for (int i = 0; i < colors.Length; i++) colors[i] = new Color32 { r = pixels[i], g = pixels[i], b = pixels[i], a = 255 };
            else MemoryMarshal.Cast<byte, Color32>(pixels).CopyTo(colors);
            texture.SetPixels32(colors);
        }

    }

    internal sealed class SameObject<T> : IEqualityComparer<T> where T : Il2CppObjectBase
    {
        public static readonly SameObject<T> Test = new SameObject<T>();
        public bool Equals(T a, T b) => ReferenceEquals(a, b) || !ReferenceEquals(a, null) && !ReferenceEquals(b, null) && a.Pointer == b.Pointer;
        public int GetHashCode(T of) => of.Pointer.GetHashCode();
    }
}
