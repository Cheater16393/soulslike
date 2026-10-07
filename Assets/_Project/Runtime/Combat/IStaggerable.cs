namespace Souls.Combat
{
    /// <summary>Anything whose combat state can be interrupted by a parry or a poise break.</summary>
    public interface IStaggerable
    {
        void ApplyStagger(float duration);
    }
}
