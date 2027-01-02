// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace POMSix
{
    // Every road/path/sidewalk renderer of the loaded map, whichever of the two road shaders it carries.
    // Unity can only look for all renderers at once, and on a big map that one call alone is a visible hitch (Customs: 150,000
    // of them, 40 ms). So this goes through the scenes' objects from their roots down, a piece at a time, spread over frames.
    // (Not through what survives a map change: no roads there.)
    internal static class RoadScan
    {
        // A hierarchy with more objects than Small is taken apart level by level until its pieces have about Piece objects
        // each, and wherever an object has Wide children or more. Largest piece in the game's maps: 12,000 objects.
        private const int Small = 2000, Piece = 200, Wide = 20, Deepest = 8;

        public static List<MeshRenderer> Roads { get; private set; } = new List<MeshRenderer>();

        private static bool IsRoad(Material material)
        {
            Shader shader = material.shader;
            return shader != null && (shader == PomApplier.RoadShader || shader.name == RoadPom.VanillaShaderName);
        }

        public static void Forget() => Roads = new List<MeshRenderer>();

        public static IEnumerable Routine()
        {
            var found = new List<MeshRenderer>();
            var known = new HashSet<int>();
            var isRoad = new Dictionary<int, bool>();   // per material: thousands of renderers share a few hundred

            void Look(MeshRenderer r)
            {
                if (r == null) return;
                // sharedMaterial (not sharedMaterials - that allocates an array per renderer); road
                // meshes are single-material per the recon.
                Material m = r.sharedMaterial;
                if (m == null) return;
                int id = m.GetInstanceID();
                if (!isRoad.TryGetValue(id, out bool road)) isRoad[id] = road = IsRoad(m);
                if (road && known.Add(r.GetInstanceID())) found.Add(r);
            }

            var roots = new List<Transform>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (GameObject root in scene.GetRootGameObjects()) roots.Add(root.transform);
            }

            FrameShare share = FrameShare.Take();
            foreach (Transform root in roots)
            {
                if (root == null) continue;
                int objects = root.hierarchyCount;
                var level = new List<Transform> { root };
                for (int depth = 0; level.Count > 0; depth++)
                {
                    bool big = objects > Small && depth < Deepest, coarse = (long)level.Count * Piece < objects;
                    var below = new List<Transform>();
                    foreach (Transform at in level)
                    {
                        if (share.Used) { yield return null; share = FrameShare.Take(); }
                        if (at == null) continue;
                        int children = big ? at.childCount : 0;
                        if (children > 0 && (coarse || children >= Wide))
                        {
                            Look(at.GetComponent<MeshRenderer>());
                            for (int i = 0; i < children; i++) below.Add(at.GetChild(i));
                            continue;
                        }
                        foreach (MeshRenderer r in EngineCalls.RenderersUnder(at))
                        {
                            if (share.Used) { yield return null; share = FrameShare.Take(); }
                            Look(r);
                        }
                    }
                    level = below;
                }
            }
            Roads = found;
        }
    }

    // One pass over the roads: find them, swap their shader, draw the mask. One at a time.
    internal static class RoadPass
    {
        private static bool _running;

        // search: a new map, or part of one. Without it the roads of the last search are taken, if there was one.
        public static IEnumerator Run(bool mask, bool search)
        {
            while (_running) yield return null;
            _running = true;
            try
            {
                PomApplier.LoadShaders();
                bool needed = PomConfig.Roads.Value && PomApplier.RoadShader != null
                    || mask && PomConfig.RoadMask.Value && PomApplier.RoadMaskShader != null;
                if (needed && (search || RoadScan.Roads.Count == 0))
                    foreach (object frame in RoadScan.Routine()) yield return frame;
                else if (search) RoadScan.Forget();   // a new map: the ones of the old map are of no use
                foreach (object frame in RoadPom.ApplyRoutine()) yield return frame;
                if (mask)
                    foreach (object frame in RoadMask.BuildRoutine()) yield return frame;
            }
            finally
            {
                _running = false;
            }
        }
    }
}
