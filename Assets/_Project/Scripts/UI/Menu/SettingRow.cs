using System;

namespace Novent.UI.Menu
{
    /// <summary>One line of the settings screen. Its texts are ui.settings.{Id} and ui.settings.{Id}.about.</summary>
    internal sealed class SettingRow
    {
        public string Id;
        public Func<string> Value;

        /// <summary>Goes one value back (-1) or on (+1).</summary>
        public Action<int> Step;
        public Action Reset;

        /// <summary>A scale with two ends. The other rows start over after their last value.</summary>
        public bool IsRange;
    }
}
