// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.
using System;

namespace POMSix
{
    // Unity's Mathf in plain C#: from a plugin, every UnityEngine.Mathf function is a call into the game (slow in a loop, and
    // not allowed on a worker thread).
    internal static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = MathF.PI / 180f;

        public static float Abs(float value) => MathF.Abs(value);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Pow(float value, float power) => MathF.Pow(value, power);
        public static float Sqrt(float value) => MathF.Sqrt(value);
        public static float Sin(float angle) => MathF.Sin(angle);
        public static float Cos(float angle) => MathF.Cos(angle);
        public static float Tan(float angle) => MathF.Tan(angle);
        public static int CeilToInt(float value) => (int)MathF.Ceiling(value);
        public static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
        public static int Clamp(int value, int least, int most) => value < least ? least : value > most ? most : value;
    }
}
