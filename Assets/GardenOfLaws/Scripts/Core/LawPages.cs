// The three Book of Laws pages, shared by all levels. Found pages are saved in PlayerPrefs.
using UnityEngine;

namespace GardenOfLaws
{
    public static class LawPages
    {
        const string Key = "GardenOfLaws.law";
        public const int Count = 3;

        public static BookOfLaws.Page[] Load()
        {
            string blue = Palette.Tag(Palette.LawBlue), purple = Palette.Tag(Palette.LoopPurple),
                   green = Palette.Tag(Palette.LeafGreen), gold = Palette.Tag(Palette.PollenGold), dim = Palette.Tag(Palette.Dim);
            string V(string x) => "<color=" + blue + "><b>" + x + "</b></color>";
            string K(string x) => "<color=" + purple + "><b>" + x + "</b></color>";
            string F(string x) => "<color=" + green + "><b>" + x + "</b></color>";
            string C(string x) => "<color=" + dim + ">" + x + "</color>";
            string Gd(string x) => "<color=" + gold + "><b>" + x + "</b></color>";

            var pages = new[]
            {
                new BookOfLaws.Page
                {
                    lockedHint = "This page is still empty.\n\nFind the secret of the flowers to fill it in.",
                    title = "The Full-Turn Law",
                    subtitle = "A flower closes when all its turns add up to one full turn.",
                    body = "A full turn is " + Gd("360°") + ". Share it equally among " + V("n") + " petals and the flower always closes, for <b>any</b> n.\n\n" +
                           "You don't have to work out 72 or 45 yourself: write " + V("360 / n") + " and the computer does the sum every time.",
                    words = new[]
                    {
                        "variable", "a name that holds a number, like " + V("n"),
                        "loop", K("for") + " ... " + K("in range(n):") + " repeats the lines under it n times",
                        "expression", "a sum the computer works out for you, like " + V("360 / n")
                    },
                    python = "n = " + V("5") + "              " + C("# a variable") + "\n" +
                             K("for") + " i " + K("in") + " range(n):    " + C("# a loop: n times") + "\n" +
                             "    petal()\n" +
                             "    turn(" + V("360 / n") + ")    " + C("# an expression")
                },
                new BookOfLaws.Page
                {
                    lockedHint = "This page is still empty.\n\nBuild a snowflake that stays perfect for any number of arms.",
                    title = "The Loop-in-a-Loop Law",
                    subtitle = "A loop inside a loop turns one small shape into a big pattern.",
                    body = "The " + Gd("inner loop") + " draws one arm with 3 branches. The " + K("outer loop") +
                           " repeats that whole arm, and " + V("turn(360 / arms)") + " spreads the arms evenly.\n\n" +
                           "Your Full-Turn Law works here too: same idea, new name.",
                    words = new[]
                    {
                        "nested loop", "a loop inside another loop",
                        "outer loop", "the big repeat: once for every arm",
                        "inner loop", "the small repeat: the 3 branches of one arm"
                    },
                    python = K("for") + " arm " + K("in") + " range(arms):   " + C("# outer loop: every arm") + "\n" +
                             "    " + "<color=" + gold + ">" + K("for") + " b " + K("in") + " range(3):</color>   " + C("# inner loop: 3 branches") + "\n" +
                             "<color=" + gold + ">        forward(30)\n        branch(20)</color>\n" +
                             "    go_home()\n" +
                             "    turn(" + V("360 / arms") + ")"
                },
                new BookOfLaws.Page
                {
                    lockedHint = "This page is still empty.\n\nMake one seed that grows every flower on the labels.",
                    title = "The Seed Law",
                    subtitle = "Write a seed once. Plant it with any label.",
                    body = F("def") + " packs your flower code into a seed called " + F("flower") + ". " +
                           "Each label, like " + F("flower") + "(" + V("5") + ", " + V("30") + "), plants it with new numbers.\n\n" +
                           "One seed, a whole garden: that is why programmers write functions.",
                    words = new[]
                    {
                        "function", "a seed: lines with a name you can plant again and again",
                        "parameter", V("n") + " and " + V("size") + ": the blanks on the label",
                        "call", F("flower") + "(5, 30): plants the seed once"
                    },
                    python = F("def flower") + "(" + V("n") + ", " + V("size") + "):    " + C("# the seed") + "\n" +
                             "    " + K("for") + " i " + K("in") + " range(" + V("n") + "):\n" +
                             "        petal(" + V("size") + ")\n" +
                             "        turn(360 / " + V("n") + ")\n\n" +
                             F("flower") + "(" + V("5") + ", " + V("30") + ")          " + C("# plant it: a call")
                }
            };
            for (int i = 0; i < pages.Length; i++) pages[i].unlocked = PlayerPrefs.GetInt(Key + i, 0) == 1;
            return pages;
        }

        /// <summary>Code of an earlier level for the Toolbox, or null while its law is not found.</summary>
        public static string ToolboxCode(int level)
        {
            if (PlayerPrefs.GetInt(Key + (level - 1), 0) != 1) return null;
            if (level == 1) return "for i in range(n):\n    petal(size)\n    turn(360 / n)";
            return "for arm in range(arms):\n    for b in range(3):\n        forward(30)\n        branch(20)\n    go_home()\n    turn(360 / arms)";
        }

        public static void MarkFound(int i)
        {
            PlayerPrefs.SetInt(Key + i, 1);
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            for (int i = 0; i < Count; i++) PlayerPrefs.DeleteKey(Key + i);
            PlayerPrefs.Save();
        }
    }
}
