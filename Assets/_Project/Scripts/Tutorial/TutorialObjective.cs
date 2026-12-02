using System.Collections;
using System.Collections.Generic;
using Project.Combat;
using Project.Dialogue;
using Project.Enemies;
using UnityEngine;
using UnityEngine.Events;

namespace Project.Tutorial
{
    // one step of the tutorial
    // shows a prompt, counts actions or kills, then opens gates when its done
    public class TutorialObjective : PlayerZone
    {
        // when the step starts
        public enum BeginMode
        {
            OnZoneEnter,
            OnSceneStart,
            Manual
        }

        // when the objective shows up compared to the dialogue
        public enum PromptTiming
        {
            Immediately,
            WhenBriefingStarts,
            AfterBriefing
        }

        private enum Phase
        {
            Idle,
            Briefing,
            Active,
            Done
        }

        [Header("Objective")]
        public string title = "DASH";
        public string keyHint = "LSHIFT";
        public PlayerAction action = PlayerAction.Dash;
        [Min(1)] public int requiredCount = 1;
        public BeginMode beginOn = BeginMode.OnZoneEnter;
        public PromptTiming showPrompt = PromptTiming.WhenBriefingStarts;
        [Min(0f)] public float promptDelay = 0.3f;

        [Header("Kill Targets")]
        public List<BaseEnemy> killTargets = new List<BaseEnemy>();
        public bool holdTargetsUntilBegin;
        public bool wakeTargetsOnBegin;
        public bool beginWhenTargetHurt = true;

        [Header("Dialogue")]
        public DialogueSequence briefing;
        public DialogueSequence debrief;
        public bool dialogueOncePerSession = true;

        [Header("Result")]
        public TutorialGate[] gatesToOpen = new TutorialGate[0];
        public string setsFlagWhenDone;
        public UnityEvent onBegan;
        public UnityEvent onCompleted;

        private Phase phase = Phase.Idle;
        private int progress;
        private ObjectiveView.Row row;

        protected override Color GizmoColor => new Color(1f, 0.78f, 0.3f);

        public bool IsComplete => phase == Phase.Done;
        private bool TracksTargets => action == PlayerAction.Kill && killTargets.Count > 0;
        private int Target => TracksTargets ? killTargets.Count : requiredCount;

        // start right away if set to
        private void Start()
        {
            if (holdTargetsUntilBegin) SetTargetsDormant(true);
            if (beginWhenTargetHurt) WatchTargets(true);
            if (beginOn == BeginMode.OnSceneStart) Begin();
        }

        private void OnDisable()
        {
            ActionFeed.Raised -= OnAction;
        }

        private void OnDestroy()
        {
            WatchTargets(false);
        }

        // listen for the training targets getting hit
        private void WatchTargets(bool watch)
        {
            foreach (BaseEnemy enemy in killTargets)
            {
                if (enemy == null) continue;
                Health health = enemy.GetComponent<Health>();
                if (health == null) continue;

                health.Damaged -= OnTargetHurt;
                if (watch) health.Damaged += OnTargetHurt;
            }
        }

        private void OnTargetHurt(float amount, Vector3 point, Vector3 direction)
        {
            if (phase == Phase.Idle) Begin();
        }

        // start when the player walks in
        protected override void OnPlayerEntered()
        {
            //Debug.Log("player entered " + name);
            if (beginOn == BeginMode.OnZoneEnter) Begin();
        }

        // starts this step, plays the briefing dialogue
        public void Begin()
        {
            if (phase != Phase.Idle) return;

            phase = Phase.Briefing;
            ActionFeed.Raised += OnAction;
            if (wakeTargetsOnBegin) SetTargetsDormant(false);
            onBegan?.Invoke();

            if (showPrompt == PromptTiming.Immediately) ShowPrompt();
            System.Action onStarted = showPrompt == PromptTiming.WhenBriefingStarts ? ShowPromptSoon : (System.Action)null;
            PlayOnce(briefing, "briefing", onStarted, ShowPrompt);
        }

        private void ShowPromptSoon()
        {
            if (promptDelay <= 0f || !isActiveAndEnabled) ShowPrompt();
            else StartCoroutine(ShowPromptAfter(promptDelay));
        }

        private IEnumerator ShowPromptAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            ShowPrompt();
        }

        // skip the step
        public void ForceComplete()
        {
            if (phase == Phase.Idle) Begin();
            if (phase != Phase.Done) Finish();
        }

        // add the objective to the HUD
        private void ShowPrompt()
        {
            if (phase != Phase.Briefing) return;

            phase = Phase.Active;
            row = ObjectiveView.Resolve().Add(title, keyHint, Target);
            Recount();
        }

        // count the action if its the one we want
        private void OnAction(PlayerAction raised, Object source)
        {
            if (raised != action || phase == Phase.Done || phase == Phase.Idle) return;

            if (TracksTargets)
            {
                if (source is BaseEnemy enemy && !killTargets.Contains(enemy)) return;
            }
            else
            {
                progress++;
            }

            Recount();
        }

        private void Recount()
        {
            if (TracksTargets) progress = CountDeadTargets();

            // done before the briefing even showed the prompt, show it so it can tick off
            if (phase == Phase.Briefing && progress >= Target)
            {
                ShowPrompt();
                return;
            }

            if (row != null) ObjectiveView.Resolve().SetProgress(row, progress);
            if (phase == Phase.Active && progress >= Target) Finish();
        }

        // step is done, open the gates and play the done dialogue
        private void Finish()
        {
            //Debug.Log("finished " + name);
            phase = Phase.Done;
            ActionFeed.Raised -= OnAction;

            if (row != null) ObjectiveView.Resolve().Complete(row);
            foreach (TutorialGate gate in gatesToOpen)
            {
                if (gate != null) gate.Open();
            }

            DialogueMemory.SetFlag(setsFlagWhenDone);

            // player beat the step while we were still talking, cut it and go straight to the next one
            if (briefing != null && DialogueDirector.Instance != null && DialogueDirector.Instance.Cancel(briefing))
            {
                RaiseCompleted();
                return;
            }

            PlayOnce(debrief, "debrief", null, RaiseCompleted);
        }

        private void RaiseCompleted()
        {
            onCompleted?.Invoke();
        }

        // how many targets are dead
        private int CountDeadTargets()
        {
            int dead = 0;
            foreach (BaseEnemy enemy in killTargets)
            {
                if (enemy == null || enemy.IsEnemyDead) dead++;
            }
            return dead;
        }

        // keep the targets frozen until the step starts
        private void SetTargetsDormant(bool dormant)
        {
            foreach (BaseEnemy enemy in killTargets)
            {
                if (enemy != null && !enemy.IsEnemyDead) enemy.SetDormant(dormant);
            }
        }

        // plays a dialogue part only once
        private void PlayOnce(DialogueSequence sequence, string part, System.Action onStarted, System.Action onDone)
        {
            string key = gameObject.scene.name + "/" + name + "/" + part;

            if (sequence == null || (dialogueOncePerSession && DialogueMemory.HasHeard(key)))
            {
                onStarted?.Invoke();
                onDone?.Invoke();
                return;
            }

            DialogueMemory.MarkHeard(key);
            DialogueDirector.Resolve().Play(sequence, onDone, onStarted);
        }
    }
}
