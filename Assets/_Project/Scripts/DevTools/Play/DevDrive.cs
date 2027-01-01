using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.IO;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Shop;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Profiling;

namespace Novent.DevTools.Play
{
    /// <summary>
    /// Lets a script steer a development build started with -novent-drive file: write one order to the file,
    /// the game takes it, deletes the file and logs "[Drive] order -> status". Orders are PlayDriver's:
    /// go x z | use x z kind [id] | fire x z slot seconds | share seconds | gather item count | home | fight | stop |
    /// click caption | hold seconds caption | buy entry | cheat name [item] [amount] | teleport x z | crowd |
    /// measure seconds | status. Measure lifts the frame limit and logs "[Measure]" when it is done.
    /// </summary>
    internal sealed class DevDrive : MonoBehaviour
    {
        private const float PollSeconds = 0.1f;

        private string _file;
        private float _nextPoll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var file = DevArgs.Parse(Environment.GetCommandLineArgs()).DriveFile;
            if (file == null)
            {
                return;
            }
            var root = new GameObject("[DevDrive]");
            DontDestroyOnLoad(root);
            root.AddComponent<DevDrive>()._file = file;
        }

        private void Update()
        {
            if (Time.unscaledDeltaTime > 0.03f)
            {
                Debug.Log($"[Hitch] {Time.unscaledDeltaTime * 1000f:0}ms at {Time.time:0.00}");
            }
            if (Time.unscaledTime < _nextPoll)
            {
                return;
            }
            _nextPoll = Time.unscaledTime + PollSeconds;
            string order;
            try
            {
                if (!File.Exists(_file))
                {
                    return;
                }
                order = File.ReadAllText(_file).Trim();
                File.Delete(_file);
            }
            catch (IOException)
            {
                // The script is still writing it.
                return;
            }

            string answer;
            try
            {
                answer = Obey(order.Split(' ', StringSplitOptions.RemoveEmptyEntries)) ?? PlayDriver.Status();
            }
            catch (Exception exception)
            {
                answer = exception.GetType().Name + ": " + exception.Message;
            }
            Debug.Log($"[Drive] {order} -> {answer.Replace('\n', '/')}");
        }

        private string Obey(string[] words)
        {
            switch (words[0])
            {
                case "go":
                    PlayDriver.Go(Number(words[1]), Number(words[2]));
                    return null;
                case "use":
                    PlayDriver.Use(Number(words[1]), Number(words[2]), words[3], words.Length > 4 ? words[4] : null);
                    return null;
                case "fire":
                    PlayDriver.Fire(Number(words[1]), Number(words[2]), int.Parse(words[3]), Number(words[4]));
                    return null;
                case "share":
                    PlayDriver.Share(Number(words[1]));
                    return null;
                case "gather":
                    PlayDriver.Gather(words[1], int.Parse(words[2]));
                    return null;
                case "home":
                    PlayDriver.GoHome();
                    return null;
                case "fight":
                    PlayDriver.Fight();
                    return null;
                case "stop":
                    PlayDriver.Stop();
                    return null;
                case "click":
                    return PlayDriver.Click(string.Join(" ", words, 1, words.Length - 1));
                case "hold":
                    StartCoroutine(Hold(string.Join(" ", words, 2, words.Length - 2), Number(words[1])));
                    return null;
                case "buy":
                    Services.Get<IRequestChannel>().Send(new BuyRequest { EntryId = words[1] });
                    return null;
                case "cheat":
                    Cheat(new DevCheatRequest
                    {
                        Cheat = Enum.Parse<DevCheat>(words[1]),
                        ItemId = words.Length > 2 ? words[2] : null,
                        Amount = words.Length > 3 ? int.Parse(words[3]) : 1
                    });
                    return null;
                case "teleport":
                    Cheat(new DevCheatRequest
                    {
                        Cheat = DevCheat.Teleport,
                        Position = new Vector3(Number(words[1]), 0f, Number(words[2]))
                    });
                    return null;
                case "crowd":
                    Cheat(new DevCheatRequest { Cheat = DevCheat.Teleport, Position = Crowd(out var near) });
                    return near + " near";
                case "measure":
                    StartCoroutine(Measure(Number(words[1])));
                    return null;
                case "status":
                    return null;
                default:
                    return "unknown order";
            }
        }

        // Straight to the modules: only for a game alone or the host.
        private static void Cheat(DevCheatRequest request)
        {
            EventBus<DevCheatEvent>.Publish(new DevCheatEvent(Services.Get<INetSession>().LocalPlayer, request));
        }

        // Where most Driftlife fits on one screen.
        private static Vector3 Crowd(out int near)
        {
            var all = Services.Get<ICreatures>().Active;
            var best = all.OrderByDescending(one => all.Count(other => Vector2.Distance(one.Position, other.Position) < 8f)).First();
            near = all.Count(other => Vector2.Distance(best.Position, other.Position) < 8f);
            return new Vector3(best.Position.x, 0f, best.Position.y);
        }

        private static IEnumerator Measure(float seconds)
        {
            var sync = QualitySettings.vSyncCount;
            var limit = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(0.5f);
            var frames = new List<float>(4096);
            var collections = GC.CollectionCount(0);
            for (var end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime);
            }
            collections = GC.CollectionCount(0) - collections;
            QualitySettings.vSyncCount = sync;
            Application.targetFrameRate = limit;

            var total = 0f;
            foreach (var frame in frames)
            {
                total += frame;
            }
            frames.Sort();
            var worst = Mathf.Max(1, frames.Count / 100);
            var slow = 0f;
            for (var i = frames.Count - worst; i < frames.Count; i++)
            {
                slow += frames[i];
            }
            Debug.Log($"[Measure] {Screen.width}x{Screen.height} fps={frames.Count / total:0} low1={worst / slow:0} "
                + $"worst={frames[^1] * 1000f:0.0}ms gc={collections} unity={Profiler.GetTotalReservedMemoryLong() >> 20}MB "
                + $"heap={Profiler.GetMonoUsedSizeLong() >> 20}MB boss={(Services.TryGet<ICreatures>(out var creatures) ? creatures.Boss?.Phase : null)}");
        }

        private static IEnumerator Hold(string caption, float seconds)
        {
            var button = PlayDriver.FindButton(caption);
            if (button == null)
            {
                Debug.Log($"[Drive] no button '{caption}'");
                yield break;
            }
            var press = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.ExecuteHierarchy(button.gameObject, press, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(seconds);
            if (button != null)
            {
                ExecuteEvents.ExecuteHierarchy(button.gameObject, press, ExecuteEvents.pointerUpHandler);
            }
        }

        private static float Number(string word)
        {
            return float.Parse(word, CultureInfo.InvariantCulture);
        }
    }
}
