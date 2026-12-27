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
    // Unity's struct maths in plain C#, for what changes a struct in place or runs per road: from a plugin each is a call into the
    // game. FitToGame.targets points the compiled calls here: Type_Method takes the place of Type.Method with the same arguments
    // (an instance's own first). Only fields may be used in here.
    internal static class PlainMaths
    {
        public static Vector4 Vector4_get_zero() => default;

        public static void Vector4_set_Item(ref Vector4 of, int axis, float value)
        {
            switch (axis)
            {
                case 0: of.x = value; break;
                case 1: of.y = value; break;
                case 2: of.z = value; break;
                default: of.w = value; break;
            }
        }

        public static Vector3 Bounds_get_center(ref Bounds of) => of.m_Center;
        public static Vector3 Bounds_get_min(ref Bounds of) => Corner(of.m_Center, of.m_Extents, -1f);
        public static Vector3 Bounds_get_max(ref Bounds of) => Corner(of.m_Center, of.m_Extents, 1f);

        public static void Bounds_Encapsulate(ref Bounds of, Bounds other)
        {
            Vector3 low = Bounds_get_min(ref of), high = Bounds_get_max(ref of), otherLow = Bounds_get_min(ref other), otherHigh = Bounds_get_max(ref other);
            Between(low.x, high.x, otherLow.x, otherHigh.x, out of.m_Center.x, out of.m_Extents.x);
            Between(low.y, high.y, otherLow.y, otherHigh.y, out of.m_Center.y, out of.m_Extents.y);
            Between(low.z, high.z, otherLow.z, otherHigh.z, out of.m_Center.z, out of.m_Extents.z);
        }

        private static Vector3 Corner(Vector3 center, Vector3 extents, float side) =>
            new Vector3 { x = center.x + extents.x * side, y = center.y + extents.y * side, z = center.z + extents.z * side };

        private static void Between(float low, float high, float otherLow, float otherHigh, out float center, out float extent)
        {
            low = Mathf.Min(low, otherLow);
            high = Mathf.Max(high, otherHigh);
            extent = (high - low) * 0.5f;
            center = low + extent;
        }
    }
}
