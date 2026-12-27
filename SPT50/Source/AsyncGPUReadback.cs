// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using Object = UnityEngine.Object;

namespace POMSix
{
    // Stand-ins, by Unity's own names, for its AsyncGPUReadback: the engine of SPT 5.0 has none.

    // What came back, as RGBA8 (first row = v 0)
    internal sealed class AsyncGPUReadbackRequest
    {
        public bool hasError;
        internal byte[] bytes;

        public NativeArray<T> GetData<T>() where T : unmanaged => new NativeArray<T>(MemoryMarshal.Cast<byte, T>(bytes));
    }

    internal readonly ref struct NativeArray<T> where T : unmanaged
    {
        private readonly ReadOnlySpan<T> _values;
        public NativeArray(ReadOnlySpan<T> values) => _values = values;
        public T this[int index] => _values[index];
        public T[] ToArray() => _values.ToArray();
    }

    // Reading waits for the GPU here, so the requests are answered one per frame.
    internal static class AsyncGPUReadback
    {
        private static readonly Queue<(RenderTexture source, Action<AsyncGPUReadbackRequest> done)> _waiting
            = new Queue<(RenderTexture source, Action<AsyncGPUReadbackRequest> done)>();

        // Mip 0 as RGBA32 is all it does.
        public static void Request(RenderTexture source, int mip, TextureFormat format, Action<AsyncGPUReadbackRequest> done)
        {
            if (mip != 0 || format != TextureFormat.RGBA32) throw new NotSupportedException("Readback of mip " + mip + " as " + format);
            EngineCalls.Keep(source);   // a map that loads meanwhile would free it
            _waiting.Enqueue((source, done));
        }

        // Main thread, every frame.
        public static void Pump()
        {
            if (_waiting.Count == 0) return;
            var (source, done) = _waiting.Dequeue();
            var request = new AsyncGPUReadbackRequest();
            try
            {
                if (source != null) request.bytes = Read(source);
            }
            catch (Exception error)
            {
                Plugin.MyLog.LogError("[POMSix] Texture read failed: " + error);
            }
            request.hasError = request.bytes == null;
            done(request);
        }

        public static byte[] Read(RenderTexture source)
        {
            int width = source.width, height = source.height;
            Texture2D copy = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = source;
            copy.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            RenderTexture.active = previous;
            byte[] pixels = MemoryMarshal.AsBytes(copy.GetPixels32().AsSpan()).ToArray();
            Object.Destroy(copy);
            return pixels;
        }
    }
}
