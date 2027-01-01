using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.Gameplay.Visuals.Art
{
    /// <summary>
    /// Turns the pack's file names into game ids. Every picture is also listed under its file name,
    /// so art without a rule here stays reachable.
    /// </summary>
    public static class ArtNaming
    {
        private static readonly string[] s_uiStates = { "Normal", "Hover", "Pressed", "Locked", "Selected", "Disabled" };

        // Item codes whose icon doubles as the dropped-item picture.
        private static readonly string[] s_itemPrefixes = { "RES-", "COM-", "CGO-", "CON-", "SMP-", "LIV-", "ENG-", "STY-", "BPR-", "BNG-", "QST-" };

        // Dialogue.csv names portraits <speaker>[_<mood>] in Vietnamese.
        private static readonly Dictionary<string, string> s_dialoguePortraits = new(StringComparer.Ordinal)
        {
            { "CHR_Viet_Portrait_Neutral", "viet" },
            { "CHR_Niamh_Portrait_Neutral", "niamh" },
            { "CHR_Ingrid_Portrait_Neutral", "ingrid" },
            { "CHR_Ingrid_Portrait_Annoyed", "ingrid_buc" },
            { "CHR_Ingrid_Portrait_Tired", "ingrid_met" },
            { "CHR_Ingrid_Portrait_Focused", "ingrid_tap_trung" },
            { "CHR_Ingrid_Portrait_Happy", "ingrid_vui" },
            { "CHR_Linh_Portrait_Neutral", "linh" },
            { "CHR_Linh_Portrait_Flustered", "linh_boi_roi" },
            { "CHR_Linh_Portrait_Worried", "linh_lo" },
            { "CHR_Linh_Portrait_Polite", "linh_lich_su" },
            { "CHR_Linh_Portrait_ShySmile", "linh_cuoi_nguong" },
            { "CHR_Tikko_Portrait_Ship", "tikko" },
            { "CHR_Elonko_Portrait_Happy", "elonko_vui" },
            { "CHR_Elonko_Portrait_LetDown", "elonko_hut_hang" },
            { "CHR_Trumbo_Portrait_Happy", "trumbo_vui" },
            { "CHR_Trumbo_Portrait_LetDown", "trumbo_hut_hang" },
            // Bram is only a voice on the radio, so the message icon stands for the speaker.
            { "STY-111_CinderCommMessage_Icon", "bram" }
        };

        // Which drawn pose stands in for each mood, best first.
        private static readonly (CreatureMood Mood, string[] Poses)[] s_moodPoses =
        {
            (CreatureMood.Calm, new[] { "Drift" }),
            (CreatureMood.Alert, new[] { "Alert", "Drift" }),
            (CreatureMood.Fleeing, new[] { "Flee", "Alert", "Drift" }),
            (CreatureMood.Chasing, new[] { "Alert", "Drift" }),
            (CreatureMood.Telegraphing, new[] { "Attack", "Alert", "Drift" }),
            (CreatureMood.Attacking, new[] { "Attack", "Alert", "Drift" }),
            (CreatureMood.Recovering, new[] { "Alert", "Drift" }),
            (CreatureMood.Struggling, new[] { "Flee", "Alert", "Drift" }),
            (CreatureMood.Stasis, new[] { "Stasis", "Drift" }),
            (CreatureMood.Dead, new[] { "Dead", "Stasis", "Drift" })
        };

        /// <summary>Bindings for all rows. A later binding of the same id, state and role loses.</summary>
        public static List<ArtBinding> Bind(IReadOnlyList<ArtRow> rows)
        {
            var result = new List<ArtBinding>(rows.Count * 3);
            var taken = new HashSet<(string, string, ArtRole)>();
            var poses = new Dictionary<string, Dictionary<string, ArtRow>>(StringComparer.Ordinal);
            var icons = new List<ArtBinding>();

            foreach (var row in rows)
            {
                if (ArtImportRules.IsCreatureAtlas(row.Path))
                {
                    continue;
                }
                var parts = row.Stem.Split('_');
                if (row.Path.StartsWith("Creatures/", StringComparison.Ordinal) && parts.Length >= 3)
                {
                    if (!poses.TryGetValue(parts[0], out var byPose))
                    {
                        poses[parts[0]] = byPose = new Dictionary<string, ArtRow>(StringComparer.Ordinal);
                    }
                    byPose[parts[2]] = row;
                    Add(parts[0], parts[2], row);
                }
                else
                {
                    BindRow(row, parts, Add);
                    if (row.Path.StartsWith("Items/Icons/", StringComparison.Ordinal) && IsItemCode(parts[0]))
                    {
                        icons.Add(new ArtBinding(parts[0], VisualStates.World, ArtRole.Sprite, row));
                    }
                }
                Add(row.Stem, VisualStates.Default, row);
                if (s_dialoguePortraits.TryGetValue(row.Stem, out var portraitId))
                {
                    Add(portraitId, VisualStates.Default, row);
                }
            }

            foreach (var species in poses)
            {
                foreach (var (mood, names) in s_moodPoses)
                {
                    foreach (var name in names)
                    {
                        if (species.Value.TryGetValue(name, out var row))
                        {
                            Add(species.Key, VisualStates.OfMood(mood), row);
                            break;
                        }
                    }
                }
                if (species.Value.TryGetValue("Drift", out var idle))
                {
                    Add(species.Key, VisualStates.Default, idle);
                }
            }

            // After the real world pictures, so those keep the slot.
            foreach (var icon in icons)
            {
                Add(icon.Id, icon.State, icon.Row);
                Add(icon.Id, VisualStates.Default, icon.Row);
            }
            return result;

            void Add(string id, string state, ArtRow row)
            {
                var role = RoleOf(row);
                if (taken.Add((id, state, role)))
                {
                    result.Add(new ArtBinding(id, state, role, row));
                }
            }
        }

        private static ArtRole RoleOf(ArtRow row)
        {
            if (row.Stem.Contains("_Side"))
            {
                return ArtImportRules.IsTexture(row) ? ArtRole.SideTexture : ArtRole.Sprite;
            }
            return ArtImportRules.IsTexture(row) ? ArtRole.TopTexture : ArtRole.Sprite;
        }

        private static bool IsItemCode(string code)
        {
            foreach (var prefix in s_itemPrefixes)
            {
                if (code.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static void BindRow(ArtRow row, string[] parts, Action<string, string, ArtRow> add)
        {
            var path = row.Path;
            var code = parts[0];
            var last = parts[parts.Length - 1];

            if (path.StartsWith("Items/", StringComparison.Ordinal) || path.StartsWith("Tools/", StringComparison.Ordinal))
            {
                var state = last switch
                {
                    "Icon" => VisualStates.Icon,
                    "Held" => VisualStates.Held,
                    "World" => VisualStates.World,
                    "Crack1" => VisualStates.Crack1,
                    "Crack2" => VisualStates.Crack2,
                    "Broken" => VisualStates.Used,
                    _ => VisualStates.Default
                };
                add(code, state, row);
                if (state == VisualStates.World || (state == VisualStates.Icon && path.StartsWith("Tools/", StringComparison.Ordinal)))
                {
                    add(code, VisualStates.Default, row);
                }
            }
            else if (path.StartsWith("Boss/", StringComparison.Ordinal))
            {
                BindBoss(row, parts, add);
            }
            else if (path.StartsWith("Environment/", StringComparison.Ordinal))
            {
                BindEnvironment(row, parts, add);
            }
            else if (path.StartsWith("StationEmber/RoomPictures/", StringComparison.Ordinal))
            {
                var state = last == "Broken" ? VisualStates.Broken : last == "Repaired" ? VisualStates.Repaired : VisualStates.Default;
                add(code, state, row);
                if (state != VisualStates.Repaired)
                {
                    add(code, VisualStates.Default, row);
                }
                // The main engine is KH13 in the art but has its own id in the rules.
                if (code == "KH13")
                {
                    add("ENG1", state, row);
                    if (state != VisualStates.Repaired)
                    {
                        add("ENG1", VisualStates.Default, row);
                    }
                }
            }
            else if (path.StartsWith("StationEmber/FullStation/", StringComparison.Ordinal))
            {
                var state = last == "Broken" ? VisualStates.Broken : VisualStates.Repaired;
                var id = row.Stem.Substring(0, row.Stem.Length - last.Length - 1);
                add(id, state, row);
                if (state == VisualStates.Broken)
                {
                    add(id, VisualStates.Default, row);
                }
            }
            else if (path.StartsWith("StationCinder/Props/", StringComparison.Ordinal) && code == "POD")
            {
                if (last == "Off")
                {
                    add("POD", VisualStates.Default, row);
                    add("POD-INGRID", VisualStates.Off, row);
                    add("POD-LINH", VisualStates.Off, row);
                }
                else
                {
                    add("POD-" + last.ToUpperInvariant(), VisualStates.Default, row);
                }
            }
            else if (code == "CHR" && parts.Length >= 3)
            {
                // CHR_<Name>_Portrait_<Expression>, CHR_<Name>_<Talk|Idle>
                var name = parts[1];
                if (parts.Length >= 4 && parts[2] == "Portrait")
                {
                    add(VisualIds.PortraitPrefix + name, parts[3], row);
                    if (parts[3] == "Neutral" || parts[3] == "Ship")
                    {
                        add(VisualIds.PortraitPrefix + name, VisualStates.Default, row);
                    }
                }
                else if (path.Contains("/Sprites/"))
                {
                    add(name, last.ToLowerInvariant(), row);
                    if (last == "Idle")
                    {
                        add(name, VisualStates.Default, row);
                    }
                }
            }
            else if (path.StartsWith("Port/", StringComparison.Ordinal))
            {
                BindPort(row, parts, add);
            }
            else if (code == "UI" && Array.IndexOf(s_uiStates, last) >= 0)
            {
                var id = row.Stem.Substring(0, row.Stem.Length - last.Length - 1);
                add(id, last.ToLowerInvariant(), row);
                if (last == "Normal")
                {
                    add(id, VisualStates.Default, row);
                }
            }
        }

        // BS-1_Scrapmaw_<Pose> for the body, BS-1_Scrapmaw_Anchor<N|S|E>[_Broken|_Cracked] and _Core for the parts.
        private static void BindBoss(ArtRow row, string[] parts, Action<string, string, ArtRow> add)
        {
            if (parts.Length < 3)
            {
                return;
            }
            var boss = parts[0];
            if (parts[2].StartsWith("Anchor", StringComparison.Ordinal) || parts[2] == "Core")
            {
                var id = VisualIds.BossPartPrefix + parts[2];
                var state = parts.Length > 3 ? parts[3].ToLowerInvariant() : VisualStates.Default;
                add(id, state, row);
                if (parts[2].StartsWith("Anchor", StringComparison.Ordinal))
                {
                    add(VisualIds.BossPartPrefix + "Anchor", state, row);
                    // The anchors' creature ids, from the map's NEO-N/S/E marks.
                    add($"{boss}:NEO-{parts[2].Substring("Anchor".Length)}", state, row);
                }
                return;
            }
            var pose = string.Join("_", parts, 2, parts.Length - 2);
            add(boss, pose, row);
            if (pose == "Phase1")
            {
                add(boss, VisualStates.Default, row);
            }
        }

        private static void BindEnvironment(ArtRow row, string[] parts, Action<string, string, ArtRow> add)
        {
            var code = parts[0];
            var last = parts[parts.Length - 1];
            var isVariant = last.Length == 1;
            var variant = isVariant ? last : VisualStates.Default;

            void Variant(string id)
            {
                add(id, variant, row);
                if (!isVariant || last == "A")
                {
                    add(id, VisualStates.Default, row);
                }
            }

            if (code == "VL")
            {
                // VL_<Set>_<Top|Side|Floor|Roof>[_<Variant>] and VL_Decal_<Name>
                var set = parts[1];
                if (set == "Decal")
                {
                    add("Decal", parts[2], row);
                }
                else if (set == "Keel" && parts[2] == "Floor")
                {
                    Variant(VisualIds.KeelFloor);
                }
                else if (set == "Keel" && parts[2] == "Roof")
                {
                    Variant(VisualIds.KeelRoof);
                }
                else
                {
                    // The demo names these solid groups; MapSolid.Kind only knows Wreck.
                    Variant(set == "Shore" ? "bank" : set == "Landmark" ? "cluster" : set == "Keel" ? "keel" : set);
                }
            }
            else if (code == "ENV-03")
            {
                Variant("Hull");
                Variant("CinderWall");
                Variant(code);
            }
            else if (code == "ENV-07")
            {
                Variant("Asteroid");
                Variant(code);
            }
            else if (code == "ENV-33")
            {
                Variant("Shatterline");
                Variant(code);
            }
            else if (code == "ENV-26" || code == "ENV-27" || code == "ENV-20")
            {
                var state = row.Stem.Contains("_Used") ? VisualStates.Used
                    : row.Stem.Contains("_On") ? VisualStates.On
                    : row.Stem.Contains("_Off") ? VisualStates.Off
                    : code == "ENV-26" ? VisualStates.Off : VisualStates.Default;
                var id = code == "ENV-26" ? VisualIds.Beacon
                    : code == "ENV-27" ? VisualIds.OxygenCache
                    : code + "/" + parts[2];
                add(id, state, row);
                if (state == VisualStates.Off || state == VisualStates.Default)
                {
                    add(id, VisualStates.Default, row);
                }
            }
            else if (code == "ENV-16")
            {
                Variant(VisualIds.CorridorBuoy);
            }
            else if (code == "ENV-28")
            {
                Variant("H01");
            }
            else if (code == "ENV-29")
            {
                Variant("H02");
            }
            else if (code == "ENV-31" && parts.Length > 2)
            {
                add("H03", parts[2], row);
                if (parts[2] == "X")
                {
                    add("H03", VisualStates.Default, row);
                }
            }
            else if (code.StartsWith("ENV-", StringComparison.Ordinal))
            {
                // Remaining scenery: ENV-13_..._WallN → state WallN; ENV-09_..._A → state A.
                if (isVariant || parts.Length < 3)
                {
                    Variant(code);
                }
                else
                {
                    add(code, last, row);
                    add(code, VisualStates.Default, row);
                }
            }
            else if (code == "L2" && parts.Length > 2)
            {
                add("L2/" + parts[1], parts[2], row);
                if (last == "A")
                {
                    add("L2/" + parts[1], VisualStates.Default, row);
                }
            }
        }

        // PORT_<Thing>[_<State>]; docks and ships use the rest of the name as the state.
        private static void BindPort(ArtRow row, string[] parts, Action<string, string, ArtRow> add)
        {
            var thing = parts[1];
            if (thing == "Floor")
            {
                add(VisualIds.PortFloor, VisualStates.Default, row);
            }
            else if (thing == "Wall")
            {
                add(VisualIds.PortWall, VisualStates.Default, row);
            }
            else if (thing == "Dock")
            {
                add("PORT_Dock", string.Join("_", parts, 2, parts.Length - 2), row);
            }
            else if (thing == "Ship")
            {
                var id = "PORT_Ship_" + parts[2];
                add(id, parts.Length > 3 ? parts[3].ToLowerInvariant() : VisualStates.Default, row);
            }
            else if (parts.Length > 2)
            {
                add("PORT_" + thing, parts[2].ToLowerInvariant(), row);
            }
        }
    }
}
