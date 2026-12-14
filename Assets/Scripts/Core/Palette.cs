using UnityEngine;

namespace SlotMachine.Core
{
    /// <summary>
    /// Single source of color truth matching the Retro Arcade Jackpot art direction:
    /// deep indigo-violet backdrop, steel cabinet trim, warm gold highlights, and crisp white text.
    /// </summary>
    public static class Palette
    {
        public static readonly Color BackdropDeep = Hex("#0C0924");
        public static readonly Color PanelIndigo = Hex("#1D1746");
        public static readonly Color PanelDark = Hex("#100D28");
        public static readonly Color CabinetSteel = Hex("#8C9AB8");
        public static readonly Color AccentGold = Hex("#F7B529");
        public static readonly Color AccentOrange = Hex("#E86E1B");
        public static readonly Color WinEmerald = Hex("#2CE88A");
        public static readonly Color JackpotCrimson = Hex("#F03E2F");
        public static readonly Color BonusCyan = Hex("#38D6FF");
        public static readonly Color TextPrimary = Hex("#F8F9FA");
        public static readonly Color TextMuted = Hex("#B2BAD3");
        public static readonly Color DisabledSlate = Hex("#636B82");

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.magenta;
        }
    }
}
