namespace Enemies.Feedback
{
    /// <summary>What kind of attack an <see cref="AttackAlert"/> warns about. Each kind has its own color.</summary>
    public enum AlertKind
    {
        /// <summary>A high close-range attack (punch): crouching avoids it.</summary>
        Melee,

        /// <summary>A thrown or charging attack along the lane.</summary>
        Ranged,

        /// <summary>A low close-range attack (kick): it hits a crouch for extra damage, so guard or step away.</summary>
        Kick
    }
}
