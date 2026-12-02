using System;
using UnityEngine;

namespace Project.Tutorial
{
    // things the player can do that the tutorial checks for
    public enum PlayerAction
    {
        Jump,
        Dash,
        Slide,
        WallJump,
        Fire,
        AltFire,
        SwapWeapon,
        Kill,
        Reach,
        ViewWeapon
    }

    // scripts raise actions here and the tutorial listens
    public static class ActionFeed
    {
        public static event Action<PlayerAction, UnityEngine.Object> Raised;

        public static void Raise(PlayerAction action, UnityEngine.Object source = null)
        {
            if (Raised != null) Raised.Invoke(action, source);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Raised = null;
        }
    }
}
