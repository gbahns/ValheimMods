using System;
using System.IO;
using BepInEx;
using UnityEngine;

namespace TheGreatestMap
{
    /// <summary>
    /// Saving the world on demand, for hosts whose panel stop is a hard kill and whose dedicated
    /// server ignores console input, so that a deploy can get a world save it has seen happen
    /// rather than hoping the last autosave was recent.
    ///
    /// <para>A file named "save-now" in BepInEx/config/TheGreatestMap/ makes the server save the
    /// world and every player's profile at once, then the file is deleted. A deploy script
    /// creates it and watches the console for the save. Server-only: it does nothing on a
    /// client, which has no world to write.</para>
    ///
    /// <para>There was a second half, "Server Autosave Minutes", adding a periodic save on top of
    /// vanilla's own. It was written for a host this project no longer rents, it was left at 0 in
    /// every profile it ever reached, and saving the world on a timer is not a map mod's job --
    /// vanilla already does it, and a host that needs more of it has its own setting for that.
    /// The trigger is kept because something depends on it: it is how a deploy knows the world
    /// reached disk before the process was killed.</para>
    /// </summary>
    internal static class ServerSave
    {
        private const string TriggerName = "save-now";
        private static float _nextCheck;

        private static string TriggerPath => Path.Combine(Paths.ConfigPath, "TheGreatestMap", TriggerName);

        internal static void Update()
        {
            if (ZNet.instance == null || !ZNet.instance.IsServer()) return;
            float now = Time.unscaledTime;
            if (now < _nextCheck) return;
            _nextCheck = now + 2f;

            try
            {
                string path = TriggerPath;
                if (File.Exists(path))
                {
                    File.Delete(path);
                    TheGreatestMapMod.Log.LogInfo("[TheGreatestMap] save-now trigger found: saving the world and player profiles.");
                    ZNet.instance.SaveWorldAndPlayerProfiles();
                }
            }
            catch (Exception e)
            {
                TheGreatestMapMod.Log.LogWarning($"[TheGreatestMap] save-now trigger failed: {e.Message}");
            }
        }
    }
}
