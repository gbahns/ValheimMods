using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using ServerSync;

namespace TheGreatestMap
{
    /// <summary>
    /// The Greatest Map: a shared, living map for a server.
    ///
    ///  * Map markers are shared instantly between players through a server-side store that is
    ///    the single source of truth (so a deleted pin stays deleted).
    ///  * The cartography table only carries exploration (fog); it syncs automatically when you
    ///    are in range.
    ///  * A "pocket" map with no inventory slot: a keybind takes it out (both hands), and only
    ///    while it is out can you write on the map.
    ///  * While the map is out, things you have actually found (looked at or interacted with)
    ///    within a few meters are recorded automatically. Never proximity radar.
    ///
    /// Install on the server and on every client.
    /// </summary>
    // No [BepInProcess] filter on purpose: the mod must load in the client, the Windows
    // dedicated server (valheim_server.exe) and the Linux one (valheim_server.x86_64), and
    // BepInEx matches that attribute against the bare process name.
    [BepInPlugin(ModGuid, ModName, ModVersion)]
    public class TheGreatestMapMod : BaseUnityPlugin
    {
        public const string ModGuid    = "DeathMonger.TheGreatestMap";
        public const string ModName    = "The Greatest Map";
        public const string ModVersion = "4.18.2";

        // Oldest version whose shared-marker wire format this build still speaks. ServerSync
        // refuses peers below this, so bump it only when the format or an RPC changes, not on
        // every fix; otherwise every patch would force the server and all players to update
        // at the same moment. 0.2.0: personal maps, merge-based sync, tombstones, new RPCs.
        //
        // 3.0.0: the saved format became 5, and a build before that refuses a format it does not
        // know rather than reading around it. Left at 0.2.0, an older client joined happily and
        // then quietly received nothing -- its own markers still worked and still reached
        // everyone else, so neither side saw anything wrong while that player's map went stale.
        // Turning them away at the door says why, which a map that silently stops filling cannot.
        //
        // 4.0.0: markers lost the GUID they used to be identified by and are now known by their
        // owner, position and source instead -- format 6. Every bump before this one could be
        // read by an older build, because the framing lets a reader step over a field it does
        // not know; it cannot step over one that is no longer written. A 3.x client reading a
        // 4.x map would take the owner for a name and come apart from there, so this is the
        // first bump that genuinely has to turn people away.
        //
        // Deliberately the floor and not ModVersion: a patch must not lock out the players who
        // installed the release before it. This rises only when the format does.
        // 4.2.0: format 7. Icon, Kind, Type and Auto left the record, because all four
        // follow from Source and a second copy of an answer is one that can disagree -- which
        // it did, on forty-two markers, for weeks. A 4.1.x client reads a 4.2 record's source
        // where it expects a pin type and comes apart from there.
        // 4.3.0: format 8, the columnar layout. 4.2.0 wrote format 7 a marker at a time; for a
        // few hours it also wrote the columnar layout under that same number 7, which is the
        // mistake this bump exists to make impossible. A 4.2 client handed a columnar map reads
        // the string table as marker records. Since both shapes went out calling themselves
        // 4.2.0, the floor has to rise to 4.3.0 -- a version number that cannot be told apart
        // from another with different bytes is no check at all.
        // 4.4.0: nothing in the format changed, and that is the point worth recording. A sync
        // now sends a watermark and gets back only what has changed since, and the whole thing
        // was built to need no bump at all -- both numbers are written after the map, so a
        // reader that predates them stops where it always did, answers in full, and works.
        //
        // The floor rises anyway, because that path was reasoned and never run. The choice is
        // between a mixed-version group taking an untested road and a group that updates
        // together taking a tested one, and nobody is owed the first. The code that tolerates a
        // missing watermark stays exactly as it is: read every shape, enforce none, and let the
        // version check decide who is allowed to speak rather than what we are able to hear.
        // Raised from 4.4.0 because 4.8.4 and 4.8.5 damaged the shared map just by logging in:
        // a pass in those versions wrote "Manual" into every marker with a blank source, which
        // rekeyed it and sent the new identity to everyone. A floor is the only thing that keeps
        // a client like that out, and tgm_unmanual can only repair a map nothing is still harming.
        //
        // A literal rather than ModVersion, which would make every release breaking. The judgment
        // is per release and it is not a close-run thing: leave the floor where it is only when
        // the release is known not to need it, and raise it to the new version whenever forcing
        // the update helps or there is any doubt. Nobody here is inconvenienced much by being
        // asked to update -- they take each version as it appears -- so doubt costs less than
        // a client doing damage nobody can see.
        //
        // Raising it cuts both ways, which is sometimes the point: a client AHEAD of the server
        // is refused too, so a server running a build nobody else has keeps the rest of the crew
        // off it. The same rule means that between publishing a raised floor and deploying the
        // server, nobody can join at all.
        // 4.18.0 and not 4.12.0: almost every synced setting changed section or key name.
        // ServerSync matches a setting by section and key, so an older client would be
        // sent two hundred values under names it does not have, ignore every one of them
        // and quietly keep its own -- for settings the server is supposed to decide.
        public const string MinCompatibleVersion = "4.18.0";

