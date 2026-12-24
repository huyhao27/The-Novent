using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Doors sink into the floor when they open.</summary>
    public sealed class DoorView : TripView
    {
        private const float OpenSeconds = 0.6f;
        private const float Clearance = 0.1f;

        private readonly List<GameObject> _doors = new();
        private readonly List<float> _open = new();

        public DoorView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
            for (var i = 0; i < _doors.Count; i++)
            {
                var door = Scene.Doors[i];
                if (door.IsBlocking || _open[i] >= 1f)
                {
                    continue;
                }
                _open[i] = Mathf.Min(1f, _open[i] + frame.DeltaTime / OpenSeconds);
                Place(i);
            }
        }

        protected override void OnEnter()
        {
            for (var i = 0; i < Scene.Doors.Count; i++)
            {
                _doors.Add(Kit.Game.Factory.CreateSolid(Scene.Doors[i], Kit.Root));
                _open.Add(Scene.Doors[i].IsBlocking ? 0f : 1f);
                Place(i);
            }
        }

        protected override void OnLeave()
        {
            foreach (var door in _doors)
            {
                Object.Destroy(door);
            }
            _doors.Clear();
            _open.Clear();
        }

        private void Place(int index)
        {
            var depth = Mathf.SmoothStep(0f, Scene.Doors[index].Height + Clearance, _open[index]);
            _doors[index].transform.position = new Vector3(0f, -depth, 0f);
            _doors[index].SetActive(_open[index] < 1f);
        }
    }
}
