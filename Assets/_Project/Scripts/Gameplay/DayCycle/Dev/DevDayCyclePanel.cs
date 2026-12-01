using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.Gameplay.DayCycle.Dev
{
    /// <summary>
    /// Test panel for Scenes/Dev/DayCycle_Test: fakes the events other modules will publish
    /// (trip started/ended, trading ended) and sends the player requests, showing the day state.
    /// </summary>
    public sealed class DevDayCyclePanel : MonoBehaviour
    {
        private IDayCycle _day;
        private IRequestChannel _requests;
        private string _lastEvent = "";

        private void Awake()
        {
            _day = Services.Get<IDayCycle>();
            _requests = Services.Get<IRequestChannel>();
        }

        private void OnEnable()
        {
            EventBus<DayPhaseChangedEvent>.Subscribe(HandlePhaseChanged);
        }

        private void OnDisable()
        {
            EventBus<DayPhaseChangedEvent>.Unsubscribe(HandlePhaseChanged);
        }

        private void HandlePhaseChanged(DayPhaseChangedEvent e)
        {
            _lastEvent = $"DayPhaseChanged: day {e.Day} {e.Phase} trip out {e.IsTripActive}";
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 360, 330), GUI.skin.box);
            GUILayout.Label($"Day {_day.Day}  Phase {_day.Phase}  Trips {_day.TripsTaken}/{DayCycleModel.MaxTripsPerDay}");
            GUILayout.Label($"Trip out: {_day.IsTripActive}  Airlock open: {_day.CanStartTrip}");
            if (GUILayout.Button("Event: trip started"))
            {
                EventBus<TripStartedEvent>.Publish(default);
            }
            if (GUILayout.Button("Event: trip ended"))
            {
                EventBus<TripEndedEvent>.Publish(default);
            }
            if (GUILayout.Button("Request: open trading"))
            {
                _requests.Send(new OpenTradeRequest());
            }
            if (GUILayout.Button("Event: trading ended"))
            {
                EventBus<TradeEndedEvent>.Publish(default);
            }
            if (GUILayout.Button("Request: sleep"))
            {
                _requests.Send(new SleepRequest());
            }
            GUILayout.Label(_lastEvent);
            GUILayout.EndArea();
        }
    }
}