        internal static TheGreatestMapMod Instance { get; private set; }
        internal static ManualLogSource Log { get; private set; }

        // Master toggle, bound first and deliberately not server-synced, so a player who runs
        // into a problem can switch the mod off in BepInEx/config/DeathMonger.TheGreatestMap.cfg
        // without removing the DLL.
        internal static ConfigEntry<bool> ModEnabled;

        private readonly Harmony _harmony = new Harmony(ModGuid);
        private static ConfigSync _configSync;

        /// <summary>
        /// Whether whatever this client is connected to is running this mod as well.
        ///
        /// <para>Three cases, one test. A host or a single-player game <i>is</i> the server, so
        /// the answer is yes by definition. A client on a server that has the mod is sent the
        /// server's settings during the connection handshake, and ServerSync marks that by
        /// handing over the deciding: IsSourceOfTruth goes false and stays false until the
        /// connection ends. A client on a server without the mod is sent nothing and goes on
        /// deciding for itself, which is the whole of the difference.</para>
        ///
        /// <para>Asked late rather than cached. The handshake runs at OnNewConnection, long
        /// before the world is drawn, so anything asking at the moment a player touches
        /// something already has its answer; a cached copy would only be a stale one to carry
        /// across a relog.</para>
        ///
        /// <para>No ConfigSync at all answers no, which is the safe way round: the thing that
        /// hangs off this is a sweep that deletes pins, and a yes it could not justify would
        /// run that sweep.</para>
        /// </summary>
        internal static bool ServerHasThisMod
        {
            get
            {
                var net = ZNet.instance;
                if (net == null || net.IsServer()) return true;
                return _configSync != null && !_configSync.IsSourceOfTruth;
            }
        }

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            // Through the helper rather than Config.Bind, so that it is numbered like every other
            // setting. Bound first and numbered highest, it is the first thing in the first
            // section, which is where the switch for the whole mod belongs. A config manager
            // sorts a section by name and would have put it third.
            ModEnabled = BindLocal("General", "Mod Enabled", true,
                "Master toggle for the entire mod. Set to false to disable every patch, the pocket map, " +
                "pin sharing, auto-recording and the console commands without removing the DLL. " +
                "Not server-synced. Requires a game restart to take effect.");
            if (!ModEnabled.Value)
            {
                Log.LogInfo("[TheGreatestMap] Mod Enabled = false in config; skipping patches and commands.");
                return;
            }

            _configSync = new ConfigSync(ModGuid)
            {
                DisplayName            = ModName,
                CurrentVersion         = ModVersion,
                MinimumRequiredVersion = MinCompatibleVersion,
            };

            // Before the settings, because binding them runs the one-time passes and those ask
            // this what has already been done.
            Progress.Load(Config);
            // Before the first Bind: a config entry's type is fixed the moment it is bound, and
            // BepInEx cannot bind a type it has no converter for.
            Colors.Register();
            TgmConfig.Bind(this);
            WatchConfigFile();
            Commands.Register();
            _harmony.PatchAll();
            Log.LogInfo($"[TheGreatestMap] {ModVersion} loaded.");
        }

        /// <summary>
        /// Read the config file again when it changes on disk, so an edit made in a text editor
        /// while the game is running takes effect. BepInEx reads the file once at startup and
        /// writes it from memory afterwards, so without this an edit is not merely ignored -- it
        /// is overwritten the next time anything saves a setting, which is how an afternoon's
        /// careful catalog edits disappear.
        ///
        /// Settings carry their own change hooks, so a reload rebuilds the catalog, restyles the
        /// markers and repositions the map by itself. Server-synced settings are safe: ServerSync
        /// patches the re-read so a value from the file lands in the local copy rather than over
        /// what the server said.
        /// </summary>
        private FileSystemWatcher _configWatcher;

