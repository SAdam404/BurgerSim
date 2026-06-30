using System;
using System.Collections.Generic;

namespace BurgerSim.Game.UI.Xml
{
    public static class KitchenSessionState
    {
        private static readonly List<string> SelectedBurgerNames = new List<string>();

        public static IReadOnlyList<string> Burgers => SelectedBurgerNames;

        public static string Difficulty { get; private set; } = "normal";

        public static void SetSelection(IEnumerable<string> burgers, string difficulty)
        {
            SelectedBurgerNames.Clear();

            if (burgers != null)
            {
                foreach (var burger in burgers)
                {
                    if (string.IsNullOrWhiteSpace(burger))
                        continue;

                    var normalizedBurger = burger.Trim();

                    if (SelectedBurgerNames.Exists(existing => string.Equals(existing, normalizedBurger, StringComparison.Ordinal)))
                        continue;

                    SelectedBurgerNames.Add(normalizedBurger);
                }
            }

            Difficulty = string.IsNullOrWhiteSpace(difficulty) ? "normal" : difficulty.Trim().ToLowerInvariant();
        }
    }
}
