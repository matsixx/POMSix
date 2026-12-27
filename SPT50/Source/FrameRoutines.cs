// POMSix - parallax occlusion mapping for Single Player Tarkov's terrain
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace POMSix
{
    // Work spread over frames: each routine runs to its next yield once a frame. A routine that yields
    // another one waits until that has finished.
    internal sealed class FrameRoutines
    {
        private readonly List<Stack<IEnumerator>> _running = new List<Stack<IEnumerator>>();

        public object Start(IEnumerator routine)
        {
            var calls = new Stack<IEnumerator>();
            calls.Push(routine);
            _running.Add(calls);
            return calls;
        }

        // Ends it where it stands, clean-up included. Null or a finished one: nothing happens.
        public void Stop(object routine)
        {
            var calls = routine as Stack<IEnumerator>;
            if (calls == null) return;
            while (calls.Count > 0) (calls.Pop() as IDisposable)?.Dispose();
            _running.Remove(calls);
        }

        public void Step()
        {
            for (int i = _running.Count - 1; i >= 0; i--)
            {
                Stack<IEnumerator> calls = _running[i];
                try
                {
                    IEnumerator current = calls.Peek();
                    if (!current.MoveNext()) calls.Pop();
                    else if (current.Current is IEnumerator inner) calls.Push(inner);
                    if (calls.Count == 0) _running.RemoveAt(i);
                }
                catch (Exception error)
                {
                    Plugin.MyLog.LogError("[POMSix] " + error);
                    Stop(calls);
                }
            }
        }

        public static IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }
    }
}
