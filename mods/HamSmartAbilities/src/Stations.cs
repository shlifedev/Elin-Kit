using System;
using System.Collections.Generic;
using System.Linq;

namespace HamSmartAbilities {
    internal enum StationState { Ready, Blocked, Missing }

    // One kind of crafting station: bare hands, a station installed on this map, a station carried
    // in the backpack, or a station that known recipes need but this map does not have.
    internal sealed class Station {
        internal string Key;
        internal string Name;
        internal Thing Thing;
        internal TraitCrafter Crafter;
        internal bool Factory;
        internal bool Carried;
        internal StationState State;
        internal int Distance;
        internal readonly List<RecipeSource> Sources = new List<RecipeSource>();
        internal readonly HashSet<string> SourceIds = new HashSet<string>(StringComparer.Ordinal);
        internal bool IsHand => Key == Stations.HandKey;
        internal bool Ready => State == StationState.Ready;
    }

    internal static class Stations {
        internal const string HandKey = "self";
        const int CandidatesPerKind = 4;

        // Stations are used from where the player stands, but only when a walking path leads to them.
        internal static List<Station> Scan() {
            var result = new List<Station>();
            var pc = EClass.pc;
            var learned = new List<RecipeSource>();
            RecipeManager.BuildList();

            var hand = new Station { Key = HandKey, Name = SmartText.T("맨손"), Factory = true, State = StationState.Ready };
            AddSources(hand, EClass.player.recipes.ListSources(null, learned));
            result.Add(hand);

            var groups = new Dictionary<string, List<Thing>>(StringComparer.Ordinal);
            foreach (Thing thing in EClass._map.things) {
                if (!thing.IsInstalled || thing.isDestroyed || !(thing.trait is TraitCrafter crafter) || !Usable(crafter)) continue;
                if (!groups.TryGetValue(thing.id, out var list)) groups[thing.id] = list = new List<Thing>();
                list.Add(thing);
            }
            foreach (var group in groups) {
                var things = group.Value.OrderBy(t => pc.pos.Distance(t.pos)).ToList();
                var station = new Station { Key = group.Key, Thing = things[0], State = StationState.Blocked, Distance = pc.pos.Distance(things[0].pos) };
                foreach (var thing in things.Take(CandidatesPerKind)) {
                    int steps = Steps(thing);
                    if (steps < 0) continue;
                    station.Thing = thing; station.State = StationState.Ready; station.Distance = steps;
                    break;
                }
                Describe(station);
                result.Add(station);
            }

            // A station in the backpack works like the game's own "use from inventory".
            pc.things.Foreach(thing => {
                if (!(thing.trait is TraitCrafter crafter) || !crafter.CanUseFromInventory || !Usable(crafter)) return;
                var known = result.FirstOrDefault(s => s.Key == thing.id);
                if (known != null && known.Ready) return;
                if (known != null) result.Remove(known);
                var station = new Station { Key = thing.id, Thing = thing, State = StationState.Ready, Carried = true };
                Describe(station);
                result.Add(station);
            });

            foreach (var station in result.Where(s => s.Factory && !s.IsHand)) AddSources(station, EClass.player.recipes.ListSources(station.Thing, learned));

            // Known recipes whose station is nowhere on this map.
            var covered = new HashSet<string>(result.SelectMany(s => s.SourceIds), StringComparer.Ordinal);
            var missing = new Dictionary<string, Station>(StringComparer.Ordinal);
            foreach (RecipeSource source in RecipeManager.list) {
                if (source.isBridgePillar || source.isChara || !source.ShouldList() || !source.NeedFactory) continue;
                if (covered.Contains(source.id) || !EClass.player.recipes.IsKnown(source.id)) continue;
                string key = source.idFactory;
                if (!missing.TryGetValue(key, out var station)) {
                    missing[key] = station = new Station { Key = key, Name = (source.NameFactory ?? key).ToTitleCase(), Factory = true, State = StationState.Missing };
                    result.Add(station);
                }
                AddSources(station, new[] { source });
            }
            result.RemoveAll(s => s.Factory && !s.IsHand && s.Sources.Count == 0 && s.State != StationState.Ready);
            return result.OrderBy(s => s.IsHand ? 0 : 1).ThenBy(s => (int)s.State).ThenBy(s => s.Distance).ThenBy(s => s.Name, StringComparer.CurrentCulture).ToList();
        }

        static void AddSources(Station station, IEnumerable<RecipeSource> sources) {
            foreach (var source in sources)
                if (station.SourceIds.Add(source.id)) station.Sources.Add(source);
        }

        static void Describe(Station station) {
            station.Crafter = (TraitCrafter)station.Thing.trait;
            station.Factory = station.Crafter.IsFactory;
            string name = station.Thing.sourceCard.GetName();
            station.Name = string.IsNullOrEmpty(name) ? station.Thing.Name : name.ToTitleCase();
        }

        static bool Usable(TraitCrafter crafter) {
            try {
                if (!crafter.CanUse(EClass.pc)) return false;
                if (crafter is TraitIncubator && !EClass._zone.IsPCFactionOrTent) return false;
                return true;
            } catch (Exception) { return false; }
        }

        // Walking steps to the station, or -1 when no path leads there.
        static int Steps(Thing thing) {
            var pc = EClass.pc;
            int direct = pc.pos.Distance(thing.pos);
            if (direct <= 1) return direct;
            var path = PathManager.Instance.RequestPathImmediate(pc.pos, thing.pos, pc);
            return path.HasPath ? path.nodes.Count : -1;
        }

        // Product id -> processing stations (sawmill, spinner, ...) on this map that turn something into it.
        internal static Dictionary<string, Station> ProcessedProducts(List<Station> stations) {
            var result = new Dictionary<string, Station>(StringComparer.Ordinal);
            foreach (var station in stations) {
                if (station.Factory || !station.Ready || station.Crafter == null) continue;
                string source = station.Crafter.IdSource;
                if (string.IsNullOrEmpty(source)) continue;
                foreach (var row in EClass.sources.recipes.rows) {
                    if (row.factory != source || string.IsNullOrEmpty(row.thing)) continue;
                    if (!result.ContainsKey(row.thing)) result[row.thing] = station;
                }
            }
            return result;
        }
    }
}
