using UnityEngine;

namespace Dialogue
{
    /// <summary>A character who speaks in dialogues: the name and portrait shown at the top left of the dialogue box.</summary>
    [CreateAssetMenu(fileName = "DialogueSpeaker", menuName = "Dialogue/Speaker")]
    public class DialogueSpeaker : ScriptableObject
    {
        [Tooltip("Name shown above the dialogue text.")]
        [SerializeField] private string displayName = "SPEAKER";

        [Tooltip("Icon shown next to the name. A placeholder color is shown if empty.")]
        [SerializeField] private Sprite portrait;

        [Tooltip("Color of the name label.")]
        [SerializeField] private Color nameColor = new Color(1f, 0.85f, 0.3f);

        public string DisplayName => displayName;

        public Sprite Portrait => portrait;

        public Color NameColor => nameColor;
    }
}
