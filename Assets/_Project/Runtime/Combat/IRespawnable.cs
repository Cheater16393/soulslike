namespace Souls.Combat
{
    /// <summary>An entity that reappears when a bonfire is rested at, unless it was permanently killed.</summary>
    public interface IRespawnable
    {
        string RespawnId { get; }
        bool IsAlive { get; }
        void Respawn();
    }
}
