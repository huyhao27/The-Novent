using System.Collections.Generic;
using Novent.Gameplay.Content;
using Novent.Tests.Gameplay.Content;

namespace Novent.Tests.UI.Fakes
{
    /// <summary>
    /// The real texts and tables. ProjectContent finds them from its caller's folder depth, so the call has to
    /// come from a folder this deep.
    /// </summary>
    internal static class ShippedContent
    {
        public static Dictionary<string, string> TextFiles()
        {
            return ProjectContent.Read("Text", "*.csv");
        }

        public static GameText Text()
        {
            return new GameText(TextFiles());
        }

        public static ContentDatabase Tables()
        {
            return new ContentDatabase(ProjectContent.Read("Tables", "*.csv"));
        }
    }
}