        private void WatchConfigFile()
        {
            try
            {
                _configWatcher = new FileSystemWatcher(Paths.ConfigPath, Path.GetFileName(Config.ConfigFilePath));
                _configWatcher.Changed += OnConfigFileChanged;
                _configWatcher.Created += OnConfigFileChanged;
                _configWatcher.Renamed += OnConfigFileChanged;
                _configWatcher.SynchronizingObject = ThreadingHelper.SynchronizingObject; // back on the main thread
                _configWatcher.EnableRaisingEvents = true;
            }
            catch (Exception ex)
            {
                Log.LogWarning($"[TheGreatestMap] Cannot watch the config file for changes: {ex.Message}");
            }
        }

        private void OnConfigFileChanged(object sender, FileSystemEventArgs e)
        {
            if (!File.Exists(Config.ConfigFilePath)) return;
            try
            {
                Config.Reload();
                Log.LogInfo("[TheGreatestMap] Config file changed on disk; settings reloaded.");
            }
            catch (Exception ex)
            {
                Log.LogError($"[TheGreatestMap] Config file changed but could not be read: {ex.Message}");
            }
        }

        private void Update()
        {
            if (!ModEnabled.Value) return;
            Watchdog.Update();
            StrayWatch.Update();
            PinStore.Update();
            ServerSave.Update();
            Portals.Update(); // also runs on the dedicated server, which is the source of the list
            Transports.Update(); // likewise: the sweep for ships and carts is the server's
            Builds.Update();     // and the sweep for what players built, which also paints the map
            Portals.Paint();
            MapPause.Refresh(); // also lets go of the pause when the player is gone
            PauseButton.Update();
            if (Player.m_localPlayer == null) return;
            if (Keys.IsDown(TgmConfig.LegendKey.Value) && Keys.CanTakeInput()) LegendPanel.Toggle();
            LegendPanel.Update();
            PicturePanel.Update();
            MarkerMenu.Update();
            MapFrame.Update();
            MarkerToggle.Update();
            OwnMarks.Update();
            ManualPlace.Update();
            ClientPins.AdoptStrays();
            PlayerSpotlight.Update();
            Locate.Paint();
            // After the ping, which is what the survey preview lives inside: when the wave ends,
            // the would-be markers come off the map.
            SurveyPreview.Update();
            PlayerArrow.Update();
            MarkerTooltip.Update();
            Reveals.Update();
            JustCrossedOff.Paint();
            PocketMap.Update();
            MapOutStatus.Update();
            DiscoveryLedger.Update();
            Recorder.Update();
            Tilled.Update();
            Migrations.Update();
            TableSync.Update();
            SyncEngine.Update();
        }

        /// <summary>
        /// Clipping the minimap happens here, after every Update in the frame has run. The game
        /// lays its markers out from Minimap.Update, and other mods add theirs from a patch on that
        /// same pass -- so anything we hid from our own Update was turned back on by whoever ran
        /// after us. That only showed while moving, because the layout pass runs when the map moves
        /// and not while you stand still. LateUpdate is after all of them, whatever the order.
        /// </summary>
        private void LateUpdate()
        {
            if (!ModEnabled.Value) return;
            MinimapClip.Update();
            // After Minimap.Update has moved the map, so the sharp layer is aimed at where the
            // map is this frame rather than where it was last one.
            MapPaint.FollowView();
        }

        private void OnDestroy()
        {
            _harmony.UnpatchSelf();
        }

        /// <summary>
        /// A setting's place in the list a player actually reads: ordinary, behind Configuration
        /// Manager's Advanced checkbox, or not shown at all.
        ///
        /// <para>Hidden is not off. The setting still works and still lives in the config file,
        /// which is what makes it the right home for the prefab-id lists -- powerful, rarely
        /// needed, and impossible to write correctly without reading the source.</para>
        /// </summary>
        internal enum Tier { Plain, Advanced, Hidden }

        /// <summary>
        /// The tag that tells Configuration Manager how to treat a setting, or nothing at all for
        /// an ordinary one -- an empty attributes object is not free, since it declares defaults
        /// that then have to agree with the real ones.
        /// </summary>
        private static ConfigDescription Describe(string description, Tier tier, AcceptableValueBase range = null)
        {
            if (tier == Tier.Plain) return new ConfigDescription(description, range);
            return new ConfigDescription(description, range, new ConfigurationManagerAttributes
            {
                IsAdvanced = tier == Tier.Advanced,
                Browsable = tier != Tier.Hidden,
            });
        }

