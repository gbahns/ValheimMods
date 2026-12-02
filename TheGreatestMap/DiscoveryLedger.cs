using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace TheGreatestMap
{
    /// <summary>
    /// What the player has actually found, and when. Four honest signals, nothing else:
    ///  1. interacted with it (picked, mined, read, used, opened);
    ///  2. it was under the crosshair within vanilla interaction range;
    ///  3. they looked straight at it with clear line of sight for a moment, within the
    ///     sighting distance for that kind of thing (a tower counts from further away than a
    ///     dandelion);
    ///  4. the wishbone they are wearing is pinging about it, which is the game itself saying
    ///     the thing is there -- the one signal nobody has to infer.
    /// No proximity radar: an object behind a tree or below the ground is never "found", unless
    /// the game has just told the player it is there, which is what the wishbone is for.
    /// Finds are forgotten after the memory window and are saved with the character so a
    /// relog inside the window does not lose them.
    /// </summary>
    internal static class DiscoveryLedger
    {
        private const int SaveVersion = 3; // 2: location center and radius per find; 3: cleared flag

        private static readonly Dictionary<string, Found> _pending = new Dictionary<string, Found>();
        private static readonly HashSet<string> _recorded = new HashSet<string>();
        // Large: RaycastNonAlloc returns an arbitrary subset when the buffer overflows, and the
        // nearest hit must never be the one left out.
        private static readonly RaycastHit[] _hits = new RaycastHit[256];
        private static float _nextScan;
        private static string _lookKey;
        private static float _lookSince;
        // Places keep their own dwell. They are found alongside what the crosshair is on rather
        // than instead of it: standing in a Fuling village with the crosshair on a berry bush is
        // still standing in a Fuling village, and one shared tracker would have let the bush
        // hold the village out for as long as you looked at it.
        private static string _placeKey;
        private static float _placeSince;

        internal static int PendingCount => _pending.Count;
        internal static int RecordedCount => _recorded.Count;
        internal static bool IsPending(string key) => key != null && _pending.ContainsKey(key);
        internal static bool IsRecorded(string key) => key != null && _recorded.Contains(key);

        internal static void Update()
        {
            if (!TgmConfig.RecordEnabled.Value) return;
            var player = Player.m_localPlayer;
            if (player == null) return;
            if (Time.time < _nextScan) return;
            _nextScan = Time.time + 0.2f;
            Prune();

            if (player.InInterior()) { _lookKey = null; return; }

            var hover = player.GetHoverObject();
            if (hover != null && Catalog.TryClassify(hover, out var hovered))
                MarkFound(hovered);

            // Before the camera is asked for. The wishbone needs no view of anything -- it
            // is the one find that works with your back turned and your head underwater --
            // and a frame with no camera yet must not cost it.
            Wishbone(player);

            var cam = GameCamera.instance;
            if (cam == null) return;
            int n = Physics.RaycastNonAlloc(cam.transform.position, cam.transform.forward, _hits,
                TgmConfig.MaxLookDistance(), Access.InteractMask(player));
            RaycastHit best = default;
            float bestDistance = float.MaxValue;
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                var hit = _hits[i];
                if (hit.collider == null || IsPlayerCollider(hit.collider, player)) continue;
                if (hit.distance < bestDistance) { bestDistance = hit.distance; best = hit; any = true; }
            }
            // What the crosshair is on, if the catalog knows it and it is near enough.
            if (any && Catalog.TryClassify(best.collider.gameObject, out var looked)
                && bestDistance <= TgmConfig.LookDistanceFor(looked))
            {
                if (looked.Key != _lookKey) { _lookKey = looked.Key; _lookSince = Time.time; }
                if (Time.time - _lookSince >= TgmConfig.LookDwell.Value) MarkFound(looked);
            }
            else _lookKey = null;

            // And what you are standing in front of. The crosshair may be on grass, on the sky
            // above the roofs, or on a goblin walking past, while a whole village fills the
            // view; a place is too big to aim at, so it is asked about directly.
            var place = Landmarks.Sighted(player, cam);
            if (place == null) { _placeKey = null; return; }
            if (place.Key != _placeKey) { _placeKey = place.Key; _placeSince = Time.time; }
            if (Time.time - _placeSince >= TgmConfig.LookDwell.Value) MarkFound(place);
        }

        /// <summary>
        /// What the wishbone is pinging about, taken from the game rather than from where the
        /// player happens to be standing.
        ///
        /// <para>Everything else in this ledger has to work out what was found, because looking
        /// at something is a guess about intent. This one does not: a wishbone is SE_Finder, and
        /// SE_Finder works by asking Beacon for the nearest beacon in range -- so the game is
        /// already holding the object, and the only honest thing to do is ask for the same list.
        /// Beacon.FindBeaconsInRange is public and static, so there is nothing to patch and
        /// nothing private to reach for. The beacon's own GameObject is the buried thing, which
        /// means the ordinary classifier names it, pictures it and files it by kind exactly as
        /// it would a vein somebody looked straight at.</para>
        ///
        /// <para>It fits "found, not detected" better than anything else here. This is not the
        /// mod sweeping the world for what it can see; it is the game ringing a bell in the
        /// player's ear to tell them something is under their feet. That is a find, and the
        /// marker goes at the thing rather than at the player, so there is no standing in the
        /// middle of the ping trying to judge the center of it.</para>
        ///
        /// <para>Everything downstream is unchanged: a switched-off kind is still refused, a
        /// Tier.Never group is still refused, and the find still waits for the map to come out
        /// before it is written. Being told where a thing is does not make it written down.</para>
        /// </summary>
        private static void Wishbone(Player player)
        {
            if (TgmConfig.RecordWishbone == null || !TgmConfig.RecordWishbone.Value) return;
            var seman = player.GetSEMan();
            if (seman == null) return;
            // Asked by type rather than by name hash. There is no SEMan.s_statusEffect for this
            // one to borrow, and a hardcoded hash of "Wishbone" is a guess about an asset name
            // that would fail silently the day it changed -- while anything that is an SE_Finder
            // is a finder whatever it is called, this mod's, a mod of somebody else's, or a
            // future one of the game's own.
            var effects = seman.GetStatusEffects();
            bool finding = false;
            for (int i = 0; effects != null && i < effects.Count && !finding; i++)
                finding = effects[i] is SE_Finder;
            if (!finding) return;

            _beacons.Clear();
            Beacon.FindBeaconsInRange(player.transform.position, _beacons);
            for (int i = 0; i < _beacons.Count; i++)
            {
                var beacon = _beacons[i];
                if (beacon == null) continue;
                if (Catalog.TryClassify(beacon.gameObject, out var found)) MarkFound(found);
            }
            _beacons.Clear();
        }

        // Reused rather than made each scan: this runs five times a second for as long as the
        // wishbone is worn, and the list is nearly always empty or holds one thing.
        private static readonly List<Beacon> _beacons = new List<Beacon>();

        private static bool IsPlayerCollider(Collider collider, Player player)
        {
            var body = collider.attachedRigidbody;
            if (body != null && body.gameObject == player.gameObject) return true;
            return collider.GetComponentInParent<Player>() == player;
        }

        /// <summary>
        /// You built it, so you have certainly found it. Placing a piece is the one discovery that
        /// needs no looking at: the portal you just raised goes straight into the ledger, and is
        /// written to the map under the usual rules, which in practice means the next time you take
        /// the map out, since both hands are busy while you are building. Only things the catalog
        /// recognizes are noted, and a house you build is not one of them, because a structure has
        /// to be part of a location the world generated.
        /// </summary>
        internal static void NotePlaced(GameObject go) => NoteInteraction(go);

        internal static void NoteInteraction(GameObject go)
        {
            if (!TgmConfig.RecordEnabled.Value) return;
            var player = Player.m_localPlayer;
            if (player == null || go == null || player.InInterior()) return;
            if (Catalog.TryClassify(go, out var found)) MarkFound(found);
        }

        /// <summary>
        /// Your own garden. What you planted you already know about, and a farm would otherwise put
        /// a marker on every carrot -- twenty-nine turnip plots within twenty meters of each other,
        /// on one real map, because planting a turnip grows the very same thing the wild one is.
        ///
        /// Two tests, and the second is the better one. A base is the game's own idea of one, the
        /// ground a workbench or fire keeps monsters out of. But a field often reaches past that,
        /// and the far end of it was being written down while the near end was not. Tilled ground
        /// settles it: somebody worked that soil, so whatever grows there was planted, wherever the
        /// workbench happens to stand.
        /// </summary>
        private static bool Planted(Found found) => Planted(found.Pos, found.Cat);

        /// <summary>
        /// Somebody's garden rather than a discovery: a growing thing on ground that was tilled,
        /// or standing inside a player's base.
        ///
        /// Both halves matter, and for a while only one of them was asked on the way out. A
        /// player wrote in to say the crop markers in his farm would not clear however much he
        /// walked over them, and clearing came only when he re-tilled the ground beneath -- his
        /// plot had been reshaped since the markers were written, so they sat on earth nobody
        /// had cultivated in weeks. Recording would have refused every one of them, because they
        /// are plainly inside his base; forgetting asked the narrower question and walked past.
        ///
        /// So the two ask the same thing now. Whatever this mod would decline to write down
        /// today is something it is willing to forget, which is the only version of this that
        /// can be explained to anybody in one sentence.
        /// </summary>
        internal static bool Planted(Vector3 pos, Category cat)
        {
            if (TgmConfig.RecordInBase != null && TgmConfig.RecordInBase.Value) return false;
            if (!Categories.IsGrown(cat)) return false;
            try
            {
                var ground = Heightmap.FindHeightmap(pos);
                if (ground != null && ground.IsCultivated(pos)) return true;
                // A collider test against the areas the game itself uses to call somewhere a
                // base, so it agrees with the player's own sense of where theirs ends. It only
                // sees what is loaded, which is no limit here: nothing is forgotten beyond the
                // ground around whoever is walking.
                return EffectArea.IsPointInsideArea(pos, EffectArea.Type.PlayerBase, 0f) != null;
            }
            catch (Exception) { return false; }
        }

        internal static void MarkFound(Found found)
        {
            if (found == null || string.IsNullOrEmpty(found.Key)) return;
            // A thing at Tier.Never is still classified -- that is what gives a marker somebody
            // wrote in an older version its name, its picture and a row it can be hidden from --
            // but it never becomes a find. Refused here rather than where the writing happens,
            // because a find is remembered in the character file until it is written or expires,
            // and the whole reason these are Never is that there are hundreds of them: letting
            // 850 heaps of stonework through would fill that memory with things waiting for a
            // decision that will never be made.
            if (Catalog.TierOf(found.Source) == Tier.Never) return;
            if (Planted(found)) return;
            // Correcting a marker that is already on the map is not recording a discovery, so it
            // does not wait for the pocket map to come out: the moment the place is seen, what the
            // map says about it can be made true. Writing a new marker still waits, as it should.
            ClientPins.CorrectDungeonIconNear(found, Mathf.Max(found.Radius, 20f));
            if (_recorded.Contains(found.Key)) return;
            if (_pending.TryGetValue(found.Key, out var existing))
            {
                // Seen again: the memory starts over, and what was seen is taken afresh. A portal
                // torn down and rebuilt under a new name keeps its place, so the pending find would
                // otherwise be written later under the name it had the first time.
                existing.FoundAt = DateTime.UtcNow.Ticks;
                existing.Name = found.Name;
                existing.Icon = found.Icon;
                existing.Pos = found.Pos;
                existing.Center = found.Center;
                existing.Radius = found.Radius;
                return;
            }
            found.FoundAt = DateTime.UtcNow.Ticks;
            _pending[found.Key] = found;
        }

        /// <summary>Finds still inside the memory window.</summary>
        internal static List<Found> Pending()
        {
            Prune();
            return new List<Found>(_pending.Values);
        }

        private static void Prune()
        {
            float minutes = TgmConfig.FoundMemoryMinutes.Value;
            if (minutes <= 0f || _pending.Count == 0) return;
            long cutoff = DateTime.UtcNow.Ticks - (long)(minutes * TimeSpan.TicksPerMinute);
            var expired = new List<string>();
            foreach (var kv in _pending) if (kv.Value.FoundAt < cutoff) expired.Add(kv.Key);
            foreach (var key in expired) _pending.Remove(key);
        }

        /// <summary>
        /// The thing was used up: mined to nothing, or picked and never growing back. Using it up
        /// is finding it, so it stays in memory like anything else found and is written down the
        /// next time the map comes out, crossed off when <paramref name="crossOff"/> says so. The
        /// same guards as any other interaction apply.
        /// </summary>
        internal static void NoteUsedUp(Found found, bool crossOff)
        {
            if (found == null || !TgmConfig.RecordEnabled.Value) return;
            var player = Player.m_localPlayer;
            if (player == null || player.InInterior()) return;
            MarkFound(found);
            if (crossOff && _pending.TryGetValue(found.Key, out var pending)) pending.Cleared = true;
        }

        /// <summary>Drop a pending find without recording it: the thing is gone for good.</summary>
        internal static void Forget(string key)
        {
            if (key != null) _pending.Remove(key);
        }

        internal static void MarkRecorded(string key)
        {
            _pending.Remove(key);
            _recorded.Add(key);
        }

        internal static void Clear()
        {
            _pending.Clear();
            _recorded.Clear();
            _lookKey = null;
            _placeKey = null;
        }

        internal static bool IsLocalAttacker(HitData hit)
        {
            return hit != null && Player.m_localPlayer != null && hit.GetAttacker() == Player.m_localPlayer;
        }

        // ── persistence in the character save ───────────────────────────────────────

        internal static string Serialize()
        {
            Prune();
            var pkg = new ZPackage();
            pkg.Write(SaveVersion);
            pkg.Write(_pending.Count);
            foreach (var f in _pending.Values)
            {
                pkg.Write(f.Key ?? "");
                pkg.Write((int)f.Cat);
                pkg.Write(f.Icon ?? "");
                pkg.Write(f.Name ?? "");
                pkg.Write(f.Pos);
                pkg.Write(f.FoundAt);
                pkg.Write(f.Center);
                pkg.Write(f.Radius);
                pkg.Write(f.Cleared);
            }
            return pkg.GetBase64();
        }

        internal static void Deserialize(string data)
        {
            if (string.IsNullOrEmpty(data)) return;
            try
            {
                var pkg = new ZPackage(data);
                int version = pkg.ReadInt();
                if (version < 1 || version > SaveVersion) return;
                int n = pkg.ReadInt();
                for (int i = 0; i < n; i++)
                {
                    var f = new Found
                    {
                        Key = pkg.ReadString(),
                        Cat = (Category)pkg.ReadInt(),
                        Icon = pkg.ReadString(),
                        Name = pkg.ReadString(),
                        Pos = pkg.ReadVector3(),
                        FoundAt = pkg.ReadLong(),
                    };
                    if (version >= 2)
                    {
                        f.Center = pkg.ReadVector3();
                        f.Radius = pkg.ReadSingle();
                    }
                    else
                    {
                        f.Center = f.Pos;
                    }
                    if (version >= 3) f.Cleared = pkg.ReadBool();
                    if (!string.IsNullOrEmpty(f.Key) && !_pending.ContainsKey(f.Key)) _pending[f.Key] = f;
                }
                Prune();
            }
            catch (Exception e)
            {
                TheGreatestMapMod.Log.LogWarning($"[TheGreatestMap] Could not read saved finds: {e.Message}");
            }
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.Save))]
    internal static class Player_Save_Finds_Patch
    {
        private static void Prefix(Player __instance)
        {
            if (__instance != Player.m_localPlayer || __instance.m_customData == null) return;
            __instance.m_customData[DiscoveryLedgerKeys.CustomData] = DiscoveryLedger.Serialize();
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.Load))]
    internal static class Player_Load_Finds_Patch
    {
        private static void Postfix(Player __instance)
        {
            if (__instance.m_customData != null && __instance.m_customData.TryGetValue(DiscoveryLedgerKeys.CustomData, out var data))
                DiscoveryLedger.Deserialize(data);
        }
    }

    internal static class DiscoveryLedgerKeys
    {
        internal const string CustomData = "TheGreatestMap.Found";
    }

    // ── interaction signals ────────────────────────────────────────────────────────

    [HarmonyPatch(typeof(Pickable), nameof(Pickable.Interact))]
    internal static class Pickable_Interact_Patch
    {
        // Classified before the pick, because afterwards a plant that never grows back no longer
        // counts as anything findable, which is the whole point.
        private static void Prefix(Pickable __instance, Humanoid character, ref Found __state)
        {
            __state = null;
            if (__instance == null || character == null || character != Player.m_localPlayer) return;
            DiscoveryLedger.NoteInteraction(__instance.gameObject);
            if (__instance.m_respawnTimeMinutes <= 0f && Catalog.TryClassify(__instance.gameObject, out var found))
                __state = found;
        }

        /// <summary>
        /// Picking the last of something that never grows back crosses its marker off, for
        /// everyone. With no marker yet, the find is kept and written down crossed off the next
        /// time the map comes out, so the record of where it was is not lost.
        /// </summary>
        private static void Postfix(bool __result, Found __state)
        {
            if (!__result || __state == null) return;
            if (ClientPins.MarkCleared(__state.Icon, __state.Pos, 2f))
            {
                DiscoveryLedger.Forget(__state.Key);
                TheGreatestMapMod.Message($"Picked the last of the {__state.Name}; marked as cleared.", console: false);
                return;
            }
            DiscoveryLedger.NoteUsedUp(__state, crossOff: true);
        }
    }

    // Mining a deposit out removes it from the world. The same shape as picking a plant that never
    // grows back: its marker is crossed off rather than erased, so the record of where it was is
    // kept, and nothing is suppressed, so an ore vein that reappears is recorded again.
    internal static class Mined
    {
        internal static void Gone(GameObject go)
        {
            if (Player.m_localPlayer == null || go == null) return;
            if (!Catalog.TryClassify(go, out var found)) return;
            bool crossOff = CrossesOff(go);
            if (crossOff && ClientPins.MarkCleared(found.Icon, found.Pos, 6f))
            {
                DiscoveryLedger.Forget(found.Key); // its marker is already there, now crossed off
                TheGreatestMapMod.Message($"Mined out the {found.Name}; marked as cleared.", console: false);
                return;
            }
            // Not on the map yet: remembered, and written down (crossed off where that applies)
            // the next time the map comes out, rather than forgotten because it is gone.
            DiscoveryLedger.NoteUsedUp(found, crossOff);
        }

        /// <summary>
        /// Copper and silver each have a switch of their own, off by default; everything else that
        /// runs out is crossed off. Told apart by what the deposit yields, as deposits are everywhere
        /// else, so a renamed or fractured copy is still copper.
        /// </summary>
        private static bool CrossesOff(GameObject go)
        {
            string yield = Catalog.DepositYield(go);
            if (string.Equals(yield, "CopperOre", StringComparison.OrdinalIgnoreCase))
                return TgmConfig.CrossOffMinedCopper != null && TgmConfig.CrossOffMinedCopper.Value;
            if (string.Equals(yield, "SilverOre", StringComparison.OrdinalIgnoreCase))
                return TgmConfig.CrossOffMinedSilver != null && TgmConfig.CrossOffMinedSilver.Value;
            return true;
        }
    }

    [HarmonyPatch(typeof(MineRock5), nameof(MineRock5.Damage))]
    internal static class MineRock5_Damage_Patch
    {
        // One prefix only: Harmony finds patch methods by name, so an overload would be ambiguous.
        // The deposit is noted as found on the way in, and remembered so the postfix can tell
        // whether this blow was the one that finished it.
        private static void Prefix(MineRock5 __instance, HitData hit, ref GameObject __state)
        {
            __state = null;
            if (__instance == null || !DiscoveryLedger.IsLocalAttacker(hit)) return;
            DiscoveryLedger.NoteInteraction(__instance.gameObject);
            __state = __instance.gameObject;
        }

        private static void Postfix(MineRock5 __instance, GameObject __state)
        {
            if (__state == null || __instance == null) return;
            if (Access.RockAllDestroyed(__instance)) Mined.Gone(__state);
        }
    }

    [HarmonyPatch(typeof(MineRock), nameof(MineRock.Damage))]
    internal static class MineRock_Damage_Patch
    {
        private static void Prefix(MineRock __instance, HitData hit, ref GameObject __state)
        {
            __state = null;
            if (__instance == null || !DiscoveryLedger.IsLocalAttacker(hit)) return;
            DiscoveryLedger.NoteInteraction(__instance.gameObject);
            __state = __instance.gameObject;
        }

        // Old-style deposits mine out the same way, and whichever kind tin turns out to be is
        // covered. The damage runs through an RPC on the owner, so the check is a moment late
        // on someone else's deposit; it still lands before the next blow.
        private static void Postfix(MineRock __instance, GameObject __state)
        {
            if (__state == null || __instance == null) return;
            if (Access.MineRockAllDestroyed(__instance)) Mined.Gone(__state);
        }
    }

    [HarmonyPatch(typeof(Destructible), nameof(Destructible.Destroy))]
    internal static class Destructible_Destroy_Patch
    {
        private static void Prefix(Destructible __instance, HitData hit)
        {
            if (__instance == null || !DiscoveryLedger.IsLocalAttacker(hit)) return;
            if (BreaksOpen(__instance)) return;
            Mined.Gone(__instance.gameObject);
        }

        /// <summary>
        /// A whole copper deposit or silver vein is destroyed by its first blow, and the game puts a
        /// fractured copy in its place, which is the part you actually mine. That is the deposit
        /// breaking open, not running out, so it must not cross the marker off; the fractured copy
        /// does that when it is finished. Anything replaced by something mineable counts.
        /// </summary>
        private static bool BreaksOpen(Destructible destructible)
        {
            var next = destructible.m_spawnWhenDestroyed;
            if (next == null) return false;
            return next.GetComponentInChildren<MineRock5>(true) != null
                || next.GetComponentInChildren<MineRock>(true) != null
                || next.GetComponentInChildren<Destructible>(true) != null;
        }
    }

    [HarmonyPatch(typeof(Destructible), nameof(Destructible.Damage))]
    internal static class Destructible_Damage_Patch
    {
        private static void Prefix(Destructible __instance, HitData hit)
        {
            if (DiscoveryLedger.IsLocalAttacker(hit)) DiscoveryLedger.NoteInteraction(__instance.gameObject);
        }
    }

    [HarmonyPatch(typeof(RuneStone), nameof(RuneStone.Interact))]
    internal static class RuneStone_Interact_Patch
    {
        private static void Prefix(RuneStone __instance, Humanoid character)
        {
            if (character != null && character == Player.m_localPlayer) DiscoveryLedger.NoteInteraction(__instance.gameObject);
        }
    }

    [HarmonyPatch(typeof(Vegvisir), nameof(Vegvisir.Interact))]
    internal static class Vegvisir_Interact_Patch
    {
        private static void Prefix(Vegvisir __instance, Humanoid character)
        {
            if (character != null && character == Player.m_localPlayer) DiscoveryLedger.NoteInteraction(__instance.gameObject);
        }
    }

    [HarmonyPatch(typeof(Teleport), nameof(Teleport.Interact))]
    internal static class Teleport_Interact_Patch
    {
        private static void Prefix(Teleport __instance, Humanoid character)
        {
            if (character != null && character == Player.m_localPlayer) DiscoveryLedger.NoteInteraction(__instance.gameObject);
        }
    }

    [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.Interact))]
    internal static class TeleportWorld_Interact_Patch
    {
        private static void Prefix(TeleportWorld __instance, Humanoid human)
        {
            if (human != null && human == Player.m_localPlayer) DiscoveryLedger.NoteInteraction(__instance.gameObject);
        }
    }

    // Opening a chest, harvesting a beehive or using a door inside a ruin is as good a sign of
    // having found it as any; the first two also count as having searched the building.
    [HarmonyPatch(typeof(Container), nameof(Container.Interact))]
    internal static class Container_Interact_Patch
    {
        private static void Prefix(Container __instance, Humanoid character)
        {
            if (character == null || character != Player.m_localPlayer) return;
            DiscoveryLedger.NoteInteraction(__instance.gameObject);
            Searched.OnSearched(__instance.gameObject);
        }
    }

    [HarmonyPatch(typeof(Beehive), nameof(Beehive.Interact))]
    internal static class Beehive_Interact_Patch
    {
        private static void Prefix(Beehive __instance, Humanoid character)
        {
            if (character == null || character != Player.m_localPlayer) return;
            DiscoveryLedger.NoteInteraction(__instance.gameObject);
            Searched.OnSearched(__instance.gameObject);
        }
    }

    [HarmonyPatch(typeof(Door), nameof(Door.Interact))]
    internal static class Door_Interact_Patch
    {
        private static void Prefix(Door __instance, Humanoid character)
        {
            if (character != null && character == Player.m_localPlayer) DiscoveryLedger.NoteInteraction(__instance.gameObject);
        }
    }

    // Building something is a discovery you cannot miss, and it is the only one where nothing has
    // to be looked at. SetCreator runs once, on the freshly placed piece, and only for a piece a
    // player put down, which makes it the natural place to notice.
    [HarmonyPatch(typeof(Piece), nameof(Piece.SetCreator))]
    internal static class Piece_SetCreator_Patch
    {
        private static void Postfix(Piece __instance)
        {
            if (__instance == null || Player.m_localPlayer == null) return;
            if (__instance.GetCreator() != Player.m_localPlayer.GetPlayerID()) return;
            // Raising a portal where one was just taken down has to undo that memory, or the new
            // one is mistaken for the old one's ghost and hidden.
            if (__instance.GetComponent<TeleportWorld>() != null) Portals.NoteBuilt(__instance.transform.position);
            DiscoveryLedger.NotePlaced(__instance.gameObject);
        }
    }
}
