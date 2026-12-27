// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using HarmonyLib;
using JBooth.MicroSplat;
using SPTushonka.Reflection.Patching;
using System.Reflection;

namespace POMSix.Patches
{
    // Sync() is the single funnel every terrain material application passes through - first spawn,
    // streamed-in slices, season swaps, quality swaps. Postfixing it re-applies our shader everywhere
    // with no scene bookkeeping. (MicroSplatMeshTerrain = mesh-ground maps, global namespace.)
    internal class TerrainSyncPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(MicroSplatTerrain), nameof(MicroSplatTerrain.Sync));

        [PatchPostfix]
        private static void Postfix(MicroSplatTerrain __instance) => PomApplier.Apply(__instance);
    }

    internal class MeshTerrainSyncPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(MicroSplatMeshTerrain), nameof(MicroSplatMeshTerrain.Sync));

        [PatchPostfix]
        private static void Postfix(MicroSplatMeshTerrain __instance) => PomApplier.Apply(__instance);
    }
}
