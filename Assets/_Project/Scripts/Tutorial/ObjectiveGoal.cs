using UnityEngine;

namespace Project.Tutorial
{
    // a "go here" objective, done when the player walks in
    public class ObjectiveGoal : PlayerZone
    {
        public GameObject beacon;
        public bool hideBeaconWhenReached = true;

        private bool reached;

        protected override Color GizmoColor { get { return new Color(0.4f, 1f, 0.5f); } }

        protected override void OnPlayerEntered()
        {
            if (reached) return;
            reached = true;

            ActionFeed.Raise(PlayerAction.Reach, this);
            if (beacon != null && hideBeaconWhenReached) beacon.SetActive(false);
        }
    }
}
