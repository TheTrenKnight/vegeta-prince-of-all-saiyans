// Caught never throws, and never changes what the catch block does next.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using VegetaMod.VegetaCode.Presentation;

namespace VegetaMod.VegetaCode.Characters
{
    public static class VegetaLog
    {
        private static readonly HashSet<string> s_seen = new HashSet<string>();
        private static readonly object s_lock = new object();

        public static void Caught(Exception ex, string owner, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0)
        {
            try
            {
                string key = owner + "." + member + ":" + line;
                lock (s_lock) { if (!s_seen.Add(key)) { return; } }
                GD.Print("[Vegeta] caught in " + owner + "." + member + " (line " + line + "): " + (ex == null ? "?" : ex.GetType().Name + ": " + ex.Message));
            }
            catch
            {
                // logging must never break the code it reports on
            }
        }
    }
}
