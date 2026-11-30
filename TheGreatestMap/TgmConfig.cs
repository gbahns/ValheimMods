using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace TheGreatestMap
{
    /// <summary>All configuration entries. Bind() once from TheGreatestMapMod.Awake.</summary>
    internal static class TgmConfig
    {
        // ── Keys ────────────────────────────────────────────────────────────────────
        internal static ConfigEntry<KeyboardShortcut> TakeOutMapKey;
        internal static ConfigEntry<KeyboardShortcut> SyncTableKey;
        internal static ConfigEntry<KeyboardShortcut> LegendKey;
        internal static ConfigEntry<KeyboardShortcut> HighlightPlayersKey;
        internal static ConfigEntry<bool> ShowMessages;

        // ── Sharing rules (server-synced) ───────────────────────────────────────────
        internal static ConfigEntry<bool> LockConfiguration;
        internal static ConfigEntry<SharingMode> SharingMode;
        internal static ConfigEntry<bool> AllowErasingMarkers;
        internal static ConfigEntry<bool> RequireMapOutToEdit;
        internal static ConfigEntry<bool> RequireMapOutToRecord;
        internal static ConfigEntry<int> CrossOffMinedDownTo;
        internal static ConfigEntry<float> ExchangeRadius;
        internal static ConfigEntry<float> ExchangeCooldown;
        internal static ConfigEntry<bool> ExchangeExploration;

        // ── what to draw ────────────────────────────────────────────────────────────
        internal static readonly Dictionary<Category, ConfigEntry<bool>> ShowKind = new Dictionary<Category, ConfigEntry<bool>>();
        internal static ConfigEntry<string> HiddenIcons;
        internal static ConfigEntry<string> IconSizes;
        internal static ConfigEntry<TypeOrder> TypeRowOrder;
        internal static ConfigEntry<bool> ShowCounts;
        internal static ConfigEntry<bool> SplitPlantsByFarming;
        internal static ConfigEntry<string> VanillaPinNames;
        internal static ConfigEntry<bool> HideVanillaControls;
        internal static ConfigEntry<bool> PingRow;
        internal static ConfigEntry<string> HiddenLandmarks;
        internal static ConfigEntry<bool> PauseWhileMapOpen;
        internal static ConfigEntry<bool> ShowPauseButton;
        internal static ConfigEntry<bool> MarkerButton;
        internal static ConfigEntry<float> MarkerButtonOffsetX;
        internal static ConfigEntry<float> MarkerButtonOffsetY;
        internal static ConfigEntry<bool> MarkerButtonAtBottom;
        internal static ConfigEntry<float> PauseButtonOffsetX;
        internal static ConfigEntry<float> PauseButtonOffsetY;
        internal static ConfigEntry<bool> ClipMinimapMarkers;
        internal static ConfigEntry<bool> MarkerTooltips;
        internal static ConfigEntry<bool> MapOutStatusIcon;
        internal static ConfigEntry<bool> HighlightPlayersHidesOthers;
        internal static ConfigEntry<Color> HighlightPlayersColor;
        internal static ConfigEntry<int> HighlightPlayersSize;
        internal static ConfigEntry<bool> CustomBossMarkers;
        internal static ConfigEntry<bool> CustomHildirMarkers;
        internal static ConfigEntry<string> MapExtraSize;
        internal static ConfigEntry<bool> MapResizeShowsMore;
        internal static ConfigEntry<string> MapPosition;
        internal static ConfigEntry<string> LegendSize;
        internal static ConfigEntry<string> LegendPosition;
        internal static ConfigEntry<bool> ShowAllMarkers;
        internal static ConfigEntry<bool> ShowManualFromOthers;
        internal static ConfigEntry<float> RevealCrossedOff;
        internal static ConfigEntry<bool> PulseCrossedOff;
        internal static ConfigEntry<int> CrossedOffFade;
        internal static ConfigEntry<bool> ShowClearedDeposits;
        internal static ConfigEntry<string> HiddenCleared;
        internal static ConfigEntry<string> HiddenSearched;
        internal static ConfigEntry<float> RevealNewMarkers;
        internal static ConfigEntry<float> ShowHiddenWithin;
        internal static ConfigEntry<bool> ThinMarkers;
        internal static ConfigEntry<float> ThinSpacing;
        internal static ConfigEntry<int> MostMarkersDrawn;
        internal static ConfigEntry<Color> PortalColor;
        internal static ConfigEntry<Color> StonePortalColor;
        internal static ConfigEntry<Color> PortalPulseColor;
        internal static ConfigEntry<float> PortalPulseSeconds;
        internal static ConfigEntry<PortalLook> PortalLook;
        internal static ConfigEntry<string> HiddenPlaces;
        internal static ConfigEntry<string> HiddenOwnIcons;
        internal static ConfigEntry<string> HiddenBiomes;
        internal static ConfigEntry<bool> ShowPrefabNames;
        private static HashSet<string> _hiddenIconKeys;
        private static HashSet<string> _hiddenPlaceKeys;
        private static HashSet<string> _hiddenOwnIconKeys;
        private static HashSet<string> _hiddenBiomeKeys;

        private static HashSet<string> HiddenIconKeys()
        {
            if (_hiddenIconKeys == null)
            {
                _hiddenIconKeys = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
                foreach (var raw in (HiddenIcons.Value ?? "").Split(','))
                {
                    string key = IconRegistry.Normalize(raw);
                    if (key != null) _hiddenIconKeys.Add(key);
                }
            }
            return _hiddenIconKeys;
        }

        /// <summary>True if this marker icon is on the player's hidden list (item names or icon keys).</summary>
        internal static bool IsIconHidden(string icon)
        {
            string k = IconRegistry.Normalize(icon);
            return k != null && HiddenIconKeys().Contains(k);
        }

        internal static int HiddenIconCount() => HiddenIconKeys().Count;

        /// <summary>Put an icon on the hidden list (saved to the config file at once).</summary>
        internal static void AddHiddenIcon(string icon)
        {
            string key = IconRegistry.Normalize(icon);
            if (key == null || IsIconHidden(key)) return;
            string entry = key.StartsWith("item:") ? key.Substring(5) : key; // the documented forms: Dandelion, pin:Icon1
            string current = (HiddenIcons.Value ?? "").Trim();
            HiddenIcons.Value = current.Length == 0 ? entry : current + "," + entry;
        }

        /// <summary>
        /// Take an icon back off the hidden list. The list is rewritten from what is left rather
        /// than cut out of the text, because it is text a player can edit: somebody who typed
        /// "Dandelion, dandelion" has one icon hidden and two words saying so, and removing one
        /// word would leave the icon hidden by the other.
        /// </summary>
        internal static void RemoveHiddenIcon(string icon)
        {
            string key = IconRegistry.Normalize(icon);
            if (key == null || !IsIconHidden(key)) return;
            var keep = new List<string>();
            foreach (var k in HiddenIconKeys())
            {
                if (IconRegistry.SameKey(k, key)) continue;
                keep.Add(k.StartsWith("item:") ? k.Substring(5) : k);   // the documented forms again
            }
            HiddenIcons.Value = string.Join(",", keep.ToArray());
        }

        private static HashSet<string> HiddenBiomeKeys()
        {
            if (_hiddenBiomeKeys == null)
            {
                _hiddenBiomeKeys = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
                foreach (var raw in (HiddenBiomes == null ? "" : HiddenBiomes.Value ?? "").Split(','))
                {
                    string key = raw.Trim();
                    if (key.Length > 0) _hiddenBiomeKeys.Add(key);
                }
            }
            return _hiddenBiomeKeys;
        }

        /// <summary>Is this kind switched off in this biome? Written by the marker list's rows.</summary>
        internal static bool IsBiomeHidden(Category kind, Heightmap.Biome biome) =>
            HiddenBiomeKeys().Count > 0 && HiddenBiomeKeys().Contains(Biomes.Key(kind, biome));

        internal static int HiddenBiomeCount() => HiddenBiomeKeys().Count;

        internal static void SetBiomeHidden(Category kind, Heightmap.Biome biome, bool hidden)
        {
            if (HiddenBiomes == null || IsBiomeHidden(kind, biome) == hidden) return;
            string key = Biomes.Key(kind, biome);
            var keep = new List<string>();
            foreach (var k in HiddenBiomeKeys())
                if (!string.Equals(k, key, System.StringComparison.OrdinalIgnoreCase)) keep.Add(k);
            if (hidden) keep.Add(key);
            HiddenBiomes.Value = string.Join(",", keep.ToArray());
        }

        private static HashSet<string> HiddenOwnIconKeys()
        {
            if (_hiddenOwnIconKeys == null)
            {
                _hiddenOwnIconKeys = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
                foreach (var raw in (HiddenOwnIcons == null ? "" : HiddenOwnIcons.Value ?? "").Split(','))
                {
                    string key = IconRegistry.Normalize(raw);
                    if (key != null) _hiddenOwnIconKeys.Add(key);
                }
            }
            return _hiddenOwnIconKeys;
        }

        /// <summary>
        /// Is this picture switched off on markers nobody recorded -- the ones a player placed?
        ///
        /// <para>Apart from <see cref="IsIconHidden"/> for the same reason places are: a picture
        /// is not one thing. Structures wear vanilla's house pin because the game draws no
        /// picture of an abandoned farm, so one list covering both made the marker list's House
        /// row -- counted and labelled for the handful of house pins a player had placed -- take
        /// 218 recorded structures down with it, and the kind switch for Structures take the
        /// player's own house pins.</para>
        /// </summary>
        internal static bool IsOwnIconHidden(string icon)
        {
            string k = IconRegistry.Normalize(icon);
            return k != null && HiddenOwnIconKeys().Contains(k);
        }

        internal static int HiddenOwnIconCount() => HiddenOwnIconKeys().Count;

        internal static void SetOwnIconHidden(string icon, bool hidden)
        {
            string key = IconRegistry.Normalize(icon);
            if (key == null || HiddenOwnIcons == null || IsOwnIconHidden(key) == hidden) return;
            var keep = new List<string>();
            foreach (var k in HiddenOwnIconKeys())
                if (!IconRegistry.SameKey(k, key)) keep.Add(k.StartsWith("item:") ? k.Substring(5) : k);
            if (hidden) keep.Add(key.StartsWith("item:") ? key.Substring(5) : key);
            HiddenOwnIcons.Value = string.Join(",", keep.ToArray());
        }

        private static HashSet<string> HiddenPlaceKeys()
        {
            if (_hiddenPlaceKeys == null)
            {
                _hiddenPlaceKeys = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
                foreach (var raw in ((HiddenPlaces != null ? HiddenPlaces.Value : null) ?? "").Split(','))
                {
                    string key = IconRegistry.Normalize(raw);
                    if (key != null) _hiddenPlaceKeys.Add(key);
                }
            }
            return _hiddenPlaceKeys;
        }

        /// <summary>
        /// True if this is one of the places the game marks itself that the player has switched
        /// off: a boss altar, one of Hildir's errands.
        ///
        /// <para>Kept apart from the hidden icons on purpose. A place is not a kind of thing. The
        /// picture one wears is borrowed from a trophy, and a player hiding that trophy is saying
        /// something about trophies -- taking the game's own pin off an altar because of it is a
        /// surprise, and it is one a player reported within a minute of meeting it: the altar's
        /// own pin went with the marker and there was no obvious way back.</para>
        /// </summary>
        internal static bool IsPlaceHidden(string icon)
        {
            string k = IconRegistry.Normalize(icon);
            return k != null && HiddenPlaceKeys().Contains(k);
        }

        internal static int HiddenPlaceCount() => HiddenPlaceKeys().Count;

        internal static void SetPlaceHidden(string icon, bool hidden)
        {
            string key = IconRegistry.Normalize(icon);
            if (key == null || HiddenPlaces == null || IsPlaceHidden(key) == hidden) return;
            var keep = new List<string>();
            foreach (var k in HiddenPlaceKeys())
                if (!IconRegistry.SameKey(k, key)) keep.Add(k.StartsWith("item:") ? k.Substring(5) : k);
            if (hidden) keep.Add(key.StartsWith("item:") ? key.Substring(5) : key);
            HiddenPlaces.Value = string.Join(",", keep.ToArray());
        }

        internal static int HiddenKindCount()
        {
            int n = 0;
            foreach (var entry in ShowKind.Values) if (!entry.Value) n++;
            return n;
        }

        /// <summary>Clear the hidden icons, switch every kind back on and undo the master hide.</summary>
        /// <summary>
        /// One-time: take the five placeable pictures out of Hidden Icons and put them on the
        /// list that is about markers a player placed. Runs on every load and finds nothing after
        /// the first, which is cheaper than remembering that it ran.
        /// </summary>
        private static void MoveOwnPicturesOut()
        {
            if (HiddenIcons == null || HiddenOwnIcons == null) return;
            var moved = new List<string>();
            for (int type = (int)Minimap.PinType.Icon0; type <= (int)Minimap.PinType.Icon4; type++)
            {
                string key = IconRegistry.KeyForVanilla(type);
                if (IsIconHidden(key)) moved.Add(key);
            }
            if (moved.Count == 0) return;
            foreach (var key in moved)
            {
                RemoveHiddenIcon(key);
                _hiddenIconKeys = null;
                SetOwnIconHidden(key, true);
                _hiddenOwnIconKeys = null;
            }
            TheGreatestMapMod.Log.LogInfo(
                $"[TheGreatestMap] Moved {moved.Count} picture(s) from Hidden Icons to the list about markers you " +
                "placed: " + string.Join(", ", moved.ToArray()) + ". The two used to be one list, so switching off " +
                "the House row under Yours also hid every recorded structure.");
        }

        internal static void ShowEverything()
        {
            // Before anything is written, so it can be taken back: see PutBack, and the reason
            // this is here rather than at the three places that ask for it -- a way of showing
            // everything that forgot to stash would be a one-way door again.
            PutBack.Take();
            Focus.Clear();
            // Here for the same reason. Every caller used to do this itself, immediately before
            // calling this, which is three chances to leave one out.
            ViewPrefs.Clear();
            if (!string.IsNullOrEmpty(HiddenIcons.Value)) HiddenIcons.Value = "";
            if (HiddenPlaces != null && !string.IsNullOrEmpty(HiddenPlaces.Value)) HiddenPlaces.Value = "";
            if (HiddenOwnIcons != null && !string.IsNullOrEmpty(HiddenOwnIcons.Value)) HiddenOwnIcons.Value = "";
            if (HiddenBiomes != null && !string.IsNullOrEmpty(HiddenBiomes.Value)) HiddenBiomes.Value = "";
            foreach (var entry in ShowKind.Values) if (!entry.Value) entry.Value = true;
            if (ShowAllMarkers != null && !ShowAllMarkers.Value) ShowAllMarkers.Value = true;
            // Worked-out deposits too. This was the one switch that hid markers and was not put
            // back here, although AnythingHidden below has always counted it -- so the mod would
            // say something was hidden, be asked to show everything, and go on hiding it.
            if (ShowClearedDeposits != null && !ShowClearedDeposits.Value) ShowClearedDeposits.Value = true;
            // And the world's landmarks, which are hidden by a list of their own.
            WorldPins.ShowAll();
            CrossedOff.ShowAll();
        }

        /// <summary>
        /// Put each saved Catalog line into the order this version ships it in, once.
        ///
        /// <para>The order of those lines meant nothing until the marker list learned to read it
        /// for its progression order, so a line saved by an older version carries whatever order
        /// that version happened to ship -- thistles before dandelions, the mountain's silver
        /// before the swamp's iron -- and a saved line always beats a new default, so nobody
        /// would ever see the order come right. Nobody chose the old one, so nothing is lost by
        /// putting it straight.</para>
        ///
        /// <para>Once, and stamped with the version that did it: afterwards the order is the
        /// player's, and reordering a line reorders the list, which is the whole point of reading
        /// the order from here rather than from a table of our own. Every entry survives exactly
        /// as written -- renamed, given an icon, or one the player added themselves.</para>
        /// </summary>
        private static void OrderTheCatalogOnce()
        {
            string stamp = Progress.CatalogOrdered;
            try
            {
                if (!string.IsNullOrEmpty(stamp)
                    && new System.Version(stamp) >= new System.Version(TheGreatestMapMod.ModVersion)) return;
            }
            catch (Exception) { /* unreadable stamp: do it again, which costs nothing */ }

            var moved = new List<string>();
            foreach (var kv in CategoryPrefabs)
            {
                string was = kv.Value.Value;
                string now = Catalog.InDefaultOrder(was, Categories.DefaultPrefabs(kv.Key));
                if (string.Equals(was, now, StringComparison.Ordinal)) continue;
                kv.Value.Value = now;
                moved.Add(Categories.Label(kv.Key));
            }
            Progress.CatalogOrdered = TheGreatestMapMod.ModVersion;
            if (moved.Count > 0)
                TheGreatestMapMod.Log.LogInfo(
                    "[TheGreatestMap] Put these Catalog lines back into the order this version ships them in, so the " +
                    "marker list can read a progression order off them: " + string.Join(", ", moved.ToArray()) +
                    ". Every entry is still there, exactly as it was written; only the order moved, and only this once.");
        }

        /// <summary>
        /// Icons this mod shipped for a thing and then changed its mind about: the prefab, what
        /// was on it before, and what it should be. A saved Catalog line always beats a new
        /// default -- which is right, since the line is where a player says what they want -- so
        /// without this a correction reaches nobody who had already run the mod.
        ///
        /// <para>Only a line that still says character for character what this mod wrote is
        /// touched, which is the one case where nobody has chosen anything, and only once: the
        /// correction is written down afterwards, so a player who sets the old picture back keeps
        /// it. An entry can be dropped from here once no map in the wild can still be carrying
        /// it, like the passes in <see cref="Migrations"/>.</para>
        /// </summary>
        private static readonly string[][] ShippedIcons =
        {
            // The skeleton trophy is what a burial chamber wears. An evil bone pile wearing it
            // too meant one picture for two different things, which is the map answering the
            // question wrong rather than not answering it.
            new[] { "Spawners", "BonePileSpawner", "TrophySkeleton", "BoneFragments" },
            // The draugr trophy was on the sunken crypts and on the draugr piles, which made one
            // picture mean a dungeon in the swamp or a nest in it. Iron scrap is what a sunken
            // crypt is full of.
            new[] { "Dungeons", "SunkenCrypt4", "TrophyDraugr", "IronScrap" },
            // The three places Hildir sends you wore their own locations' map pictures, and the
            // game has one for the cavern and none for the other two -- so two of the three asked
            // for a sprite that does not exist and said so at every login. The trophy of whoever
            // waits inside says what the place is for and tells the three apart.
            new[] { "Hildir Quests", "Hildir_cave", "loc:Hildir_cave", "TrophyCultist_Hildir" },
            new[] { "Hildir Quests", "Hildir_crypt", "loc:Hildir_crypt", "TrophySkeletonHildir" },
            new[] { "Hildir Quests", "Hildir_plainsfortress", "loc:Hildir_plainsfortress", "TrophyGoblinBruteBrosBrute" },
            // And from her camp's picture, which an unreleased build put in those two lines for a
            // day. Published nowhere, so this is only for the maps it was tested on -- and it is
            // the reason the record below is kept per correction rather than per icon.
            new[] { "Hildir Quests", "Hildir_crypt", "loc:Hildir_camp", "TrophySkeletonHildir" },
            new[] { "Hildir Quests", "Hildir_plainsfortress", "loc:Hildir_camp", "TrophyGoblinBruteBrosBrute" },
            // Iron scrap was on the sunken crypts and on the muddy scrap piles, which made one
            // picture mean a dungeon in the swamp or a buried iron deposit in it -- the same
            // collision the draugr trophy made above, one correction later. The scrap has the
            // better claim: a scrap pile is iron and nothing else, while a crypt has a key that
            // nothing else in the game is about.
            new[] { "Dungeons", "SunkenCrypt4", "IronScrap", "CryptKey" },
            // The dvergr trophy was on all four kinds of dvergr base and on the fallen guard
            // towers beside them, so a garrison and a ruin read alike. It is a braid that reads
            // as nothing at pin size besides; their lantern is what one of these places looks
            // like from across a bog.
            new[] { "Enemy Bases", "Mistlands_GuardTower*", "TrophyDvergr", "piece:piece_dvergr_lantern" },
            new[] { "Enemy Bases", "Mistlands_Excavation*", "TrophyDvergr", "piece:piece_dvergr_lantern" },
            new[] { "Enemy Bases", "Mistlands_Harbour*", "TrophyDvergr", "piece:piece_dvergr_lantern" },
            new[] { "Enemy Bases", "Mistlands_Lighthouse*", "TrophyDvergr", "piece:piece_dvergr_lantern" },
        };

        /// <summary>
        /// Types this mod recorded and should not have: the prefab, and the kind whose line it was
        /// on. Each is dropped from that line and added to the structure exclusions, so it cannot
        /// come back through the unlisted sweep.
        ///
        /// <para>A shipped list is corrected rather than simply changed because a saved
        /// <c>[Catalog]</c> line always beats a new default -- that is what makes the catalog the
        /// player's own -- so a type dropped from what the mod ships stays on every config file
        /// that already had it, which is every config file.</para>
        /// </summary>
        private static readonly string[][] ShippedCuts =
        {
            // A swamp tree with guck sacks on it. The sacks are recorded as guck, which is what
            // anybody goes there for, and there are 700 of these trees in a world.
            new[] { "InfestedTree", "Structures" },
            // The swamp, which is marked by what is worth going to rather than by its buildings:
            // crypts are dungeons, the bone and body piles in the graveyards are spawners, the
            // bog witch is a trader. Grave1 is the graveyard, FireHole the surtling geyser and
            // ShipWreck the wrecks; none of the three was ever listed, so they were recorded by
            // the unlisted sweep and only the exclusion stops them.
            new[] { "SwampHut", "Structures" },
            new[] { "SwampRuin", "Structures" },
            new[] { "SwampWell", "Structures" },
            new[] { "Grave1", "Structures" },
            new[] { "FireHole", "Structures" },
            new[] { "ShipWreck", "Structures" },
            // Stones laid out in the shape of a ship. There is nothing in it and nothing to do
            // with it.
            new[] { "ShipSetting", "Structures" },
            // The Ashlands are laid out of these, and what is in one does not pay for the second
            // walk a marker invites. The fortresses are still marked, and the charred spawners
            // in them are their own kind.
            new[] { "CharredRuins", "Structures" },
            // The rubble, of which there are a hundred in a world -- not the fortress, which is
            // recorded under CharredFortress and wears the trophy these used to.
            new[] { "FortressRuins", "Structures" },
            // Volture nests. Nothing was ever listed for them; the sweep recorded 350 a world.
            new[] { "VoltureNest", "Structures" },
            // The Black Forest's and the Mountain's answer to the swamp hut: a building with
            // nothing in it to search, 400 and 450 of them in a world. The swamp set the
            // precedent and a biome is no reason to decide it differently.
            new[] { "StoneHouse", "Structures" },
            new[] { "StoneTowerRuins", "Structures" },
            // Ruin1, Ruin2 and Ruin3: 450 heaps of stonework a world, with nothing to search.
            // The prefix is "Ruin" exactly, which is what the catalog line matched; the other
            // ruins in the game are named for what they are the ruins of (SwampRuin, CharredRuins,
            // FortressRuins, StoneTowerRuins, AshlandRuins) and none of them starts with it.
            new[] { "Ruin", "Structures" },
        };

        /// <summary>
        /// Types that have changed kind: the prefab, and the label of the kind whose line it used
        /// to be written in. Moving one in the shipped catalog is not enough on its own -- a
        /// player's own saved line is read before the one this version ships, so an entry still
        /// sitting in their Structures line goes on classifying as a structure however the
        /// defaults are rearranged. Dropping it there lets the lookup fall through to the kind
        /// that claims it now.
        ///
        /// <para>Deliberately not a cut: nothing is added to Structures Exclude Prefixes, because
        /// the type is still recorded. Its new kind's line names it, and a listed location is
        /// recorded because it is listed whatever the exclusion list says.</para>
        ///
        /// <para>Both shapes of a prefix are listed where a line could hold either: a config
        /// written before the Plains towers were named exactly says StoneTower*, and one written
        /// after says StoneTower1 and StoneTower3. Each is matched on its own, and an id that
        /// matches nothing is written down as done all the same.</para>
        /// </summary>
        private static readonly string[][] ShippedMoves =
        {
            // Somewhere something lives, which is one idea and is now one kind.
            new[] { "StoneTower", "Structures" },
            new[] { "StoneTower1", "Structures" },
            new[] { "StoneTower3", "Structures" },
            new[] { "Greydwarf_camp", "Structures" },
            new[] { "Mistlands_GuardTower", "Structures" },
            new[] { "Mistlands_Excavation", "Structures" },
            new[] { "Mistlands_Harbour", "Structures" },
            new[] { "Mistlands_Lighthouse", "Structures" },
            new[] { "CharredFortress", "Structures" },
            // Its own kind, under Points of Interest: marked for the eggs, not the stonework.
            new[] { "DrakeNest", "Structures" },
        };

        private static void MoveShippedLinesOnce()
        {
            string done = Progress.CatalogMovesMade;
            var made = new List<string>();
            foreach (var move in ShippedMoves)
            {
                if (Listed(done, move[0])) continue;
                made.Add(move[0]);
                foreach (var kv in CategoryPrefabs)
                {
                    if (!string.Equals(Categories.Label(kv.Key), move[1], StringComparison.Ordinal)) continue;
                    string now = Catalog.Without(kv.Value.Value, move[0]);
                    if (!string.Equals(kv.Value.Value, now, StringComparison.Ordinal))
                    {
                        kv.Value.Value = now;
                        TheGreatestMapMod.Log.LogInfo(
                            $"[TheGreatestMap] {move[0]} belongs to another kind now, so its line has been taken out " +
                            $"of your {move[1]} catalog once. It is still recorded, under its new kind.");
                    }
                    break;
                }
            }
            if (made.Count == 0) return;
            foreach (var id in made) done = done.Length == 0 ? id : done + "," + id;
            Progress.CatalogMovesMade = done;
        }

        /// <summary>
        /// Entries this mod shipped and then corrected: the kind's line, what it used to say word
        /// for word, and what it says now. Only a line that still says the old thing exactly is
        /// changed, so a name you have written yourself is yours.
        /// </summary>
        private static readonly string[][] ShippedEntries =
        {
            // The names the game itself uses, which are what a player reading the map would call
            // them. "Draugr Pile" and "Charred Spawner" were this mod's own inventions.
            new[] { "Spawners", "Spawner_GreydwarfNest=Greydwarf Nest|TrophyGreydwarfBrute",
                                "Spawner_GreydwarfNest=Greydwarf nest|TrophyGreydwarfBrute" },
            new[] { "Spawners", "Spawner_DraugrPile=Draugr Pile|TrophyDraugr",
                                "Spawner_DraugrPile=Body pile|TrophyDraugr" },
            // And a prefix with it, so the swamp's own bone pile prefab is caught at last.
            new[] { "Spawners", "BonePileSpawner=Evil Bone Pile|BoneFragments",
                                "BonePileSpawner*=Evil bone pile|BoneFragments" },
            new[] { "Spawners", "CharredStone_Spawner*=Charred Spawner|TrophyCharredMelee",
                                "CharredStone_Spawner=Monument of Torment|TrophyCharredMelee" },
        };

        private static void FixShippedEntriesOnce()
        {
            string done = Progress.CatalogEntriesFixed;
            var made = new List<string>();
            foreach (var fix in ShippedEntries)
            {
                string id = fix[2];
                if (Listed(done, id)) continue;
                made.Add(id);
                foreach (var kv in CategoryPrefabs)
                {
                    if (!string.Equals(Categories.Label(kv.Key), fix[0], StringComparison.Ordinal)) continue;
                    string now = Catalog.Swap(kv.Value.Value, fix[1], fix[2]);
                    if (!string.Equals(kv.Value.Value, now, StringComparison.Ordinal))
                    {
                        kv.Value.Value = now;
                        TheGreatestMapMod.Log.LogInfo(
                            $"[TheGreatestMap] Your {fix[0]} catalog said \"{fix[1]}\", which is what this mod used " +
                            $"to ship; it is \"{fix[2]}\" now. Change it to anything you like and it stays changed.");
                    }
                    break;
                }
            }
            if (made.Count == 0) return;
            // Separated by commas, which a catalog entry can never contain -- commas are what
            // separates the entries themselves. A bar would have been wrong: every entry with an
            // icon has one.
            foreach (var id in made) done = done.Length == 0 ? id : done + "," + id;
            Progress.CatalogEntriesFixed = done;
        }

        private static void CutShippedLinesOnce()
        {
            string done = Progress.CatalogCutsMade;
            var made = new List<string>();
            foreach (var cut in ShippedCuts)
            {
                if (Listed(done, cut[0])) continue;
                // Written down whether or not there was anything to drop, like the icon
                // corrections: a fresh config never had it, and that is the same job finished.
                made.Add(cut[0]);
                foreach (var kv in CategoryPrefabs)
                {
                    if (!string.Equals(Categories.Label(kv.Key), cut[1], StringComparison.Ordinal)) continue;
                    string now = Catalog.Without(kv.Value.Value, cut[0]);
                    if (!string.Equals(kv.Value.Value, now, StringComparison.Ordinal))
                    {
                        kv.Value.Value = now;
                        TheGreatestMapMod.Log.LogInfo(
                            $"[TheGreatestMap] {cut[0]} is no longer recorded at all, so its line has been taken out " +
                            $"of your {cut[1]} catalog once. Put it back by hand if you want it.");
                    }
                    break;
                }
                // And the prefix, so the unlisted sweep cannot record it under a tidied-up prefab
                // name now that nothing names it.
                if (StructuresExcludePrefixes != null && !Listed(StructuresExcludePrefixes.Value, cut[0]))
                    StructuresExcludePrefixes.Value = string.IsNullOrEmpty(StructuresExcludePrefixes.Value)
                        ? cut[0] : StructuresExcludePrefixes.Value + "," + cut[0];
            }
            if (made.Count == 0) return;
            foreach (var id in made) done = done.Length == 0 ? id : done + "," + id;
            Progress.CatalogCutsMade = done;
        }

        private static void FixShippedIconsOnce()
        {
            string done = Progress.CatalogIconsFixed;
            var made = new List<string>();
            foreach (var fix in ShippedIcons)
            {
                // Which correction, rather than only what it corrected to: an icon can be
                // thought better of twice, and then two corrections for one prefab end at the
                // same picture by different routes. Written down by route, so the second is not
                // taken for the first and skipped -- which is exactly what happened when
                // Hildir's two went from a missing location picture to her camp's and then to
                // the trophies.
                string id = fix[1] + "=" + fix[2] + ">" + fix[3];
                if (Listed(done, id)) continue;
                // Written down whether or not there was anything to correct: a fresh config has
                // the new icon already, and this is a correction that has been dealt with either
                // way. Otherwise every start would look at it again forever.
                made.Add(id);
                foreach (var kv in CategoryPrefabs)
                {
                    if (!string.Equals(Categories.Label(kv.Key), fix[0], StringComparison.Ordinal)) continue;
                    string now = Catalog.WithIcon(kv.Value.Value, fix[1], fix[2], fix[3]);
                    if (string.Equals(kv.Value.Value, now, StringComparison.Ordinal)) break;
                    kv.Value.Value = now;
                    TheGreatestMapMod.Log.LogInfo(
                        $"[TheGreatestMap] {fix[1]} wore {fix[2]} because that is what this mod used to ship for it; " +
                        $"it is {fix[3]} now. Your Catalog line said the old one word for word, so it has been " +
                        "corrected once. Change it to anything you like and it stays changed.");
                    break;
                }
            }
            if (made.Count == 0) return;
            foreach (var id in made) done = done.Length == 0 ? id : done + "," + id;
            Progress.CatalogIconsFixed = done;
        }

        private static bool Listed(string all, string one)
        {
            if (string.IsNullOrEmpty(all)) return false;
            foreach (var word in all.Split(','))
                if (string.Equals(word.Trim(), one, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>True when anything at all is being hidden, by any of the switches.</summary>
        internal static bool AnythingHidden()
        {
            if (ShowAllMarkers != null && !ShowAllMarkers.Value) return true;
            if (ShowClearedDeposits != null && !ShowClearedDeposits.Value) return true;
            if (Focus.On) return true;
            if (CrossedOff.HiddenGroupCount() > 0) return true;
            if (CrossedOff.HiddenClearedCount() > 0) return true;
            if (WorldPins.HiddenCount() > 0) return true;
            // Markers hidden one at a time count too. They did not, and the question this answers
            // is asked to decide whether to offer a way back -- so a player who had hidden five
            // markers by hand and nothing else was told nothing was hidden and offered nothing.
            if (ViewPrefs.Count > 0) return true;
            return HiddenIconCount() > 0 || HiddenOwnIconCount() > 0 || HiddenBiomeCount() > 0 || HiddenKindCount() > 0;
        }

        // ── Cartography table ───────────────────────────────────────────────────────
        internal static ConfigEntry<bool> AutoSyncTable;
        internal static ConfigEntry<float> TableSyncRadius;
        internal static ConfigEntry<float> TableSyncCooldown;

        // ── Recording ───────────────────────────────────────────────────────────────
        internal static ConfigEntry<bool> RecordEnabled;
        internal static ConfigEntry<bool> RecordManualFromOthers;
        internal static ConfigEntry<float> RecordRadius;
        internal static ConfigEntry<float> RecordDwell;
        internal static ConfigEntry<bool> BlockWhileAttacked;
        internal static ConfigEntry<float> AttackedSeconds;
        internal static ConfigEntry<Movement> BlockWhileMoving;
        internal static ConfigEntry<float> FoundMemoryMinutes;
        internal static ConfigEntry<float> LookDwell;
        internal static readonly Dictionary<Category, ConfigEntry<float>> LookDistance = new Dictionary<Category, ConfigEntry<float>>();

        internal static float LookDistanceFor(Category cat)
        {
            return LookDistance.TryGetValue(cat, out var entry) ? Mathf.Max(0f, entry.Value) : 30f;
        }

        /// <summary>
        /// The same, for a thing that has been identified: its kind's distance, unless it is one
        /// of the handful the catalog says is seen from further off. The larger of the two, so
        /// raising the kind's setting is never undone by the exception.
        /// </summary>
        internal static float LookDistanceFor(Found found)
        {
            if (found == null) return 30f;
            return Mathf.Max(LookDistanceFor(found.Cat), Categories.FarSight(found.Source));
        }

        /// <summary>The longest sighting distance of any kind: how far the look ray is cast.</summary>
        internal static float MaxLookDistance()
        {
            float max = 5f;
            foreach (var entry in LookDistance.Values) if (entry.Value > max) max = entry.Value;
            return Mathf.Max(max, Categories.FarthestSight());
        }
        internal static readonly Dictionary<Category, ConfigEntry<bool>> CategoryEnabled = new Dictionary<Category, ConfigEntry<bool>>();
        internal static readonly Dictionary<Category, ConfigEntry<float>> MarkerSpacing = new Dictionary<Category, ConfigEntry<float>>();
        internal static readonly Dictionary<Category, ConfigEntry<float>> LabelSpacing = new Dictionary<Category, ConfigEntry<float>>();
        internal static readonly Dictionary<Category, ConfigEntry<int>> MarkerSize = new Dictionary<Category, ConfigEntry<int>>();
        internal static readonly Dictionary<Category, ConfigEntry<bool>> ShowOnMinimap = new Dictionary<Category, ConfigEntry<bool>>();

        /// <summary>
        /// The same two questions for the kinds drawn live from the server, which have no stored
        /// marker for the styling pass to read. Kept in dictionaries of their own rather than in
        /// the two above: the range is wider, and a 400 reaching the arithmetic that assumes a
        /// recorded marker's 20 to 100 would be a bug waiting rather than a saving. Applied in
        /// <see cref="LiveMarkers"/>.
        /// </summary>
        internal static readonly Dictionary<Category, ConfigEntry<int>> LiveSize = new Dictionary<Category, ConfigEntry<int>>();

        internal static readonly Dictionary<Category, ConfigEntry<bool>> LiveOnMinimap = new Dictionary<Category, ConfigEntry<bool>>();
        internal static readonly Dictionary<Category, ConfigEntry<string>> CategoryPrefabs = new Dictionary<Category, ConfigEntry<string>>();
        internal static readonly Dictionary<Category, ConfigEntry<string>> CategoryIcon = new Dictionary<Category, ConfigEntry<string>>();
        /// <summary>The second portal picture. Not a category: stone portals are portals.</summary>
        internal static ConfigEntry<string> StonePortalIcon;
        internal static ConfigEntry<bool> StructuresIncludeUnlisted;
        internal static ConfigEntry<string> RecordingExceptions;
        internal static ConfigEntry<bool> ShowNotRecording;
        internal static ConfigEntry<bool> RecordWishbone;
        internal static ConfigEntry<string> StructuresExcludePrefixes;
        internal static ConfigEntry<bool> RecordInBase;
        internal static ConfigEntry<bool> ForgetTilledCrops;
        internal static ConfigEntry<bool> CrossOffStructuresOnChest;
        internal static ConfigEntry<bool> CrossOffMinedCopper;
        internal static ConfigEntry<bool> CrossOffMinedSilver;
        internal static ConfigEntry<bool> ApplyLabelRulesOnSync;
        internal static ConfigEntry<bool> FoldDuplicates;
        internal static ConfigEntry<bool> RepairDungeonIcons;
        internal static ConfigEntry<float> TransportSweepSeconds;
        internal static ConfigEntry<float> TransportLiveSeconds;
        internal static ConfigEntry<bool> PaintEnabled;
        internal static ConfigEntry<bool> PaintBuildings;
        internal static ConfigEntry<bool> PaintRoads;
        internal static ConfigEntry<bool> PaintDirtPaths;
        internal static ConfigEntry<bool> PaintFarmland;
        internal static ConfigEntry<float> PaintDetailMeters;
        internal static ConfigEntry<float> BuildSweepSeconds;
        internal static ConfigEntry<int> PaintLeastPieces;
        internal static ConfigEntry<bool> PaintRaisedGround;
        internal static ConfigEntry<bool> PaintDugGround;
        internal static ConfigEntry<float> PaintShapedLeastMeters;
        internal static ConfigEntry<bool> ShowMapPaint;
        internal static ConfigEntry<Color> WoodColor;
        internal static ConfigEntry<Color> StoneColor;
        internal static ConfigEntry<Color> IronColor;
        internal static ConfigEntry<Color> MarbleColor;
        internal static ConfigEntry<bool> PaintOutlines;
        internal static ConfigEntry<float> PaintGroundVariation;
        internal static ConfigEntry<bool> PaintSharpMinimap;
        internal static ConfigEntry<Color> PavedColor;
        internal static ConfigEntry<Color> DirtColor;
        internal static ConfigEntry<Color> FarmColor;
        internal static ConfigEntry<int> PaintSpread;
        internal static ConfigEntry<bool> PaintOverWater;
        internal static ConfigEntry<int> StopWaitingAfter;
        internal static ConfigEntry<bool> ShowTransportLabels;
        internal static ConfigEntry<bool> ShowMarkerLabels;
        internal static ConfigEntry<bool> ShowBossLabels;
        internal static ConfigEntry<bool> ShowPortalLabels;
        internal static ConfigEntry<float> LocateSeconds;
        internal static ConfigEntry<int> PlayerMarkerSize;
        internal static ConfigEntry<int> PlayerArrowSize;
        internal static ConfigEntry<bool> PinMarkerMenu;
        internal static ConfigEntry<string> AdoptNameHints;
        internal static ConfigEntry<string> AdoptPinMeanings;
        internal static ConfigEntry<Vector2> PinnedMenuSpot;

        /// <summary>
        /// Settings for markers the server finds and the client draws, rather than markers written
        /// on the map. They behave differently enough to be worth keeping apart: nothing here is
        /// recorded, shared or saved.
        /// </summary>
        /// <summary>
        /// Where the dynamic-marker settings used to live, before they joined the kinds they are
        /// about. Only ever read from now.
        /// </summary>
        private const string WasDynamic = "Dynamic Markers";

        /// <summary>
        /// What players have made, colored into the map picture rather than pinned on top of it:
        /// their buildings, roads, paths, fields and earthworks.
        ///
        /// <para>It was called Map Painting, which named the technique rather than the subject.
        /// Painting is how it is drawn; every one of the seventeen settings in here is about
        /// what players have built, including the two that already said so -- Server Shares
        /// Player Developments and Show Player Developments -- and including Sharp Minimap,
        /// which is about drawing this on the minimap and not about the minimap.</para>
        /// </summary>
        private const string Painting = "Player Developments";

        /// <summary>
        /// A kind's own section, holding every setting about that kind.
        ///
        /// <para>The settings about one kind of thing used to be spread across four sections:
        /// whether to record ore and how big its markers are in Recording, whether to show it in
        /// Display, its picture in Icons, its prefabs in Catalog. That is the config transposed
        /// the wrong way. Nobody has ever wanted to set every kind's marker size at once; they
        /// want to set up ore, and that meant four stops. Sixty-eight of the settings in those
        /// four sections were one kind's business and nobody else's.</para>
        ///
        /// <para>Prefixed so the two dozen of them sort together under one heading rather than
        /// interleaving alphabetically with the sections about the map itself.</para>
        /// </summary>
        /// <summary>
        /// Which section holds every setting about one kind of thing: the heading that kind
        /// already stands under in the marker list.
        ///
        /// <para>4.18.0 gave each kind a section of its own, which was right about the problem --
        /// a kind's settings had been spread across four sections -- and wrong about the answer.
        /// Twenty-four sections of nine settings is a list of sections nobody can read either.
        /// One section of a hundred and sixty-three was the other end of the same mistake: it put
        /// the six kinds you harvest, the three the game marks itself and the two you can only
        /// place by hand into one list where they all look like each other, and they do not have
        /// the same settings. Fish has four and Ore has nine, for a reason nothing in that list
        /// could show.</para>
        ///
        /// <para>Five groups, and they are not invented here: <see cref="Categories.GroupOf"/>
        /// already sorts every kind into the headings the marker list draws, so the words in the
        /// config file are the words on the screen. Each group's kinds mostly have the same
        /// settings as each other, which is what makes a short list readable -- and
        /// "Placed Markers" holding exactly Fish and Big Game says why those two have no
        /// recording settings better than any description could.</para>
        ///
        /// <para>Every key begins with the name of its kind, so a kind's settings sort together
        /// inside the group and searching the file for "Berries" finds all of them. Kinds come
        /// alphabetically; the settings within a kind come in the order they are bound here, and
        /// a config manager is told the same order through <c>Order</c>.</para>
        /// </summary>
        private static string GroupSection(Category cat) => "Markers - " + GroupName(Categories.GroupOf(cat));

        /// <summary>
        /// The second half of a marker section's name.
        ///
        /// <para>Not <see cref="Categories.GroupLabel"/>, which is the heading the marker list
        /// draws and has to read as one on its own: "Dynamic Markers" is right above a list of
        /// markers and wrong after the word Markers. These say the same thing in the shape a
        /// section name wants, so that all five sort together under Markers and read as one
        /// family.</para>
        /// </summary>
        private static string GroupName(Group g)
        {
            switch (g)
            {
                case Group.Resources: return "Resources";
                case Group.Points:    return "Points of Interest";
                case Group.Places:    return "Places";
                case Group.Yours:     return "Placed";
                case Group.Dynamic:   return "Dynamic";
                default:              return g.ToString();
            }
        }

        // Display was broken into eight sections in 4.18.0, which was too many headings holding
        // too little each. These are what they come to once the ones answering the same question
        // are put back together. Every setting still carries across, so nobody loses one.

        /// <summary>The map window and the two buttons this mod puts on it.</summary>
        private const string MapScreen = "Map Screen";

        /// <summary>The marker list panel: what it shows, how it sorts, where it sits.</summary>
        private const string MarkerList = "Marker List";

        /// <summary>What a marker says, on the map and under the pointer.</summary>
        private const string Labels = "Marker Labels";

        /// <summary>
        /// Whether a marker is drawn at all: the master switches, the lists of what to hide, the
        /// ones crossed off, the thinning that keeps a pile of them readable, and the players.
        ///
        /// <para>This was four sections and three stragglers left in Display, and all of them
        /// answer one question: why is this marker showing, or not. The three stragglers are the
        /// reason they belong together rather than apart -- Show Markers overrides every per-kind
        /// switch and Reveal New Markers Seconds punches through the hidden lists, so they are
        /// the top of this stack and were sitting in a section of their own.</para>
        /// </summary>
        private const string MarkerDisplay = "Marker Display";

        /// <summary>
        /// What gets written down, and which things in the world each kind is made of.
        ///
        /// <para>Catalog was the second half of this and never a subject of its own: naming the
        /// prefabs a kind is made of is only ever a question about what gets recorded.</para>
        /// </summary>
        private const string MarkerRecording = "Marker Recording";

        /// <summary>
        /// The map you hold and the pencil you draw with: a prop in the world, not part of the
        /// interface. It was called Visuals, which named nothing -- six other sections are
        /// visuals too.
        /// </summary>
        private const string Hands = "Map In Your Hands";

        private static string LiveShowNote(string label)
        {
            string one = label.ToLowerInvariant().TrimEnd('s');
            return "Draw every " + one + " in the world on your map, where it is now. The server finds them and tells " +
                   "everyone, so this covers the whole world rather than what is loaded around you. These pins are drawn " +
                   "only: never written to your map, never shared, and gone the moment this is off.";
        }

        // ── Pocket map visuals ──────────────────────────────────────────────────────
        internal static ConfigEntry<bool> ShowMapInHands;
        internal static ConfigEntry<int> MapPose;
        internal static ConfigEntry<float> MapViewFraction;
        internal static ConfigEntry<string> MapOffset, MapRotation, MapScale;
        internal static ConfigEntry<string> PencilItem, PencilSize, PencilPositionTweak, PencilRotationTweak;

        internal static void Bind(TheGreatestMapMod mod)
        {
            // First, before a single Bind call: every line in the file is unclaimed at this
            // point, so this is the one moment the whole of it can be rewritten into the
            // headings it is about to be looked for under. It used to sit further down, which
            // was enough when only the per-kind sections moved; now that settings bound at the
            // top of this method have moved too, anything later would be too late for them.
            mod.FoldOrphanSections(WhereItLivesNow);

            TakeOutMapKey = mod.BindLocal("Keys", "Take Out Map", new KeyboardShortcut(KeyCode.Y),
                "Takes the map out of your pocket (both hands: map left, pencil right) or puts it away. " +
                "Use a key no other mod acts on: a mod that equips something on the same key folds the map straight back up.");
            SyncTableKey = mod.BindLocal("Keys", "Sync Cartography Table", new KeyboardShortcut(KeyCode.U),
                "Reads and writes the nearest cartography table within reach right now, ignoring the auto-sync cooldown.");
            LegendKey = mod.BindLocal("Keys", "Legend", new KeyboardShortcut(KeyCode.L),
                "Opens the legend: every marker this mod can draw and the thing it stands for, with the icon resolved " +
                "the way recording resolves it. The console command tgm_legend does the same.");
            HighlightPlayersKey = mod.BindLocal("Keys", "Highlight Players", new KeyboardShortcut(KeyCode.T),
                "On the large map, light up the other players and put every other marker out, so you can find each " +
                "other on a map carrying hundreds of markers. Press again, or close the map, to bring it all back. " +
                "Only players who are sharing their position can be shown, which is all the game tells your client.");

            LockConfiguration = mod.BindSynced("General", "Lock Configuration", true,
                "Only server admins may change the settings marked [Synced with Server]. Those are the rules of the " +
                "shared map rather than personal taste: who may erase a marker, how near and how often two players' maps " +
                "merge, what the cartography table carries and how readily you touch one, and which finds are crossed " +
                "off for everyone, so one player's config should not decide them for the rest. The settings marked " +
                "\"Server only\" are in here as well: nothing on your machine reads them, and the mark says so. " +
                "Everything else stays yours. Off lets any player set them for the whole server, which is the " +
                "behavior before 1.2.0. No effect in single player or when you host the game yourself.");
            mod.LockConfig(LockConfiguration);

            ShowMessages = mod.BindLocal("General", "Show Messages", true,
                "Show small top-left messages when the map is taken out, a marker is recorded, and so on.");

            SharingMode = mod.BindSynced("Sharing", "Sharing Mode", TheGreatestMap.SharingMode.Table,
                "Table: markers travel like exploration. What you record or place stays on your own map until you merge " +
                "it with the shared map at a cartography table, or with another player's map when you both have your maps " +
                "out standing together. Instant: every change goes to the shared map at once and out to everyone.");
            AllowErasingMarkers = mod.BindSynced("Sharing", "Allow Erasing Markers", false,
                "Let players erase recorded markers, the ones this mod wrote for something really in the world. Off by " +
                "default, because the world does not forget: erase the marker and the next player to walk past records it " +
                "again, so removing one is a repair for a marker that is wrong rather than an everyday action. Hiding is " +
                "what you want for markers you simply do not care to see. A marker somebody placed by hand is not covered: " +
                "whoever placed it can always take it back, and this switch decides whether anyone else may.");
            ExchangeRadius = mod.BindRenamed("Sharing", "Exchange Radius", "Player Exchange Radius", 5f,
                "Server only. Distance in meters within which two players who both have their maps out compare and " +
                "merge their maps. Only one of the two decides -- whoever reaches out uses their own radius -- so a " +
                "wide setting starts an exchange on somebody across the camp who never called a meeting.",
                synced: true);
            ExchangeCooldown = mod.BindRenamed("Sharing", "Exchange Cooldown", "Player Exchange Cooldown", 60f,
                "Server only. Seconds before the same two players compare maps again. Comparing explored ground costs " +
                "a few hundred milliseconds on the main thread of both machines, and the player reaching out sets the " +
                "pace -- on a moving ship a stutter that long is enough to put somebody through the deck.",
                synced: true);
            ExchangeExploration = mod.BindRenamed("Sharing", "Exchange Exploration",
                "Player Exchange Shares Exploration", true,
                "Server only. When two players meet with their maps out, share explored ground (the fog of war) as " +
                "well as markers, the way a cartography table does. It governs only what you send -- taking the other " +
                "player's ground in is never gated -- so off means you receive everything and give nothing back.",
                synced: true);
            CrossOffMinedDownTo = mod.BindLocalRange(MarkerRecording, "Cross Off Deposits Mined Down To", 25, 0, 100,
                "Write a deposit's marker crossed off when this much or less of it is left, as a percentage of the " +
                "pieces it is made of. The game keeps a health for every piece of a vein, so a deposit somebody has " +
                "mined down to a stub can be told from a fresh one without standing on it -- and until this the map " +
                "said \"copper here\" with the same confidence either way. A deposit mined to nothing is not covered, " +
                "because the game destroys that one outright and there is nothing left to mark. 0 switches it off and " +
                "every deposit is written the same.");

            ShowCounts = mod.BindMoved("Display", MarkerList, "Show Counts", true,
                "Write how many markers each heading, kind and type has after its name, and how many of those are " +
                "being drawn where the two differ. Off leaves the names alone, which is quieter to read down and is " +
                "worth having once you know your own map: the numbers answer \"how much is there\" rather than " +
                "\"what is there\". The count of what you are finished with keeps its button either way, that one " +
                "being the switch for them as well as the number.");
            ShowCounts.SettingChanged += (_, __) => KindMenu.Relayout();

            VanillaPinNames = mod.BindMoved("Display", Labels, "Vanilla Pin Names", VanillaPins.DefaultNames,
                "What the marker list calls the map's own pins, as PinType=Name pairs. The game gives its five " +
                "placeable icons no names at all -- they are five pictures, and what each one means is whatever you " +
                "decided it means -- so they ship named after what they look like and this is where you write down " +
                "what yours are for: Icon2=Places, Icon3=Resources. Anything you leave out keeps its shipped name. " +
                "Icon0 is the fire, Icon1 the house, Icon2 the hammer, Icon3 the plain dot and Icon4 the portal. " +
                "The game's landmarks are not here: they are told apart by what they stand on and named on their own " +
                "rows under Places, with Hidden Landmarks for the switches.");
            VanillaPinNames.SettingChanged += (_, __) => KindMenu.Relayout();

            // The lists of ids that take markers back off the map, under the two switches that
            // decide whether anything is drawn at all. Importance first: the master switch is
            // what somebody opening this section is most likely to have come for.
            ShowAllMarkers = mod.BindLocal(MarkerDisplay, "Show Markers", true,
                "Draw this mod's markers on your map at all. Off hides every one of them, whatever the per-kind switches " +
                "say, including markers that have no kind; they stay on your map and keep syncing. This is what the " +
                "map-pin button on the map screen toggles.");
            ShowAllMarkers.SettingChanged += (_, __) => ClientPins.Restyle();
            ShowManualFromOthers = mod.BindLocal(MarkerDisplay, "Show Manual Markers From Others", true,
                "Draw the markers other players placed by hand. Off hides them on the large map and the minimap " +
                "alike; they stay on your map and keep syncing, so this is the one to reach for when the markers are " +
                "already there -- and it can be switched back without having to meet anybody again. Your own placed " +
                "markers are unaffected, and so are the markers this mod recorded. Searching for something still " +
                "finds them, as it does for everything else hidden by a switch.");
            ShowManualFromOthers.SettingChanged += (_, __) => ClientPins.Restyle();
            HiddenLandmarks = mod.BindMoved("Display", MarkerDisplay, "Hidden Landmarks", "",
                "Comma-separated kinds of the game's own landmark pins not drawn on your map: Center (the middle of " +
                "the world), Boss (the altars), Trader (Haldor, Hildir, the Bog Witch), Hildir (the three places she " +
                "sends you), Other (any landmark this mod cannot name). The game draws all of these as one kind of " +
                "pin and gives no button for any of them, so these are hidden one pin at a time; the marker list's " +
                "rows under Places are what write this.");
            HiddenLandmarks.SettingChanged += (_, __) => { WorldPins.ForgetHidden(); WorldPins.Apply(); };

            HideVanillaControls = mod.BindMoved("Display", MapScreen, "Hide Vanilla Controls", false,
                "Take the game's own row of pin buttons off the large map, the marker list having grown to cover " +
                "every one of them: a row for each icon, which presses the same switch that double-clicking its " +
                "button does, a place-by-hand button on the five you can drop, and a line at the foot of the list " +
                "for pinging out loud. Nothing else of the map's is touched -- the public-position box stays where " +
                "it is -- and nothing is hidden while the marker button is off, since that is the way to the list. " +
                "Off leaves the buttons where the game put them; both work, and the only reason to take them away " +
                "is that two sets of controls for one map is one set too many. Off to begin with: it takes part of " +
                "the game's own screen away, which is a thing to be asked for rather than arrive with an update.");
            PingRow = mod.BindMoved("Display", MarkerList, "Ping Row", true,
                "Keep the line at the foot of the marker list that arms the game's ping, which stands in for the " +
                "ping button taken off the map by the setting above. Turn it off if you ping by middle-clicking the " +
                "map: that gesture is the game's and this mod never touched it, so the row is a second way to a " +
                "thing you already have. It is only ever drawn while the game's own buttons are hidden anyway.");
            HideVanillaControls.SettingChanged += (_, __) => KindMenu.Relayout();
            // A row's worth of the foot, so the list is rebuilt rather than repainted:
            // what the foot does not take is what the scrolling part gets.
            PingRow.SettingChanged += (_, __) => KindMenu.Relayout();

            SplitPlantsByFarming = mod.BindMoved("Display", MarkerList, "Split Plants By Farming", true,
                "In the marker list, stand two rows in place of the five plant kinds -- Farm and Gather, instead " +
                "of berries, mushrooms, herbs, seeds and wild crops -- each listing its types directly. What you " +
                "can plant you only have to find once, so those markers are worth folding away and forgetting; what " +
                "you cannot plant you have to go out and gather again every time you run low, which is what a map " +
                "is for. The line falls between types rather than between kinds because the game puts it there: " +
                "magecap and jotun puffs can be planted and the other four mushrooms cannot, flax and barley can " +
                "and fiddlehead cannot. Off lists the five kinds as before. Ore is a row of its own either way, no " +
                "vein being farmable.");
            SplitPlantsByFarming.SettingChanged += (_, __) => KindMenu.Relayout();

            TypeRowOrder = mod.BindMoved("Display", MarkerList, "Type Order", TypeOrder.Progression,
                "How the types under a kind are listed in the marker list. Progression is the order the catalog " +
                "lines are written in, which is the order you meet the things in them -- a dandelion before a " +
                "thistle, copper before silver -- and reordering a Catalog line reorders these to match. Most First " +
                "puts the commonest at the top, which is what this did before there was a choice. A To Z is by name.");
            TypeRowOrder.SettingChanged += (_, __) => KindMenu.Relayout();

            IconSizes = mod.BindMoved("Display", MarkerDisplay, "Icon Size Tweaks", IconRegistry.DefaultSizes,
                "Icons drawn at a percentage of normal, as Icon=percent pairs: TrophyDraugr=80. Every marker is " +
                "drawn into a box of one size, so how big an icon looks is how much of its own frame the drawing " +
                "fills -- the draugr trophy fills its frame to the edges where the skeleton trophy sits inside a " +
                "margin, and two markers of the same size then look like two sizes. This is the list of the ones " +
                "somebody has judged by eye; nothing measures it. Empty the line to draw them all as the game does.");
            IconSizes.SettingChanged += (_, __) => ClientPins.Restyle();

            HiddenIcons = mod.BindMoved("Display", MarkerDisplay, "Hidden Icons", "",
                "Comma-separated marker icons never drawn on your map, as item prefab names or icon keys, e.g. Dandelion,Thistle,pin:Icon1. " +
                "Hidden markers stay on your map and keep syncing; they are just not shown. Applies at once.");
            HiddenIcons.SettingChanged += (_, __) => { _hiddenIconKeys = null; ClientPins.Restyle(); };

            HiddenOwnIcons = mod.BindMoved("Display", MarkerDisplay, "Hidden Icons On Markers You Placed", "",
                "The pictures you have switched off for markers you placed yourself, under Yours in the marker list. " +
                "The list writes this; there is nothing here to edit by hand. It is kept apart from Hidden Icons " +
                "because a picture is not one thing: a recorded farmstead wears the same house as a house pin you " +
                "dropped, and switching off one should not take the other with it.");
            HiddenOwnIcons.SettingChanged += (_, __) => { _hiddenOwnIconKeys = null; ClientPins.Restyle(); };

            ShowPrefabNames = mod.BindMoved("Display", Labels, "Prefab Names In Tooltips", false,
                "Add a line to a marker's tooltip with the game's own name for the thing it stands for and the icon " +
                "key it is wearing -- \"WoodFarm1 - pin:Icon1\". It is what an argument about the catalog is " +
                "actually about, and it is noise the rest of the time, so it is off until you want it.");

            HiddenBiomes = mod.BindMoved("Display", MarkerDisplay, "Hidden Biomes", "",
                "The kinds you have switched off in one biome -- Structure/Mountain switches off mountain ruins and " +
                "leaves the meadows farms alone. The marker list writes this; there is nothing here to edit by hand.");
            HiddenBiomes.SettingChanged += (_, __) => { _hiddenBiomeKeys = null; ClientPins.Restyle(); };

            // Entries written before the two lists were told apart. Anything in Hidden Icons
            // naming one of the five pictures a player can place was put there by the Yours rows,
            // which is the half that moves: left where it was it would now switch off recorded
            // markers instead, which is the opposite of what the player asked for.
            MoveOwnPicturesOut();

            HiddenPlaces = mod.BindMoved("Display", MarkerDisplay, "Hidden Places", "",
                "The places the game marks itself that you have switched off in the marker list -- a boss altar, one " +
                "of Hildir's errands -- by the picture each one wears. The list writes this; there is nothing here to " +
                "edit by hand. It is kept apart from Hidden Icons because a place is not a kind of thing: hiding the " +
                "Bonemass trophy is about trophies, and it should not take the game's own pin off the altar.");
            HiddenPlaces.SettingChanged += (_, __) =>
            {
                _hiddenPlaceKeys = null;
                // The markers the swap draws are not records and are not restyled: they are put
                // up and taken down, so the thing that draws them has to look again. At once,
                // rather than at its next look: a switch that takes a second to answer reads as
                // a switch that did not work.
                OwnMarks.Forget();
                WorldPins.Apply();
            };
            PauseWhileMapOpen = mod.BindMoved("Display", MapScreen, "Pause While Map Open", false,
                "Pause the game while the large map screen is open, the way the ESC menu does. Works by itself when " +
                "playing solo or hosting alone; on a dedicated server it takes the Pause My Server mod, which then " +
                "pauses only while you are the only player online. Closing the map resumes. Applies at once.");
            PauseWhileMapOpen.SettingChanged += (_, __) => MapPause.Refresh();
            ShowPauseButton = mod.BindMoved("Display", MapScreen, "Pause Button On Map", true,
                "Show a pause toggle in the top-right corner of the large map, the same mark GrabMaterials puts on its " +
                "inventory panel. Gray when pausing is switched off, orange while the game really is paused, and red " +
                "with a slash through it when the pause was asked for but refused, which happens on a server with other " +
                "players online or one without the Pause My Server mod.");
            MarkerButton = mod.BindMoved("Display", MapScreen, "Marker Button On Map", true,
                "Add a map-pin button to the row in the top-right corner of the large map, beside the maximize square. " +
                "Right-clicking it hides or shows every marker from this mod at once, as right-clicking a vanilla icon " +
                "does for that icon; left-clicking it opens the list of kinds, for hiding them one at a time. The pin is " +
                "drawn gold while markers are shown and gray while they are hidden.");
            MarkerButtonOffsetX = mod.BindMoved("Display", MapScreen, "Marker Button Offset X", 0f,
                "Move the map-pin button sideways from its place in the row, in pixels: positive right, negative left. " +
                "0 leaves it beside the maximize square. Changes show at once with the map open.");
            MarkerButtonOffsetY = mod.BindMoved("Display", MapScreen, "Marker Button Offset Y", 0f,
                "Move the map-pin button up or down from its place in the row, in pixels: positive up, negative down. " +
                "Measured from whichever corner the setting below names, which is the only way a large offset can hold " +
                "its place: the map grows about its middle, so the two corners travel in opposite directions as it is " +
                "resized.");
            MarkerButtonAtBottom = mod.BindMoved("Display", MapScreen, "Marker Button At Map Bottom", false,
                "Put the map-pin button in the bottom-right corner of the large map rather than the top-right, next to " +
                "the game's own column of icon buttons, and measure the two offsets above from there. Worth having if " +
                "you keep the game's buttons (see Hide Vanilla Controls) and would rather all the pin controls sat " +
                "together. Moving the button down with a large negative Offset Y instead does not survive resizing the " +
                "map, because that offset is measured from the top edge and the icons are measured from the bottom.");
            PauseButtonOffsetX = mod.BindMoved("Display", MapScreen, "Pause Button Offset X", 0f,
                "Move the whole row of map buttons sideways from the map's top-right corner, in pixels: positive " +
                "right, negative left. The pause mark, the maximize square and the map pin move together.");
            PauseButtonOffsetY = mod.BindMoved("Display", MapScreen, "Pause Button Offset Y", 0f,
                "Move the whole row of map buttons up or down, in pixels: negative down, positive up. The row sits in " +
                "the map's top-right corner and the biome name is moved down to sit under it, so it follows the row.");

            ClipMinimapMarkers = mod.BindMoved("Display", MapScreen, "Clip Minimap Markers", true,
                "Hide any marker that falls outside the minimap's circle, whichever mod drew it. Only applies when " +
                "something has made the minimap round, such as the Round Minimap mod: the game still decides what to " +
                "draw by the square the minimap used to be, so markers in the corners stand on the HUD outside the " +
                "circle with nothing under them. The game's own square minimap is left alone, corners and all. This " +
                "only ever hides, and only ever shows again what it hid itself, so nothing another mod wanted hidden " +
                "is disturbed.");

            MarkerTooltips = mod.BindMoved("Display", Labels, "Marker Tooltips", true,
                "Hovering a marker on the large map names it: what it is, its icon, whether it has been cleared or " +
                "searched, and who recorded it and when. Most markers carry no label on purpose, which is what keeps a " +
                "crowded map readable, so this is where that information lives.");
            MapOutStatusIcon = mod.BindMoved("Display", MapScreen, "Map Out Status Icon", true,
                "Show a folded-map icon among your status effects, beside Rested and Wet, while your pocket map is out, " +
                "so a glance tells you whether what you find is being written down. Applies at once.");
            HighlightPlayersHidesOthers = mod.BindMoved("Display", MarkerDisplay, "Highlight Players Hides Others", true,
                "While the players are lit up, draw nothing else at all. Off keeps the rest of the map and only grows " +
                "and colors the player markers, which is gentler but harder to read on a crowded map.");
            HighlightPlayersColor = mod.BindMoved("Display", MarkerDisplay, "Highlight Players Color", Colors.FromHex("#66E0FF"),
                "Color of the player markers while they are lit up.");
            HighlightPlayersSize = mod.BindMovedRange("Display", MarkerDisplay, "Highlight Players Size", 170, 100, 400,
                "How large the player markers are drawn while lit up, as a percentage of their normal size. They also " +
                "breathe slightly, so they read as alive rather than as another pin.");

            MapExtraSize = mod.BindMoved("Display", MapScreen, "Map Extra Size", "0,0",
                "How much larger than normal the large map is drawn, as width,height in UI pixels. The game leaves a " +
                "margin of wasted screen around the map; 0,0 keeps it and the largest value fills the screen. Negative " +
                "values make it smaller than the game draws it, down to a map still worth reading. Drag the gold grip " +
                "in the map's lower-right corner rather than typing here.");
            MapExtraSize.SettingChanged += (_, __) => MapFrame.Reload();
            MapPosition = mod.BindMoved("Display", MapScreen, "Map Position", "0,0",
                "Where the large map sits, measured from the middle of the screen in UI pixels. Drag the strip along " +
                "the very top edge of the map. It cannot be dragged off the screen, and there is nowhere to move it " +
                "once it fills the screen.");
            MapPosition.SettingChanged += (_, __) => MapFrame.Reload();
            MapResizeShowsMore = mod.BindMoved("Display", MapScreen, "Map Resize Shows More", true,
                "Growing the map shows more of the world instead of drawing the same world larger. The map's scale " +
                "comes from its height, so a taller map magnifies unless the zoom is let out to match; this lets it " +
                "out. Off keeps the zoom where you set it and a taller map simply draws bigger.");

            LegendSize = mod.BindMoved("Display", MarkerList, "Legend Size", "560,620",
                "Width and height of the legend panel, in pixels. Dragging its corner grip changes this.");
            LegendPosition = mod.BindMoved("Display", MarkerList, "Legend Position", "0,0",
                "Where the legend sits, measured from the middle of the screen. Dragging its title bar changes this.");
            CrossedOffFade = mod.BindMovedRange("Display", MarkerDisplay, "Crossed Off Fade", 70, 0, 100,
                "How far a crossed-off marker fades, as a percentage: it washes toward gray and goes part " +
                "transparent, so what is done stops competing with what is not. The small cross the game draws " +
                "over it is easy to lose on a dark or busy picture, and a neighboring marker's label can cover it " +
                "outright, which is why the marker itself changes too. 0 leaves crossed-off markers as bright as " +
                "the rest. Applies at once.");
            CrossedOffFade.SettingChanged += (_, __) => ClientPins.Restyle();

            ShowClearedDeposits = mod.BindMoved("Display", MarkerDisplay, "Show Cleared Deposits", true,
                "Keep drawing berry bushes, mushrooms, herbs and ore deposits after they have been used up, crossed " +
                "off, so you can see which ground has already been worked. Off hides every one of them whatever " +
                "Hidden Cleared Types says, that being the blanket switch for the lot; on, each type is drawn unless " +
                "that setting names it. The record is kept either way, and this does not touch places you have " +
                "searched, which Hidden Searched Places covers.");
            ShowClearedDeposits.SettingChanged += (_, __) => ClientPins.Restyle();
            HiddenCleared = mod.BindMoved("Display", MarkerDisplay, "Hidden Cleared Types", "",
                "Comma-separated types of deposit and plant whose markers are not drawn once used up, as item prefab " +
                "names or icon keys, e.g. Copper,Dandelion -- the same spelling the Catalog lines use. One type at a " +
                "time, which is what the \"done\" button on a row in the marker list writes: crossing off your copper " +
                "has nothing to do with whether you still want to see which raspberry bushes you have picked. Show " +
                "Cleared Deposits above is the blanket switch, and while it is off this one has nothing left to say.");
            HiddenCleared.SettingChanged += (_, __) => { CrossedOff.ForgetCleared(); ClientPins.Restyle(); };
            HiddenSearched = mod.BindMoved("Display", MarkerDisplay, "Hidden Searched Places", "",
                "Comma-separated kinds of place whose markers are not drawn once crossed off. Dungeons go by type " +
                "(Burial Chambers, Sunken Crypts, Frost Caves, Troll Caves, Infested Mines, Bear Caves, Other Dungeons, " +
                "named as in the Dungeons catalog with an s added); everything else by kind (Structures, Camps, Runestones, " +
                "Traders, Boss Altars, Portals), plus Placed Markers for the ones you put down yourself. The marker button's " +
                "list on the map edits this. The record is kept either way; used-up deposits have their own switch above.");
            HiddenSearched.SettingChanged += (_, __) => { CrossedOff.ForgetHidden(); ClientPins.Restyle(); };
            // "Map All Portals" was retired in 4.1.0. It asked whether to draw the portals
            // nobody had recorded, which was a real question while portals were recorded and is
            // not one now that none of them are: every portal is drawn from the server's list or
            // none is. "Show Portals", under Dynamic Markers with the ships and carts, is that
            // switch. Leaving both would be two settings for one thing, and the one that sounds
            // like it only adds extras would be the one that turns them all off.
            PortalColor = mod.BindLocal(GroupSection(Category.Portal), "Portals Marker Color", Colors.FromHex("#FF6600"),
                "Color of portal markers, which are worth picking out of the crowd because they are how you travel. " +
                "The default pair is two shades of orange; #A05BDD with #B07CFF as the pulse is a good violet " +
                "alternative.");
            StonePortalColor = mod.BindLocal(GroupSection(Category.Portal), "Portals Stone Marker Color", Colors.FromHex("#00B4FF"),
                "Color of the markers for portals that take ore and metal through, so the one that carries the copper " +
                "home is not the same color as the six that do not. Far from the portal color on purpose -- these are " +
                "told apart at a glance from across the map or not at all. Set it to the same value as Portal Marker " +
                "Portals Marker Color to stop telling them apart by color.");
            PortalPulseColor = mod.BindLocal(GroupSection(Category.Portal), "Portals Pulse Color", Colors.FromHex("#FF8800"),
                "Portal markers fade back and forth between their color and this one, so they catch the eye on a busy " +
                "map. Two shades of the same color read as a gentle pulse; two different colors are far louder. Pull " +
                "the alpha slider to zero for a steady color instead.");
            RevealNewMarkers = mod.BindLocal(MarkerDisplay, "Reveal New Markers Seconds", 30f,
                "How long a marker you have just recorded is drawn on both maps even though its kind or its icon is " +
                "hidden, so writing something down always shows you what you wrote. 0 turns it off. It does not " +
                "override the map-pin button's master switch or a marker you hid by hand, and it cannot show kinds " +
                "drawn on a vanilla icon (structures, portals, camps, boss altars) while vanilla's own icon button " +
                "has that icon switched off.");
            RevealCrossedOff = mod.BindMoved("Display", MarkerDisplay, "Reveal Crossed Off Seconds", 5f,
                "How long a marker you have just crossed off by clicking it stays on the map. Without this it can " +
                "go in the same frame -- hidden, if you hide that kind of crossed-off marker, or thinned away, " +
                "since a crossed-off marker loses its place to any neighbor that is not one -- taking with it the " +
                "thing that undoes it, which is another click on the same marker. Short on purpose: it is an undo " +
                "window rather than something to read. 0 turns it off and a cross-off goes at once, as it did " +
                "before 4.15.0.");
            PulseCrossedOff = mod.BindMoved("Display", MarkerDisplay, "Pulse Crossed Off Markers", true,
                "Swell and settle a marker through the seconds above, where it would otherwise have left the map, " +
                "so it reads as one on its way out rather than one you have chosen to keep. Worth having on: held " +
                "still, a crossed-off marker looks exactly like a marker that is staying, and anybody who hides " +
                "theirs would take the few seconds for the hiding having failed.");
            RevealCrossedOff.SettingChanged += (_, __) => ClientPins.Restyle();
            PulseCrossedOff.SettingChanged += (_, __) => ClientPins.Restyle();

            // Three settings and not one for each kind, because the whole point of thinning by
            // cell is that it needs no per-kind tuning: the cell follows the zoom and the counts
            // follow the ground. The mod has 121 settings already.
            ThinMarkers = mod.BindMoved("Display", MarkerDisplay, "Thin Overlapping Markers", true,
                "Zoomed out, markers wearing the same picture pile on top of each other -- the same berry bush forty " +
                "times over one meadow -- and drawing them all is what makes the full map slow. With this on, one " +
                "marker of each picture is drawn per patch of ground, so you still see that there are blueberries " +
                "and raspberries and tin here, without forty of each. Zoom in and the rest come back. Markers near " +
                "you are never thinned.");
            ThinSpacing = mod.BindMoved("Display", MarkerDisplay, "Marker Spacing On Screen", 1f,
                "How close two markers of the same kind have to be before one of them is held back, measured in " +
                "that kind's own marker widths on screen. 1 means their pictures are touching, which is what being " +
                "in the way means; below 1 they have to overlap outright, and above 1 they are thinned while a gap " +
                "still shows -- 2 holds one back with a clear marker's width between them. The patch is rounded down to " +
                "a power of two in meters, so what you ask for is an upper bound and a little less is what you get: " +
                "that draws more markers rather than fewer, and it is what keeps a thinned marker from reappearing " +
                "as you zoom out. Every marker drawn costs frames on a crowded map, so this is the dial between a " +
                "readable map and a fast one. Only matters with Thin Overlapping Markers on.");
            MostMarkersDrawn = mod.BindMoved("Display", MarkerDisplay, "Most Markers Drawn", 800,
                "A limit on how many markers are drawn at once, whatever the spacing allows. Each patch of ground " +
                "keeps one marker of every picture, which is the point of it, so enough different things standing " +
                "together can still add up; this is the backstop. Markers are given up from whichever kind has the " +
                "most of them drawn. 0 turns the limit off. The patch doubles to come under this, and a doubling " +
                "is four times the ground, so what gets drawn " +
                "lands somewhere under the limit rather than on it -- and the patch widens as soon as the limit is " +
                "passed but narrows again only once there is clear room, so a count wandering about the limit does " +
                "not take the whole map with it each time. Raise this if the map is quieter than you want: the cost " +
                "of a marker is in the hundreds nothing and in the thousands real.");
            ThinMarkers.SettingChanged += (_, __) => ClientPins.Restyle();
            ThinSpacing.SettingChanged += (_, __) => ClientPins.Restyle();
            MostMarkersDrawn.SettingChanged += (_, __) => ClientPins.Restyle();
            ShowHiddenWithin = mod.BindMoved("Display", MarkerDisplay, "Show Hidden Markers Within", 50f,
                "Markers this close to you are drawn even when their kind or their icon is switched off, so the map " +
                "near you always tells the truth: nothing there means nothing recorded there, rather than something " +
                "recorded and not shown. It is what makes switching off the common plants bearable -- you can hide " +
                "every raspberry on the map and still see the one you are standing next to. 0 turns it off. Same " +
                "limits as the reveal above: not against the master switch, not against a marker you hid by hand, " +
                "not over a crossed-off kind you have put away, and not for kinds drawn on one of vanilla's own " +
                "icons while vanilla has that icon switched off.");
            RequireMapOutToEdit = mod.BindSynced("Sharing", "Require Map Out To Edit", false,
                "You must have the pocket map out to place a marker, erase one (yours, someone else's or a recorded one) " +
                "or cross one off on the map screen. Pings are always allowed. Off by default: the map screen edits like vanilla.");
            RequireMapOutToRecord = mod.BindSynced("Sharing", "Require Map Out To Record", true,
                "Automatic recording of found things only happens while the pocket map is out. Turn off to record " +
                "found things whenever you are within the record radius, map or no map.");

            // All three are the server's. A table visit is not a local act: its last step is a
            // merge of your map with the shared map on the server, so how readily you touch a
            // table is how readily you ask the server to do that work. Five players with a wide
            // radius and a short cooldown standing in a base full of tables is a load nobody
            // chose. The sync key is deliberately left out of it -- asking for a sync by hand is
            // always allowed, whatever these say.
            AutoSyncTable = mod.BindSynced("Sharing", "Auto Sync", true,
                "Automatically read and write the cartography table when near and there are changes. Use advanced " +
                "settings to customize the radius and cooldown.");
            // Named for auto-sync though the sync key obeys it too, because auto-sync is what
            // a player meets it through: walking up to a table is how syncing normally happens,
            // and the key is best read as asking for that same sync a moment early.
            //
            // BindMoved and not BindRenamed, the two being easy to confuse here: BindRenamed
            // drops the old value on purpose, which is right where a rename carries a change of
            // meaning, and this one changes nothing but the word in front of it. Same section
            // either way, so this is a pure rename that keeps what the player set and takes the
            // old line out of their file.
            TableSyncRadius = mod.BindMoved("Sharing", "Sharing", "Auto Sync Radius", 1f,
                "Server only. How close to a cartography table you must stand, in meters from you to its edge, for " +
                "auto-sync and the sync key.", synced: true, oldKey: "Sync Radius");
            TableSyncCooldown = mod.BindSynced("Sharing", "Auto Sync Cooldown", 60f,
                "Seconds between automatic syncs of the same table while you stay in reach. The sync key ignores this, " +
                "so a player who wants their map up to date right now never has to wait on it.");

            RecordEnabled = mod.BindLocal(MarkerRecording, "Enabled", true,
                "While the pocket map is out, automatically record things you have found. Nothing is ever recorded " +
                "that you did not look at or interact with yourself.");
            RecordManualFromOthers = mod.BindLocal(MarkerRecording, "Record Manual Markers From Others", true,
                "Copy markers other players placed by hand onto your map, when you merge at a cartography table or " +
                "compare maps standing together. A Record switch of the same sort as the ones below, because taking a " +
                "marker off somebody else's map is the same act as writing one down on seeing the thing itself. " +
                "Off turns them away as they arrive: nothing is erased, the other map keeps every one of them, and " +
                "turning this back on takes them in at the next merge. Your own placed markers are never affected, " +
                "nor is anything this mod recorded for something really in the world. A marker you do not copy is one " +
                "you cannot pass on to a third player, which is the honest cost of not having it. To hide the ones " +
                "already on your map, use \"Show Manual Markers From Others\" instead -- this one only ever decides " +
                "what arrives next.");
            RecordRadius = mod.BindLocal(MarkerRecording, "Record Range", 0f,
                "0 (default): taking the map out writes down everything you have found recently, wherever you are now. " +
                "Otherwise only finds within this many meters of you are written down.");
            RecordDwell = mod.BindLocal(MarkerRecording, "Record Dwell", 0f,
                "Seconds the map must be out before it starts recording. Zero writes as soon as it is out, which is " +
                "the deliberate act already. A delay here reads as nothing happening, so set it only if you want the " +
                "map to feel slow to write.");
            BlockWhileAttacked = mod.BindLocal(MarkerRecording, "Cannot Write Under Attack", true,
                "You cannot write on the map while something is hitting you. Enemies merely being nearby do not stop " +
                "you, unlike resting: you can stand your ground and write if you choose, but not while taking hits.");
            AttackedSeconds = mod.BindLocal(MarkerRecording, "Under Attack Seconds", 5f,
                "How long after being hit you still count as under attack.");
            BlockWhileMoving = mod.BindLocal(MarkerRecording, "Cannot Write While", Movement.Never,
                "Writing needs you to hold still: Never means movement is no obstacle, Running blocks writing only " +
                "while you run, and Moving means you must stop for a moment, walking included.");
            FoundMemoryMinutes = mod.BindLocal(MarkerRecording, "Found Memory Minutes", 30f,
                "How long your character remembers something found but not yet written down. Seeing it again restarts the " +
                "clock. The memory is saved with the character, so a relog inside the window does not lose it. 0 = never forget.");
            LookDwell = mod.BindLocal(MarkerRecording, "Look Dwell", 0.75f,
                "Seconds you must keep looking at something for it to count as found. Things under the crosshair within " +
                "interaction range, and anything you interact with, count immediately.");

            RecordWishbone = mod.BindLocal(MarkerRecording, "Record What The Wishbone Finds", true,
                "While a wishbone is worn, write down whatever it is pinging about -- buried treasure, a silver vein " +
                "under the snow -- at the spot itself, without digging it up. Nothing is invented: the game tells the " +
                "wishbone exactly which thing it has found, and this asks it the same question. Kinds you have switched " +
                "off stay off, and a thing already marked is still only marked once.");

            foreach (var cat in InGroupOrder())
            {
                string label = Categories.Label(cat);
                // A kind only ever placed by hand, or drawn live from the server, is never
                // recorded, so none of the recording settings would mean anything for it.
                if (!Categories.IsPlacedOnly(cat) && !Categories.IsLive(cat) && !Categories.MarkedByGame(cat))
                {
                CategoryEnabled[cat] = mod.BindMoved("Recording", GroupSection(cat), label + " Recorded", Categories.DefaultEnabled(cat),
                    "Record " + label.ToLowerInvariant() + " you have found." +
                    (cat == Category.Structure ? " Off by default: useful if you like to track which ruins and abandoned houses you have already searched (click a marker on the map to cross it off)." : ""),
                    oldKey: "Record " + label);
                }
                // A live kind's switch belongs with the other dynamic-marker settings rather than
                // among the display ones, which are all about markers written on the map.
                ShowKind[cat] = Categories.IsLive(cat)
                    // A live kind's switch has been in two places: Display, and then Dynamic
                    // Markers from 3.x. Somebody who never ran a version in between still has
                    // theirs in Display, so both are looked for -- the nearer home first, and
                    // CarryOver only takes a value when the setting is still at its default, so
                    // asking twice cannot overwrite the answer the first one found.
                    ? mod.CarryOver(mod.BindMoved(WasDynamic, GroupSection(cat), label + " Shown", true, LiveShowNote(label),
                                                  oldKey: "Show " + label),
                                    "Display", GroupSection(cat), label + " Shown", true, oldKey: "Show " + label)
                    : mod.BindMoved("Display", GroupSection(cat), label + " Shown", true,
                      "Draw recorded " + label.ToLowerInvariant() + " markers on your map. Off hides them on both the large map and the " +
                    "minimap; they stay on your map and keep syncing. To hide single icons instead (say only dandelions) use Hidden Icons.",
                      oldKey: "Show " + label);
                ShowKind[cat].SettingChanged += (_, __) =>
                {
                    ClientPins.Restyle();
                    // The two kinds the game marks itself can be drawn by this mod instead, and
                    // those markers are put up rather than restyled. Told here so the switch
                    // answers in the same frame instead of at the drawer's next look, which is
                    // every two seconds and reads as a switch that did not work.
                    OwnMarks.Forget();
                };
                // Size and minimap for a marker this mod drew into your map, which is what the
                // styling pass reads. A live kind has no such marker -- its pins are the server's
                // answer, drawn and thrown away -- so it answers the same two questions in its own
                // section, at its own range, applied after a layout in LivePins. A kind the game
                // marks itself answers neither: those are drawn from the game's own pins in
                // OwnMarks, which reads nothing of ours, so both were a control wired to nothing.
                if (!Categories.IsLive(cat) && !Categories.MarkedByGame(cat))
                {
                ShowOnMinimap[cat] = mod.BindMoved("Recording", GroupSection(cat), label + " On Minimap", true,
                    "Show recorded " + label.ToLowerInvariant() + " markers on the small minimap (when they are shown at all).");
                MarkerSize[cat] = mod.BindMovedRange("Recording", GroupSection(cat), label + " Marker Size", Categories.DefaultSize(cat), 20, 100,
                    "Size of recorded " + label.ToLowerInvariant() + " markers on the map, as a percentage of the normal marker size.",
                    TheGreatestMapMod.Tier.Advanced);
                ShowOnMinimap[cat].SettingChanged += (_, __) => ClientPins.Restyle();
                MarkerSize[cat].SettingChanged += (_, __) => ClientPins.Restyle();
                }
                else if (Categories.IsLive(cat))
                {
                LiveOnMinimap[cat] = mod.BindMoved(WasDynamic, GroupSection(cat), label + " On Minimap", true,
                    "Show the " + label.ToLowerInvariant() + " on the small minimap, when they are shown at all. " +
                    "Off leaves them on the large map alone.");
                LiveSize[cat] = mod.BindMovedRange(WasDynamic, GroupSection(cat), label + " Marker Size", 100, 50, 400,
                    "Size of the " + label.ToLowerInvariant() + " drawn on the map, as a percentage of the normal " +
                    "marker size. It goes to 400 where a recorded kind stops at 100, because these are the few " +
                    "moving things on a map of still ones and there are a handful of them against thousands of " +
                    "markers: a ship you are trying to find at sea is worth the room it takes, while a bigger " +
                    "raspberry bush is only a crowded map made worse.", TheGreatestMapMod.Tier.Advanced);
                LiveSize[cat].SettingChanged += (_, __) => ClientPins.Restyle();
                LiveOnMinimap[cat].SettingChanged += (_, __) => ClientPins.Restyle();
                }
                // The numbers that tune recording, last because they are the least of it: a
                // config manager keeps them behind its Advanced box, and the three of them have
                // never been touched in either test profile. They are per kind and not one
                // global with a list of exceptions because their defaults genuinely differ --
                // one marker per berry bush so a clump shows its size, twenty meters for a
                // dungeon; a dandelion seen at twenty meters, a crypt mouth at eighty. A global
                // default would have to ship with thirteen of the fourteen kinds listed as
                // exceptions, which is this matrix again with the explanations stripped off.
                if (!Categories.IsPlacedOnly(cat) && !Categories.IsLive(cat) && !Categories.MarkedByGame(cat))
                {
                MarkerSpacing[cat] = mod.BindMoved("Recording", GroupSection(cat), label + " Marker Spacing", Categories.DefaultSpacing(cat),
                    "Do not record " + label.ToLowerInvariant() + " if a marker with the same icon already exists within this many " +
                    "meters. Small values give one icon per plant so a clump shows how many there are. The find stays pending and " +
                    "is written once that marker is gone.", tier: TheGreatestMapMod.Tier.Advanced);
                LabelSpacing[cat] = mod.BindMoved("Recording", GroupSection(cat), label + " Label Spacing", Categories.DefaultLabelSpacing(cat),
                    "Text labels on recorded " + label.ToLowerInvariant() + " markers: -1 = never (the icon says it all), " +
                    "0 = always, or a distance in meters so a clump gets one label (a new marker is icon-only when a marker " +
                    "with the same icon and name that already has a label lies within that distance). Whether a marker " +
                    "carries a label is settled when it is written, so this decides the " + label.ToLowerInvariant() +
                    " you find from now on. Asking for fewer labels thins the markers you already have, at the next " +
                    "sync; asking for more does not write a label onto a marker that has none, because a marker whose " +
                    "label you rubbed out yourself looks exactly like one that never had one. Hovering a marker names " +
                    "it whatever this says.", tier: TheGreatestMapMod.Tier.Advanced);
                // Nests labeled every single marker, because the kind reached the enum after the
                // switch that decides this and fell through to a catch-all that labels. A fixed
                // default cannot reach anybody who has already run a version with the bug: their
                // config holds the 0 it wrote for them. This can.
                if (cat == Category.DrakeNest)
                    LabelSpacing[cat] = mod.Retune(LabelSpacing[cat], 0f, -1f);
                LookDistance[cat] = mod.BindMoved("Recording", GroupSection(cat), label + " Look Distance", Categories.DefaultLookDistance(cat),
                    "How far away " + label.ToLowerInvariant() + " can be and still count as seen when you look straight at them " +
                    "with clear line of sight. Interacting, or having them under the crosshair within reach, always counts.",
                    tier: TheGreatestMapMod.Tier.Advanced);
                }
                OneOffs(mod, cat);
                if (Categories.UsesPrefabList(cat))
                {
                    CategoryPrefabs[cat] = mod.BindMoved("Catalog", GroupSection(cat), label + " Prefabs", Categories.DefaultPrefabs(cat),
                        "Comma-separated prefab names that count as " + label.ToLowerInvariant() +
                        ". Prefab=Display Name overrides the marker text; add |Icon (an item prefab name, or pin:<VanillaPinType>) " +
                        "to override the icon. Without |Icon, plants use the icon of the item they give and deposits the icon " +
                        "of what they drop. " + Categories.CatalogNote(cat),
                        tier: TheGreatestMapMod.Tier.Hidden, oldKey: label);
                }
                CategoryIcon[cat] = mod.BindMoved("Icons", GroupSection(cat), label + " Icon", Categories.DefaultIcon(cat),
                    "Fallback icon for " + label.ToLowerInvariant() + " markers when the thing's own item icon cannot be worked out: " +
                    "an item prefab name (its inventory icon is used), piece:<prefab> (a building piece's build-menu picture) " +
                    "or pin:<VanillaPinType> such as pin:Icon0, pin:Memorial, pin:Boss.",
                    tier: TheGreatestMapMod.Tier.Hidden, oldKey: label);
            }

            OrderTheCatalogOnce();
            FixShippedIconsOnce();

            // Written by the marker list, not by hand. It holds what the player has changed
            // rather than what is on, so that a group added by a later version starts at the tier
            // that version chose for it -- a saved list of what was on would have said nothing
            // about a group that did not exist yet, and silence would have read as off.
            RecordingExceptions = mod.BindLocal(MarkerRecording, "Recording Exceptions", "",
                "Groups of things you have switched recording on or off for, as Group=on or Group=off separated by " +
                "the | character. The marker list writes this: tick 'Show what you are not recording' in its gear " +
                "menu to see every group and switch any of them. Anything not named here is recorded or not " +
                "according to what this version ships, so leaving it empty is the ordinary state.");
            ShowNotRecording = mod.BindMoved("Display", MarkerList, "Show What You Are Not Recording", false,
                "Add a row to the marker list for each group of things this mod knows about and is not writing " +
                "markers for, so you can see what they are and ask for any of them. There is no other honest way " +
                "to offer the choice: a group nobody is recording has no markers, so nothing in a list built from " +
                "the map could ever mention it, and a config file full of prefab names is not a question anyone " +
                "can answer. Also in the marker list's gear menu, which is where it is meant to be used.");
            ShowNotRecording.SettingChanged += (_, __) => KindMenu.Relayout();

            RecordingExceptions.SettingChanged += (_, __) =>
            {
                Tiers.Forget();
                ClientPins.Restyle();
            };

            StructuresIncludeUnlisted = mod.BindLocal(MarkerRecording, "Structures Include Unlisted", true,
                "Treat any outdoor location that is not listed under another kind as a structure (the location's prefab name, " +
                "tidied up, becomes the marker text). Turn off to record only the listed structure prefixes.");
            StructuresExcludePrefixes = mod.BindLocal(MarkerRecording, "Structures Exclude Prefixes", "Vegvisir_,Runestone_,Meteorite,TarPit,Rock,Hugin,StartTemple,Pickable,Vegetation,Tree,Bush,MountainGrave,MountainWell," +
                "InfestedTree,SwampHut,SwampRuin,SwampWell,Grave1,FireHole,ShipWreck,ShipSetting,CharredRuins," +
                "FortressRuins,VoltureNest,Ruin,StoneHouse,StoneTowerRuins,Mistlands_Statue,Mistlands_Viaduct",
                "Comma-separated prefab name prefixes never swept in as structures. This is about the places the " +
                "catalog does not name: a location listed under Structures above is recorded because it is listed, " +
                "whatever this says, so leaving one out means taking its line out as well.");
            CutShippedLinesOnce();
            // And the ones that changed kind rather than went away. After the cuts, so a type
            // that was cut and then moved is not written to the exclusion list by one pass and
            // recorded by the other.
            MoveShippedLinesOnce();
            // After the icon corrections above, not before: an entry correction matches the whole
            // entry, icon and all, so it has to see the icon the correction leaves behind.
            FixShippedEntriesOnce();
            FoldDuplicates = mod.BindSynced(MarkerRecording, "Fold Markers Standing On One Another", true,
                "After markers arrive from somebody else, fold any that stand on one another into one. Recording " +
                "already refuses to write a marker where one of the same icon is in the way, but it can only check " +
                "this map -- another player who found the same cave first wrote theirs just as honestly, and a merge " +
                "keeps both, so the pair sits one on top of the other and crossing one off leaves a bright marker " +
                "wearing a red cross. What the folded ones knew is kept: crossed off if any of them was, and a name " +
                "if the survivor had none. Two markers that carry different names are left alone, since two names " +
                "side by side are two things somebody meant to tell apart. Every map folds a pair the same way " +
                "round, so they agree rather than " +
                "erasing each other's. The console command tgm_dedupe does the same on demand, and lists first.");

            ApplyLabelRulesOnSync = mod.BindSynced(MarkerRecording, "Apply Label Rules To Existing Markers", true,
                "After each sync, apply the label rules above to recorded markers that already exist: within each kind, the " +
                "oldest marker of a same-named cluster keeps its label and the others lose theirs, for everyone. Labels are only " +
                "ever removed, never added back. The console command tgm_relabel does the same on demand.");
            RepairDungeonIcons = mod.BindSynced(MarkerRecording, "Repair Dungeon Icons", true,
                "Correct dungeon markers wearing the swamp crypt key because their cave was not in the catalog when they " +
                "were written, such as bear caves. Only markers with that icon whose name says otherwise are touched, so a " +
                "real sunken crypt keeps it. Runs when your map loads and after each merge, which also catches markers " +
                "arriving from players still on an older version. The console command tgm_reicon does the same on demand.");
            ForgetTilledCrops = mod.BindSynced(MarkerRecording, "Forget Crops On Tilled Ground", true,
                "Server only. Erase markers for plants growing on ground somebody tilled, as you come across them. " +
                "Maps written before this mod knew the difference carry a marker for every crop in a farm -- dozens " +
                "on one field -- and they are not discoveries. Whether ground is tilled can only be read where " +
                "terrain is loaded, so there is no world sweep: a farm clears itself the next time anyone walks " +
                "across it. Your own \"Record Plants In Your Base\" still holds it off your client.");

            RecordInBase = mod.BindLocal(MarkerRecording, "Record Plants In Your Base", false,
                "Write down berries, mushrooms, herbs, seeds and plants growing on ground you have tilled, or standing " +
                "inside one of your own bases. Off by " +
                "default: the carrots and turnips in your own garden are not a discovery, and a farm fills the map " +
                "with markers for crops you planted and already know about. A base is the game's own idea of one, the " +
                "ground a workbench or fire keeps monsters out of, so it covers the yard as well as the house. Ore " +
                "deposits are not covered: one standing in your yard is still worth knowing about.");

            CrossOffStructuresOnChest = mod.BindSynced(MarkerRecording, "Cross Off Structures When Searched", true,
                "Opening a chest inside a structure or an enemy base crosses its marker off for everyone. If it has no " +
                "marker yet, the place is remembered as searched and its marker starts crossed off when it is recorded. " +
                "The key says structures because that is all it covered when it was written; the dvergr excavations and " +
                "the charred fortresses it has always applied to are enemy bases now, and the fuling villages joined them.");
            CrossOffMinedCopper = mod.BindSynced(MarkerRecording, "Cross Off Mined Copper", false,
                "Cross a copper deposit's marker off for everyone once it has been mined to nothing. Off by default, because " +
                "a copper deposit runs on underground and a player cannot always tell whether they have got all of it, so " +
                "crossing it off for them would tell them something they could not know. Tin and plants are always crossed " +
                "off, since there is no doubt when those are done. You can still cross one off by hand.");
            CrossOffMinedSilver = mod.BindSynced(MarkerRecording, "Cross Off Mined Silver", false,
                "Cross a silver vein's marker off for everyone once it has been mined to nothing. Off by default for the " +
                "same reason as copper: part of a vein can be out of sight, and the map should not know more than the " +
                "player does. You can still cross one off by hand.");
            foreach (var entry in CategoryPrefabs.Values)
                entry.SettingChanged += (_, __) => { Catalog.Invalidate(); KindInference.Invalidate(); };
            StructuresExcludePrefixes.SettingChanged += (_, __) => Catalog.Invalidate();
            // A kind's fallback icon is the last step of working out what a marker wears, so a
            // change to one has to throw the worked-out answers away and redraw.
            foreach (var entry in CategoryIcon.Values)
                entry.SettingChanged += (_, __) => { Catalog.Invalidate(); ClientPins.Restyle(); };

            PinMarkerMenu = mod.BindMoved("Display", MarkerList, "Pin Marker List Open", false,
                "Keep the marker button's list open: it stops closing when you click elsewhere on the map, comes back " +
                "by itself each time you open the map, and can be dragged about the map by its title. Escape still " +
                "closes it. The stick pin in the list's top corner sets this, so it can be set without leaving the map.");
            PinnedMenuSpot = mod.BindMoved("Display", MarkerList, "Pinned Marker List Spot", Vector2.zero,
                "Where the marker list sits, as a fraction of the screen. Dragging the list by its title is what sets " +
                "this; zero means it has never been moved, and then the list opens where you clicked the button. It is " +
                "honored whether the list is pinned or not, so a list you have carried to a corner of the map stays in " +
                "that corner. Pinning does not write it, so a value typed in here is not overwritten.");

            AdoptNameHints = mod.BindLocal(MarkerRecording, "Adopt Name Hints", "",
                "What your own shorthand on a hand-placed marker means, for tgm_adopt, as " +
                "name=answer pairs: \"T=TrollCave, S=Greydwarf_camp, BARNACLE=none, PLAINS=none\". The answer is " +
                "part of a prefab name or of the name this mod would give the thing, and the marker is only " +
                "converted if something matching it is within reach; \"none\" means never convert that marker at " +
                "all, which is the answer for a note about a biome or a two-star boar. A leading star level is " +
                "ignored, so T covers 1*T and 2*T. Without a hint, a marker you named is converted only if the " +
                "answer agrees with the name, so nothing you wrote is lost quietly -- the listing names every " +
                "marker it left alone and what the world offered for it, which is how you know what to put here.");
            AdoptPinMeanings = mod.BindLocal(MarkerRecording, "Adopt Pin Meanings", "",
                "Which of the game's five placeable pins mean what, for tgm_adopt, as type=meaning pairs: " +
                "\"Icon3=place, Icon0=fire, Icon1=resource\". The meanings are place, resource, fire and unknown. " +
                "Left empty it reads the name of the picture the game draws for each pin -- a hammer is a place, a " +
                "dot is a resource -- and the listing prints what it decided for each of your pins, so a wrong " +
                "guess is something you can see rather than something that happens to your map.");

            PlayerArrowSize = mod.BindMovedRange("Display", MarkerDisplay, "Player Arrow Size", 100, 50, 400,
                "Size of your own arrow on the large map, as a percentage of the normal size. Pan and zoom around a " +
                "few hundred markers and a small arrow is easy to lose; this is the one thing on the map that had no " +
                "size of its own, because the game draws it as part of the map rather than as a marker. It does not " +
                "apply while you have a ship's helm: there is next to nothing on the water to lose an arrow among, so " +
                "the size buys nothing there and costs the precision you want while steering.");
            PlayerArrowSize.SettingChanged += (_, __) => { if (PlayerArrowSize.Value == 100) PlayerArrow.Reset(); };

            PlayerMarkerSize = mod.BindMovedRange("Display", MarkerDisplay, "Player Marker Size", 100, 50, 400,
                "Size of the other players' markers on the map, as a percentage of the normal size. These are the " +
                "game's own markers rather than this mod's, and on a map carrying hundreds of markers three moving " +
                "dots are easy to lose; making them larger is the quietest way to keep them findable.");
            PlayerMarkerSize.SettingChanged += (_, __) => ClientPins.Restyle();

            LocateSeconds = mod.BindMoved("Display", MarkerList, "Locate Seconds", 6f,
                "How long markers pulse after you press \"locate\" on their row in the marker list. They swell and " +
                "brighten twice a second and fade back over the last second; nothing is hidden and nothing is changed.");

            ShowMarkerLabels = mod.BindMoved("Display", Labels, "Show Marker Labels", true,
                "Write marker names on the large map. Off draws the icons alone, which is worth having on a map with " +
                "thousands of them: the label rules already thin a cluster down to one name, and past a certain " +
                "density even that is a wall of words over the terrain. The names are not lost -- hovering a marker " +
                "still names it, the marker list still finds it by name, and switching this back on writes them all " +
                "again. There is a row in the marker list that does the same thing without leaving the map.");
            ShowMarkerLabels.SettingChanged += (_, __) => ClientPins.RedrawLabels();

            ShowBossLabels = mod.BindMoved("Display", Labels, "Show Boss Labels", true,
                "Write the names of the boss altars on the large map -- the ones the game writes itself when you find " +
                "a summoning stone. Kept apart from the marker labels for the same reason the portal names are: there " +
                "are five of them on a whole world, each one is worth reading, and they have nothing in common with " +
                "the thousands of names a recorded map carries. Turning the marker labels off used to take these with " +
                "them, which is a lot to lose for a change made about berry bushes.");
            ShowBossLabels.SettingChanged += (_, __) => ClientPins.RedrawLabels();



            ShowPortalLabels = mod.BindMoved("Display", Labels, "Show Portal Labels", true,
                "Write portal names on the large map. Kept apart from the marker labels because the two are not the " +
                "same complaint: a portal name is worth reading and there are a dozen of them, while marker names run " +
                "to thousands. A base with six portals writes six words across itself, which is reason enough to want " +
                "these gone while keeping the rest.");
            ShowPortalLabels.SettingChanged += (_, __) => Portals.Redraw();

            // All three carry from [Dynamic Markers] and not from where they first lived,
            // which is where 4.17.2 left them: each had already moved once, and naming the
            // older section here would look for a line that release rewrote years ago. The
            // chained CarryOver is the older section, for a file old enough to still hold it --
            // "Sharing" rather than "Server" for the two below, because the fold at the top of
            // Bind has renamed every [Server] line but one before any of this runs.
            ShowTransportLabels = mod.CarryOver(
                mod.BindMoved(WasDynamic, GroupSection(Category.Ship), "Show Transport Labels", false,
                    "Write the name of each ship and cart beside its pin on the large map. Off by default: a harbor of six " +
                    "ships writes six names across the coast, the icon already says what is there, and hovering a pin names it."),
                "Display", GroupSection(Category.Ship), "Show Transport Labels", false);
            ShowTransportLabels.SettingChanged += (_, __) => Transports.Redraw();

            TransportSweepSeconds = mod.CarryOver(
                mod.BindMoved(WasDynamic, GroupSection(Category.Ship), "Transport Sweep Seconds", 5f,
                    "Server only. How often the server walks the world for ships and carts and tells clients where they " +
                    "are. These pins answer \"where did I leave it\", not \"where is it this second\", so a tighter interval " +
                    "buys little and costs a walk of every object in the world. A vessel actually moving does not wait on " +
                    "this -- see Transport Movement Seconds.", synced: true),
                "Sharing", GroupSection(Category.Ship), "Transport Sweep Seconds", 5f);

            TransportLiveSeconds = mod.CarryOver(
                mod.BindMoved(WasDynamic, GroupSection(Category.Ship), "Transport Movement Seconds", 0.25f,
                    "Server only. How often a vessel already found has its new position passed on -- a lookup each, so " +
                    "it costs nothing. A ship under sail slides along the map instead of jumping every few seconds, while " +
                    "moored ships send nothing, because nothing has moved. Raise it if the server is short of " +
                    "bandwidth.", synced: true),
                "Sharing", GroupSection(Category.Ship), "Transport Movement Seconds", 0.25f);

            StopWaitingAfter = mod.BindMoved("Server", "Sharing", "Stop Waiting For A Player After", 5000,
                "Server only. How far behind a player may fall, in changes to the shared map, before the server " +
                "stops holding erased markers open for them. Without a cutoff, one player who quits pins every " +
                "later erasure forever. For five people exploring, 5000 is about two months of play.",
                synced: true);

            // ── what players have made, colored into the map ───────────────────────
            //
            // The switches here are the server's because they decide whether the server sweeps
            // the world and whether every client samples the ground it walks over. The colors and
            // how boldly it is drawn are nobody's business but the player looking at the map.
            PaintEnabled = mod.BindRenamed(Painting, "Player Structures Enabled", "Server Shares Player Developments", false,
                "Server only. The master switch, off by default. On, the server works out where players have " +
                "built, paved, hoed and farmed across the whole world and sends it to everybody, to be colored " +
                "into their maps. Off, none of it runs and any map already painted goes back to the way the game " +
                "drew it. Players each need Show Player Developments as well, which is also off by default, so " +
                "turning this on does not redraw anybody's map until they ask for it. The settings below only " +
                "matter once this is on.", true);
            ShowMapPaint = mod.BindRenamed(Painting, "Show Map Painting", "Show Player Developments", false,
                "Off by default. Color what the server shares into your own map -- large map, " +
                "minimap and the parchment alike, with fog and zoom handled for free. Off leaves the map exactly " +
                "as the game drew it. It is drawn at the map's own resolution of about twelve meters to a pixel, " +
                "so a path comes out wider and softer than it is; sharpening that is the part still being worked " +
                "on.");
            PaintBuildings = mod.BindSynced(Painting, "Paint Player Buildings", true,
                "Server only. Color the ground players have built on into the map itself, wood in one color and " +
                "stone in another, rather than putting a marker on it. A base is not a point and a marker cannot say " +
                "how big it is. The server sweeps for pieces a player raised -- the ruins and camps the world " +
                "generated are not touched, since only a player's piece carries a builder.");
            PaintRoads = mod.BindSynced(Painting, "Paint Paved Roads", true,
                "Server only. Color paved ground into the map, so the roads players have laid show up as roads. Read " +
                "from the world's own record of every patch of ground anybody has shaped, so a road is on the map " +
                "whether or not anyone has walked it since -- including ones laid before this mod was installed.");
            PaintDirtPaths = mod.BindSynced(Painting, "Paint Dirt Paths", true,
                "Color the ground players have flattened with a hoe, which is how most trails between places get " +
                "made. Read the same way as paved road, from the world's record rather than from anyone walking it. " +
                "This covers a leveled yard as well as a path: both are ground somebody deliberately made flat. " +
                "Ground that went somewhere instead -- up into a wall, down into a pit -- is the other two " +
                "settings.");
            PaintFarmland = mod.BindSynced(Painting, "Paint Farmland", true,
                "Color cultivated ground into the map, so fields read as fields rather than as whatever grows on " +
                "them. This is the ground the cultivator turned over, not the crops standing in it -- the mod does " +
                "not mark planted crops at all.");
            PaintSharpMinimap = mod.BindLocal(Painting, "Sharp Minimap", true,
                "Draw the painting on the minimap at the resolution of what you are looking at, the way the " +
                "large map does, instead of at the map's own twelve meters to a pixel. The minimap shows a " +
                "small enough patch of world that twelve meters a pixel is a blur, so this is most of the " +
                "difference between a path and a smear. It is drawn to a window wider than the minimap shows " +
                "and panned across, so walking does not redraw it. Turn it off if you would rather spend " +
                "nothing at all on the minimap.");
            PaintOutlines = mod.BindLocal(Painting, "Draw Outlines", true,
                "Draw a hard line around the edge of each building, road and field instead of leaving it as a " +
                "block of color. Straightens the steps the grid leaves behind, so a wall looks like a wall. " +
                "Turn it off to see the plain coloring underneath.");
            PaintGroundVariation = mod.BindLocal(Painting, "Varied Ground Shades", 0.2f,
                "How much the shade of paths, roads and fields wanders from place to place, so that ground " +
                "reads as ground rather than as a sticker laid over the map. The game's own map does this -- " +
                "meadows are a dozen greens and not one -- and a single flat brown is most of what makes a " +
                "painted yard look pasted on. The pattern is fixed to the world, so it does not crawl when you " +
                "pan or zoom, and it is the same for everybody. 0 is one flat color, 0.35 is a gentle mottling, " +
                "and 1 is as varied as it goes. Buildings are left alone: a hall is made of something, and " +
                "dappling it only looks like dirt. The default is measured rather than chosen: real " +
                "ground in the game wanders about a seventh either side of its own brightness.");
            PaintDetailMeters = mod.BindSynced(Painting, "Paint Detail Meters", 1f,
                "Server only. How fine the painting is recorded, in meters. Smaller draws a truer shape and costs " +
                "more to send; past the ceiling on one message the server drops farmland, then dirt paths, and says " +
                "so in its log. Raise this if your world is large enough to hit it. One meter is the smallest floor " +
                "piece; half a meter is as fine as it goes and costs four times as many cells.");
            BuildSweepSeconds = mod.BindSynced(Painting, "Build Sweep Seconds", 120f,
                "Server only. How often the server walks the world for player-built pieces. The heaviest sweep the " +
                "mod does -- four hundred prefabs across every sector -- and a base does not move, so it is spread " +
                "over many frames and run rarely. Paths and paving come in the same pass, so it is also how long " +
                "ground you have just hoed takes to reach the map.");
            PaintRaisedGround = mod.BindSynced(Painting, "Paint Raised Ground", false,
                "Server only. Whether ground you built up -- a terrace, an earth wall, a causeway across a marsh -- " +
                "is drawn as well as ground you deliberately made a path of. These are often the landmarks of a " +
                "base, which is why they get their own setting rather than sharing one with the holes.");
            PaintDugGround = mod.BindSynced(Painting, "Paint Dug Ground", false,
                "Server only. Whether ground you cut away -- a pit, a moat, a mining scrape -- is drawn. Mostly " +
                "this is not something anybody meant to draw: the game paints dirt under its own earthworks, so " +
                "every swing that clipped the ground beside a copper vein comes out as though it were a road. A " +
                "moat around a base is the exception.");
            PaintShapedLeastMeters = mod.BindSynced(Painting, "Shaped Ground Least Meters", 1f,
                "How far the ground has to have moved before it counts as an earthwork rather than as ground " +
                "somebody leveled. Below this it is drawn as a dirt path; above it, it is a wall or a hole and " +
                "only shows if Paint Raised Ground or Paint Dug Ground says so. Raise it if mining scrapes are " +
                "coming out as yards, lower it if a shallow terrace is.");
            PaintLeastPieces = mod.BindSynced(Painting, "Least Pieces To Draw", 6,
                "Server only. How much building has to stand in one place before the map draws it. Everything a " +
                "player raises is a piece, so without this the campfire lit while exploring and the lone torch on a " +
                "hilltop came out as buildings in the middle of nowhere. A cell is drawn when this many pieces stand " +
                "within twelve meters of it, so a hut counts and a torch does not. Counted over a distance rather " +
                "than over cells, so Paint Detail Meters can change without retuning it. 1 draws everything.");
            PaintSpread = mod.BindRetuned(Painting, "Paint Spread", 1, 0,
                "How many map pixels around each painted one are painted too. A map pixel is about ten meters, which " +
                "is already wider than most of what is drawn on it, so each step up this multiplies what you see: 1 " +
                "makes every painted pixel a three by three block, about thirty meters across, and a four meter road " +
                "comes out as a thirty meter band with soft edges. 0 draws what is really there and nothing more, " +
                "which is the default; raise it only if you are reading the map at arm's length and want small " +
                "things to shout.");
            PaintOverWater = mod.BindLocal(Painting, "Paint Over Water", true,
                "Draw building and road that stand over water -- docks, bridges, a longhouse on stilts. The game " +
                "decides where the sea is from the map's heights rather than its colors, so these have to be lifted " +
                "a meter above the water line to be seen at all; that is a liberty with the map, and off leaves the " +
                "water alone and loses them.");
            // Dark again, and this is the third value rather than a return to the first. The
            // original #704F2E was abandoned for reading as swamp, and that is a warning about
            // muted browns rather than about dark ones: the map's terrain is all low saturation,
            // so a color is mistaken for ground when it is washed out, not when it is deep. This
            // one is darker than the tan it replaces and far more saturated than anything the
            // terrain is painted in. Two retunes because there are two old defaults to carry.
            WoodColor = mod.Retune(mod.Retune(
                mod.BindLocal(Painting, "Wood Color", Colors.FromHex("#8A5524"),
                "The color wooden building is drawn in. " +
                "Hardwood and the rest of the timbers count as wood. A deep saturated brown: it reads as something " +
                "somebody built rather than as ground, which a paler or greyer brown does not."),
                Colors.FromHex("#704F2E"), Colors.FromHex("#8A5524")),
                Colors.FromHex("#C49A6C"), Colors.FromHex("#8A5524"));
            StoneColor = mod.BindLocal(Painting, "Stone Color", Colors.FromHex("#808085"),
                "The color stone building is drawn in. Marble, ashstone and ancient stone count as stone.");
            IronColor = mod.BindLocal(Painting, "Iron Color", Colors.FromHex("#555A66"),
                "The color iron building is drawn in -- the reinforced pieces, which usually trace the frame of " +
                "something large.");
            MarbleColor = mod.BindLocal(Painting, "Black Marble Color", Colors.FromHex("#121218"),
                "The color black marble building is drawn in. Not quite true black, so that a hall still reads as a " +
                "hall against dark water or a night map rather than as a hole in it; set it blacker if you would " +
                "rather it did.");
            PavedColor = mod.BindLocal(Painting, "Paved Color", Colors.FromHex("#9E998C"),
                "The color paved road is drawn in. Building wins where a road runs under it, so a courtyard reads as " +
                "the building it belongs to.");
            // Darker and less saturated than the ground it stands for, deliberately, and this
            // is the third value. #78603F gave way to #AB8042 because that one was measured off
            // real dirt -- and measuring was the mistake. Sampled from a screenshot, a wooden
            // floor is #B2878E and the dirt beside it #C9A471: the dirt is the brighter of the
            // two, so a palette faithful to the materials draws somebody's hall darker than the
            // yard around it. A map is a diagram and not a photograph. The ground belongs under
            // the things standing on it, which puts dirt below wood whatever the real thing does.
            DirtColor = mod.Retune(mod.Retune(
                mod.BindLocal(Painting, "Dirt Path Color", Colors.FromHex("#5E4A30"),
                "The color hoed dirt path and leveled ground are drawn in. Darker and less saturated than real " +
                "dirt, on purpose: ground on a map wants to sit under the buildings standing on it, and the real " +
                "thing is lighter than a wooden floor rather than darker. Paving wins where a path runs into a " +
                "road."),
                Colors.FromHex("#78603F"), Colors.FromHex("#5E4A30")),
                Colors.FromHex("#AB8042"), Colors.FromHex("#5E4A30"));
            FarmColor = mod.Retune(mod.BindLocal(Painting, "Farmland Color", Colors.FromHex("#4A3520"),
                "The color cultivated ground is drawn in. A dark brown, the color of turned earth. Both paving and " +
                "dirt path win over it, so a track across a field reads as a track."),
                Colors.FromHex("#615430"), Colors.FromHex("#4A3520"));

            ShowMapInHands = mod.BindLocal(Hands, "Show Map In Hands", true,
                "Show a parchment map in the left hand and a pencil in the right while the pocket map is out (visible to other players too).");
            MapPose = mod.BindLocal(Hands, "Map Pose", 0,
                "Animator 'crafting' state to play while the map is out (0 = none). 1 is the hand-crafting pose; experimental, may look odd while moving.");
            MapViewFraction = mod.BindLocal(Hands, "Map View Fraction", 0.12f,
                "How much of the world map the parchment shows around you (fraction of the full map per side).");
            MapOffset = mod.BindLocal(Hands, "Map Offset", "0,0.08,0.02", "Local position (x,y,z) of the parchment relative to the left hand bone.");
            MapRotation = mod.BindLocal(Hands, "Map Rotation", "0,90,0", "Local rotation (euler x,y,z) of the parchment relative to the left hand bone.");
            MapScale = mod.BindLocal(Hands, "Map Scale", "0.28,0.2,0.004", "Local scale (x,y,z) of the parchment.");
            PencilItem = mod.BindLocal(Hands, "Pencil Item", "Club",
                "Vanilla item whose held model is shown, scaled down, as the pencil in the right hand. It is placed exactly the way " +
                "the game places that item when held, so it sits in the grip correctly. Any held item prefab works, e.g. Club, KnifeFlint, Torch.");
            PencilSize = mod.BindLocal(Hands, "Pencil Size", "0.25,0.25,0.25", "Scale (x,y,z) applied to the pencil model.");
            PencilPositionTweak = mod.BindLocal(Hands, "Pencil Position Tweak", "0,0,0", "Extra local offset (x,y,z) for the pencil on top of the vanilla hand placement.");
            PencilRotationTweak = mod.BindLocal(Hands, "Pencil Rotation Tweak", "0,0,0", "Extra local rotation (euler x,y,z) for the pencil on top of the vanilla hand placement.");

            Rank(mod);
            Sweep(mod);

            // Last, because it reads the tiers the table above has just set. The per-kind
            // sections are left out of it: there, a kind's tuning numbers belong under their own
            // kind rather than in a heap of everybody's numbers at the foot of the section.
            mod.AdvancedLast(section => !section.StartsWith("Markers - ", System.StringComparison.Ordinal));
            mod.SaidTheMoves();

            // Write the file, because nothing else is going to. BepInEx saves after each Bind,
            // so the fold and the carries reach the disk on their own -- but Sweep runs after
            // the last of them, and a line it drops is dropped only from the table in memory.
            // Without this the forgotten lines stay in the file, are read back as orphans at
            // the next launch, are forgotten again, and are reported tidied every time while
            // never actually going: fourteen of them in a real config file, every launch.
            mod.Config.Save();
        }

        /// <summary>
        /// Every kind, in the order its settings are written: by the group it stands under in the
        /// marker list, and alphabetically inside the group.
        ///
        /// <para><see cref="Categories.All"/> is in catalog order -- the order you meet things,
        /// which is what the marker list reads it for -- and that is the wrong order for a list
        /// somebody is searching rather than reading. Alphabetical is the order you look
        /// something up in.</para>
        /// </summary>
        private static System.Collections.Generic.IEnumerable<Category> InGroupOrder()
        {
            var groups = new System.Collections.Generic.List<Group>(Categories.AllGroups);
            // Alphabetical by section, which is the order the config file writes the sections in
            // whatever we do -- BepInEx sorts the headings -- so binding in any other order would
            // read as one order in the file and another in a config manager.
            groups.Sort((a, b) => string.Compare(GroupName(a), GroupName(b),
                                                 System.StringComparison.OrdinalIgnoreCase));
            foreach (var group in groups)
            {
                var kinds = new System.Collections.Generic.List<Category>();
                foreach (var cat in Categories.All)
                    if (Categories.GroupOf(cat) == group) kinds.Add(cat);
                kinds.Sort((a, b) => string.Compare(Categories.Label(a), Categories.Label(b),
                                                    System.StringComparison.OrdinalIgnoreCase));
                foreach (var cat in kinds) yield return cat;
            }
        }

        /// <summary>Where a setting about one kind lives now.</summary>
        private static ConfigDefinition Moved(Category cat, string key) =>
            new ConfigDefinition(GroupSection(cat), key);

        /// <summary>
        /// Where a line written by one of the two layouts between 4.17.2 and this one belongs.
        ///
        /// <para>Neither shipped. 4.18.0 wrote a section per kind, "Markers - Ore"; the build
        /// after it wrote one "Markers" holding all of them. Both are read here so that the
        /// profiles they were tested in keep their values, and nothing else in any config file
        /// matches either shape. It can go once those profiles have loaded.</para>
        ///
        /// <para>The five that are named first are about one kind without beginning with its
        /// name, which is why they were renamed; matching them before the kinds matters, because
        /// "Show Custom Boss Markers" would otherwise be read as the switch for a kind called
        /// "Custom Boss Markers".</para>
        /// </summary>
        private static bool Among(string[] keys, string key) =>
            System.Array.IndexOf(keys, key) >= 0;

        /// <summary>The three left in Display once the per-kind settings had gone to their kinds.</summary>
        private static readonly string[] LeftInDisplay =
        {
            "Show Markers", "Show Manual Markers From Others", "Reveal New Markers Seconds",
        };

        /// <summary>Recording without its per-kind lines: the rules about writing things down.</summary>
        private static readonly string[] LeftInRecording =
        {
            "Enabled", "Record Manual Markers From Others", "Record Range", "Record Dwell",
            "Cannot Write Under Attack", "Under Attack Seconds", "Cannot Write While",
            "Found Memory Minutes", "Look Dwell", "Record What The Wishbone Finds",
            "Recording Exceptions", "Fold Markers Standing On One Another",
            "Apply Label Rules To Existing Markers", "Repair Dungeon Icons",
            "Forget Crops On Tilled Ground", "Record Plants In Your Base",
            "Cross Off Deposits Mined Down To", "Cross Off Structures When Searched",
            "Cross Off Mined Copper", "Cross Off Mined Silver",
        };

        /// <summary>Catalog without its per-kind prefab lists.</summary>
        private static readonly string[] LeftInCatalog =
        {
            "Structures Include Unlisted", "Structures Exclude Prefixes",
            "Adopt Name Hints", "Adopt Pin Meanings",
        };

        private static ConfigDefinition WhereItLivesNow(ConfigDefinition was)
        {
            // Where settings live now rather than where they lived; nothing below is about
            // them, and a second load must leave them alone.
            if (was.Section == MarkerDisplay || was.Section == MarkerRecording ||
                was.Section == MapScreen || was.Section == Hands || was.Section == Painting) return was;
            foreach (var group in Categories.AllGroups)
                if (was.Section == "Markers - " + GroupName(group)) return was;

            // ── Headings that became part of another, every key crossing as it stands ──
            switch (was.Section)
            {
                // Named for the technique until 4.18.0. Unlike the rest of these, this one and
                // the four below it are in every config file that has run 4.x, not only in the
                // profiles the unreleased layouts were tested in.
                case "Map Painting":      return new ConfigDefinition(Painting, was.Key);
                case "Visuals":           return new ConfigDefinition(Hands, was.Key);
                case "Cartography Table": return new ConfigDefinition("Sharing", was.Key);
                // The autosave is gone rather than moved, so it is left where Sweep forgets it.
                case "Server":            return was.Key == "Server Autosave Minutes"
                                                 ? was : new ConfigDefinition("Sharing", was.Key);
                case "Map Panel":
                case "Map Buttons":       return new ConfigDefinition(MapScreen, was.Key);
                case "Hiding Markers":
                case "Crossed Off":
                case "Thinning":
                case "Player Markers":    return new ConfigDefinition(MarkerDisplay, was.Key);
            }

            // ── Every color to the thing it colors ──
            // Colors was a section about a data type rather than a subject: eleven settings
            // belonging to three unrelated features, filed together because they are all colors.
            if (was.Section == "Colors" || was.Section == "Display")
                switch (was.Key)
                {
                    case "Portal Marker Color":       return Moved(Category.Portal, "Portals Marker Color");
                    case "Stone Portal Marker Color": return Moved(Category.Portal, "Portals Stone Marker Color");
                    case "Portal Pulse Color":        return Moved(Category.Portal, "Portals Pulse Color");
                }
            if (was.Section == "Colors")
                return new ConfigDefinition(
                    was.Key == "Highlight Players Color" ? MarkerDisplay : Painting, was.Key);

            // ── Three headings give up part of what they hold and keep the rest ──
            // What stays is the per-kind lines, which the per-kind binds below still carry from
            // under their old names. Moving those here would take them out from under that carry
            // and reset every kind for everybody, so each of these is a list and not a section.
            if (was.Section == "Display")
                return Among(LeftInDisplay, was.Key) ? new ConfigDefinition(MarkerDisplay, was.Key) : was;
            if (was.Section == "Recording")
                return Among(LeftInRecording, was.Key) ? new ConfigDefinition(MarkerRecording, was.Key) : was;
            if (was.Section == "Catalog")
                return Among(LeftInCatalog, was.Key) ? new ConfigDefinition(MarkerRecording, was.Key) : was;

            // The group headings the unreleased layouts between 4.17.2 and 4.18.0 used, before
            // they gained the "Markers - " that says what they are. Their keys are already in
            // the per-kind shape, so the matcher below moves each to its kind's section.
            bool wasGroupHeading = was.Section == "Resources" || was.Section == "Points of Interest" ||
                                   was.Section == "Places" || was.Section == "Placed Markers" ||
                                   was.Section == WasDynamic;

            bool perKind = was.Section.StartsWith("Markers - ", System.StringComparison.Ordinal);
            if (!perKind && !wasGroupHeading && was.Section != "Markers") return was;

            switch (was.Key)
            {
                case "Portal Marker Style":        return Moved(Category.Portal, "Portals Marker Style");
                case "Portal Pulse Seconds":       return Moved(Category.Portal, "Portals Pulse Seconds");
                case "Stone Portal Icon":          return Moved(Category.Portal, "Portals Stone Icon");
                case "Show Custom Boss Markers":   return Moved(Category.BossAltar, "Boss Altars Custom Markers");
                case "Show Custom Hildir Markers": return Moved(Category.HildirQuest, "Hildir Quests Custom Markers");
            }

            foreach (var cat in Categories.All)
            {
                string label = Categories.Label(cat);
                // A section per kind says which kind it is; one flat section leaves the key to
                // say it, and every key there begins with the name of its kind.
                if (perKind && was.Section != "Markers - " + label) continue;
                if (was.Key == "Record " + label) return Moved(cat, label + " Recorded");
                if (was.Key == "Show " + label) return Moved(cat, label + " Shown");
                if (was.Key.StartsWith(label + " ", System.StringComparison.Ordinal)) return Moved(cat, was.Key);
            }
            return was;
        }

        /// <summary>
        /// The few settings that belong to one kind and to nothing else.
        ///
        /// <para>Bound with that kind, so that they sit beside its other settings instead of
        /// at the top or the foot of a section it shares with five other kinds -- which is what
        /// happened while they were bound where they used to live, among the colors and the
        /// labels. Being about one kind is also why they were renamed to begin with its name,
        /// like everything else here.</para>
        /// </summary>
        private static void OneOffs(TheGreatestMapMod mod, Category cat)
        {
            switch (cat)
            {
                case Category.Portal:
                    PortalLook = mod.BindMoved("Display", GroupSection(Category.Portal), "Portals Marker Style", TheGreatestMap.PortalLook.ColoredPins,
                        "How the portal markers drawn from the server's list are drawn. ColoredPins is the plain portal pin " +
                        "in the portal color, which is loud and says nothing about which portal it is, and is the " +
                        "default. Icons is the game's " +
                        "own build-menu render of that portal, which tells the wood one from the stone one and a modded one " +
                        "from both, and is quiet on a busy map because a picture of a thing cannot also be a flat color. The " +
                        "last two put the render and the color together: OutlinedIcons traces the color around the render's " +
                        "own outline, which thickens it and colors it at once, and BoldOutlinedIcons traces it thicker. " +
                        "Whichever you pick, a portal nobody can build has no render and falls back to the Portals and " +
                        "Stone Portals icon settings.",
                        oldKey: "Portal Marker Style");
                    PortalPulseSeconds = mod.BindMoved("Display", GroupSection(Category.Portal), "Portals Pulse Seconds", 2f,
                        "How long one fade from the portal color to the pulse color and back takes. Lower is faster; " +
                        "0 stops the fade.",
                        oldKey: "Portal Pulse Seconds");
                    // Beside the kinds in the Icons section, though it is not a kind of its own. A
                    // stone portal is a portal -- it belongs to the Portal row, the Portal color and the
                    // Portal switch, and only the picture differs -- so making it a category to give it
                    // a picture would have split one idea in two everywhere else to settle one line.
                    StonePortalIcon = mod.BindMoved("Icons", GroupSection(Category.Portal), "Portals Stone Icon", Portals.StoneIconDefault,
                        "The picture for an ore-carrying portal that nobody can build, and so has no build-menu render " +
                        "of its own -- a modded one. Anything you can build wears its own render, and on ColoredPins every " +
                        "portal wears the plain pin, so this is only ever reached by that one case. Takes the same forms as " +
                        "the other icons, plus drawn:stoneportal for the stone arch this mod draws itself.",
                        tier: TheGreatestMapMod.Tier.Hidden, oldKey: "Stone Portals");
                    StonePortalIcon.SettingChanged += (_, __) => Portals.Redraw();
                    break;
                case Category.BossAltar:
                    CustomBossMarkers = mod.BindMoved("Display", GroupSection(Category.BossAltar), "Boss Altars Custom Markers", false,
                        "Draw this mod's own marker for a boss altar instead of the game's pin: the boss's own trophy, named " +
                        "for him, where the game draws one picture for all of them. The game marks every altar on every map, " +
                        "so a marker of this mod's beside one is the same stones twice -- on, ours is drawn and the game's " +
                        "pins are hidden; off, the game's stand as they always did. One marker per altar either way, whether " +
                        "or not this mod has ever recorded that one: these are drawn from what the game has marked rather " +
                        "than from what has been written down.",
                        oldKey: "Show Custom Boss Markers");
                    CustomBossMarkers.SettingChanged += (_, __) =>
                    {
                        OwnMarks.Forget();
                        // Put the game's pins back on the way out. The pass that hides them only runs
                        // while this is on, so nothing else would.
                        if (!CustomBossMarkers.Value)
                            VanillaPins.SetDrawn(Minimap.instance, Minimap.PinType.Boss, true);
                        WorldPins.Redraw();
                        ClientPins.Restyle();
                    };
                    break;
                case Category.HildirQuest:
                    CustomHildirMarkers = mod.BindMoved("Display", GroupSection(Category.HildirQuest), "Hildir Quests Custom Markers", false,
                        "Draw this mod's own markers for the three places Hildir sends you instead of the game's. Nothing is " +
                        "recorded for her errands -- the game marks all three itself once she has asked -- so this is a swap " +
                        "and not an addition: on, ours are drawn and the game's are hidden; off, the game's stand as they " +
                        "always did. Ours are drawn from the game's own marks, so they appear and go with her quests.",
                        oldKey: "Show Custom Hildir Markers");
                    CustomHildirMarkers.SettingChanged += (_, __) =>
                    {
                        OwnMarks.Forget();
                        WorldPins.Redraw();
                        ClientPins.Restyle();
                    };
                    break;
            }
        }
        /// <summary>
        /// The lines older versions left in everybody's config file. See
        /// <see cref="TheGreatestMapMod.Forget"/> for why they are still there at all.
        /// </summary>
        private static void Sweep(TheGreatestMapMod mod)
        {
            // Deleted in 4.15.0 for being controls wired to nothing: the game marks these two
            // kinds itself, so a size and a minimap switch of ours never reached them.
            mod.Forget("Recording",
                "Record Boss Altars", "Boss Altars Marker Spacing", "Boss Altars Label Spacing",
                "Boss Altars Look Distance", "Boss Altars Marker Size", "Boss Altars On Minimap",
                "Hildir Quests Marker Size", "Hildir Quests On Minimap",
                "Traders Marker Size", "Traders On Minimap",
                // Sighting became Fish and Big Game in 4.14.0.
                "Sightings Marker Size", "Sightings On Minimap");
            mod.Forget("Display", "Show Sightings",
                       // Renamed, too long ago to be worth carrying a value across.
                       "Flash Crossed Off Markers", "Portal Markers Look Like");
            mod.Forget("Icons", "Sightings");

            // Found by running a real config file older than 4.14 through this version. Every
            // one of these was already dead on 4.17.2 -- nothing has bound them for releases --
            // but nothing swept them either, so they have been riding along in the file being
            // read, and occasionally edited, by people who had no way to know they did nothing.
            //
            // Dropped rather than carried, deliberately. A value this old is not the player's
            // current intent: "Camps" became "Enemy Bases" several releases ago and the kind's
            // default prefab list has been rewritten since, so reviving the old line would put
            // a stale catalog over a better one. Forget only ever touches a line nothing has
            // claimed, so naming a key here that some version does still bind costs nothing.
            mod.Forget("Catalog", "Camps");
            mod.Forget("Icons", "Camps");
            mod.Forget("Display", "Show Camps",
                       // Retired in 4.1.0; see the note beside the portal colors above.
                       "Map All Portals");
            // Became "Enemy Bases".
            mod.Forget("Recording", "Record Camps", "Camps Marker Spacing", "Camps Label Spacing",
                       "Camps Look Distance", "Camps Marker Size", "Camps On Minimap");
            // Portals stopped being recorded: every one is drawn from the server's live list,
            // so there is nothing for a spacing or a look distance to apply to. The live
            // [Markers - Dynamic] settings of the same name are a different thing and stay.
            mod.Forget("Recording", "Record Portals", "Portals Marker Spacing", "Portals Label Spacing",
                       "Portals Look Distance", "Portals Marker Size", "Portals On Minimap");
            // Traders are marked by the game itself, which 4.15.0 recognized for the size and
            // the minimap switch above without noticing these four said the same thing.
            mod.Forget("Recording", "Record Traders", "Traders Marker Spacing",
                       "Traders Label Spacing", "Traders Look Distance");
            // One switch for a question the marker identity rule answered: a marker placed by
            // hand is shared because of what it is, not because of a setting.
            mod.Forget("Sharing", "Share Placed Markers");
            // Became "Nests". Found on the live server after 4.18.0 went out: neither config
            // file this was tested against happened to hold them, which is the argument for
            // reading a third one rather than trusting two.
            mod.Forget("Catalog", "Drake Nests");
            mod.Forget("Icons", "Drake Nests");
            mod.Forget("Display", "Show Drake Nests", "Kind Buttons On Map");
            // Renamed Least Pieces To Draw before 4.17, and left behind: a released config file
            // holds both, the live one and this. Named in [Player Developments] because the
            // fold has moved it out of [Map Painting] by the time Sweep runs.
            mod.Forget(Painting, "Least Pieces In One Cell");
            // Vanilla's own pin sharing through a cartography table, which is now worked out
            // rather than chosen: see TheGreatestMapMod.ServerHasThisMod. Both names, because
            // the setting was renamed and deleted in the one release, so a file can hold either.
            mod.Forget("Sharing", "Table Carries Vanilla Pins", "Table Carries Player Markers");
            // Repeated this mod's log lines in the dev console. Never used, and the log file says
            // the same thing with timestamps and survives a crash, which is where anybody
            // diagnosing this actually looks.
            mod.Forget("General", "Echo Log To Console");
            // An extra world save on a timer, for a host this project no longer rents. Vanilla
            // autosaves by itself and a host that wants more has its own setting; saving the
            // world was never this mod's job. The save-now trigger beside it stays, because a
            // deploy uses it to see the world reach disk before the process is killed.
            mod.Forget("Server", "Server Autosave Minutes");
        }

        /// <summary>
        /// Which settings a player meets first.
        ///
        /// <para>Said here, in one table, rather than as a flag trailing three hundred bind
        /// calls. The question "what does somebody see when they open the settings" is the whole
        /// point of the exercise and it has one answer, so it reads better as a list than as
        /// something to be reassembled from three hundred places. The per-kind settings are the
        /// exception and carry their tier at the bind: those are bound in a loop, where one line
        /// already covers two dozen kinds.</para>
        ///
        /// <para>A name here that matches no setting is logged rather than ignored, because a
        /// table that has drifted from the bindings fails silently otherwise -- the setting just
        /// quietly shows up where it was not meant to.</para>
        /// </summary>
        private static void Rank(TheGreatestMapMod mod)
        {
            // Numbers worth having, and not worth meeting before the switch they tune.
            mod.SetTier(MapScreen, TheGreatestMapMod.Tier.Advanced,
                "Pause Button Offset X", "Pause Button Offset Y",
                "Marker Button Offset X", "Marker Button Offset Y");
            mod.SetTier(MarkerList, TheGreatestMapMod.Tier.Advanced,
                "Legend Size", "Legend Position", "Locate Seconds");
            mod.SetTier(Labels, TheGreatestMapMod.Tier.Advanced,
                "Prefab Names In Tooltips", "Vanilla Pin Names");
            mod.SetTier(MarkerDisplay, TheGreatestMapMod.Tier.Advanced,
                "Marker Spacing On Screen", "Most Markers Drawn", "Show Hidden Markers Within");
            mod.SetTier(MarkerDisplay, TheGreatestMapMod.Tier.Advanced,
                "Crossed Off Fade", "Reveal Crossed Off Seconds");
            mod.SetTier(MarkerDisplay, TheGreatestMapMod.Tier.Advanced,
                "Highlight Players Size", "Player Arrow Size", "Player Marker Size");
            mod.SetTier(MarkerDisplay, TheGreatestMapMod.Tier.Advanced, "Reveal New Markers Seconds");
            mod.SetTier(GroupSection(Category.Portal), TheGreatestMapMod.Tier.Advanced,
                "Portals Marker Color", "Portals Stone Marker Color", "Portals Pulse Color",
                        "Portals Pulse Seconds");
            mod.SetTier(GroupSection(Category.Ship), TheGreatestMapMod.Tier.Advanced,
                "Transport Sweep Seconds", "Transport Movement Seconds");
            mod.SetTier("Sharing", TheGreatestMapMod.Tier.Advanced, "Stop Waiting For A Player After");
            mod.SetTier("Sharing", TheGreatestMapMod.Tier.Advanced, "Auto Sync Radius", "Auto Sync Cooldown");
            mod.SetTier("Sharing", TheGreatestMapMod.Tier.Advanced,
                "Player Exchange Radius", "Player Exchange Cooldown");
            mod.SetTier(MarkerRecording, TheGreatestMapMod.Tier.Advanced,
                "Record Range", "Record Dwell", "Under Attack Seconds", "Found Memory Minutes", "Look Dwell",
                // The threshold stays beside the three rules it belongs with, which are synced
                // settings: moving those would change the key ServerSync keeps its bookkeeping
                // under, and a tidier section is not worth finding out what that costs.
                "Cross Off Deposits Mined Down To");
            // One-shot repairs rather than settings: each fixes something an older version wrote
            // wrong, and once it has run there is nothing to decide.
            mod.SetTier(MarkerRecording, TheGreatestMapMod.Tier.Advanced,
                "Fold Markers Standing On One Another", "Apply Label Rules To Existing Markers",
                "Repair Dungeon Icons");
            // The painting numbers. The switches above them are the settings; these are the dials
            // behind each one.
            mod.SetTier(Painting, TheGreatestMapMod.Tier.Advanced,
                "Varied Ground Shades", "Paint Detail Meters", "Build Sweep Seconds",
                "Shaped Ground Least Meters", "Least Pieces To Draw", "Paint Spread");

            // Written by the mod, not by a player: a panel's place, saved when it is dragged.
            // Editing these by hand in a list of settings is not a thing anybody wants to do,
            // and the panel overwrites whatever is typed at the next drag anyway.
            mod.SetTier(MarkerList, TheGreatestMapMod.Tier.Hidden, "Pinned Marker List Spot");
            mod.SetTier(MarkerRecording, TheGreatestMapMod.Tier.Hidden, "Recording Exceptions");
            mod.SetTier(MarkerRecording, TheGreatestMapMod.Tier.Hidden, "Adopt Name Hints", "Adopt Pin Meanings");

            // Lists of prefab ids. They stay, because they are the only way to reach a thing the
            // catalog does not know about, and they go out of the list, because writing one needs
            // the source open beside you. The plain-language settings they sit behind are what a
            // player is meant to find.
            mod.SetTier(MarkerDisplay, TheGreatestMapMod.Tier.Hidden,
                "Hidden Icons", "Hidden Icons On Markers You Placed", "Hidden Biomes", "Hidden Places",
                "Hidden Landmarks", "Icon Size Tweaks");
            mod.SetTier(MarkerDisplay, TheGreatestMapMod.Tier.Hidden,
                "Hidden Cleared Types", "Hidden Searched Places");
            mod.SetTier(MarkerRecording, TheGreatestMapMod.Tier.Hidden,
                "Structures Exclude Prefixes");

            // The map-in-hands placement. Every one of these was found by nudging a number and
            // relaunching until the parchment sat right in the hand; they are the mod's own
            // workings, not choices, and the two settings above them that are choices --
            // whether to show the map at all, and what the pencil is -- stay out here.
            mod.SetTier(Hands, TheGreatestMapMod.Tier.Hidden,
                "Map Pose", "Map Offset", "Map Rotation", "Map Scale",
                "Pencil Size", "Pencil Position Tweak", "Pencil Rotation Tweak");
            mod.SetTier(Hands, TheGreatestMapMod.Tier.Advanced, "Map View Fraction", "Pencil Item");

            // The two dials on Auto Sync, kept under it instead of sinking to the foot of
            // [Sharing]. Its tooltip sends the reader to them, so they have to be where the
            // reader looks; and neither is a choice on its own -- each is a number belonging to
            // the switch above it.
            mod.KeepInPlace("Sharing", "Auto Sync Radius", "Auto Sync Cooldown");
        }

        internal static Vector3 ParseVector(string s, Vector3 fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            var parts = s.Split(',');
            // Two is as valid as three: a panel's size and place are written as "width,height",
            // and insisting on three quietly threw them away and handed back the fallback, so the
            // legend forgot where it was every time it opened.
            if (parts.Length != 2 && parts.Length != 3) return fallback;
            if (!float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float x) ||
                !float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                return fallback;
            if (parts.Length == 2) return new Vector3(x, y, 0f);
            if (float.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
                return new Vector3(x, y, z);
            return fallback;
        }
    }
}
