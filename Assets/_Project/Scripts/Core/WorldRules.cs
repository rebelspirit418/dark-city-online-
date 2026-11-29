namespace DarkCity.Core
{
    /// <summary>Hard project rules from docs/REQUIREMENTS.md expressed as code.</summary>
    public static class WorldRules
    {
        // D1 always night
        public const bool AlwaysNight = true;
        public const float NightHour = 23.5f;
        public const float MaxMoonIntensity = 0.3f;

        // D6 character creation: text only, no voice-over
        public const bool NarrationVoiceOver = false;
        public const float TypewriterCharsPerSecond = 28f;

        // D9 possessed NPCs
        public const float PossessedNpcChance = 0.04f;
        public const float PossessionCheckInterval = 20f;

        // D8 shooting
        public const float DiveTimeScale = 0.3f;
    }
}
