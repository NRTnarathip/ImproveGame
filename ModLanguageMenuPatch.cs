using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.GameData;
using StardewValley.Menus;

namespace ImproveGame;

[HarmonyPatch]
internal static class ModLanguageMenuPatch
{
    private const string EntryPrefix = "ModLanguage:";
    private const BindingFlags InstanceNonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
    private const int ScrollbarWidth = 24;

    private static readonly FieldInfo ScrollAreaField = typeof(LanguageSelectionMenu).GetField("scrollArea", InstanceNonPublic)!;
    private static readonly FieldInfo MainBoxField = typeof(LanguageSelectionMenu).GetField("mainBox", InstanceNonPublic)!;
    private static readonly FieldInfo NewScrollbarField = typeof(LanguageSelectionMenu).GetField("newScrollbar", InstanceNonPublic)!;
    private static readonly FieldInfo CurrentItemIndexField = typeof(LanguageSelectionMenu).GetField("currentItemIndex", InstanceNonPublic)!;
    private static readonly FieldInfo ButtonHeightField = typeof(LanguageSelectionMenu).GetField("buttonHeight", InstanceNonPublic)!;

    private static readonly Dictionary<ClickableComponent, Rectangle> HiddenBounds = new();
    private static readonly Dictionary<string, Texture2D?> ButtonTextureCache = new();

    private static List<ModLanguage> GetModLanguages()
    {
        try
        {
            return Game1.content.Load<List<ModLanguage>>("Data/AdditionalLanguages") ?? new List<ModLanguage>();
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to load Data/AdditionalLanguages: {ex.Message}");
            return new List<ModLanguage>();
        }
    }

    private static ModLanguage? FindModLanguage(string componentName)
    {
        if (!componentName.StartsWith(EntryPrefix, StringComparison.Ordinal))
            return null;

        string id = componentName.Substring(EntryPrefix.Length);
        return GetModLanguages().FirstOrDefault(language => language.Id == id);
    }

    private static void HighlightCurrentModLanguage(LanguageSelectionMenu menu)
    {
        var current = LocalizedContentManager.CurrentModLanguage;
        if (LocalizedContentManager.CurrentLanguageCode != LocalizedContentManager.LanguageCode.mod || current == null)
            return;

        string targetName = EntryPrefix + current.Id;
        for (int i = 0; i < menu.languages.Count; i++)
        {
            if (menu.languages[i].name == targetName)
            {
                CurrentItemIndexField.SetValue(menu, i);
                menu.highlightLanguage(i);
                break;
            }
        }
    }

    private static void SelectModLanguage(LanguageSelectionMenu menu, ModLanguage modLanguage)
    {
        Game1.playSound("select");
        ModEntry.Instance.SavePreferredModLanguage(modLanguage.Id);
        LocalizedContentManager.SetModLanguage(modLanguage);
        menu.exitThisMenu();
    }

