// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.
using System.Text;
using UnityEngine;

namespace POMSix
{
    public static partial class TerrainRecon
    {
        // Without the property types: Shader.GetPropertyType is not in this game's engine.
        private static void AppendShaderProperties(StringBuilder sb, Material m, Shader sh)
        {
            if (sh == null) return;
            int n = sh.GetPropertyCount();
            sb.Append("  shader properties (").Append(n).AppendLine("):");
            for (int i = 0; i < n; i++)
            {
                string pn = sh.GetPropertyName(i);
                sb.Append("    ").Append(pn).Append(" ");
                // GetPropertyName reads asset metadata; HasProperty is native-backed. A property in
                // the table but not the native side = broken/stripped compiled shader data - say so
                // instead of letting the strict getters below spam Unity errors.
                int id = Shader.PropertyToID(pn);
                if (!m.HasProperty(id)) { sb.AppendLine("<in table but NOT in native material>"); continue; }
                if (m.HasTexture(id)) AppendTex(sb, m.GetTexture(id));
                else if (m.HasFloat(id)) sb.Append("= ").Append(m.GetFloat(id));
                else sb.Append("= ").Append(m.GetVector(id).ToString());
                sb.AppendLine();
            }
        }
    }
}
