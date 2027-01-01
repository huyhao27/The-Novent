using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Hints;
using Novent.UI.Hud;
using Novent.UI.Map;
using Novent.UI.Menu;
using Novent.UI.Menu.Opening;
using Novent.UI.Station;
using Novent.UI.Story;
using Novent.UI.Trade;
using Novent.UI.Trips;
using UnityEngine;

namespace Novent.UI.Flow
{
    /// <summary>
    /// Opens panels: the HUD of the current place, the reports and scenes that come by themselves,
    /// the room the player stands at, and the shortcut keys. Sits on the canvas next to UIRoot.
    /// </summary>
    [RequireComponent(typeof(UIRoot))]
    public sealed class UiFlow : MonoBehaviour
    {
        private PanelService _panels;
        private ISceneFlow _flow;
        private IExpedition _expedition;
        private ITrade _trade;
        private ITradePreparation _tradePreparation;
        private int _tradeCrewCount;
        private ITripMap _map;
        private IStory _story;
        private UiInbox _inbox;
        private StationQueue _queue;
        private RoomDoor _door;
        private StationScreen _shown;

        private void Start()
        {
            if (!Services.TryGet(out _panels) || !Services.TryGet(out _flow))
            {
                enabled = false;
                return;
            }
            _panels.Open<ToastPanel>();
            if (_flow.Current == GameScene.MainMenu)
            {
                _panels.Open<MainMenuPanel>();
                return;
            }
            _expedition = Services.Get<IExpedition>();
            _trade = Services.Get<ITrade>();
            Services.TryGet(out _tradePreparation);
            _tradeCrewCount = _tradePreparation?.CrewCount ?? 0;
            _story = Services.Get<IStory>();
            _inbox = Services.Get<UiInbox>();
            Services.TryGet(out _map);
            _queue = new StationQueue(_inbox, _expedition, _trade, _story, Services.Get<INetSession>);
            _door = new RoomDoor(Services.Get<IStation>(), _trade);
            _panels.Open<HintPanel>();
            _inbox.RepeatOpeningNotices();
            if (PlaceFade.IsNeeded(_inbox.LastPlace, _flow.Current))
            {
                PlaceFade.Play();
            }
            _inbox.MarkPlace(_flow.Current);
            if (_flow.Current == GameScene.Station && Services.TryGet<WorldStarter>(out var starter) && starter.TakeOpeningFilm())
            {
                _panels.PlayOpeningFilm();
            }
        }

        private void OnEnable()
        {
            EventBus<RoomOpenedEvent>.Subscribe(HandleRoomOpened);
            EventBus<ResidentTalkedEvent>.Subscribe(HandleResidentTalked);
            EventBus<TradeStartedEvent>.Subscribe(HandleTradeStarted);
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            Application.focusChanged += HandleFocusChanged;
        }

        private void OnDisable()
        {
            EventBus<RoomOpenedEvent>.Unsubscribe(HandleRoomOpened);
            EventBus<ResidentTalkedEvent>.Unsubscribe(HandleResidentTalked);
            EventBus<TradeStartedEvent>.Unsubscribe(HandleTradeStarted);
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            Application.focusChanged -= HandleFocusChanged;
        }

        private void Update()
        {
            _panels.Refresh();
            if (_tradePreparation != null && _tradeCrewCount != _tradePreparation.CrewCount)
            {
                _tradeCrewCount = _tradePreparation.CrewCount;
                EventBus<TradePreparationChangedEvent>.Publish(new TradePreparationChangedEvent());
            }
            if (_expedition != null)
            {
                ShowHud();
                HideDialogueDuringTrade();
                if (_flow.Current == GameScene.Expedition)
                {
                    Show<TripReportPanel>(_expedition.PendingCrewChoice != null);
                    if (_expedition.Current != null && _panels.Top == null && _queue.Next() == StationScreen.Dialogue)
                    {
                        OpenDialogue();
                    }
                }
                else if (_expedition.Current == null)
                {
                    ShowWhatHappened();
                }
            }
            ReadKeys();
        }

