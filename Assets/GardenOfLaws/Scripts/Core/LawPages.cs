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
            string blue = Palette.Tag(Palette.LawBlue);
            var pages = new[]
            {
                new BookOfLaws.Page
                {
                    lockedHint = "This page is still empty.\n\nFind the secret of the flowers to fill it in.",
                    title = "The Full-Turn Law",
                    body = "A full turn is 360°.\n\nShare it equally among n petals and the flower always closes, for any n.\n\n" +
                           "<color=" + blue + ">n</color> is a <b>variable</b>: a name that holds a number. " +
                           "When n changes, the turn changes with it.",
                    python = "turn(360 / n)"
                },
                new BookOfLaws.Page
                {
                    lockedHint = "This page is still empty.\n\nBuild a snowflake that stays perfect for any number of arms.",
                    title = "The Loop-in-a-Loop Law",
                    body = "One arm repeats its branches. Then the whole arm repeats around the centre.\n\n" +
                           "A loop inside another loop is a <b>nested loop</b>. The inner loop builds one arm; the outer loop turns it into a snowflake.",
                    python = "<size=22>for arm in range(arms):\n    for b in range(3):</size>"
                },
                new BookOfLaws.Page
                {
                    lockedHint = "This page is still empty.\n\nGrow every flower in the order book with one recipe.",
                    title = "The Flower Tool",
                    body = "You gave your flower recipe a name. Now one line grows any flower.\n\n" +
                           "<b>def</b> makes a <b>function</b>: a recipe with a name. <color=" + blue + ">n</color> and <color=" + blue +
                           ">size</color> are its <b>parameters</b>: the numbers you give it each time.",
                    python = "def flower(n, size):"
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
