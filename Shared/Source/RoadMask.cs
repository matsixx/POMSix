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
using UnityEngine.Rendering;

namespace POMSix
{
    // Top-down road coverage mask: every road/path decal mesh drawn once from above into a world-aligned
    // R8 texture at raid load. The terrain shaders read it (POMSixRoadFlat) and fade the carve - tessellation
    // displacement and POM depth - to zero under and beside roads. Roads sit on compacted, level ground;
    // carving rock pits there put a depth cliff along every crumbled asphalt edge (asphalt at the road plane,
    // the pit floor through each hole), which screen-space AO shaded as a wall and lighting as pits.
    public static class RoadMask
    {
        private const float TexelMeters = 0.25f;
        private const int MaxRes = 4096;
        private const float Margin = 4f;
        private const int CheckMip = 3;   // 2 m a texel: what is read back to check the mask

        private static RenderTexture _rt;
        private static readonly Dictionary<Material, Material> _maskMats = new Dictionary<Material, Material>();
        private static readonly List<MeshRenderer> _roads = new List<MeshRenderer>();
        private static HashSet<long> _drawn = new HashSet<long>();   // the roads in the mask, each with its material

        // Of what RoadScan found.
        public static IEnumerable BuildRoutine()
        {
            if (!PomConfig.RoadMask.Value || PomApplier.RoadMaskShader == null) { Clear(); yield break; }

            _roads.Clear();
            var roads = new HashSet<long>();
            foreach (MeshRenderer r in RoadScan.Roads)
            {
                if (r == null) continue;
                Material m = r.sharedMaterial;
                if (m == null) continue;
                _roads.Add(r);
                roads.Add((long)r.GetInstanceID() << 32 | (uint)m.GetInstanceID());
            }
            if (_roads.Count == 0) { Clear(); yield break; }
            if (_rt != null && _rt.IsCreated() && roads.SetEquals(_drawn)) yield break;   // a later pass on the same map

            RenderTexture mask = null, small = null;
            try
            {
                // The old one stays in use until this one is ready.
                int drawn = Draw(out mask, out small, out float minX, out float minZ, out float sizeX, out float sizeZ);
                int w = small.width, h = small.height;

                byte[] pixels = null;
                bool read = false;
                RenderTexture source = small;
                small = null;   // the read lets go of it, also if this routine is ended meanwhile
                AsyncGPUReadback.Request(source, 0, TextureFormat.RGBA32, request =>
                {
                    read = true;
                    if (!request.hasError) pixels = request.GetData<byte>().ToArray();
                    Free(source);
                });
                while (!read) yield return null;

                // Verify by reading the mask back: coverage, and WHICH orientation puts the roads where the
                // meshes are (the top-down render's axis/flip conventions are checked, not assumed).
                Vector4 st = new Vector4(1f / sizeX, 1f / sizeZ, -minX / sizeX, -minZ / sizeZ);
                if (!Verify(pixels, w, h, minX, minZ, sizeX, sizeZ, ref st))
                {
                    Clear();
                    RoadPom.StampAll();   // no usable mask: the depth stamps keep the pits out of the lighting
                    yield break;
                }
                Shader.SetGlobalTexture("_POMSixRoadMask", mask);
                Shader.SetGlobalVector("_POMSixRoadMaskST", st);
                Shader.SetGlobalFloat("_POMSixRoadMaskOn", 1f);
                Free(_rt);
                _rt = mask;
                mask = null;
                _drawn = roads;
                Plugin.MyLog.LogInfo("[POMSix] Road mask: " + drawn + " road meshes over " + sizeX.ToString("0") + "x"
                    + sizeZ.ToString("0") + " m -> " + _rt.width + "x" + _rt.height + " (carve flattened under/beside roads)");
            }
            finally
            {
                Free(mask);
                Free(small);
                // Kept, each would hold this map's road textures in memory when the map is gone
                // (CopyPropertiesFromMaterial), and so would its key, the road material.
                foreach (Material made in _maskMats.Values) if (made != null) Object.Destroy(made);
                _maskMats.Clear();
            }
        }

