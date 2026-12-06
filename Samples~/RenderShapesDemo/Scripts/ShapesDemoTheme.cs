using UnityEngine;
namespace MUD.Modules.SelectionBox.Samples.RenderShapes {
    internal static class ShapesDemoTheme {
        public static readonly Color Background = Hex("#FCFCFD");
        public static readonly Color PanelBackground = Hex("#F9F9FB");
        public static readonly Color PanelSubtle = Hex("#F1F3F5");
        public static readonly Color BorderSubtle = Hex("#ECEEF0");
        public static readonly Color Border = Hex("#DFE3E6");
        public static readonly Color Text = Hex("#11181C");
        public static readonly Color TextMuted = Hex("#687076");
        public static readonly Color Accent = Hex("#46A758");
        public static readonly Color AccentText = Hex("#2A7E3B");
        private static Color Hex(string hex){ if(ColorUtility.TryParseHtmlString(hex,out var c)) return c; return Color.magenta; }
    }
}