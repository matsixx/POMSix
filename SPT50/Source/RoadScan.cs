// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.
using Il2CppInterop.Runtime;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace POMSix
{
    // Every road/path/sidewalk renderer of the loaded map, whichever of the two road shaders it carries: what the shared
    // road routines walk in place of all renderers (reading one costs several calls into the game here).
    // CHUNKED over frames - Tarkov scenes have enormous renderer counts and a single-frame scan is a visible raid-start lag spike.
    internal static class RoadScan
    {
        private const int RenderersPerFrame = 1500;

        public static MeshRenderer[] Roads { get; private set; } = new MeshRenderer[0];

        private static bool IsRoad(Material material)
        {
            Shader shader = material.shader;
            return shader != null && (shader == PomApplier.RoadShader || shader.name == RoadPom.VanillaShaderName);
        }

        public static IEnumerator Routine()
        {
            var found = new List<MeshRenderer>();
            var isRoad = new Dictionary<int, bool>();   // per material: thousands of renderers share a few hundred
            var all = Resources.FindObjectsOfTypeAll(Il2CppType.Of<MeshRenderer>());
            for (int i = 0; i < all.Length; i++)
            {
                if (i % RenderersPerFrame == RenderersPerFrame - 1) yield return null;
                MeshRenderer r = all[i]?.TryCast<MeshRenderer>();
                if (r == null) continue;
                // sharedMaterial (not sharedMaterials - that allocates an array per renderer); road
                // meshes are single-material per the recon.
                Material m = r.sharedMaterial;
                if (m == null) continue;
                int id = m.GetInstanceID();
                if (!isRoad.TryGetValue(id, out bool road)) isRoad[id] = road = IsRoad(m);
                if (road && r.gameObject.scene.IsValid()) found.Add(r);
            }
            Roads = found.ToArray();
        }
    }

    public static partial class PomApplier
    {
        // A map without MicroSplat ground has roads too.
        internal static void LoadShaders() => LoadShader();
    }

    // The shared routines on a fresh scan. A scene that loads meanwhile ends one halfway, an error too: "finally" lets the next one start.
    public static partial class RoadPom
    {
        private static bool _scanning;

        public static IEnumerator ScanAndApply()
        {
            if (_scanning) yield break;
            _scanning = true;
            try
            {
                PomApplier.LoadShaders();
                if (PomConfig.Roads.Value && PomApplier.RoadShader != null) yield return RoadScan.Routine();
                yield return ApplyRoutine();
            }
            finally
            {
                _scanning = _running = false;
            }
        }
    }

    public static partial class RoadMask
    {
        private static bool _scanning;

        public static IEnumerator ScanAndBuild()
        {
            if (_scanning) yield break;
            _scanning = true;
            try
            {
                PomApplier.LoadShaders();
                if (PomConfig.RoadMask.Value && PomApplier.RoadMaskShader != null) yield return RoadScan.Routine();
                yield return BuildRoutine();
                foreach (Material made in _maskMats.Values) if (made != null) Object.Destroy(made);
                _maskMats.Clear();
            }
            finally
            {
                _scanning = _running = false;
            }
        }
    }
}
