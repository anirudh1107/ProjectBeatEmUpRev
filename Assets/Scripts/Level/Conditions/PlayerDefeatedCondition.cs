using Combat;
using UnityEngine;

namespace Level.Conditions
{
    /// <summary>Ends the run when the player's health reaches zero.</summary>
    public class PlayerDefeatedCondition : GameOverCondition
    {
        private const string PlayerTag = "Player";
        private const string Reason = "PlayerDefeated";

        [Tooltip("The player's health. Found on the object tagged Player if left empty.")]
        [SerializeField] private Health playerHealth;

        private void Awake()
        {
            if (playerHealth == null)
            {
                GameObject playerObject = GameObject.FindWithTag(PlayerTag);
                if (playerObject != null)
                {
                    playerHealth = playerObject.GetComponent<Health>();
                }
            }

            if (playerHealth == null)
            {
                Debug.LogError("PlayerDefeatedCondition couldn't find the player's Health.", this);
            }
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.Died += OnPlayerDied;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.Died -= OnPlayerDied;
            }
        }

        private void OnPlayerDied()
        {
            EndRun(Reason);
        }
    }
}
