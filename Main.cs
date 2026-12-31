using System;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

namespace ChinaPopulationDecline
{
    public static class Main
    {
        internal static bool Enabled;
        internal static UnityModManager.ModEntry Entry;

        private static Harmony _harmony;
        private static bool _loggedError;

        public static bool Load(UnityModManager.ModEntry entry)
        {
            try
            {
                Entry = entry;
                _harmony = new Harmony(entry.Info.Id);

                entry.OnToggle = OnToggle;
                entry.OnUnload = OnUnload;
                entry.OnGUI = OnGUI;

                entry.Logger.Log("Loaded China Population Decline " + typeof(Main).Assembly.GetName().Version + ".");
                return true;
            }
            catch (Exception exception)
            {
                entry.Logger.Error("Failed to load China Population Decline: " + exception);
                return false;
            }
        }

        private static bool OnToggle(UnityModManager.ModEntry entry, bool value)
        {
            if (Enabled == value)
            {
                return true;
            }

            try
            {
                if (value)
                {
                    _harmony.PatchAll(typeof(Main).Assembly);
                    Enabled = true;
                }
                else
                {
                    Enabled = false;
                    _harmony.UnpatchAll(entry.Info.Id);
                }

                entry.Logger.Log("Enabled=" + Enabled + ". China target path: 1.30B by 2040, 1.25B by 2050, then about -0.39%/yr.");
                return true;
            }
            catch (Exception exception)
            {
                Enabled = false;
                try
                {
                    _harmony.UnpatchAll(entry.Info.Id);
                }
                catch
                {
                    // Preserve the original failure in the log.
                }

                entry.Logger.Error("Failed to toggle China Population Decline: " + exception);
                return false;
            }
        }

        private static bool OnUnload(UnityModManager.ModEntry entry)
        {
            return OnToggle(entry, false);
        }

        private static void OnGUI(UnityModManager.ModEntry entry)
        {
            GUILayout.Label("China population path:");
            GUILayout.Label("  1.30 billion by 1 Jan 2040");
            GUILayout.Label("  1.25 billion by 1 Jan 2050");
            GUILayout.Label("  Then continues declining at about 0.39%/yr.");
            GUILayout.Label("Monthly random variation is left intact.");
        }

        internal static void LogErrorOnce(Exception exception)
        {
            if (_loggedError)
            {
                return;
            }

            _loggedError = true;
            if (Entry != null)
            {
                Entry.Logger.Error("China Population Decline growth patch error (further errors suppressed): " + exception);
            }
        }
    }
}