        /// <summary>
        /// Writes a tier onto a setting that is already bound.
        ///
        /// <para>Every attributes object in the setting's tags is set rather than the first one
        /// found, because ServerSync prepends one of its own to each synced setting so it has
        /// somewhere to write ReadOnly: whichever a config manager reads, it says the same
        /// thing. If there is none -- an ordinary setting bound without a tier -- one is put
        /// there, the way ServerSync does it, since the Tags array is fixed at construction and
        /// a setting cannot otherwise be told anything after the fact.</para>
        /// </summary>
        private static void Apply(ConfigEntryBase entry, Tier tier)
        {
            if (tier == Tier.Plain) return;
            foreach (var attrs in Attrs(entry))
            {
                attrs.IsAdvanced = tier == Tier.Advanced;
                attrs.Browsable = tier != Tier.Hidden;
            }
        }

        /// <summary>
        /// Every attributes object in a setting's tags, with one put there if it has none.
        ///
        /// <para>All of them rather than the first found, because ServerSync prepends one of its
        /// own to each synced setting so it has somewhere to write ReadOnly: whichever a config
        /// manager reads, it says the same thing. The new one goes at the front so that
        /// ServerSync's, which is read later and wins, still decides ReadOnly.</para>
        ///
        /// <para>Putting one there at all needs the backing field, the Tags array being fixed at
        /// construction -- the same reach ServerSync itself makes in AddConfigEntry. A setting
        /// cannot otherwise be told anything after it is bound.</para>
        /// </summary>
        private static System.Collections.Generic.List<ConfigurationManagerAttributes> Attrs(ConfigEntryBase entry)
        {
            var found = new System.Collections.Generic.List<ConfigurationManagerAttributes>();
            var tags = entry.Description.Tags ?? System.Array.Empty<object>();
            foreach (var tag in tags)
                if (tag is ConfigurationManagerAttributes attrs) found.Add(attrs);
            if (found.Count > 0) return found;

            var mine = new ConfigurationManagerAttributes();
            var added = new object[tags.Length + 1];
            added[0] = mine;
            tags.CopyTo(added, 1);
            HarmonyLib.AccessTools.DeclaredField(typeof(ConfigDescription), "<Tags>k__BackingField")
                ?.SetValue(entry.Description, added);
            found.Add(mine);
            return found;
        }

        /// <summary>
        /// Sends every advanced setting of a section to the bottom of it, keeping the order they
        /// are in, so that ticking Advanced in a config manager adds a block underneath what was
        /// already there instead of shuffling new rows in among it. Hidden settings are not
        /// touched: a manager never draws one, so where it sorts is nobody's question.
        ///
        /// <para>This moves nothing in the config file, which has no idea what advanced means
        /// and keeps each setting beside the one it belongs to -- an offset under its button.
        /// The two orders say different things on purpose: the file groups by subject, the
        /// manager by how often you would want to see it.</para>
        ///
        /// <para><paramref name="applies"/> decides which sections take part, because one kind
        /// of section must not: in a per-kind section the tuning numbers belong under their own
        /// kind, which is the whole reason those sections exist. Sinking them would gather every
        /// kind's numbers into one heap at the bottom.</para>
        ///
        /// <para>One setting at a time is spared by <see cref="KeepInPlace"/>, and such a setting
        /// counts as plain when working out where the sunk block starts -- otherwise the block
        /// could begin above it and surround it, which is the arrangement it was spared from.</para>
        /// </summary>
        internal void AdvancedLast(System.Func<string, bool> applies)
        {
            var bySection = new System.Collections.Generic.Dictionary<
                string, System.Collections.Generic.List<ConfigurationManagerAttributes>>();
            var lowestPlain = new System.Collections.Generic.Dictionary<string, int>();

            foreach (var def in new System.Collections.Generic.List<ConfigDefinition>(Config.Keys))
            {
                if (!applies(def.Section)) continue;
                ConfigEntryBase entry;
                try { entry = Config[def]; } catch { continue; }
                if (entry == null) continue;

                bool stays = _keptInPlace.Contains(def);
                foreach (var a in Attrs(entry))
                {
                    if (a.Browsable == false) continue;
                    if (a.IsAdvanced == true && !stays)
                    {
                        if (!bySection.TryGetValue(def.Section, out var list))
                            bySection[def.Section] = list =
                                new System.Collections.Generic.List<ConfigurationManagerAttributes>();
                        list.Add(a);
                    }
                    else if (a.Order.HasValue)
                    {
                        int got = a.Order.Value;
                        if (!lowestPlain.TryGetValue(def.Section, out int least) || got < least)
                            lowestPlain[def.Section] = got;
                    }
                }
            }

            int sunk = 0;
            foreach (var pair in bySection)
            {
                // Nothing plain to sit under means the section is advanced all the way down,
                // and its order is already whatever it was.
                if (!lowestPlain.TryGetValue(pair.Key, out int floor)) continue;
                // Highest first is the order a manager draws them in, so sorting that way here
                // keeps them among themselves exactly as they were.
                pair.Value.Sort((x, y) => (y.Order ?? 0).CompareTo(x.Order ?? 0));
                int next = floor - 1;
                foreach (var a in pair.Value) { a.Order = next--; sunk++; }
            }
            if (sunk > 0)
                Log.LogDebug($"[TheGreatestMap] {sunk} advanced setting(s) sent to the bottom of their section.");
        }

