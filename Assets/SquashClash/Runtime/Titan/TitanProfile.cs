using SquashClash.Core.Rally;
using SquashClash.Core.Titan;
using SquashClash.Runtime.Menu;
using SquashClash.Runtime.Visual;
using UnityEngine;

namespace SquashClash.Runtime.Titan
{
    // The stored Titan (spec 2026-12-22-my-titan, section 5.1) and what the game dresses with it. A save from a newer build is never
    // written: every write here goes through Save.
    public static class TitanProfile
    {
        public const string Key = "sc.titan.v1", BrokenKey = "sc.titan.broken";
        // Only if the caller gives no usable name; the creator always offers one.
        private const string FallbackName = "Titan";

        // What InUse and State read, parsed once per stored text.
        private static string parsedText;
        private static TitanSave parsed;
        private static TitanSaveState parsedState;

        private static string Text => PlayerPrefs.GetString(Key, "");

        private static void Refresh()
        {
            string text = Text;
            if (text == parsedText) return;
            parsed = TitanSave.Parse(text, out parsedState);
            parsedText = text;
        }

        public static TitanSaveState State
        {
            get
            {
                Refresh();
                return parsedState;
            }
        }

        // A fresh copy to change and save; null without a readable one.
        public static TitanSave Load() => TitanSave.Parse(Text, out _);

        // The Titan being played with, or null. Shared between readers: change a Load() copy, not this.
        public static TitanSave InUse
        {
            get
            {
                Refresh();
                return parsed != null && parsed.Active ? parsed : null;
            }
        }

        public static bool CanWrite => State != TitanSaveState.Newer;

        public static bool Save(TitanSave save)
        {
            var state = State;
            if (state == TitanSaveState.Newer) return false;
            // Never lose unreadable text in silence.
            if (state == TitanSaveState.Broken) PlayerPrefs.SetString(BrokenKey, Text);
            PlayerPrefs.SetString(Key, save.Serialize());
            PlayerPrefs.Save();
            return true;
        }

        // Null when there is a Titan already (its progress is never replaced) or the save is a newer one.
        public static TitanSave Create(string name, TitanLook look)
        {
            if (State == TitanSaveState.Ready) return null;
            long wins = 0;
            foreach (AiLevel level in new[] { AiLevel.Easy, AiLevel.Medium, AiLevel.Hard }) wins += PersonalRecords.Wins(level);
            var save = new TitanSave
            {
                Name = TitanName.Clean(name, FallbackName), Active = true, Look = look ?? TitanLook.Default,
                Xp = TitanRewards.WelcomeXp(CareerProgress.Load().Won, (int)System.Math.Min(wins, int.MaxValue))
            };
            return Save(save) ? save : null;
        }

        public static void SetActive(bool active)
        {
            var save = Load();
            if (save == null || save.Active == active) return;
            save.Active = active;
            Save(save);
        }

        public static Color Shirt(string profileId)
        {
            var titan = InUse;
            return titan != null ? (Color)AthleteLook.Of(titan.Look).Kit.Shirt : PlayerPicker.Shirt(profileId);
        }
    }
}
