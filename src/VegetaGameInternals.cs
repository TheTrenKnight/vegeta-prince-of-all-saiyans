// VegetaGameInternals: every private or protected part of the game the mod reaches by its name, in one place.
// Public game members are named directly in the code (a game update that renames them fails the build); these cannot be, so before
// this step each was looked up by text in its own file and a game update that renamed one made that feature stop without a word. Now
// each is looked up once here, and Check() (called at mod start) writes one log line per missing member, saying what stops working:
// [Vegeta] game update check: NEventLayout._portrait not found - Vegeta's event pictures keep the game's own size or, when all are
// there: [Vegeta] game update check: all 17 game internals found.
// Reading a missing field gives the type's default and writing one does nothing, as the old Traverse calls did.
// Other mods' members (the Frieza mod, VegetaFriezaChain) stay there: that mod is optional and its absence is normal.
using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Saves;

namespace VegetaMod.VegetaCode.Patches
{
    public static class VegetaGameInternals
    {
        // private fields
        public static readonly FieldInfo EnergyCounterPlayer = AccessTools.Field(typeof(NEnergyCounter), "_player");
        public static readonly FieldInfo StarCounterPlayer = AccessTools.Field(typeof(NStarCounter), "_player");
        public static readonly FieldInfo StarCounterHoverTip = AccessTools.Field(typeof(NStarCounter), "_hoverTip");
        public static readonly FieldInfo MerchantRoomPlayers = AccessTools.Field(typeof(NMerchantRoom), "_players");
        public static readonly FieldInfo FakeMerchantPlayers = AccessTools.Field(typeof(NFakeMerchant), "_players");
        public static readonly FieldInfo FakeMerchantCharacters = AccessTools.Field(typeof(NFakeMerchant), "_characterContainer");
        public static readonly FieldInfo ActRooms = AccessTools.Field(typeof(ActModel), "_rooms");
        public static readonly FieldInfo ArchitectDialogue = AccessTools.Field(typeof(TheArchitect), "_dialogue");
        public static readonly FieldInfo EventLayoutPortrait = AccessTools.Field(typeof(NEventLayout), "_portrait");
        public static readonly FieldInfo HealthBarCreature = AccessTools.Field(typeof(NHealthBar), "_creature");
        public static readonly FieldInfo RelicFlashTarget = AccessTools.Field(typeof(NRelicFlashVfx), "_target");
        public static readonly FieldInfo RelicFlashRelic = AccessTools.Field(typeof(NRelicFlashVfx), "_relic");
        public static readonly FieldInfo OverlayStackOverlays = AccessTools.Field(typeof(NOverlayStack), "_overlays");
        public static readonly FieldInfo MegaLabelLastSetSize = AccessTools.Field(typeof(MegaLabel), "_lastSetSize");

