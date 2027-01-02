// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT.CameraControl;
using POMSix.Patches;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace POMSix
{
    [BepInPlugin("com.matsix.pomsix", "POMSix", ModVersion.Text)]
    public class Plugin : BasePlugin
    {
        public static ManualLogSource MyLog;

        public override void Load()
        {
            MyLog = Log;
            PomConfig.Bind(Config);
            HeightGen.PublishAmps(); // fixes the global array's size (32) before anything else sets it
            new TerrainSyncPatch().Enable();
            new MeshTerrainSyncPatch().Enable();
            AddComponent<PomUpdater>();
            MyLog.LogInfo("POMSix loaded");
        }

        public static void RunRoadApply() => PomUpdater.RunRoadApply();
        public static void RunRoadMask() => PomUpdater.RunRoadMask();
    }

    // Everything that happens per frame, and the scans after a map loads.
    internal class PomUpdater : MonoBehaviour
    {
        private static readonly FrameRoutines Routines = new FrameRoutines();
        private static object _loadScan;
        private HashSet<int> _scenes = new HashSet<int>();   // the loaded ones
        private int _sceneCount = -1;
        private int _activeScene;
        private bool _loading;

        public PomUpdater(IntPtr pointer) : base(pointer)
        {
        }

        public static void RunRoadApply() => Routines.Start(RoadPass.Run(false, false));

        public static void RunRoadMask()
        {
            RoadPom.RestoreAll();   // whether roads get depth stamps depends on the mask setting
            Routines.Start(RoadPass.Run(true, false));
        }

        // Height-map generation finishes on worker threads; the upload must happen main-thread.
        // Sun direction re-published per frame (it moves through the raid). The main camera
        // position feeds POM's distance fade inside the SHADOW CASTER pass, where the shader's own
        // camera is the light (w = 0 -> the shader falls back to its own camera distance).
        private void Update()
        {
            WatchScenes();
            Routines.Step();
            AsyncGPUReadback.Pump();
            HeightGen.Pump();
            RoadHeights.Pump();
            SunTracker.UpdateGlobal();

            Camera cam = CameraManager.Instance?.Camera;
            if (cam == null) cam = Camera.main;
            Vector4 position = Vector4.zero;
            if (cam != null)
            {
                Vector3 p = cam.transform.position;
                position = new Vector4(p.x, p.y, p.z, 1f);
            }
            Shader.SetGlobalVector("_POMSixMainCamPos", position);
            PomApplier.UpdateCameraGlobals(cam); // tessellation density follows FOV/resolution (ADS zoom, VR)
        }

        // Terrain (and Streets' mesh ground) streams in after the scene "loads", so a few passes over
        // the first seconds catch late arrivals. The recon dedupes per instance, so repeat passes only
        // log what's new.
        private void WatchScenes()
        {
            int count = SceneManager.sceneCount, active = SceneManager.GetActiveScene().handle;
            if (count == _sceneCount && active == _activeScene && !_loading) return;
            _sceneCount = count;
            _activeScene = active;
            _loading = false;
            bool more = false;
            var loaded = new HashSet<int>();
            for (int i = 0; i < count; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) { _loading = true; continue; }   // counted since its load began: its objects are still coming
                int handle = scene.handle;
                loaded.Add(handle);
                if (!_scenes.Contains(handle)) more = true;
            }
            _scenes = loaded;
            if (!more) return;   // some only went away
            Routines.Stop(_loadScan);
            _loadScan = Routines.Start(RaidLoadScans());
        }

        private static IEnumerator RaidLoadScans()
        {
            // Two passes (2s catches the loaded map, 15s the stragglers): more multiply the scan cost
            // into a visible raid-start spike. Terrain re-syncs are covered by the Sync postfixes regardless.
            float[] delays = { 2f, 13f };
            foreach (float d in delays)
            {
                yield return FrameRoutines.Wait(d);
                if (PomConfig.ReconDump.Value)
                {
                    string sceneName = SceneManager.GetActiveScene().name;
                    TerrainRecon.Dump(sceneName);
                    TerrainRecon.DumpRoads(sceneName);
                }
                PomApplier.ReapplyLoaded();              // cheap: few MicroSplat objects
                yield return RoadPass.Run(true, true);   // spread over frames
            }
        }
    }
}
