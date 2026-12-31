using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.UI.Screens;

namespace Novent.UI.Map
{
    /// <summary>
    /// Which marks the map may show: the way home, entrances, and what the crew found. Creatures are left out on
    /// purpose, and so are resources until someone has been near them.
    /// </summary>
    public static class MapSigns
    {
        private const string OpenPocket = "PocketOpen";
        private const string ClosedPocket = "PocketClosed";
        private const string LooseKind = "Loose";
        private const string ContainerKind = "Container";
        private const int MaxNumberedNooks = 10;

        public static void Collect(MapScene scene, MapMemory memory, UiText text, List<MapSignModel> into)
        {
            into.Clear();
            // First, so every other mark lies over them.
            foreach (var node in scene.Nodes)
            {
                if (!node.IsDone && node.Definition.Kind != LooseKind && memory.Knows(node))
                {
                    var sign = node.Definition.Kind == ContainerKind ? MapSign.Container : MapSign.Ore;
                    into.Add(new MapSignModel { Sign = sign, Position = node.Position });
                }
            }
            if (scene.ReturnArea.HasValue)
            {
                into.Add(new MapSignModel
                {
                    Sign = MapSign.Home, Sprite = "Map_Home", Position = scene.Spawn, Name = text.Get("ui.map.home")
                });
            }
            foreach (var portal in scene.Portals)
            {
                into.Add(new MapSignModel
                {
                    Sign = MapSign.Entrance,
                    Sprite = "Map_Entrance",
                    Position = portal.Area.center,
                    Name = text.Get(portal.ToSceneId == SceneIds.Belt ? "ui.map.exit" : "ui.map.entrance")
                });
            }
            AddPlaces(scene, memory, into);
            foreach (var cache in scene.Caches)
            {
                if (!cache.IsUsed && memory.Knows(cache))
                {
                    into.Add(new MapSignModel { Sign = MapSign.Cache, Sprite = "Map_OxygenCache", Position = cache.Position });
                }
            }
            foreach (var beacon in scene.Beacons)
            {
                if (beacon.IsKnown)
                {
                    into.Add(new MapSignModel
                    {
                        Sign = beacon.IsActive ? MapSign.BeaconOn : MapSign.BeaconOff,
                        Sprite = beacon.IsActive ? "Map_Beacon_On" : "Map_Beacon_Off",
                        Position = beacon.Position
                    });
                }
            }
        }

        private static void AddPlaces(MapScene scene, MapMemory memory, List<MapSignModel> into)
        {
            var nook = 0;
            foreach (var mark in scene.Marks)
            {
                var isNook = mark.Kind is OpenPocket or ClosedPocket;
                // Numbered by place, seen or not, so a nook keeps its number while others are found.
                nook += isNook ? 1 : 0;
                if ((!isNook && string.IsNullOrEmpty(mark.Name)) || !memory.Knows(mark))
                {
                    continue;
                }
                var isOpen = mark.Kind == OpenPocket;
                into.Add(new MapSignModel
                {
                    Sign = !isNook ? MapSign.Place : isOpen ? MapSign.NookOpen : MapSign.NookClosed,
                    Sprite = isNook && nook <= MaxNumberedNooks ? "Map_Nook_" + nook + (isOpen ? string.Empty : "_Row") : null,
                    Position = mark.Position,
                    Name = mark.Name,
                    // Region descriptions are paragraphs; on the map they would cover each other.
                    Note = isNook ? mark.Note : null
                });
            }
        }
    }
}
