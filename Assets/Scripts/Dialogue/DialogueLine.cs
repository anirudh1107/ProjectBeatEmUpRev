using System;
using UnityEngine;

namespace Dialogue
{
    /// <summary>One line of a <see cref="DialogueChain"/>: who says it and what they say.</summary>
    [Serializable]
    public class DialogueLine
    {
        [SerializeField] private DialogueSpeaker speaker;

        [TextArea(2, 5)]
        [SerializeField] private string text = "";

        [Tooltip("Typing speed for this line, in characters per second. 0 uses the dialogue box's default.")]
        [SerializeField, Min(0f)] private float charactersPerSecond;

        public DialogueSpeaker Speaker => speaker;

        public string Text => text;

        public float CharactersPerSecond => charactersPerSecond;
    }
}
