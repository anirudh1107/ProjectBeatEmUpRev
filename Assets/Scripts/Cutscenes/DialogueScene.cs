using Dialogue;
using UI;
using UnityEngine;

namespace Cutscenes
{
    /// <summary>
    /// A conversation: shows a <see cref="DialogueChain"/> in the dialogue box and ends when the chain is finished
    /// or skipped. Actors stand idle meanwhile.
    /// </summary>
    public class DialogueScene : CutsceneScene
    {
        [SerializeField] private DialogueChain chain;

        [Tooltip("Whether holding East (L) can skip the whole chain.")]
        [SerializeField] private bool allowSkipChain = true;

        private DialogueBox box;

        public DialogueChain Chain => chain;

        public override void Play(CutsceneContext context)
        {
            IsFinished = false;
            box = context.Services.DialogueBox;
            if (box == null || chain == null)
            {
                Debug.LogWarning($"Dialogue scene '{name}' needs a dialogue chain and a dialogue box; skipping it.", this);
                IsFinished = true;
                return;
            }

            box.Finished += OnChainFinished;
            box.Play(chain, allowSkipChain);
        }

        public override void Stop()
        {
            if (box != null)
            {
                box.Finished -= OnChainFinished;
                box.SkipChain();
            }

            IsFinished = true;
        }

        private void OnChainFinished()
        {
            box.Finished -= OnChainFinished;
            IsFinished = true;
        }
    }
}