        private void HideDialogueDuringTrade()
        {
            if (_trade?.Session == null)
            {
                return;
            }
            if (_panels.IsOpen<DialoguePanel>())
            {
                _panels.Close<DialoguePanel>();
                _queue.SuspendDialogue();
            }
            if (_panels.IsOpen<ChapterEndPanel>())
            {
                _panels.Close<ChapterEndPanel>();
                _queue.SuspendChapterEnd();
            }
        }

        private void HandleTradeStarted(TradeStartedEvent e) => HideDialogueDuringTrade();

        private void HandleTripStarted(TripStartedEvent e)
        {
            if (_queue == null || INetSession.IsAlone(Services.Get<INetSession>()))
            {
                return;
            }
            _panels.Close<OpeningFilmPanel>();
            _panels.Close<DialoguePanel>();
            _panels.Close<ChapterEndPanel>();
            _queue.SuspendDialogue();
            _queue.SuspendChapterEnd();
        }

        private void ShowHud()
        {
            var isOut = _expedition.Current != null;
            var isTrading = _trade.Session != null;
            Show<TripHudPanel>(isOut);
            Show<PortHudPanel>(!isOut && isTrading);
            Show<StationHudPanel>(DayClock.IsVisible(isOut, isTrading, _flow.Current == GameScene.Expedition));
        }

        private void Show<T>(bool isShown) where T : Panel
        {
            if (_panels.IsOpen<T>() == isShown)
            {
                return;
            }
            if (isShown)
            {
                _panels.Open<T>();
            }
            else
            {
                _panels.Close<T>();
            }
        }

        private void ShowWhatHappened()
        {
            MarkRead();
            var phase = Services.Get<IDayCycle>().Phase;
            if (_panels.IsOpen<EveningPanel>() && phase != DayPhase.Evening)
            {
                _panels.Close<EveningPanel>();
                if (phase == DayPhase.Sleep && _tradePreparation?.IsCoop == true && _flow.Current == GameScene.Station)
                {
                    _panels.Open<SleepPanel>();
                }
            }
            if (_flow.Current == GameScene.Station && _tradePreparation?.IsSkipPending == true
                && phase == DayPhase.Evening && !_panels.IsOpen<EveningPanel>())
            {
                _panels.Close<TradeMenuPanel>();
                _panels.Close<SleepPanel>();
                _panels.Open<EveningPanel>();
            }
            if (_panels.IsOpen<DayCardPanel>())
            {
                // This night is on screen already.
                _inbox.MarkDayShown();
            }
            if (_panels.Top != null)
            {
                return;
            }
            _shown = _queue.Next();
            switch (_shown)
            {
                case StationScreen.TripReport:
                    _panels.Open<TripReportPanel>();
                    break;
                case StationScreen.TradeReport:
                    _panels.Open<TradeReportPanel>();
                    break;
                case StationScreen.Dialogue:
                    OpenDialogue();
                    break;
                case StationScreen.ChapterEnd:
                    _queue.MarkShown(_shown);
                    _panels.Open<ChapterEndPanel>();
                    break;
                default:
                    AnnounceDay();
                    break;
            }
        }

        private void OpenDialogue()
        {
            var sceneId = _story.PendingSceneId;
            if (_inbox.ActiveDialogue?.SceneId != sceneId)
            {
                _inbox.ActiveDialogue = new DialogueScript(Services.Get<IContentDatabase>(), sceneId);
            }
            _queue.MarkShown(StationScreen.Dialogue);
            _panels.Open<DialoguePanel>(panel => panel.Play(_inbox.ActiveDialogue));
        }

        // A report counts as read when it was closed here. If the scene goes first, the next one shows it again.
        private void MarkRead()
        {
            if (_shown == StationScreen.TripReport && !_panels.IsOpen<TripReportPanel>())
            {
                _inbox.MarkTripRead();
                _shown = StationScreen.None;
            }
            else if (_shown == StationScreen.TradeReport && !_panels.IsOpen<TradeReportPanel>())
            {
                _inbox.MarkTradeRead();
                _shown = StationScreen.None;
            }
        }

