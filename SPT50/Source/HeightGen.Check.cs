// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.
using UnityEngine;

namespace POMSix
{
    public static partial class HeightGen
    {
        // Layer 0 read back from the GPU against what was sent: heights that never arrived look like no relief at all.
        static partial void CheckUpload(ushort[][] chain)
        {
            const int size = 64;
            int mip = 0;
            while (Res >> mip > size) mip++;
            RenderTexture target = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            EngineCalls.BlitSlice(_tex, target, 0);
            byte[] read = AsyncGPUReadback.Read(target);
            RenderTexture.ReleaseTemporary(target);
            float difference = 0f;
            for (int i = 0; i < size * size; i++) difference += Mathf.Abs(read[i * 4] / 255f - chain[mip][i] / 65535f);
            difference /= size * size;
            string text = "[POMSix] Height check: what the GPU holds is " + (difference * 100f).ToString("0.0") + "% off what was sent";
            if (difference < 0.05f) Plugin.MyLog.LogInfo(text + " (fine).");
            else Plugin.MyLog.LogWarning(text + " - the heights did not arrive.");
        }
    }
}
