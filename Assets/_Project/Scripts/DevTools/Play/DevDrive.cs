using System;
using System.Collections;
using System.Globalization;
using System.IO;
using Novent.Core;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Shop;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Novent.DevTools.Play
{
    /// <summary>
    /// Lets a script steer a development build started with -novent-drive file: write one order to the file,
    /// the game takes it, deletes the file and logs "[Drive] order -> status". Orders are PlayDriver's:
    /// go x z | use x z kind [id] | fire x z slot seconds | gather item count | home | fight | stop |
    /// click caption | hold seconds caption | buy entry | status.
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
                case "status":
                    return null;
                default:
                    return "unknown order";
            }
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
