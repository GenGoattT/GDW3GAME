using UnityEngine;

namespace Project.Tutorial
{
    public class ObjectiveGoal : PlayerZone
    {
        [SerializeField] private GameObject beacon;
        [SerializeField] private bool hideBeaconWhenReached = true;

        private bool reached;

        protected override Color GizmoColor => new Color(0.4f, 1f, 0.5f);

        protected override void OnPlayerEntered()
        {
            if (reached) return;
            reached = true;

            ActionFeed.Raise(PlayerAction.Reach, this);
            if (beacon != null && hideBeaconWhenReached) beacon.SetActive(false);
        }
    }
}
