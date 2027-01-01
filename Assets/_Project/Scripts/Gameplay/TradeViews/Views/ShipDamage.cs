using System.Collections.Generic;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>
    /// A docked ship wears the colours of its trade and the damage the ordered product repairs
    /// (web 164, render/tau-hang.mjs, GD-183).
    /// </summary>
    public static partial class ShipDamage
    {
        public readonly struct Cell
        {
            public Cell(int x, int y, int width, int height, int shiftX, int shiftY)
            {
                Area = new Rect(x, y, width, height);
                Shift = new Vector2(shiftX, shiftY);
            }

            public Rect Area { get; }

            public Vector2 Shift { get; }
        }

        /// <summary>What to draw behind the ship, in place of it and over it; null = nothing there.</summary>
        public readonly struct Look
        {
            public Look(string behind, string body, string front)
            {
                Behind = behind;
                Body = body;
                Front = front;
            }

            public string Behind { get; }

            public string Body { get; }

            public string Front { get; }
        }

        public static bool TryGetCell(string name, out Cell cell)
        {
            return s_cells.TryGetValue(name, out cell);
        }

        /// <summary>Where a cell lies in the texture that holds the sheet.</summary>
        public static Rect UvOf(Rect area, Vector2 textureSize, in Cell cell)
        {
            var part = cell.Area;
            return new Rect((area.x + area.width * part.x / SheetWidth) / textureSize.x,
                (area.y + area.height * (1f - (part.y + part.height) / SheetHeight)) / textureSize.y,
                area.width * part.width / SheetWidth / textureSize.x, area.height * part.height / SheetHeight / textureSize.y);
        }

        public static string FaultOf(string productId)
        {
            return productId switch
            {
                "CGO-101" => "va",
                "CGO-115" => "cap",
                "CGO-116" => "day",
                "CGO-161" => "loc",
                "CGO-162" => "nhiet",
                "CGO-163" => "te",
                "CGO-164" => "pin",
                _ => null
            };
        }

        /// <param name="isBlinkedOff">The short dark moment of the sparks.</param>
        /// <param name="sinceRepaired">Seconds since the product was delivered.</param>
        public static Look Of(string typeId, string professionId, string productId, bool isRepaired, bool isBlinkedOff,
            float sinceRepaired)
        {
            var fault = FaultOf(productId);
            // The streak on the window and the halo of the lamp only flash for half a second.
            var isOff = isRepaired ? (fault == "loc" || fault == "pin") && sinceRepaired > 0.5f : isBlinkedOff && fault == "day";
            var name = fault == null || isOff ? null : typeId + "-" + fault + (isRepaired ? "-lanh" : "-hong");
            if (name != null && !s_cells.ContainsKey(name))
            {
                name = null;
            }
            var body = professionId != null && s_cells.ContainsKey(professionId) ? professionId : null;
            // Only the cables trail behind the hull.
            var isBehind = fault == "cap";
            return new Look(isBehind ? name : null, body, isBehind ? null : name);
        }

        /// <summary>Lean in degrees, counter-clockwise, and a jolt to the right in u.</summary>
        public static (float Tilt, float Jolt) PoseOf(string productId, bool isRepaired, ShipState state, float time, bool isCalm)
        {
            if (isRepaired)
            {
                return (0f, 0f);
            }
            var fault = FaultOf(productId);
            var lean = (fault == "day" ? 0.14f : 0f) + (state == ShipState.Undocking ? 0.25f : 0f);
            var jolt = fault == "te" && !isCalm && time % 0.7f < 0.1f ? 0.07f : 0f;
            return (-lean * Mathf.Rad2Deg, jolt);
        }
    }
}
