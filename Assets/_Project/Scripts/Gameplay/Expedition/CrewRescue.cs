using System;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Expedition
{
    internal sealed class CrewRescue
    {
        public string Profile;
        public PlayerId? Recipient;
        public double SuffocationSeconds;
        public double ProtectionSeconds;
        public bool HasReceivedOxygen;
        public bool HasGivenOxygen;
        public bool StartedThisStep;
        public bool HasLostConnection;
        public double? ReconnectBy;
        public CrewOxygen Snapshot;

        public static bool CanShare(IFlyer donor, IFlyer recipient, RescueSettings settings)
        {
            return donor.Owner != recipient.Owner && donor.IsOutside && recipient.IsOutside
                && !donor.IsSuffocating && donor.Oxygen > settings.DonorMinimum
                && (recipient.IsSuffocating || recipient.Oxygen > 0f)
                && recipient.Oxygen < recipient.MaxOxygen
                && (donor.RequestPosition - recipient.RequestPosition).sqrMagnitude <= settings.ShareRange * settings.ShareRange;
        }

        public static double Transfer(double oxygen, double space, double seconds, RescueSettings settings)
        {
            return Math.Max(0d, Math.Min(oxygen - settings.DonorMinimum,
                Math.Min(space, settings.TransferRate * seconds)));
        }

        public void ReadTank(IFlyer flyer, string sceneId)
        {
            Snapshot = new CrewOxygen(flyer.Oxygen, flyer.BottleRestoreLeft,
                Mathf.Max(0f, (float)SuffocationSeconds), Mathf.Max(0f, (float)ProtectionSeconds),
                sceneId, flyer.RequestPosition, HasGivenOxygen);
        }
    }
}
