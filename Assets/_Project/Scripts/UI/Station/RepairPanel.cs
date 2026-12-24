using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class RepairPanel : ScreenPanel
    {
        private RepairPresenter _repair;
        private string _roomId;

        /// <summary>Call before the panel opens.</summary>
        public void ShowRoom(string roomId)
        {
            _roomId = roomId;
            if (_repair != null)
            {
                _repair.RoomId = roomId;
            }
        }

        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            _repair = new RepairPresenter(
                text,
                this,
                Services.Get<IStation>(),
                Services.Get<IStorage>(),
                Services.Get<IContentDatabase>(),
                Services.Get<IRequestChannel>())
            {
                RoomId = _roomId
            };
            return _repair;
        }
    }
}
