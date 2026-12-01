using System;
using ModeSwitch;

internal static class VerifyRelease {
    private static int _checks;
    private static void Check(bool ok, string message) {
        _checks++;
        if (!ok) throw new Exception("FAILED: " + message);
        Console.WriteLine("PASS: " + message);
    }
    private static void Main() {
        AppConfig cfg = new AppConfig();
        ConfigStore.EnsureDefaults(cfg);
        Check(cfg.activeProfile == ProfileNames.Everyday, "Everyday is default");
        Check(cfg.profiles.Count >= 4, "all four profiles configured");
        Check(cfg.profiles[ProfileNames.Everyday].dc.powerMode == PowerPreferenceNames.BatterySaver,
            "Everyday uses battery saver on DC");
        Check(cfg.profiles[ProfileNames.Everyday].dc.sleepAfterMinutes == 15,
            "Everyday battery sleep defaults to 15 minutes");
        Check(cfg.profiles[ProfileNames.Gaming].ac.sleepAfterMinutes == 0 &&
              cfg.profiles[ProfileNames.Gaming].dc.sleepAfterMinutes == 0,
            "Gaming disables inactivity sleep by default");
        Check(cfg.profiles[ProfileNames.Development].ac.sleepAfterMinutes == 30 &&
              cfg.profiles[ProfileNames.Development].dc.sleepAfterMinutes == 30,
            "Development sleeps after 30 minutes by default");
        Check(cfg.profiles[ProfileNames.Everyday].dc.sleepAfterSeconds == 0,
            "Experimental 15-second sleep is off by default");
        cfg.profiles[ProfileNames.Gaming].ac.sleepAfterMinutes = null;
        ConfigStore.EnsureDefaults(cfg);
        Check(cfg.profiles[ProfileNames.Gaming].ac.sleepAfterMinutes == null,
            "Explicit keep-current sleep preference is preserved after migration");
        Check(PowerPreferenceNames.Normalize("Best Power Efficiency") == PowerPreferenceNames.BatterySaver,
            "legacy power preference normalization");
        Check(ProfileNames.Normalize("gaming") == ProfileNames.Gaming,
            "case-insensitive profile normalization");
        Check(!MemoryCleaner.Clean(MemoryCleanupAreas.None).Success,
            "memory cleanup rejects empty selection without modifying system state");
        Console.WriteLine("PASS: " + _checks + " non-destructive smoke checks");
    }
}
