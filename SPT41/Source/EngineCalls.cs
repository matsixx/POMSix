// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.
using HarmonyLib;
using JBooth.MicroSplat;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace POMSix
{
    // Engine calls the shared code makes that need another way in one of the SPT versions: SPT50 has the same methods. Here each is
    // Unity's own call and nothing else.
    internal static class EngineCalls
    {
        // Every object of a type that is loaded, switched off ones and assets included
        public static T[] FindAll<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>();
        public static T[] LoadAll<T>(AssetBundle bundle) where T : Object => bundle.LoadAllAssets<T>();

        // The grounds that are switched on: MicroSplat keeps a (private) list of each kind
        public static List<MicroSplatObject> Grounds()
        {
            var grounds = new List<MicroSplatObject>();
            if (AccessTools.Field(typeof(MicroSplatTerrain), "sInstances")?.GetValue(null) is List<MicroSplatTerrain> terrains) grounds.AddRange(terrains);
            if (AccessTools.Field(typeof(MicroSplatMeshTerrain), "sInstances")?.GetValue(null) is List<MicroSplatMeshTerrain> meshes) grounds.AddRange(meshes);
            return grounds;
        }

        // Every mesh renderer on this object and under it, switched off ones too. Good until the next call.
        private static readonly List<MeshRenderer> _under = new List<MeshRenderer>();
        public static List<MeshRenderer> RenderersUnder(Transform at)
        {
            at.GetComponentsInChildren(true, _under);
            return _under;
        }

        // What the mod makes, loads or puts back later: SPT 5.0 would free it as a map changes.
        [Conditional("SPT50")] public static void Keep(Object thing) { }

        public static bool Contains<T>(List<T> list, T thing) => list.Contains(thing);

        // For the log: its own class, and a list of texts
        public static string Class(object thing) => thing.GetType().Name;
        public static List<string> Texts(List<string> texts) => texts;

        // One slice of a texture array into a plain target
        public static void BlitSlice(Texture from, RenderTexture to, int slice) => Graphics.Blit(from, to, slice, 0);

        public static void SetHeights(Texture2DArray array, ushort[] heights, int mip, int slice) => array.SetPixelData(heights, mip, slice);
        public static void SetPixels(Texture2D texture, byte[] pixels) => texture.SetPixelData(pixels, 0);
    }
}
