using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.Dialogue
{
    // higher priority interrupts lower
    public enum DialoguePriority
    {
        Ambient = 0,
        Story = 1,
        Critical = 2
    }

    // one line of dialogue
    [Serializable]
    public class DialogueLine
    {
        public DialogueSpeaker speaker;
        [TextArea(2, 4)] public string text;
        public AudioClip voice;
        [Min(0f)] public float pauseBefore;
        [Min(0f)] public float holdOverride;
    }

    // a list of lines that play in order
    [CreateAssetMenu(menuName = "Stories End/Dialogue/Sequence", fileName = "Seq_")]
    public class DialogueSequence : ScriptableObject
    {
        [SerializeField] private DialoguePriority priority = DialoguePriority.Story;
        [SerializeField] private bool interruptible = true;
        [SerializeField] private List<DialogueLine> lines = new List<DialogueLine>();

        public DialoguePriority Priority { get { return priority; } }
        public bool Interruptible { get { return interruptible; } }
        public IReadOnlyList<DialogueLine> Lines { get { return lines; } }
        public bool IsEmpty { get { return lines == null || lines.Count == 0; } }
    }
}
