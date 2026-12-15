/// <summary>Who may shoot whom during an active Hunt match.</summary>
public static class HuntCombat
{
    public static bool InMatch => HuntMatch.Instance != null && HuntMatch.Instance.MatchLive;

    public static bool IsFreeForAll => InMatch && HuntMatch.Instance.Mode == HuntMode.Solo;

    public static bool AreEnemies(IBotTarget a, IBotTarget b)
    {
        if (a == null || b == null || a.IsDead || b.IsDead)
            return false;
        if (!InMatch)
            return CombatTeams.AreEnemies(a.Team, b.Team);

        if (HuntMatch.Instance.Mode == HuntMode.Solo)
            return a.HuntSlot >= 0 && b.HuntSlot >= 0 && a.HuntSlot != b.HuntSlot;

        return CombatTeams.AreEnemies(a.Team, b.Team);
    }

    public static bool CanDamage(IBotTarget attacker, IBotTarget victim)
    {
        if (attacker == null || victim == null)
            return false;
        if (!InMatch)
            return CombatTeams.CanDamage(attacker.Team, victim.Team);
        return AreEnemies(attacker, victim);
    }

    public static IBotTarget ResolveAttacker(int sourceId)
    {
        if (BotController.TryGetBot(sourceId, out BotController bot))
            return bot;

        PlayerHealth local = PlayerHealth.Local;
        if (local == null)
            return null;

        if (local.gameObject.GetHashCode() == sourceId)
            return local;

        // Legacy / stray shots: weapon prefabs used to stamp their own GO hash.
        WeaponController[] weapons = local.GetComponentsInChildren<WeaponController>(true);
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null && weapons[i].gameObject.GetHashCode() == sourceId)
                return local;
        }

        return null;
    }
}
