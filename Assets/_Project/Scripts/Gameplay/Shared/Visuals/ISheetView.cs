using UnityEngine;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>One cell of a picture sheet, standing on the play plane. Owned by whoever created it.</summary>
    public interface ISheetView
    {
        Transform Root { get; }

        /// <summary>Picks the sheet; false when the catalog has no picture of this id.</summary>
        bool Bind(string sheetId, SheetGrid grid);

        void Show(int column, int row, bool isFlipped = false);

        /// <param name="nearer">Moves it towards the camera by this many u without moving it on screen.</param>
        void SetPosition(Vector2 plane, float height = 0f, float nearer = 0f);

        /// <summary>Multiplied over the art. An alpha below 1 lets the background through.</summary>
        void SetTint(Color tint);

        void SetVisible(bool isVisible);

        /// <summary>Destroys the view.</summary>
        void Release();
    }
}