    [HarmonyPatch(typeof(LanguageSelectionMenu), "SetupButtons")]
    [HarmonyPostfix]
    private static void Postfix_SetupButtons(LanguageSelectionMenu __instance)
    {
        var modLanguages = GetModLanguages();
        if (modLanguages.Count == 0)
            return;

        int oldIndex = (int)CurrentItemIndexField.GetValue(__instance)!;
        var buttonHeight = (int)ButtonHeightField.GetValue(__instance)!;
        var mainBox = (Rectangle)MainBoxField.GetValue(__instance)!;

        var modEntries = new List<ClickableComponent>();
        foreach (var modLanguage in modLanguages)
        {
            if (string.IsNullOrWhiteSpace(modLanguage.Id))
                continue;

            modEntries.Add(new ClickableComponent(
                Rectangle.Empty,
                EntryPrefix + modLanguage.Id,
                null));
        }

        if (modEntries.Count == 0)
            return;

        __instance.languages.InsertRange(0, modEntries);

        int total = __instance.languages.Count;
        int viewportWidth = Game1.uiViewport.Width;
        int viewportHeight = Game1.uiViewport.Height;
        int newHeight = Math.Min(viewportHeight, total * buttonHeight + 32);
        __instance.height = newHeight;

        int boxWidth = __instance.buttonWidth + 32;
        MobileScrollbox? scrollArea = null;
        MobileScrollbar? newScrollbar = null;
        if (total * buttonHeight >= viewportHeight - 32)
        {
            boxWidth += ScrollbarWidth;
            mainBox = new Rectangle((viewportWidth - boxWidth) / 2, (viewportHeight - newHeight) / 2, boxWidth, newHeight);
            newScrollbar = new MobileScrollbar(mainBox.X + __instance.buttonWidth, mainBox.Y + 16, ScrollbarWidth, newHeight - 36, 0, 32);
            int contentHeight = (int)(buttonHeight * (total - (newHeight - 32f) / buttonHeight));
            scrollArea = new MobileScrollbox(
                mainBox.X, mainBox.Y, __instance.buttonWidth, newHeight, contentHeight,
                new Rectangle(mainBox.X + 16, mainBox.Y + 16, __instance.buttonWidth, newHeight - 32),
                newScrollbar);
        }
        else
        {
            mainBox = new Rectangle((viewportWidth - boxWidth) / 2, (viewportHeight - newHeight) / 2, boxWidth, newHeight);
        }

        MainBoxField.SetValue(__instance, mainBox);
        ScrollAreaField.SetValue(__instance, scrollArea);
        NewScrollbarField.SetValue(__instance, newScrollbar);

        for (int i = 0; i < __instance.languages.Count; i++)
        {
            __instance.languages[i].bounds = new Rectangle(mainBox.X + 16, mainBox.Y + 16 + buttonHeight * i, __instance.buttonWidth, buttonHeight);
        }

        if (LocalizedContentManager.CurrentLanguageCode == LocalizedContentManager.LanguageCode.mod
            && LocalizedContentManager.CurrentModLanguage != null)
        {
            HighlightCurrentModLanguage(__instance);
        }
        else
        {
            int newIndex = oldIndex + modEntries.Count;
            if (newIndex >= __instance.languages.Count)
                newIndex = 0;
            CurrentItemIndexField.SetValue(__instance, newIndex);
            __instance.highlightLanguage(newIndex);
        }
    }

    [HarmonyPatch(typeof(LanguageSelectionMenu), "setCurrentItemIndex")]
    [HarmonyPostfix]
    private static void Postfix_SetCurrentItemIndex(LanguageSelectionMenu __instance)
    {
        HighlightCurrentModLanguage(__instance);
    }

    [HarmonyPatch(typeof(LanguageSelectionMenu), nameof(LanguageSelectionMenu.draw))]
    [HarmonyPrefix]
    private static void Prefix_Draw(LanguageSelectionMenu __instance)
    {
        HiddenBounds.Clear();
        foreach (var language in __instance.languages)
        {
            if (!language.name.StartsWith(EntryPrefix, StringComparison.Ordinal))
                continue;

            HiddenBounds[language] = language.bounds;
            language.bounds = new Rectangle(-10000, -10000, 1, 1);
        }
    }

