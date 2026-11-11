using System.Collections.Generic;
using Dalamud.Game.Chat;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Text;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.Game;
using ICE.Utilities.Cosmic_Helper;
using Lumina.Excel.Sheets;

namespace ICE.Fork;

// Fork only: the game can refuse a start without naming why (LogMessage 10763), and upstream retried it forever.
internal static class RefusedMissions
{
    private const string Tag = "[ICE fork]";
    private const int MaxAttempts = 5;
    private static readonly TimeSpan SkipFor = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RerollWindow = TimeSpan.FromMinutes(10);

    private static readonly Dictionary<uint, DateTime> SkipUntil = [];
    private static readonly List<DateTime> RerollStarts = [];
    private static uint attemptMission;
    private static int attempts;
    private static int refusalsSeen;
    private static DateTime firstAttemptAt;
    private static DateTime lastStartAt;
    private static string refusalText = string.Empty;

    internal static void Init()
    {
        refusalText = Svc.Data.GetExcelSheet<LogMessage>().GetRowOrDefault(10763)?.Text.ExtractText() ?? string.Empty;
        Svc.Chat.ChatMessage += OnChat;
    }

    internal static void Dispose() => Svc.Chat.ChatMessage -= OnChat;

    internal static bool IsSkipped(uint missionId)
        => SkipUntil.TryGetValue(missionId, out var until) && until > DateTime.Now;

    // greyed out on the board until Inscrutable Tastes is done; a direct start fails without a chat line (2026-11-11)
    internal static bool NeedsCollectables(uint missionId)
        => CosmicHelper.SheetMissionDict.TryGetValue(missionId, out var m)
           && m.Attributes.HasFlag(MissionAttributes.Collectables) && !QuestCheck.CollectablesUnlocked();

    internal static bool IsBlocked(uint missionId) => IsSkipped(missionId) || NeedsCollectables(missionId);

    internal static bool AllBlocked(IEnumerable<uint> missionIds)
    {
        var ids = missionIds.ToList();
        return ids.Count > 0 && ids.All(IsBlocked);
    }

    internal static bool GiveUp(uint missionId)
    {
        if (missionId != attemptMission)
        {
            attemptMission = missionId;
            attempts = 0;
            refusalsSeen = 0;
            firstAttemptAt = DateTime.Now;
        }
        return ++attempts > MaxAttempts;
    }

    internal static void Started(uint missionId, bool reroll)
    {
        var now = DateTime.Now;
        RerollStarts.RemoveAll(t => now - t > RerollWindow);
        if (reroll)
            RerollStarts.Add(now);
        PluginLog.Information($"{Tag} mission {Describe(missionId)} started: reroll {reroll}, attempts {attempts}, "
            + $"refusals seen {refusalsSeen}, reroll starts in the last 10 min {RerollStarts.Count}");
        lastStartAt = now;
        Reset();
    }

    internal static void Skip(uint missionId, bool reroll)
    {
        SkipUntil[missionId] = DateTime.Now + SkipFor;
        PluginLog.Warning($"{Tag} mission {Describe(missionId)} did not start after {attempts - 1} attempts over "
            + $"{(DateTime.Now - firstAttemptAt).TotalSeconds:0}s; skipping it for {SkipFor.TotalMinutes:0} min. {Context(reroll)}");
        Reset();
    }

    // nothing on the board will start: stop and wait at home
    internal static void StopAllRefused()
        => Stop("Every mission on the board refused to start, so ICE stopped and is heading home. "
            + "The dalamud log lines tagged [ICE fork] have the details.");

    internal static void StopRankBlocked(IEnumerable<uint> missionIds)
    {
        var ids = missionIds.ToList();
        var text = ids.All(NeedsCollectables)
            ? "ICE stopped and is heading home: every mission of the rank it needs is a collectables mission, and this "
              + "character has not unlocked collectables. Complete the quest Inscrutable Tastes in Foundation, then start ICE again."
            : "ICE stopped and is heading home: every mission of the rank it needs refused to start, and rerolling the other "
              + "ranks never changes them. The dalamud log lines tagged [ICE fork] have the details.";
        Stop(text, $"Blocked: [{string.Join("; ", ids.Select(id => $"{Describe(id)} {Reason(id)}"))}].");
    }

    internal static void Stop(string text, string detail = "")
    {
        PluginLog.Warning($"{Tag} {text} {detail} {Context(true)}");
        Svc.Chat.Print(new XivChatEntry { Message = text, Name = "I.C.E.", Type = XivChatType.Notice });
        SchedulerMain.DisablePlugin();
        P.Lifestream.ExecuteCommand("auto");
    }

    private static void Reset()
    {
        attemptMission = 0;
        attempts = 0;
        refusalsSeen = 0;
    }

    private static void OnChat(IHandleableChatMessage message)
    {
        if (attemptMission != 0 && refusalText.Length > 0 && message.Message.TextValue.Contains(refusalText))
            refusalsSeen++;
    }

    private static string Describe(uint missionId)
        => CosmicHelper.SheetMissionDict.TryGetValue(missionId, out var m)
            ? $"{missionId} '{m.Name}' (rank {m.Rank}, level {m.Level}, {m.Attributes})"
            : missionId.ToString();

    private static string Reason(uint missionId)
        => NeedsCollectables(missionId) ? "needs collectables" : IsSkipped(missionId) ? "refused, skipped" : "startable";

    private static string Context(bool reroll)
    {
        var job = Player.Job;
        var board = CosmicHandler.Basic_AvailableMissions();
        var flags = new[]
            {
                ConditionFlag.Mounted, ConditionFlag.InFlight, ConditionFlag.Casting, ConditionFlag.Gathering,
                ConditionFlag.Occupied, ConditionFlag.OccupiedInEvent, ConditionFlag.OccupiedInQuestEvent, ConditionFlag.BetweenAreas,
            }
            .Where(f => Svc.Condition[f])
            .Select(f => f.ToString());
        var sinceStart = lastStartAt == default ? "none this session" : $"{(DateTime.Now - lastStartAt).TotalSeconds:0}s";
        return $"Context: reroll {reroll}; job {job} level {Player.GetLevel(job)}; approx average item level {AverageItemLevel()}; "
            + $"chat refusals seen {refusalsSeen}; current mission {CosmicHelper.CurrentLunarMission}; last start {sinceStart} ago; "
            + $"reroll starts in the last 10 min {RerollStarts.Count}; territory {Svc.ClientState.TerritoryType}; "
            + $"conditions [{string.Join(", ", flags)}]; board [{string.Join("; ", board.Select(Describe))}]";
    }

    // approximate: twelve slots, waist and soul crystal left out
    private static unsafe string AverageItemLevel()
    {
        var inventory = InventoryManager.Instance();
        if (inventory == null)
            return "?";
        var equipped = inventory->GetInventoryContainer(InventoryType.EquippedItems);
        if (equipped == null)
            return "?";
        var sheet = Svc.Data.GetExcelSheet<Item>();
        var total = 0u;
        foreach (var index in new[] { 0, 1, 2, 3, 4, 6, 7, 8, 9, 10, 11, 12 })
        {
            var slot = equipped->GetInventorySlot(index);
            if (slot == null || slot->GetItemId() == 0)
                continue;
            total += sheet.GetRowOrDefault(slot->GetItemId() % 1_000_000)?.LevelItem.RowId ?? 0;
        }
        return (total / 12.0).ToString("0.0");
    }
}
