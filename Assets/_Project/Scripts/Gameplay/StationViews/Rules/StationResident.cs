using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Story;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Where a rescued person is right now, and what the walker bumps into there.</summary>
    public sealed class StationResident
    {
        private readonly MapSolid _postBlock;
        private readonly MapSolid _bunkBlock;

        /// <param name="blockRadius">Of the solid at their feet, u.</param>
        public StationResident(ResidentPlan plan, float blockRadius)
        {
            Plan = plan;
            // Invisible: a height of 0. Both are part of the station from the start and only switched.
            _postBlock = MapSolid.Circle(plan.Id + ":post", FurnitureKinds.Stool, plan.Post, blockRadius, 0f);
            _bunkBlock = MapSolid.Circle(plan.Id + ":bunk", FurnitureKinds.Stool, plan.Bunk, blockRadius, 0f);
            Stand(false, false);
        }

        public ResidentPlan Plan { get; }

        public MapSolid PostBlock => _postBlock;

        public MapSolid BunkBlock => _bunkBlock;

        /// <summary>False until the milestone brings them to the station.</summary>
        public bool IsHere { get; private set; }

        public bool IsAtPost { get; private set; }

        public string RoomId => IsAtPost ? Plan.RoomId : StationRooms.CryoPods;

        public Vector2 Position => IsAtPost ? Plan.Post : Plan.Bunk;

        public void Refresh(IStation station, IStory story)
        {
            Stand(story.HasReached(Plan.MilestoneId), station.IsWorking(Plan.RoomId));
        }

        public bool IsIn(string roomId)
        {
            return IsHere && RoomId == roomId;
        }

        private void Stand(bool isHere, bool isAtPost)
        {
            IsHere = isHere;
            IsAtPost = isHere && isAtPost;
            _postBlock.IsBlocking = IsAtPost;
            _bunkBlock.IsBlocking = isHere && !IsAtPost;
        }
    }
}
