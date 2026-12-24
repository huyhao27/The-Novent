using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Tool colours from Equipment.csv and recoil from RecoilProfile.csv, read once per tool.</summary>
    public sealed class ToolLooks
    {
        private readonly Dictionary<string, ToolLook> _looks = new();
        private readonly IContentDatabase _content;

        public ToolLooks(IContentDatabase content)
        {
            _content = content;
        }

        public ToolLook Of(string toolId)
        {
            if (!_looks.TryGetValue(toolId, out var look))
            {
                _looks[toolId] = look = Read(toolId);
            }
            return look;
        }

        private ToolLook Read(string toolId)
        {
            var color = Color.white;
            if (_content.Equipment.TryGet(toolId, out var tool))
            {
                ColorUtility.TryParseHtmlString(tool.Color, out color);
            }
            foreach (var row in _content.Rows("RecoilProfile"))
            {
                if (row.Id == toolId)
                {
                    return new ToolLook(
                        color, row.Float("GunKick"), row.Float("GunTime"), row.Float("ShakePx"), row.Float("ShakeTime"));
                }
            }
            return new ToolLook(color, 0f, 0f, 0f, 0f);
        }
    }
}