        /// <summary>Counts down, so that the first setting bound is the first one shown.</summary>
        private int _order = 100000;

        /// <summary>
        /// Numbers a setting so a config manager lists it where this file lists it.
        ///
        /// <para>A manager sorts a section by name, and the config file writes it in the order it
        /// was bound. Those are two different orders, and one section holding every setting about
        /// twenty-four kinds of thing needs the second one: alphabetically, "Berries Recorded"
        /// and "Berries Shown" are separated by every setting of every kind beginning B through
        /// S. Stamping the bind order onto all of them keeps one list, in one order, wherever it
        /// is read -- which also means reordering the binds reorders both at once.</para>
        /// </summary>
        private ConfigEntry<T> Sequence<T>(ConfigEntry<T> entry)
        {
            int order = _order--;
            foreach (var attrs in Attrs(entry)) attrs.Order = order;
            return entry;
        }

        /// <summary>How many settings this load found in an old section and carried across.</summary>
        private int _carried;

        /// <summary>
        /// Says once what the moves did, rather than once per setting.
        ///
        /// <para>Nothing at all when there was nothing to move, which is every load after the
        /// one that reorganizes the file -- a release that moves no settings should be silent
        /// about it.</para>
        /// </summary>
        internal void SaidTheMoves()
        {
            if (_carried == 0) return;
            Log.LogInfo($"[TheGreatestMap] The settings have been reorganized into sections: {_carried} of yours " +
                        "were found where they used to live and carried across, so nothing you had set has " +
                        "changed. Turn on debug logging to see them one by one.");
            _carried = 0;
        }

        /// <summary>
        /// Moves every unclaimed line of one family of sections into a single section, renaming
        /// keys on the way.
        ///
        /// <para>BepInEx fills a setting from the orphan table when its definition matches, so
        /// rewriting the table before anything binds carries a value across without the binds
        /// themselves knowing a section ever changed. That is the right shape when a whole family
        /// of sections collapses into one: twenty-four sections times nine settings is two
        /// hundred and sixteen moves to spell out and one rule to describe.</para>
        ///
        /// <para>It only ever helps somebody who ran the layout being folded away. A player
        /// coming from an older one has nothing in these sections, and the ordinary
        /// <see cref="BindMoved"/> carry from where they do have it runs as it always did.</para>
        /// </summary>
        internal void FoldOrphanSections(System.Func<ConfigDefinition, ConfigDefinition> move)
        {
            try
            {
                var orphans = HarmonyLib.AccessTools.Property(typeof(ConfigFile), "OrphanedEntries")
                    ?.GetValue(Config) as System.Collections.IDictionary;
                if (orphans == null) return;

                var was = new System.Collections.Generic.List<ConfigDefinition>();
                foreach (ConfigDefinition def in orphans.Keys) was.Add(def);

                int moved = 0;
                foreach (var def in was)
                {
                    var to = move(def);
                    if (to == null || to.Equals(def)) continue;
                    string raw = orphans[def] as string;
                    orphans.Remove(def);
                    // Anything already waiting under the new name was put there by a newer
                    // layout, so it is the better answer and this one is the leftover.
                    if (orphans.Contains(to)) continue;
                    orphans[to] = raw;
                    moved++;
                }
                if (moved > 0)
                    Log.LogDebug($"[TheGreatestMap] Moved {moved} unclaimed setting(s) to where they are now looked " +
                                 "for, before binding.");
            }
            catch (Exception e)
            {
                Log.LogWarning($"[TheGreatestMap] Could not move the unclaimed settings to their new sections: {e.Message}");
            }
        }