    [HarmonyPatch(typeof(LanguageSelectionMenu), nameof(LanguageSelectionMenu.draw))]
    [HarmonyPostfix]
    private static void Postfix_Draw(LanguageSelectionMenu __instance, SpriteBatch b)
    {
        if (HiddenBounds.Count == 0)
            return;

        var scrollArea = ScrollAreaField.GetValue(__instance) as MobileScrollbox;
        bool scrollStarted = false;
        try
        {
            if (scrollArea != null)
            {
                scrollArea.setUpForScrollBoxDrawing(b);
                scrollStarted = true;
            }

            foreach (var language in __instance.languages)
            {
                if (!language.name.StartsWith(EntryPrefix, StringComparison.Ordinal))
                    continue;
                if (!HiddenBounds.TryGetValue(language, out var bounds))
                    continue;

                language.bounds = bounds;
                var modLanguage = FindModLanguage(language.name);
                if (modLanguage != null)
                    DrawModLanguageButton(b, language, modLanguage, bounds);
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to draw mod language buttons: {ex.Message}");
        }
        finally
        {
            if (scrollStarted && scrollArea != null)
                scrollArea.finishScrollBoxDrawing(b);

            foreach (var language in __instance.languages)
            {
                if (HiddenBounds.TryGetValue(language, out var bounds))
                    language.bounds = bounds;
            }
            HiddenBounds.Clear();
        }
    }

    private static void DrawModLanguageButton(SpriteBatch b, ClickableComponent component, ModLanguage modLanguage, Rectangle bounds)
    {
        bool hovered = component.label != null;
        var texture = GetButtonTexture(modLanguage.ButtonTexture);
        if (texture != null)
        {
            int frameHeight = texture.Height >= 78 ? 39 : texture.Height;
            int sourceY = hovered && texture.Height >= 78 ? 39 : 0;
            var source = new Rectangle(0, sourceY, Math.Min(174, texture.Width), frameHeight);
            b.Draw(texture, bounds, source, Color.White);
            return;
        }

        IClickableMenu.drawTextureBox(
            b, Game1.mouseCursors, new Rectangle(403, 373, 9, 9),
            bounds.X, bounds.Y, bounds.Width, bounds.Height,
            hovered ? new Color(255, 245, 200) : Color.White, 1f, false);

        string label = GetDisplayName(modLanguage.Id);
        var textSize = Game1.dialogueFont.MeasureString(label);
        float scale = Math.Min(1f, (bounds.Width - 32) / Math.Max(1f, textSize.X));
        var position = new Vector2(
            bounds.Center.X - textSize.X * scale / 2f,
            bounds.Center.Y - textSize.Y * scale / 2f);
        Utility.drawTextWithShadow(b, label, Game1.dialogueFont, position, Game1.textColor, scale);
    }

    private static string GetDisplayName(string id)
    {
        int separator = id.LastIndexOf('.');
        return separator >= 0 && separator < id.Length - 1 ? id.Substring(separator + 1) : id;
    }

    private static Texture2D? GetButtonTexture(string? assetName)
    {
        if (string.IsNullOrWhiteSpace(assetName))
            return null;

        if (ButtonTextureCache.TryGetValue(assetName, out var cached))
            return cached;

        Texture2D? texture = null;
        try
        {
            texture = Game1.content.Load<Texture2D>(assetName);
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to load language button texture '{assetName}': {ex.Message}");
        }

        ButtonTextureCache[assetName] = texture;
        return texture;
    }

    [HarmonyPatch(typeof(LanguageSelectionMenu), nameof(LanguageSelectionMenu.releaseLeftClick))]
    [HarmonyPrefix]
    private static bool Prefix_ReleaseLeftClick(LanguageSelectionMenu __instance, int x, int y)
    {
        var scrollArea = ScrollAreaField.GetValue(__instance) as MobileScrollbox;
        if (scrollArea != null && scrollArea.havePanelScrolled)
            return true;

        foreach (var language in __instance.languages)
        {
            if (!language.name.StartsWith(EntryPrefix, StringComparison.Ordinal))
                continue;
            if (!language.containsPoint(x, y))
                continue;

            var modLanguage = FindModLanguage(language.name);
            if (modLanguage == null)
                continue;

            SelectModLanguage(__instance, modLanguage);
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(LanguageSelectionMenu), nameof(LanguageSelectionMenu.releaseLeftClick))]
    [HarmonyPostfix]
    private static void Postfix_ReleaseLeftClick(LanguageSelectionMenu __instance)
    {
        if (LocalizedContentManager.CurrentLanguageCode != LocalizedContentManager.LanguageCode.mod)
            ModEntry.Instance.SavePreferredModLanguage(null);
    }

    [HarmonyPatch(typeof(LanguageSelectionMenu), nameof(LanguageSelectionMenu.receiveGamePadButton))]
    [HarmonyPrefix]
    private static bool Prefix_ReceiveGamePadButton(LanguageSelectionMenu __instance, Buttons b)
    {
        if (b != Buttons.A)
            return true;

        int index = (int)CurrentItemIndexField.GetValue(__instance)!;
        if (index < 0 || index >= __instance.languages.Count)
            return true;

        var language = __instance.languages[index];
        if (!language.name.StartsWith(EntryPrefix, StringComparison.Ordinal))
            return true;

        var modLanguage = FindModLanguage(language.name);
        if (modLanguage == null)
            return true;

        SelectModLanguage(__instance, modLanguage);
        return false;
    }

    [HarmonyPatch(typeof(LanguageSelectionMenu), nameof(LanguageSelectionMenu.receiveGamePadButton))]
    [HarmonyPostfix]
    private static void Postfix_ReceiveGamePadButton(LanguageSelectionMenu __instance, Buttons b)
    {
        if (b == Buttons.A && LocalizedContentManager.CurrentLanguageCode != LocalizedContentManager.LanguageCode.mod)
            ModEntry.Instance.SavePreferredModLanguage(null);
    }
}
