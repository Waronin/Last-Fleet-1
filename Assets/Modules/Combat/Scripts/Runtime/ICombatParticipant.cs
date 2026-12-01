namespace LastFleet.Combat
{
    /// <summary>
    /// A ship component from another module that needs the combat service, e.g. a bomber's torpedo
    /// launcher. <see cref="CombatService"/> hands itself over when the ship joins a side.
    /// </summary>
    public interface ICombatParticipant
    {
        void Initialize(CombatService combat);
    }
}
