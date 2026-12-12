using HamShared;

namespace HamGuide {
    // Test entry for the QA harness: call|HamGuide.Automation|Run|<step>. Window steps use this mod's book.
    public static class Automation {
        public static string Run(string step) {
            if (step == "test-list-start") {
                var blocks = HamMdParser.Parse("１２) first\n１３) second");
                return blocks.Count == 1 && blocks[0].Ordered && blocks[0].Level == 12 && blocks[0].Children.Count == 2
                    ? "ok list starts at 12" : "ERROR full-width list markers";
            }
            return HamGuideWindow.Automate(Plugin.Book, step);
        }
    }
}