        private void AnnounceDay()
        {
            if (_inbox.NewDay > 0)
            {
                var day = _inbox.NewDay;
                _inbox.MarkDayShown();
                _panels.Open<DayCardPanel>(panel => panel.ShowDay(day));
            }
        }

        private void ReadKeys()
        {
            if (!Services.TryGet(out IGameInput input))
            {
                return;
            }
            var top = _panels.Top;
            if (top != null)
            {
                var isToggledOff = (top is CargoPanel or StoragePanel && input.WasPressed(InputCommand.Cargo))
                    || (top is WorldMapPanel && input.WasPressed(InputCommand.Map))
                    || (top is NotebookPanel && input.WasPressed(InputCommand.Notebook));
                // A panel that leaves the player in control never sees Cancel: Esc is Pause out there.
                var isClosed = input.WasPressed(InputCommand.Cancel)
                    || (!top.TakesInput && input.WasPressed(InputCommand.Pause));
                if (isToggledOff || isClosed)
                {
                    _panels.Back();
                }
                return;
            }
            if (_expedition == null)
            {
                return;
            }
            if (input.WasPressed(InputCommand.Pause) && Services.TryGet(out ITradeBoard board) && board.IsOpen)
            {
                board.Close();
            }
            else if (input.WasPressed(InputCommand.Pause))
            {
                _panels.Open<PausePanel>();
            }
            else if (input.WasPressed(InputCommand.Notebook))
            {
                _panels.Open<NotebookPanel>();
            }
            else if (input.WasPressed(InputCommand.Map) && _trade.Session == null && _map?.Chart != null)
            {
                _panels.Open<WorldMapPanel>();
            }
            else if (input.WasPressed(InputCommand.Cargo) && _trade.Session == null)
            {
                OpenBag();
            }
        }

        private void OpenBag()
        {
            if (_expedition.Current != null)
            {
                _panels.Open<CargoPanel>();
            }
            else
            {
                _panels.Open<StoragePanel>();
            }
        }

        private void HandleFocusChanged(bool isFocused)
        {
            // Automated play checks run the Editor in the background and must not be stopped.
            if (isFocused || (Application.isEditor && Application.runInBackground))
            {
                return;
            }
            if (FocusPause.ShouldPause(_expedition != null, _panels?.Top != null))
            {
                _panels.Open<PausePanel>();
            }
        }

        private void HandleResidentTalked(ResidentTalkedEvent e)
        {
            if (_story == null || _trade.Session != null || _panels.Top != null || !Services.TryGet(out ISmallTalk talk))
            {
                return;
            }
            var lineId = talk.NextLine(e.SpeakerId);
            if (lineId != null)
            {
                _panels.Open<DialoguePanel>(panel => panel.Say(e.SpeakerId, lineId));
            }
        }

        private void HandleRoomOpened(RoomOpenedEvent e)
        {
            if (_door == null || _panels.Top != null)
            {
                return;
            }
            switch (_door.Open(e.RoomId, out var message))
            {
                case RoomScreen.Repair:
                    _panels.Open<RepairPanel>(panel => panel.ShowRoom(e.RoomId));
                    break;
                case RoomScreen.Sleep:
                    _panels.Open<SleepPanel>();
                    break;
                case RoomScreen.Airlock:
                    _panels.Open<AirlockPanel>();
                    break;
                case RoomScreen.Storage:
                    _panels.Open<StoragePanel>();
                    break;
                case RoomScreen.Workshop:
                    _panels.Open<WorkshopPanel>();
                    break;
                case RoomScreen.Shop:
                    _panels.Open<ShopPanel>();
                    break;
                case RoomScreen.Evening:
                    _panels.Open<EveningPanel>();
                    break;
                default:
                    EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(message));
                    break;
            }
        }
    }
}
