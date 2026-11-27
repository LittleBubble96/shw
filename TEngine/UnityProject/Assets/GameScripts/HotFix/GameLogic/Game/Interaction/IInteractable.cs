namespace GameLogic
{
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract(PlayerInteractor actor);
        bool TryInteract(PlayerInteractor actor);
    }
}
