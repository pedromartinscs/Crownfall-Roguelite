namespace Crownfall
{
    public static class PlayerCombatTuning
    {
        public const float DashStaminaCost = 18f;
        public const float DashDuration = 0.19f;
        public const float DashInvulnerabilitySeconds = 0.22f;

        public static bool IsDashInvulnerable(float dashStartedAt, float currentTime)
        {
            float elapsed = currentTime - dashStartedAt;
            return elapsed >= 0f && elapsed < DashInvulnerabilitySeconds - 0.00001f;
        }
    }
}
