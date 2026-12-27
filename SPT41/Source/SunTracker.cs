// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using System.Collections.Generic;
using UnityEngine;

namespace POMSix
{
    // Publishes the active directional light's direction (TOD sun by day, moon by night) as
    // _POMSixSunDir for the terrain self-shadow horizon test. Scan once at raid load (FogSix
    // zero-poll pattern); per frame just pick the enabled brightest and set the global.
    public static class SunTracker
    {
        private static readonly List<Light> _directionals = new List<Light>();

        public static void Rescan()
        {
            _directionals.Clear();
            foreach (Light l in Object.FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) _directionals.Add(l);
        }

        public static void UpdateGlobal()
        {
            Light best = null;
            float bi = 0f;
            for (int i = 0; i < _directionals.Count; i++)
            {
                Light l = _directionals[i];
                if (l == null || !l.enabled || !l.gameObject.activeInHierarchy) continue;
                if (l.intensity > bi) { bi = l.intensity; best = l; }
            }
            if (best != null)
                Shader.SetGlobalVector("_POMSixSunDir", -best.transform.forward);
        }
    }
}
