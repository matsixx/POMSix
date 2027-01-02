// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.
using System;
using System.Diagnostics;
using UnityEngine;

namespace POMSix
{
    // For work spread over frames: a tenth of a frame is what it may take of each, so that nobody sees it.
    // if (share.Used) { yield return null; share = FrameShare.Take(); }
    internal struct FrameShare
    {
        private long _end;

        public static FrameShare Take()
        {
            double seconds = Math.Clamp(Time.unscaledDeltaTime * 0.1, 0.0005, 0.01);
            return new FrameShare { _end = Stopwatch.GetTimestamp() + (long)(seconds * Stopwatch.Frequency) };
        }

        public bool Used => Stopwatch.GetTimestamp() >= _end;
    }
}
