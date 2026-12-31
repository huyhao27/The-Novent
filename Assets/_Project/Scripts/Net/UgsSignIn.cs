using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

namespace Novent.Net
{
    /// <summary>
    /// Unity Gaming Services start-up + anonymous sign-in, needed before Relay. Started when the game
    /// opens so hosting by code does not wait for it; every Relay call awaits the same task.
    /// </summary>
    public static class UgsSignIn
    {
        private static Task s_signIn;

        /// <summary>Starts sign-in in the background; failures surface on the first Relay call.</summary>
        public static void BeginAtStartup()
        {
            // Without a linked cloud project UGS logs an error on every Play; only Relay needs it,
            // so the error waits until someone actually hosts or joins by code.
            if (string.IsNullOrEmpty(Application.cloudProjectId))
            {
                return;
            }
            EnsureSignedInAsync().ContinueWith(
                task => Debug.LogWarning($"[Net] Online play unavailable: {task.Exception?.GetBaseException().Message}"),
                TaskContinuationOptions.OnlyOnFaulted);
        }

        public static Task EnsureSignedInAsync()
        {
            // A failed attempt (offline, project not linked) is retried on the next call.
            if (s_signIn == null || s_signIn.IsFaulted || s_signIn.IsCanceled)
            {
                s_signIn = SignInAsync();
            }
            return s_signIn;
        }

        private static async Task SignInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }

        // With domain reload disabled the cached task would survive into the next play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnEnterPlayMode()
        {
            s_signIn = null;
        }
    }
}
