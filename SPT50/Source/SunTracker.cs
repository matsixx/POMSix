// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using RenderStackStructure.Core;
using RenderStackStructure.PbrSkyStructure;
using UnityEngine;

namespace POMSix
{
    // Publishes the direction to the sky's light (the sun by day, the moon by night: the game uses one
    // light for both) as _POMSixSunDir for the terrain self-shadow horizon test.
    public static class SunTracker
    {
        private static RenderStack _renderStack;
        private static PbrSky _sky;

        public static void UpdateGlobal()
        {
            FindSky();
            Light light = _sky != null ? _sky.Sun : null;
            if (light != null)
                Shader.SetGlobalVector("_POMSixSunDir", -light.transform.forward);
        }

        // One render stack per map; it keeps the same sky for its whole life.
        private static void FindSky()
        {
            RenderStack renderStack = RenderStackInstance.Instance;
            if (renderStack != null && _renderStack != null && renderStack.Pointer == _renderStack.Pointer) return;
            _renderStack = renderStack;
            _sky = null;
            if (renderStack == null) return;

            var features = renderStack._features._features;
            for (int i = 0; i < features.Count && _sky == null; i++)
                _sky = features[i].TryCast<PbrSky>();
        }
    }
}
