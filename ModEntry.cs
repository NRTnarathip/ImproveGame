using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData;

namespace ImproveGame;

public sealed partial class ModEntry : Mod
{
    public static ModEntry Instance { get; private set; } = null!;
    public Harmony harmony { get; private set; } = null!;
    public ModConfig Config { get; private set; } = new();
    public static bool IsModLoaded(string id) => Instance.Helper.ModRegistry.IsLoaded(id);

    public override void Entry(IModHelper helper)
    {
        //Initialize
        Instance = this;
        Logger.Init(this);
        Config = Helper.ReadConfig<ModConfig>();

        //ready
        harmony = new Harmony(Helper.ModRegistry.ModID);
        harmony.PatchAll();

        Helper.Events.Content.AssetReady += Content_AssetReady;
        Helper.Events.GameLoop.SaveLoaded += GameLoop_SaveLoaded;
    }

    private void Content_AssetReady(object? sender, StardewModdingAPI.Events.AssetReadyEventArgs e)
    {
        if (e.Name.Name.Equals("Data/AdditionalLanguages"))
            ApplySavedModLanguage();
    }

    private void ApplySavedModLanguage()
    {
        string? preferredId = Config.PreferredModLanguageId;
        if (string.IsNullOrWhiteSpace(preferredId))
            return;

        List<ModLanguage> modLanguages = Game1.content.Load<List<ModLanguage>>("Data/AdditionalLanguages");
        var targetModLanguage = modLanguages.FirstOrDefault(language => language.Id == preferredId);
        if (targetModLanguage == null)
            return;

        if (LocalizedContentManager.CurrentLanguageCode == LocalizedContentManager.LanguageCode.mod
            && LocalizedContentManager.CurrentModLanguage?.Id == targetModLanguage.Id)
            return;

        LocalizedContentManager.SetModLanguage(targetModLanguage);
    }

    public void SavePreferredModLanguage(string? modLanguageId)
    {
        string normalized = modLanguageId ?? "";
        if (Config.PreferredModLanguageId == normalized)
            return;

        Config.PreferredModLanguageId = normalized;
        Helper.WriteConfig(Config);
    }

    private void GameLoop_SaveLoaded(object? sender, StardewModdingAPI.Events.SaveLoadedEventArgs e)
    {
        // remove this event
        Helper.Events.GameLoop.SaveLoaded -= GameLoop_SaveLoaded;

        if (LocalizedContentManager.CurrentLanguageCode != LocalizedContentManager.LanguageCode.mod)
            return;

        // patch the HUD clock for any mod language that defines a time format
        // (e.g. Thai ELL.StardewValleyTHAI, Ukrainian Pereclaw.ukrainizacija, ...)
        var modLanguage = LocalizedContentManager.CurrentModLanguage;
        if (!string.IsNullOrWhiteSpace(modLanguage?.ClockTimeFormat)
            || !string.IsNullOrWhiteSpace(modLanguage?.TimeFormat))
            DayTimeMoneyBoxClockFormat.ApplyPatch(Instance.harmony);
    }
}