        /// <summary>
        /// Drops settings that no version binds any more.
        ///
        /// <para>BepInEx keeps a line it does not recognize and writes it back on every save, so
        /// a setting deleted in the code lives on in every file that ever held it -- and goes on
        /// being found, and changed, by somebody who then wonders why nothing happens. A dozen
        /// such lines had collected: the Boss Altars recording settings deleted in 4.15.0 for
        /// being wired to nothing, the Sightings ones from when that kind became Fish and Big
        /// Game in 4.14.0, and a couple of keys renamed long enough ago that carrying the value
        /// across is no longer worth the risk of failing to parse it.</para>
        ///
        /// <para>This is the one operation here that loses something: the value is not read
        /// first. That is the point -- nothing reads it, and it is the line itself that is the
        /// problem.</para>
        /// </summary>
        internal void Forget(string section, params string[] keys)
        {
            try
            {
                var orphans = HarmonyLib.AccessTools.Property(typeof(ConfigFile), "OrphanedEntries")
                    ?.GetValue(Config) as System.Collections.IDictionary;
                if (orphans == null) return;
                int gone = 0;
                foreach (string key in keys)
                {
                    var was = new ConfigDefinition(section, key);
                    if (!orphans.Contains(was)) continue;
                    orphans.Remove(was);
                    gone++;
                }
                if (gone > 0)
                    Log.LogInfo($"[TheGreatestMap] Tidied {gone} dead setting(s) out of [{section}] in your config " +
                                "file. They were left behind by older versions and nothing has read them for a while.");
            }
            catch (Exception e)
            {
                Log.LogWarning($"[TheGreatestMap] Could not tidy the dead settings out of [{section}]: {e.Message}");
            }
        }

        /// <summary>
        /// Puts named settings of one section behind the Advanced checkbox, or out of the list.
        ///
        /// <para>By name, because the alternative is a flag on every one of three hundred bind
        /// calls and no single place that answers what a player sees first. The cost of going by
        /// name is that a key can be misspelled or renamed out from under the table, so a name
        /// that matches nothing is logged: the failure this guards against is silent, since the
        /// setting simply appears where it was not meant to and nothing goes wrong until
        /// somebody opens the settings and finds them as crowded as before.</para>
        /// </summary>
        /// <summary>
        /// Settings that <see cref="AdvancedLast"/> leaves where they are, as (section, key).
        /// </summary>
        private readonly System.Collections.Generic.HashSet<ConfigDefinition> _keptInPlace =
            new System.Collections.Generic.HashSet<ConfigDefinition>();

        /// <summary>
        /// Keeps an advanced setting where it was bound instead of sending it to the foot of its
        /// section: the exception to the rule <see cref="AdvancedLast"/> enforces, for the
        /// setting that is a dial on the plain one directly above it rather than a separate
        /// choice. Sunk settings still land below it, so ticking Advanced fills the dial in
        /// under its switch and puts everything else at the bottom.
        /// </summary>
        internal void KeepInPlace(string section, params string[] keys)
        {
            foreach (string key in keys)
            {
                var def = new ConfigDefinition(section, key);
                if (!Config.ContainsKey(def))
                {
                    Log.LogWarning($"[TheGreatestMap] Nothing called \"{key}\" in [{section}] to keep in place; " +
                                   "the list has drifted from the settings themselves. The setting is bound and " +
                                   "works, it will just sort to the bottom of its section with the other " +
                                   "advanced ones.");
                    continue;
                }
                _keptInPlace.Add(def);
            }
        }

        internal void SetTier(string section, Tier tier, params string[] keys)
        {
            foreach (string key in keys)
            {
                var def = new ConfigDefinition(section, key);
                if (!Config.ContainsKey(def))
                {
                    Log.LogWarning($"[TheGreatestMap] Nothing called \"{key}\" in [{section}] to mark {tier}; " +
                                   "the list of what is advanced and what is hidden has drifted from the settings " +
                                   "themselves. The setting is bound and works, it is just in the wrong tier.");
                    continue;
                }
                Apply(Config[def], tier);
            }
        }

        /// <summary>Binds a config entry and registers it with ServerSync so the server's value overrides clients.</summary>
        internal ConfigEntry<T> BindSynced<T>(string section, string key, T defaultValue, string description,
                                              Tier tier = Tier.Plain)
        {
            var entry = Config.Bind(section, key, defaultValue, Describe(description + " [Synced with Server]", tier));
            _configSync.AddConfigEntry(entry).SynchronizedConfig = true;
            Apply(entry, tier);
            return Sequence(entry);
        }

        /// <summary>
        /// Registers the entry that decides whether synced settings are the server's to set. Until
        /// one is registered ServerSync's IsLocked is permanently false, which switches off both
        /// halves of its enforcement: a client broadcasts its own edits to everyone, and the server
        /// skips the admin check on a config package it receives. Synced settings are then merely
        /// shared, and the last player to touch one wins.
        /// </summary>
        internal void LockConfig<T>(ConfigEntry<T> entry) where T : System.IConvertible
        {
            _configSync.AddLockingConfigEntry(entry);
        }

