namespace Combat
{
    /// <summary>What happened when a hit reached a target.</summary>
    public enum HitResult
    {
        /// <summary>The hit landed and dealt full damage.</summary>
        Hit,

        /// <summary>The target guarded and took reduced damage.</summary>
        Blocked,

        /// <summary>The target guarded with perfect timing and took no damage.</summary>
        PerfectBlocked,

        /// <summary>The target was dodging and took no damage.</summary>
        Dodged,

        /// <summary>The target can't be hit right now (e.g. knocked down).</summary>
        Ignored
    }
}
