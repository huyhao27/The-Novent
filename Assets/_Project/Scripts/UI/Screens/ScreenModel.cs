using System.Collections.Generic;

namespace Novent.UI.Screens
{
    /// <summary>
    /// Everything a menu-like screen shows. Parts a screen does not use stay null or empty, and the
    /// parts its prefab does not have are ignored, so one view serves very different layouts.
    /// </summary>
    public sealed class ScreenModel
    {
        public string Title;
        public string Subtitle;
        public string Tally;
        public string CapacityText;
        public float CapacityRatio;

        public List<ItemModel> Tabs = new();
        public List<ItemModel> Items = new();

        /// <summary>Shown instead of the list when it is empty.</summary>
        public string EmptyText;

        public string PictureId;
        public string DetailIconId;

        /// <summary>What the thing looks like after the upgrade; shown beside the icon with an arrow between.</summary>
        public string DetailNextIconId;

        public string DetailTitle;
        public string DetailBody;

        public string LinesTitle;
        public List<ItemModel> Lines = new();

        public string SideTitle;
        public List<ItemModel> Side = new();

        public StepperModel Stepper;
        public ActionModel Primary;
        public ActionModel Secondary;
        public ActionModel Extra;
        public string Note;

        /// <summary>False when leaving needs a choice, e.g. picking the item to keep.</summary>
        public bool CanClose = true;
    }
}
