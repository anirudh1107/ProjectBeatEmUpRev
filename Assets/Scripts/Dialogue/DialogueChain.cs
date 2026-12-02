using System.Collections.Generic;
using UnityEngine;

namespace Dialogue
{
    /// <summary>
    /// A conversation: dialogue lines shown one after another in the dialogue box. The player advances each line
    /// (South / K) or skips the whole chain (hold East / L).
    /// </summary>
    [CreateAssetMenu(fileName = "DialogueChain", menuName = "Dialogue/Dialogue Chain")]
    public class DialogueChain : ScriptableObject
    {
        [SerializeField] private DialogueLine[] lines = new DialogueLine[0];

        public IReadOnlyList<DialogueLine> Lines => lines;

        public int Count => lines.Length;
    }
}
