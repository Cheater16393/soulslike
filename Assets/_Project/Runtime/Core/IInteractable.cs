using Souls.Combat;

namespace Souls.Core
{
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract(CombatCharacter by);
        void Interact(CombatCharacter by);
    }
}
