using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ImproveGame;

public static class DayTimeMoneyBoxClockFormat
{
    public static bool IsApplyPatch { get; private set; } = false;
    public static void ApplyPatch(Harmony harmony)
    {
        if (IsApplyPatch)
            return;

        IsApplyPatch = true;

        var dayTimeMoneyBoxDrawMethod = typeof(DayTimeMoneyBox).GetMethod("draw", [typeof(SpriteBatch)]);
        if (dayTimeMoneyBoxDrawMethod == null)
        {
            Logger.Error("Could not find DayTimeMoneyBox.draw(SpriteBatch); HUD clock format patch was not applied.");
            return;
        }

        harmony.Patch(
            original: dayTimeMoneyBoxDrawMethod,
            prefix: new HarmonyMethod(typeof(DayTimeMoneyBoxClockFormat).GetMethod(nameof(PrefixSpriteBatchDraw))),
            postfix: new HarmonyMethod(typeof(DayTimeMoneyBoxClockFormat).GetMethod(nameof(PostfixSpriteBatchDraw))));

        Type[] paramTypes =
        [
            typeof(SpriteBatch), typeof(string), typeof(SpriteFont),
            typeof(Vector2), typeof(Color), typeof(float), typeof(float),
            typeof(int), typeof(int), typeof(float), typeof(int)
        ];
        var drawTextWithShadowMethod = typeof(Utility).GetMethod(nameof(Utility.drawTextWithShadow), paramTypes);
        if (drawTextWithShadowMethod == null)
        {
            Logger.Error("Could not find Utility.drawTextWithShadow signature; HUD clock format patch was not applied.");
            return;
        }

        harmony.Patch(
            original: drawTextWithShadowMethod,
            prefix: new HarmonyMethod(typeof(DayTimeMoneyBoxClockFormat).GetMethod(nameof(PrefixDrawTextWithShadow))));
    }

    public static int CallStack_drawTextWithShadow_Count = 0;
    private static bool _isDrawingDayTimeMoneyBox;

    public static void PrefixSpriteBatchDraw(SpriteBatch b)
    {
        _isDrawingDayTimeMoneyBox = true;
        CallStack_drawTextWithShadow_Count = 0;
    }

    public static void PostfixSpriteBatchDraw()
    {
        _isDrawingDayTimeMoneyBox = false;
        CallStack_drawTextWithShadow_Count = 0;
    }

    public static void PrefixDrawTextWithShadow(SpriteBatch b, ref string text, SpriteFont font, Vector2 position, Color color, float scale = 1f, float layerDepth = -1f,
        int horizontalShadowOffset = -1, int verticalShadowOffset = -1, float shadowIntensity = 1f, int numShadows = 3)
    {
        if (!_isDrawingDayTimeMoneyBox)
            return;

        CallStack_drawTextWithShadow_Count++;

        //public override void draw(SpriteBatch b)
        //line:297: Utility.drawTextWithShadow(b, dateText,
        if (CallStack_drawTextWithShadow_Count != 2)
            return;

        // the HUD clock should use ClockTimeFormat (like desktop DayTimeMoneyBox does),
        // falling back to TimeFormat if the language pack doesn't define it
        var modLanguage = LocalizedContentManager.CurrentModLanguage;
        if (modLanguage == null)
            return;

        var format = !string.IsNullOrWhiteSpace(modLanguage.ClockTimeFormat)
            ? modLanguage.ClockTimeFormat
            : modLanguage.TimeFormat;
        if (string.IsNullOrWhiteSpace(format))
            return;

        text = LocalizedContentManager.FormatTimeString(Game1.timeOfDay, format).ToString();
    }

}
