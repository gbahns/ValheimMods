using System;
using UnityEngine;

namespace TheGreatestMap
{
    /// <summary>
    /// Why the connection dropped, written down while it happens.
    ///
    /// A player thrown off a server sees "Lost connection", and the server says only "ZRpc
    /// timeout detected": it stopped hearing from that client for thirty seconds. Three very
    /// different faults look identical from there -- the client froze, the client was paused
    /// (a frozen client sends nothing, because ZNet's heartbeat counts in scaled time), or the
    /// packets simply stopped arriving. Guessing between them from the outside is how an evening
    /// disappears.
    ///
    /// So this watches how long a frame took and says something only when one is alarming. The
    /// line carries the wall clock, because the server's log has timestamps and this mod's does
    /// not, and lining the two up is the whole point.
    ///
    /// It used to report long pauses too, and that half has done its work and gone. It answered
    /// the question it was asked -- a pause cannot cost a connection, because the pong that
    /// resets the server's timeout is sent from the receive handler whenever a package arrives
    /// rather than on a timer, so even a frozen client still replies. Once that was known the
    /// lines said nothing, and with the map pausing the game by design they said it every time
    /// anybody opened the map.
    ///
    /// Quiet when nothing is wrong: no line is written for a healthy frame, and the cost is two
    /// comparisons.
    ///
    /// It also waits for the game to be running before it judges anything, which it did not, and
    /// so spent every server start shouting about the world being loaded. Valheim loads a world
    /// on the main thread in one unbroken frame -- 1.8 million objects, eight seconds of it, then
    /// Unity's own unused-asset sweep on the end -- and from in here that is indistinguishable
    /// from the game having frozen. The warning named twenty-one seconds, said a connection dies
    /// at thirty, and pointed at nothing: there is no connection to lose yet, and no fault.
    ///
    /// A warning that fires on every single restart is worse than no warning. It is read once,
    /// understood to be noise, and then not read on the day it is about something -- and in the
    /// meantime it sends whoever is looking into the wrong half of the boot.
    /// </summary>
    internal static class Watchdog
    {
        /// <summary>
        /// A frame this long is a stall a player would notice. Half a second rather than a whole
        /// one: the point is to catch the thing before it grows into a disconnect, and a report
        /// that only fires at the catastrophic end tells you nothing about what led there.
        /// </summary>
        private const float StallSeconds = 0.5f;

        /// <summary>
        /// How long the game has to keep up before a long frame counts as a stall rather than as
        /// the game still arriving. Two seconds is about sixty frames on the server's capped
        /// clock: long enough that loading is certainly over, short enough that a freeze in the
        /// first moments of play is still caught.
        ///
        /// <para>Measured in frames that were themselves healthy, not in wall clock. A stretch
        /// of time is no evidence the game is running -- the twenty-one second load is a stretch
        /// of time -- whereas sixty frames in a row under half a second each is exactly that.
        /// </para>
        /// </summary>
        private const float WarmupSeconds = 2f;

        private static float _lastFrame;
        private static float _worst;
        private static float _healthy;
        private static bool _running;

        internal static void Reset()
        {
            _lastFrame = 0f;
            _worst = 0f;
            _healthy = 0f;
            _running = false;
        }

        private static string Now => DateTime.Now.ToString("HH:mm:ss");

        internal static void Update()
        {
            float now = Time.unscaledTime;

            if (_lastFrame > 0f)
            {
                float gap = now - _lastFrame;
                if (gap < StallSeconds)
                {
                    // Healthy, and the only thing that can vouch for the game being up.
                    if (!_running)
                    {
                        _healthy += gap;
                        if (_healthy >= WarmupSeconds) _running = true;
                    }
                }
                else if (_running)
                {
                    if (gap > _worst) _worst = gap;
                    TheGreatestMapMod.Log.LogWarning(
                        $"[TheGreatestMap] {Now} the game stopped for {gap:0.0} s (worst so far {_worst:0.0} s). " +
                        "A stop of 30 s is long enough for the server to close the connection.");
                }
                else
                {
                    // Still arriving. Said rather than swallowed, because how long a world takes
                    // to load is worth knowing -- it is the larger half of a server start -- and
                    // because a line that explains its own silence is easier to trust than one
                    // that is simply missing. Not a warning: nothing is wrong and nobody is
                    // connected to be thrown off.
                    _healthy = 0f;
                    if (gap >= 1f)
                        TheGreatestMapMod.Log.LogInfo(
                            $"[TheGreatestMap] {Now} {gap:0.0} s of loading before the game started running. " +
                            "Not a stall: watching for those starts once the game keeps up.");
                }
            }
            _lastFrame = now;
        }
    }
}
