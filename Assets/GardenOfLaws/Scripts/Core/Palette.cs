// Colours from the proposal. Each concept keeps one colour in all levels.
using UnityEngine;

namespace GardenOfLaws
{
    public static class Palette
    {
        public static readonly Color NightSoil  = Hex("#14161F"); // background
        public static readonly Color MossShadow = Hex("#1F2230"); // panels
        public static readonly Color Moonlight  = Hex("#ECEAF2"); // text
        public static readonly Color PetalRose  = Hex("#C2557A"); // drawings
        public static readonly Color PollenGold = Hex("#F2B33D"); // Lumi, rewards
        public static readonly Color LawBlue    = Hex("#5B8DEF"); // current line, actions, variables
        public static readonly Color LoopPurple = Hex("#9B7BEA"); // loops
        public static readonly Color LeafGreen  = Hex("#5FBF7F"); // success, functions
        public static readonly Color EmberRed   = Hex("#E5534B"); // gaps, errors

        // Helper shades (derived, not new concepts)
        public static readonly Color CodeBg     = Hex("#171925");
        public static readonly Color Bubble     = Hex("#2A2E42");
        public static readonly Color Dim        = Hex("#8A8799");
        public static readonly Color OwlBody    = Hex("#4A4466");

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out Color c);
            return c;
        }

        public static string Tag(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        public static Color A(Color c, float a) { c.a = a; return c; }
    }
}