        // protected / private methods and accessors
        public static readonly MethodInfo PowerDisplayAmountChanged = typeof(PowerModel).GetMethod("InvokeDisplayAmountChanged", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[0], null);
        public static readonly MethodInfo PowerFlash = typeof(PowerModel).GetMethod("Flash", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[0], null);
        public static readonly MethodInfo AttackDamagePropsSetter = Setter(typeof(AttackCommand).GetProperty("DamageProps"));
        public static readonly PropertyInfo CombatHistoryRound = typeof(CombatHistoryEntry).GetProperty("RoundNumber", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        public static readonly PropertyInfo RunManagerState = typeof(MegaCrit.Sts2.Core.Runs.RunManager).GetProperty("State", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        public static MegaCrit.Sts2.Core.Runs.IRunState RunOf(MegaCrit.Sts2.Core.Runs.RunManager run)
        {
            if (RunManagerState == null || run == null) { return null; }
            return RunManagerState.GetValue(run) as MegaCrit.Sts2.Core.Runs.IRunState;
        }

        // an internal game class: CardKeywordExtensions.GetCardText(CardKeyword)
        public static readonly MethodInfo KeywordCardText = KeywordText();

        // runs won, as the Architect counts them.
        public static readonly PropertyInfo ProgressWins = typeof(ProgressState).GetProperty("Wins", BindingFlags.Instance | BindingFlags.Public);
        public static readonly MethodInfo ProgressTotalWins = typeof(ProgressState).GetMethod("GetTotalNumberOfWins", BindingFlags.Instance | BindingFlags.Public, null, new Type[0], null);
        public static readonly PropertyInfo CharacterTotalWins = typeof(CharacterStats).GetProperty("TotalWins", BindingFlags.Instance | BindingFlags.Public);
        public static readonly KeyValuePair<PropertyInfo, PropertyInfo>[] CharacterModeWins = ModeWins();

        // every stats block of CharacterStats that counts wins: (the block, its TotalWins)
        private static KeyValuePair<PropertyInfo, PropertyInfo>[] ModeWins()
        {
            List<KeyValuePair<PropertyInfo, PropertyInfo>> found = new List<KeyValuePair<PropertyInfo, PropertyInfo>>();
            try
            {
                foreach (PropertyInfo block in typeof(CharacterStats).GetProperties(BindingFlags.Instance | BindingFlags.Public))
                {
                    if (block.GetIndexParameters().Length != 0 || !block.PropertyType.IsClass || block.PropertyType == typeof(string)) { continue; }
                    PropertyInfo wins = block.PropertyType.GetProperty("TotalWins", BindingFlags.Instance | BindingFlags.Public);
                    if (wins != null && wins.PropertyType == typeof(int)) { found.Add(new KeyValuePair<PropertyInfo, PropertyInfo>(block, wins)); }
                }
            }
            catch (Exception)
            {
                found.Clear();   // Check() reports it as missing
            }
            return found.ToArray();
        }

        /// <summary>Runs won with every character together, in every game mode.</summary>
        public static int AllWins(ProgressState progress)
        {
            if (progress == null) { return 0; }
            if (ProgressWins != null) { return Convert.ToInt32(ProgressWins.GetValue(progress)); }
            return ProgressTotalWins != null ? Convert.ToInt32(ProgressTotalWins.Invoke(progress, null)) : 0;
        }

        /// <summary>Runs won with one character, in every game mode.</summary>
        public static int WinsOf(CharacterStats stats)
        {
            if (stats == null) { return 0; }
            if (CharacterTotalWins != null) { return Convert.ToInt32(CharacterTotalWins.GetValue(stats)); }
            int wins = 0;
            foreach (KeyValuePair<PropertyInfo, PropertyInfo> mode in CharacterModeWins)
            {
                object block = mode.Key.GetValue(stats);
                if (block != null) { wins += Convert.ToInt32(mode.Value.GetValue(block)); }
            }
            return wins;
        }

        private static MethodInfo Setter(PropertyInfo p)
        {
            return p == null ? null : p.GetSetMethod(true);
        }

        private static MethodInfo KeywordText()
        {
            Type type = typeof(CardKeyword).Assembly.GetType("MegaCrit.Sts2.Core.Entities.Cards.CardKeywordExtensions");
            return type == null ? null : type.GetMethod("GetCardText", BindingFlags.Static | BindingFlags.Public, null, new Type[1] { typeof(CardKeyword) }, null);
        }

        public static T Get<T>(FieldInfo field, object owner)
        {
            if (field == null || owner == null) { return default(T); }
            object value = field.GetValue(owner);
            return value is T ? (T)value : default(T);
        }

        public static void Set(FieldInfo field, object owner, object value)
        {
            if (field != null && owner != null) { field.SetValue(owner, value); }
        }

        // one line per missing member, at mod start
        public static void Check()
        {
            try
            {
                object[][] all = new object[][]
                {
                    new object[] { "NEnergyCounter._player", EnergyCounterPlayer, "the Dragon Ball energy counter keeps the game's look" },
                    new object[] { "NStarCounter._player", StarCounterPlayer, "the Ki counter keeps the game's star frame" },
                    new object[] { "NStarCounter._hoverTip", StarCounterHoverTip, "the Ki counter's tooltip keeps the game's text" },
                    new object[] { "NMerchantRoom._players", MerchantRoomPlayers, "Vegeta's picture in the shop keeps the stand-in" },
                    new object[] { "NFakeMerchant._players", FakeMerchantPlayers, "Vegeta's picture at the fake merchant keeps the stand-in" },
                    new object[] { "NFakeMerchant._characterContainer", FakeMerchantCharacters, "Vegeta's picture at the fake merchant keeps the stand-in" },
                    new object[] { "ActModel._rooms", ActRooms, "Vegeta's events are not added to the act's event list" },
                    new object[] { "TheArchitect._dialogue", ArchitectDialogue, "the Architect borrows no lines for Vegeta" },
                    new object[] { "NEventLayout._portrait", EventLayoutPortrait, "Vegeta's event pictures keep the game's own size" },
                    new object[] { "NHealthBar._creature", HealthBarCreature, "Cell's health bar keeps its colours during his Full Power transformation" },
                    new object[] { "NRelicFlashVfx._target", RelicFlashTarget, "relic flashes are not raised above his hair" },
                    new object[] { "NRelicFlashVfx._relic", RelicFlashRelic, "relic flashes are not raised above his hair" },
                    new object[] { "NOverlayStack._overlays", OverlayStackOverlays, "a stuck reward screen is not cleared when a room is entered" },
                    new object[] { "MegaLabel._lastSetSize", MegaLabelLastSetSize, "a card title leaving two-line mode keeps a stale size" },
                    new object[] { "PowerModel.InvokeDisplayAmountChanged", PowerDisplayAmountChanged, "some power numbers (Cell's Big Bang Attack, Power of Ego's Plating) redraw only at their next change" },
                    new object[] { "PowerModel.Flash", PowerFlash, "Vegeta's powers do not flash when they trigger" },
                    new object[] { "AttackCommand.DamageProps (setter)", AttackDamagePropsSetter, "Perfect Cell's Special Beam Cannon no longer ignores Block" },
                    new object[] { "CombatHistoryEntry.RoundNumber", CombatHistoryRound, "Stardust Breaker / Big Bang Flash lose their discount" },
                    new object[] { "RunManager.State", RunManagerState, "the stuck-loot clean-up runs in every run, not only Vegeta runs" },
                    new object[] { "CardKeywordExtensions.GetCardText", KeywordCardText, "the Ego keyword line is left off Ego cards" },
                    new object[] { "ProgressState.Wins / GetTotalNumberOfWins", (object)ProgressWins ?? ProgressTotalWins, "the Architect picks Vegeta's borrowed lines as if no run had ever been won" },
                    new object[] { "CharacterStats.TotalWins / per-mode TotalWins", CharacterTotalWins != null ? (object)CharacterTotalWins : (CharacterModeWins.Length > 0 ? (object)CharacterModeWins : null), "the Architect picks Vegeta's borrowed lines as if he had never won a run" },
                };
                int missing = 0;
                foreach (object[] row in all)
                {
                    if (row[1] == null) { missing++; GD.PrintErr("[Vegeta] game update check: " + row[0] + " not found - " + row[2]); }
                }
                if (missing == 0) { GD.Print("[Vegeta] game update check: all " + all.Length + " game internals found."); }
            }
            catch (Exception ex)
            {
                GD.PrintErr("[Vegeta] game update check failed: " + ex.Message);
            }
        }
    }
}
