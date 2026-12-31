using System;
using UnityEngine;

namespace Novent.Gameplay.Shared.DevTools
{
    /// <summary>
    /// A cheat from the dev menu. Goes through the request channel like any player action, so the
    /// host applies it and everyone sees the same result. Only dev builds can send it.
    /// </summary>
    [Serializable]
    public struct DevCheatRequest
    {
        public DevCheat Cheat;
        public string ItemId;
        public int Amount;
        public Vector3 Position;
    }
}
