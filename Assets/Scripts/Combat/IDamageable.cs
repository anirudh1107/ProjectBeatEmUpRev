namespace Combat
{
    /// <summary>Anything a <see cref="Hitbox"/> can hit.</summary>
    public interface IDamageable
    {
        /// <summary>Handles an incoming hit and reports how it was resolved.</summary>
        HitResult ReceiveHit(in HitInfo hit);
    }
}
