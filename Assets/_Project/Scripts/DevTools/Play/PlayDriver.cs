using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Storage;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Novent.DevTools.Play
{
    /// <summary>
    /// Plays the running game from an Editor script or a development build's command file (DevDrive): steers through IPlayerCommands and presses real buttons,
    /// so a play check goes through the same path as a player. One job at a time; a new one replaces it.
    /// </summary>
    public static class PlayDriver
    {
        private const float WalkerRadius = 0.42f;
        private const float FlyerRadius = 0.6f;
        private const float StuckSeconds = 25f;

        private static IEnumerator<PlayerCommand> s_job;
        private static string s_result = "idle";

        /// <summary>Set = every job goes through a real keyboard and mouse. Whoever sets it calls Tick each frame.</summary>
        public static KeyHands Hands { get; set; }

        public static bool IsBusy => s_job != null;

        public static string Result => s_result;

        public static void Tick()
        {
            Hands.Apply(Next());
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void Register()
        {
            UnityEditor.EditorApplication.playModeStateChanged += _ => Stop();
        }
#endif

        public static string Status()
        {
            var text = new StringBuilder();
            text.Append(SceneManager.GetActiveScene().name).Append(" | job: ").Append(s_result);
            if (Services.TryGet<IDayCycle>(out var day))
            {
                text.Append(" | day ").Append(day.Day).Append(' ').Append(day.Phase);
            }
            if (TryGetActor(out var actor))
            {
                text.Append(" | at ").Append(actor.Position);
            }
            if (Services.TryGet<IFlyers>(out var flyers) && flyers.Local != null)
            {
                text.Append(" | oxy ").Append(flyers.Local.Oxygen.ToString("F0")).Append('/').Append(flyers.Local.MaxOxygen)
                    .Append(' ').Append(flyers.Local.State);
            }
            if (Services.TryGet<IGear>(out var gear) && gear.Cargo != null)
            {
                text.Append("\nbag ").Append(gear.Cargo.UsedGrams).Append('/').Append(gear.Cargo.CapacityGrams).Append(" g: ")
                    .Append(string.Join(", ", gear.Cargo.Items.Select(i => i.ItemId + "x" + i.Quantity)))
                    .Append(" | belt ").Append(string.Join(",", gear.Belt.Slots)).Append(" | drops ").Append(gear.Drops.Count);
            }
            if (Services.TryGet<IStorage>(out var storage))
            {
                text.Append("\nstorage T").Append(storage.Tally).Append(": ")
                    .Append(string.Join(", ", storage.Items.Select(i => i.Key + "x" + i.Value)));
            }
            if (Services.TryGet<IInteractions>(out var interactions))
            {
                text.Append("\nprompts ").Append(string.Join(", ", interactions.Prompts.Select(p =>
                    p.Button + ":" + p.Kind + ":" + p.TargetId + (p.Availability.IsOk ? "" : "(no)"))));
            }
            return text.Append("\nbuttons ").Append(string.Join(" | ", Buttons().Select(b => Caption(b) + (b.interactable ? "" : "(off)"))))
                .ToString();
        }

        /// <summary>Presses the button whose caption is, or starts with, the text.</summary>
        public static string Click(string caption, int index = 0)
        {
            var button = FindButton(caption, index);
            if (button == null)
            {
                return "no button '" + caption + "'";
            }
            button.onClick.Invoke();
            return "clicked " + button.name;
        }

        /// <summary>A button that can be pressed now and whose caption is, or starts with, the text; null = none.</summary>
        public static Button FindButton(string caption, int index = 0)
        {
            var buttons = Buttons().Where(b => b.interactable).ToList();
            var found = buttons.Where(b => Caption(b) == caption).ToList();
            if (found.Count == 0)
            {
                found = buttons.Where(b => Caption(b).StartsWith(caption, StringComparison.Ordinal)).ToList();
            }
            return index < found.Count ? found[index] : null;
        }

        public static void Go(float x, float z, float reach = 0.4f)
        {
            Run(GoTo(new Vector2(x, z), reach));
        }

        /// <summary>Goes to a place and holds E until the prompt of that kind is used up.</summary>
        public static void Use(float x, float z, string kind, string id = null)
        {
            Run(GoAndUse(new Vector2(x, z), kind, id));
        }

        /// <summary>Collects from the nearest nodes that can hold the item (any item when null).</summary>
        public static void Gather(string itemId, int nodes)
        {
            Run(GatherNodes(itemId, nodes));
        }

        /// <summary>Flies into the boss room and fights until one side is down.</summary>
        public static void Fight()
        {
            Run(FightBoss());
        }

        /// <summary>Holds the trigger on a place with the tool of that belt slot, 1 to 4.</summary>
        public static void Fire(float x, float z, int slot, float seconds)
        {
            Run(FireAt(new Vector2(x, z), slot, seconds));
        }

        /// <summary>Holds the key that gives Oxygen to the crewmate next to the player.</summary>
        public static void Share(float seconds)
        {
            Run(HoldShare(seconds));
        }

        public static void GoHome()
        {
            var area = Services.Get<ITripMap>().Current.ReturnArea.Value;
            Run(GoAndUse(area.center, InteractionKinds.Return, null));
        }

        public static void Stop()
        {
            s_job = null;
            s_result = "idle";
            if (Services.TryGet<IPlayerCommands>(out var commands))
            {
                commands.SetOverride(null);
            }
        }

        private static void Run(IEnumerator<PlayerCommand> job)
        {
            s_job = job;
            s_result = "running";
            if (Hands == null)
            {
                Services.Get<IPlayerCommands>().SetOverride(Next);
            }
        }

        private static PlayerCommand Next()
        {
            if (s_job == null)
            {
                return default;
            }
            if (s_job.MoveNext())
            {
                return s_job.Current;
            }
            s_job = null;
            if (s_result == "running")
            {
                s_result = "done";
            }
            return default;
        }

        private static IEnumerator<PlayerCommand> GoTo(Vector2 target, float reach)
        {
            var geometry = Geometry();
            var isFlying = Services.Get<ITripMap>().Current != null;
            var ways = new GridPathfinder(geometry, isFlying ? FlyerRadius : WalkerRadius, isFlying ? 0.5f : 0.125f);
            // Without a way over the grid, as in the open port, it walks straight there.
            var hasWay = ways.SetTarget(target);
            var best = float.MaxValue;
            var bestAt = Time.time;
            while (TryGetActor(out var actor) && Vector2.Distance(actor.Position, target) > reach)
            {
                var left = hasWay ? ways.DistanceFrom(actor.Position) : Vector2.Distance(actor.Position, target);
                if (left < best - 0.2f)
                {
                    best = left;
                    bestAt = Time.time;
                }
                if (float.IsInfinity(left) || Time.time - bestAt > StuckSeconds)
                {
                    s_result = "stuck at " + actor.Position + " on the way to " + target;
                    yield break;
                }
                var distance = Vector2.Distance(actor.Position, target);
                if (!hasWay || distance < 1.5f || !ways.TryGetDirection(actor.Position, out var direction))
                {
                    direction = (target - actor.Position).normalized;
                }
                yield return new PlayerCommand { Move = direction * Mathf.Clamp01(distance / 2f + 0.25f) };
            }
        }

        private static IEnumerator<PlayerCommand> GoAndUse(Vector2 place, string kind, string id)
        {
            for (var way = GoTo(place, 0.3f); !Offers(kind, id) && way.MoveNext();)
            {
                yield return way.Current;
            }
            var end = Time.time + 15f;
            yield return default;
            var isFirst = true;
            var wasOffered = false;
            while (Time.time < end)
            {
                var isOffered = Offers(kind, id);
                if (wasOffered && !isOffered && !isFirst)
                {
                    yield break;
                }
                wasOffered |= isOffered;
                yield return new PlayerCommand { InteractPressed = isOffered && isFirst, InteractHeld = isOffered };
                isFirst &= !isOffered;
            }
            // Rooms keep their prompt while the panel they open is shown.
            s_result = wasOffered ? "used, prompt still there" : "no prompt " + kind + ":" + id;
        }

        private static IEnumerator<PlayerCommand> FightBoss()
        {
            var routine = new BossRoutine();
            if (routine.Boss == null)
            {
                s_result = "no boss here";
                yield break;
            }
            for (var way = GoTo(routine.Boss.RoomCorePosition + new Vector2(-6f, -3.5f), 0.8f); way.MoveNext();)
            {
                yield return way.Current;
            }
            for (var fight = routine.Fight(); fight.MoveNext();)
            {
                yield return fight.Current;
            }
        }

        private static IEnumerator<PlayerCommand> GatherNodes(string itemId, int count)
        {
            var skipped = new HashSet<MapNode>();
            var taken = 0;
            while (taken < count && TryGetActor(out var actor) && Services.Get<ITripMap>().Current != null)
            {
                var node = Services.Get<ITripMap>().Current.Nodes
                    .Where(n => !n.IsDone && !skipped.Contains(n) && (itemId == null || n.Loot.Any(l => l.ItemId == itemId)))
                    .OrderBy(n => Vector2.Distance(n.Position, actor.Position)).FirstOrDefault();
                if (node == null)
                {
                    s_result = "no more nodes, took " + taken;
                    yield break;
                }
                skipped.Add(node);
                var isMined = node.Definition.Kind == "Node";
                for (var way = GoTo(node.Position, isMined ? 1.6f : 1f); way.MoveNext();)
                {
                    yield return way.Current;
                }
                s_result = "running";
                for (var end = Time.time + 20f; !node.IsDone && Time.time < end;)
                {
                    yield return isMined ? Mine(node) : new PlayerCommand { InteractHeld = true, InteractPressed = true };
                }
                if (!node.IsDone)
                {
                    continue;
                }
                taken++;
                for (var end = Time.time + 1f; Time.time < end;)
                {
                    yield return default;
                }
                var drops = Services.Get<IGear>().Drops;
                foreach (var drop in drops.Where(d => Vector2.Distance(d.Position, node.Position) < 6f).ToList())
                {
                    for (var way = GoAndUse(drop.Position, InteractionKinds.Drop, null); drops.Contains(drop) && way.MoveNext();)
                    {
                        yield return way.Current;
                    }
                    s_result = "running";
                }
            }
        }

        private static IEnumerator<PlayerCommand> FireAt(Vector2 target, int slot, float seconds)
        {
            for (var end = Time.time + seconds; Time.time < end;)
            {
                var isReady = Services.Get<IGear>().Belt.ActiveIndex == slot - 1;
                yield return new PlayerCommand { IsAiming = true, AimPoint = target, Slot = isReady ? 0 : slot, FireHeld = isReady };
            }
        }

        private static IEnumerator<PlayerCommand> HoldShare(float seconds)
        {
            for (var end = Time.time + seconds; Time.time < end;)
            {
                yield return new PlayerCommand { ShareHeld = true };
            }
        }

        private static PlayerCommand Mine(MapNode node)
        {
            var slots = Services.Get<IGear>().Belt;
            var drill = slots.Slots.ToList().IndexOf(GameIds.MiningDrill);
            var slot = 1 + (drill >= 0 ? drill : slots.Slots.ToList().FindIndex(s => !string.IsNullOrEmpty(s)));
            return new PlayerCommand
            {
                IsAiming = true,
                AimPoint = node.Position,
                Slot = slots.ActiveIndex == slot - 1 ? 0 : slot,
                FireHeld = slots.ActiveIndex == slot - 1,
            };
        }

        private static bool Offers(string kind, string id)
        {
            return Services.Get<IInteractions>().Prompts.Any(p =>
                p.Kind == kind && (id == null || p.TargetId == id) && p.Availability.IsOk);
        }

        private static bool TryGetActor(out IInteractionActor actor)
        {
            actor = Services.TryGet<IInteractions>(out var interactions) ? interactions.Actor : null;
            return actor != null;
        }

        // The walker's room is not part of its contract; only this tool wants it.
        private static IMapGeometry Geometry()
        {
            var scene = Services.Get<ITripMap>().Current;
            if (scene != null)
            {
                return scene.Geometry;
            }
            var walker = Services.Get<IWalker>();
            var field = walker.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
                .First(f => f.FieldType == typeof(IMapGeometry));
            return (IMapGeometry)field.GetValue(walker);
        }

        private static IEnumerable<Button> Buttons()
        {
            return UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.InstanceID)
                .Where(b => b.isActiveAndEnabled && b.GetComponentsInParent<CanvasGroup>().All(g => g.interactable));
        }

        private static string Caption(Button button)
        {
            return string.Join(" ", button.GetComponentsInChildren<TMP_Text>().Select(t => t.text)).Trim();
        }
    }
}