        /// <summary>Binds a client-only config entry.</summary>
        internal ConfigEntry<T> BindLocal<T>(string section, string key, T defaultValue, string description,
                                             Tier tier = Tier.Plain)
        {
            return Sequence(Config.Bind(section, key, defaultValue, Describe(description, tier)));
        }

        /// <summary>
        /// A setting that used to live in a different section. BepInEx binds by section and key
        /// together, so moving one leaves the player's line behind as an orphan and the new entry
        /// starts at its default: a tidier config file would quietly switch somebody's settings
        /// back. The old value is carried across once, and only when the new entry is still at its
        /// default, so a choice already made in the new place wins.
        /// </summary>
        /// <summary>
        /// Bind a setting whose default has changed, and carry over anybody who never chose for
        /// themselves.
        ///
        /// <para>A config file is written once and kept forever, so changing a default in the
        /// code reaches nobody who has already played: their file still holds the old value, and
        /// the mod goes on doing the thing that was wrong. A player holding exactly the old
        /// default never chose it -- the file chose it for them -- so they are moved to the new
        /// one and told so. Anybody who picked something of their own keeps it.</para>
        ///
        /// <para>Somebody who deliberately set the old default is overridden once, which is the
        /// price of the other hundred people getting the fix. The log line says what changed and
        /// the setting is still theirs to set back.</para>
        /// </summary>
        internal ConfigEntry<T> BindRetuned<T>(string section, string key, T oldDefault, T defaultValue,
                                               string description, bool synced = false, Tier tier = Tier.Plain)
        {
            var entry = synced
                ? BindSynced(section, key, defaultValue, description, tier)
                : BindLocal(section, key, defaultValue, description, tier);
            return Retune(entry, oldDefault, defaultValue);
        }

        /// <summary>
        /// The retune on its own, for a setting that has also moved.
        ///
        /// <para>BindMoved and BindRetuned each do one thing to a setting and a setting can need
        /// both, so the part that can be shared is. Order matters and is the caller's to get
        /// right: carry the old value across first, then decide whether it was a choice or a
        /// leftover default, because doing it the other way round retunes a value that has not
        /// arrived yet.</para>
        /// </summary>
        internal ConfigEntry<T> Retune<T>(ConfigEntry<T> entry, T oldDefault, T defaultValue)
        {
            if (!Equals(entry.Value, oldDefault) || Equals(oldDefault, defaultValue)) return entry;
            entry.Value = defaultValue;
            Log.LogInfo($"[TheGreatestMap] \"{entry.Definition.Key}\" has a better default than it used to, so " +
                        $"yours is now {defaultValue} instead of {oldDefault}. Set it yourself if you preferred " +
                        "the old one.");
            return entry;
        }

        internal ConfigEntry<T> BindMoved<T>(string oldSection, string section, string key, T defaultValue, string description,
                                             bool synced = false, Tier tier = Tier.Plain, string oldKey = null)
        {
            var entry = synced
                ? BindSynced(section, key, defaultValue, description, tier)
                : BindLocal(section, key, defaultValue, description, tier);
            return CarryOver(entry, oldSection, section, key, defaultValue, oldKey);
        }

        /// <summary>
        /// The carrying-across on its own, so a setting bound some other way -- a slider, say --
        /// can still change section without resetting everybody who had set it.
        /// </summary>
        internal ConfigEntry<T> CarryOver<T>(ConfigEntry<T> entry, string oldSection, string section, string key,
                                             T defaultValue, string oldKey = null)
        {
            try
            {
                // A setting that moved section and changed name at once; the same key unless said.
                oldKey = oldKey ?? key;
                // ConfigFile.OrphanedEntries is internal; AccessTools so runtime enforcement
                // does not throw, and a BepInEx that renames it costs a log line, not a crash.
                var orphans = HarmonyLib.AccessTools.Property(typeof(ConfigFile), "OrphanedEntries")
                    ?.GetValue(Config) as System.Collections.IDictionary;
                var was = new ConfigDefinition(oldSection, oldKey);
                string raw = orphans != null && orphans.Contains(was) ? orphans[was] as string : null;
                // And take the old one out, or BepInEx writes it back beside the new one and the
                // file ends up with the same setting twice -- the dead copy in the section it
                // used to live in, where somebody will eventually change it and wonder why
                // nothing happens.
                if (orphans != null && orphans.Contains(was)) orphans.Remove(was);
                if (!string.IsNullOrEmpty(raw) && Equals(entry.Value, defaultValue))
                {
                    var carried = (T)TomlTypeConverter.ConvertToValue(raw, typeof(T));
                    if (!Equals(carried, entry.Value))
                    {
                        entry.Value = carried;
                        _carried++;
                        // One line each would be a hundred and seventy of them on the one load
                        // that reorganizes the file, so the count is said once and the detail is
                        // here for when a particular setting is the question.
                        string named = oldKey == key ? $"\"{key}\"" : $"\"{oldKey}\" as \"{key}\"";
                        Log.LogDebug($"[TheGreatestMap] Moved {named} from [{oldSection}] to [{section}], " +
                                     $"keeping your {carried}.");
                    }
                }
            }
            catch (Exception e)
            {
                Log.LogWarning($"[TheGreatestMap] Could not carry \"{oldKey ?? key}\" over from [{oldSection}]: {e.Message}");
            }
            return entry;
        }

