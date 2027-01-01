using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Who can be chased or attacked: every flyer that still has Oxy.</summary>
    public sealed class FlyerTargets
    {
        private readonly IFlyers _flyers;

        public FlyerTargets(IFlyers flyers)
        {
            _flyers = flyers;
        }

        /// <summary>Nearest valid flyer, or null.</summary>
        public IFlyer Nearest(Vector2 position)
        {
            return NearestInside(position, null);
        }

        /// <summary>Nearest valid flyer inside an area, or null.</summary>
        public IFlyer NearestInside(Vector2 position, Rect? area)
        {
            IFlyer nearest = null;
            var best = float.PositiveInfinity;
            var all = _flyers.All;
            for (var i = 0; i < all.Count; i++)
            {
                var flyer = all[i];
                if (!CanTarget(flyer) || (area.HasValue && !IsInside(area.Value, flyer.Position)))
                {
                    continue;
                }
                var distance = (flyer.Position - position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = flyer;
                }
            }
            return nearest;
        }

        /// <summary>Still out here and breathing; false for null and for players who left.</summary>
        public bool IsValid(IFlyer flyer)
        {
            return flyer != null && CanTarget(flyer) && IsPresent(flyer);
        }

        private static bool CanTarget(IFlyer flyer)
        {
            return flyer.IsOutside && !flyer.IsSuffocating && flyer.Oxygen > 0f;
        }

        /// <summary>Counts flyers out of Oxy too: they still keep the boss fight going (E16).</summary>
        public bool IsAnyoneInside(Rect area)
        {
            var all = _flyers.All;
            for (var i = 0; i < all.Count; i++)
            {
                if ((!all[i].UsesHostOxygen || all[i].IsOutside) && IsInside(area, all[i].Position))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Any flyer at all within a distance, out of Oxy or not; true as well when there is none to measure from.</summary>
        public bool IsAnyoneNear(Vector2 position, float distance)
        {
            var all = _flyers.All;
            for (var i = 0; i < all.Count; i++)
            {
                if ((all[i].Position - position).sqrMagnitude < distance * distance)
                {
                    return true;
                }
            }
            return all.Count == 0;
        }

        public int Count => _flyers.All.Count;

        /// <summary>The player's flyer, or null.</summary>
        public IFlyer Of(PlayerId player)
        {
            return _flyers.TryGet(player, out var flyer) ? flyer : null;
        }

        private bool IsPresent(IFlyer flyer)
        {
            var all = _flyers.All;
            for (var i = 0; i < all.Count; i++)
            {
                if (ReferenceEquals(all[i], flyer))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsInside(Rect area, Vector2 position)
        {
            return position.x > area.xMin && position.x < area.xMax && position.y > area.yMin && position.y < area.yMax;
        }
    }
}