        // The mask, and one of its small mips by itself for the check
        private static int Draw(out RenderTexture mask, out RenderTexture small, out float minX, out float minZ, out float sizeX, out float sizeZ)
        {
            Bounds b = _roads[0].bounds;
            for (int i = 1; i < _roads.Count; i++) b.Encapsulate(_roads[i].bounds);
            float maxX = b.max.x + Margin, maxZ = b.max.z + Margin;
            minX = b.min.x - Margin;
            minZ = b.min.z - Margin;
            sizeX = maxX - minX;
            sizeZ = maxZ - minZ;
            int w = Mathf.Clamp(Mathf.CeilToInt(sizeX / TexelMeters), 64, MaxRes);
            int h = Mathf.Clamp(Mathf.CeilToInt(sizeZ / TexelMeters), 64, MaxRes);

            mask = new RenderTexture(w, h, 0, RenderTextureFormat.R8)
            {
                name = "POMSix road mask",
                useMipMap = true,          // the shader reads a coarse mip: a ~1 m ramp at the edges
                autoGenerateMips = false,  // the command buffer makes them, Unity refuses that when they are automatic
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            EngineCalls.Keep(mask);
            mask.Create();
            small = new RenderTexture(w >> CheckMip, h >> CheckMip, 0, RenderTextureFormat.R8) { name = "POMSix road mask check" };
            EngineCalls.Keep(small);
            small.Create();

            // Orthographic top-down view: camera x = world x, camera y = world z, looking straight down.
            float top = b.max.y + 10f, depth = (b.max.y - b.min.y) + 20f;
            Vector3 pos = new Vector3((minX + maxX) * 0.5f, top, (minZ + maxZ) * 0.5f);
            Quaternion rot = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            Matrix4x4 view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(pos, rot, Vector3.one).inverse;
            Matrix4x4 proj = Matrix4x4.Ortho(-sizeX * 0.5f, sizeX * 0.5f, -sizeZ * 0.5f, sizeZ * 0.5f, 0.1f, depth);

            CommandBuffer cb = new CommandBuffer { name = "POMSix road mask" };
            cb.SetRenderTarget(mask);
            cb.ClearRenderTarget(false, true, Color.clear);
            cb.SetViewProjectionMatrices(view, GL.GetGPUProjectionMatrix(proj, true));
            int drawn = 0;
            for (int i = 0; i < _roads.Count; i++)
            {
                MeshRenderer r = _roads[i];
                if (r == null) continue;
                Material mm = MaskMaterial(r.sharedMaterial);
                if (mm == null) continue;
                cb.DrawRenderer(r, mm, 0, 0);
                drawn++;
            }
            cb.GenerateMips(mask);   // the shader reads mip 2; an ungenerated mip is zero = "no road anywhere"
            cb.CopyTexture(mask, 0, CheckMip, small, 0, 0);
            Graphics.ExecuteCommandBuffer(cb);
            cb.Release();
            return drawn;
        }

        // Scores the four axis-flip candidates by the mask value under each road renderer's centre;
        // adopts the winner. Returns false if the mask is empty. `rgba`: the small mip, the mask is its red.
        private static bool Verify(byte[] rgba, int w, int h, float minX, float minZ, float sizeX, float sizeZ, ref Vector4 st)
        {
            long covered = 0;
            for (int i = 0; rgba != null && i < rgba.Length; i += 4) covered += rgba[i];
            float coverage = covered / 255f / (w * h);
            if (covered == 0)
            {
                Plugin.MyLog.LogWarning("[POMSix] Road mask came back EMPTY (nothing drawn) - using depth stamps instead.");
                return false;
            }

            float[] score = new float[4];
            int n = 0;
            int step = Mathf.Max(1, _roads.Count / 96);
            for (int i = 0; i < _roads.Count; i += step)
            {
                MeshRenderer r = _roads[i];
                if (r == null) continue;
                Vector3 c = r.bounds.center;
                float u = (c.x - minX) / sizeX, v = (c.z - minZ) / sizeZ;
                for (int k = 0; k < 4; k++)
                {
                    float uu = (k & 1) != 0 ? 1f - u : u, vv = (k & 2) != 0 ? 1f - v : v;
                    int x = Mathf.Clamp((int)(uu * w), 0, w - 1), y = Mathf.Clamp((int)(vv * h), 0, h - 1);
                    score[k] += rgba[(y * w + x) * 4] / 255f;
                }
                n++;
            }
            int best = 0;
            for (int k = 1; k < 4; k++) if (score[k] > score[best]) best = k;
            if ((best & 1) != 0) { st.x = -st.x; st.z = 1f - st.z; }   // u -> 1 - u
            if ((best & 2) != 0) { st.y = -st.y; st.w = 1f - st.w; }   // v -> 1 - v
            Plugin.MyLog.LogInfo("[POMSix] Road mask check: coverage " + (coverage * 100f).ToString("0.0") + "%, road-centre hit "
                + (n > 0 ? (score[best] / n * 100f).ToString("0") : "?") + "% with orientation " + best
                + " (flipU=" + ((best & 1) != 0) + " flipV=" + ((best & 2) != 0) + "; others: "
                + string.Join(" ", System.Array.ConvertAll(score, s => n > 0 ? (s / n * 100f).ToString("0") : "?")) + ")");
            if (n > 0 && score[best] / n < 0.3f)
                Plugin.MyLog.LogWarning("[POMSix] Road mask: roads are NOT where the mask says in any orientation - check the log above.");
            return true;
        }

        // The mask shader samples the road's own alpha mask, so each road material gets a copy of the
        // mask shader carrying that material's _Heights / _Heights_ST / _AlphaStrength.
        private static Material MaskMaterial(Material road)
        {
            if (road == null) return null;
            if (_maskMats.TryGetValue(road, out Material m) && m != null) return m;
            m = new Material(PomApplier.RoadMaskShader) { name = road.name + " (POMSix mask)" };
            m.CopyPropertiesFromMaterial(road);
            _maskMats[road] = m;
            return m;
        }

        public static void Clear()
        {
            Shader.SetGlobalFloat("_POMSixRoadMaskOn", 0f);
            Free(_rt);
            _rt = null;
            _drawn.Clear();
        }

        private static void Free(RenderTexture target)
        {
            if (target == null) return;
            target.Release();
            Object.Destroy(target);
        }
    }
}