        /// <summary>
        /// Bind a setting that used to go by another name in the same section.
        ///
        /// <para><see cref="BindMoved"/> is the near neighbor and does not fit: it carries the old
        /// value across, which is right for a setting that only changed address. A rename usually
        /// comes with a change of meaning or of default, and here it comes with both -- so the old
        /// value is deliberately dropped and everybody starts at the new default.</para>
        ///
        /// <para>What still has to happen is the cleanup. BepInEx keeps a line it does not
        /// recognize and writes it back on the next save, so without this the file ends up holding
        /// the setting twice: the live one under the new name and a dead one under the old, which
        /// somebody will eventually find and change and then wonder why nothing happens.</para>
        /// </summary>
        internal ConfigEntry<T> BindRenamed<T>(string section, string oldKey, string key, T defaultValue,
                                               string description, bool synced = false)
        {
            var entry = synced
                ? BindSynced(section, key, defaultValue, description)
                : BindLocal(section, key, defaultValue, description);
            try
            {
                var orphans = HarmonyLib.AccessTools.Property(typeof(ConfigFile), "OrphanedEntries")
                    ?.GetValue(Config) as System.Collections.IDictionary;
                var was = new ConfigDefinition(section, oldKey);
                if (orphans != null && orphans.Contains(was)) orphans.Remove(was);
            }
            catch (Exception e)
            {
                Log.LogWarning($"[TheGreatestMap] Could not tidy away the old \"{oldKey}\" line: {e.Message}");
            }
            return entry;
        }

        /// <summary>Binds a client-only integer entry with an allowed range (shown as a slider by config managers).</summary>
        internal ConfigEntry<int> BindLocalRange(string section, string key, int defaultValue, int min, int max,
                                                 string description, Tier tier = Tier.Plain)
        {
            return Sequence(Config.Bind(section, key, defaultValue,
                               Describe(description, tier, new AcceptableValueRange<int>(min, max))));
        }

        /// <summary>The range form of <see cref="BindMoved"/>, for a slider that has changed section.</summary>
        internal ConfigEntry<int> BindMovedRange(string oldSection, string section, string key, int defaultValue,
                                                 int min, int max, string description, Tier tier = Tier.Plain,
                                                 string oldKey = null)
        {
            return CarryOver(BindLocalRange(section, key, defaultValue, min, max, description, tier),
                             oldSection, section, key, defaultValue, oldKey);
        }

        /// <summary>
        /// Small top-left HUD message, respecting the ShowMessages toggle.
        ///
        /// <para><paramref name="console"/> is for the notes that could not be answering anything
        /// a player typed -- the ones the mod says to itself while you play. Those belong on the
        /// HUD and nowhere else: a nag that repeats while you fight pushes the answer you were
        /// reading off the top of a console that holds a limited scrollback.</para>
        /// </summary>
        internal static void Message(string text, bool console = true)
        {
            // The console first, and not only when messages are switched on. Anything worth
            // telling a player is worth finishing a command they typed: a console command whose
            // answer arrives over the network can only print "working on it..." when it runs,
            // and if the answer then goes to the HUD alone the command appears to hang. Worse,
            // the HUD does not draw while the game is paused -- which is exactly when somebody
            // has the console open.
            if (console) Say(text);
            if (TgmConfig.ShowMessages == null || !TgmConfig.ShowMessages.Value) return;
            if (MessageHud.instance == null) return;
            MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, text);
        }

        /// <summary>Write a line into the dev console, if one is open to write to.</summary>
        internal static void Say(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            var console = Console.instance;
            if (console == null) return;
            try { console.AddString("[TheGreatestMap] " + text); } catch (Exception) { /* never worth a crash */ }
        }
    }
}
