using AmongUs.GameOptions;
using AmongUs.InnerNet.GameDataMessages;
using Hazel;
using System.Text;
using TONE.Modules;
using TONE.Modules.Rpc;
using TONE.Roles.Core;
using TONE.Roles.Core.AssignManager;
using UnityEngine;
using static TONE.RoleBase;
using static TONE.Translator;
using static TONE.Utils;
using Tree = TONE.Modules.Tree;

namespace TONE;

internal class BonfireNight : GameModeBase
{
    public override CustomGameMode GameMode => CustomGameMode.BonfireNight;
    private const int Id = 67_228_001;
    public override bool ShowTimerBar => true;
    public override int TotalTime => GameTime.GetInt();
    public override bool OpeningHours => ShouldActive(GameMode);

    public static OptionItem GameTime;
    public static OptionItem WoodToWin;
    public static OptionItem KillCooldown;
    public static OptionItem ReviveCooldown;
    public static OptionItem InvincibilityCooldownAfterRevive;
    public static OptionItem PickUpWoodCooldown;
    public static OptionItem MaximumWoodHoldingQuantity;
    public static OptionItem FireThiefMaximumWoodHoldingQuantity;
    public static OptionItem FireThiefCanStealWood;
    public static OptionItem WoodGrowthTime;
    public static OptionItem MaximumWoodRefreshQuantity;
    public static OptionItem SakuraWoodGrowthTime;
    public static OptionItem MaximumSakuraWoodRefreshQuantity;

    public static TeamState PurpleTeamState;
    public static TeamState CyanTeamState;
    public static TeamState FireThiefState;

    public static long StartedAt = 0;
    public static (int, int, int) BonfireState = (0, 0, 0);
    public static bool FireThief = false;
    public static (string, string) Draw = (string.Empty, string.Empty);
    public static int CachedWoodGrowthTime;
    public static int CachedMaxWoodRefresh;
    public static int CachedSakuraGrowthTime;
    public static int CachedMaxSakuraRefresh;

    private long LastStateUpdateTime = -1;

    public static TreeState Tree1;
    public static TreeState Tree2;
    public static TreeState Tree3;
    public static TreeState Tree4;
    public static SakuraTreeState SakuraTree1;
    public static SakuraTreeState SakuraTree2;

    public override void SetupCustomOption()
    {
        TextOptionItem.Create(10000039, "MenuTitle.BonfireNight", TabGroup.ModSettings)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue));

        GameTime = IntegerOptionItem.Create(Id + 2, "GameTime", (60, 600, 15), 300, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds)
            .SetHeader(true);
        WoodToWin = IntegerOptionItem.Create(Id + 3, "BonfireNight_WoodToWin", (10, 300, 10), 100, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Pieces);

        KillCooldown = FloatOptionItem.Create(Id + 4, GeneralOption.KillCooldown, (2.5f, 300f, 2.5f), 15f, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds)
            .SetHeader(true);
        ReviveCooldown = FloatOptionItem.Create(Id + 5, "ReviveCooldown", (2.5f, 300f, 2.5f), 10f, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
        InvincibilityCooldownAfterRevive = IntegerOptionItem.Create(Id + 14, "InvincibilityCooldownAfterRevive", (0, 300, 1), 5, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
        PickUpWoodCooldown = IntegerOptionItem.Create(Id + 6, "BonfireNight_PickUpWoodCooldown", (3, 60, 1), 3, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);

        MaximumWoodHoldingQuantity = IntegerOptionItem.Create(Id + 7, "BonfireNight_MaximumWoodHoldingQuantity", (1, 60, 1), 3, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Pieces)
            .SetHeader(true);
        FireThiefMaximumWoodHoldingQuantity = IntegerOptionItem.Create(Id + 8, "BonfireNight_FireThiefMaximumWoodHoldingQuantity", (1, 60, 1), 10, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Pieces);
        FireThiefCanStealWood = BooleanOptionItem.Create(Id + 9, "BonfireNight_FireThiefCanStealWood", true, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue));
        WoodGrowthTime = IntegerOptionItem.Create(Id + 10, "BonfireNight_WoodGrowthTime", (1, 60, 1), 20, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
        MaximumWoodRefreshQuantity = IntegerOptionItem.Create(Id + 11, "BonfireNight_MaximumWoodRefreshQuantity", (1, 60, 1), 10, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Pieces);
        SakuraWoodGrowthTime = IntegerOptionItem.Create(Id + 12, "BonfireNight_SakuraWoodGrowthTime", (1, 60, 1), 15, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
        MaximumSakuraWoodRefreshQuantity = IntegerOptionItem.Create(Id + 13, "BonfireNight_MaximumSakuraWoodRefreshQuantity", (1, 60, 1), 30, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.BonfireNight)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Pieces);
    }

    public override void Init()
    {
        if (GetGameMode() != CustomGameMode.BonfireNight) return;

        StartedAt = GetTimeStamp();
        BonfireState = (0, 0, 0);
        FireThief = false;
        Draw = (string.Empty, string.Empty);
        LastStateUpdateTime = -1;
        Tree1.Wood = MaximumWoodRefreshQuantity.GetInt();
        Tree2.Wood = MaximumWoodRefreshQuantity.GetInt();
        Tree3.Wood = MaximumWoodRefreshQuantity.GetInt();
        Tree4.Wood = MaximumWoodRefreshQuantity.GetInt();
        SakuraTree1.Wood = MaximumSakuraWoodRefreshQuantity.GetInt();
        SakuraTree2.Wood = MaximumSakuraWoodRefreshQuantity.GetInt();
        Tree1.Grow = 0;
        Tree2.Grow = 0;
        Tree3.Grow = 0;
        Tree4.Grow = 0;
        SakuraTree1.Grow = 0;
        SakuraTree2.Grow = 0;
        CachedWoodGrowthTime = WoodGrowthTime.GetInt();
        CachedMaxWoodRefresh = MaximumWoodRefreshQuantity.GetInt();
        CachedSakuraGrowthTime = SakuraWoodGrowthTime.GetInt();
        CachedMaxSakuraRefresh = MaximumSakuraWoodRefreshQuantity.GetInt();

        switch (GetActiveMapName())
        {
            case MapNames.Skeld:
                PurpleTeamState.Position = new Vector2(-9.0f, -4.0f);
                CyanTeamState.Position = new Vector2(4.0f, -15.5f);
                FireThiefState.Position = new Vector2(4.5f, -7.9f);
                SakuraTree1.Position = new Vector2(9.3f, 1.0f);
                SakuraTree2.Position = new Vector2(-17.0f, -13.5f);
                Tree1.Position = new Vector2(-20.5f, -5.5f);
                Tree2.Position = new Vector2(-1.0f, 3.0f);
                Tree3.Position = new Vector2(-7.5f, -8.8f);
                Tree4.Position = new Vector2(16.5f, -4.8f);
                break;
            case MapNames.MiraHQ:
                PurpleTeamState.Position = new Vector2(25.5f, 2.0f);
                CyanTeamState.Position = new Vector2(9.5f, 12.0f);
                FireThiefState.Position = new Vector2(-4.5f, 2.0f);
                SakuraTree1.Position = new Vector2(15.3f, 3.8f);
                SakuraTree2.Position = new Vector2(17.8f, 23.0f);
                Tree1.Position = new Vector2(19.5f, 4.0f);
                Tree2.Position = new Vector2(15.0f, 19.0f);
                Tree3.Position = new Vector2(15.5f, -0.5f);
                Tree4.Position = new Vector2(2.5f, 10.5f);
                break;
            case MapNames.Polus:
                PurpleTeamState.Position = new Vector2(36.5f, -7.5f);
                CyanTeamState.Position = new Vector2(2.3f, -24.0f);
                FireThiefState.Position = new Vector2(21.75f, -25.15f);
                SakuraTree1.Position = new Vector2(26.0f, -17.0f);
                SakuraTree2.Position = new Vector2(9.5f, -12.5f);
                Tree1.Position = new Vector2(36.5f, -22.0f);
                Tree2.Position = new Vector2(2.0f, -17.5f);
                Tree3.Position = new Vector2(20.5f, -12.0f);
                Tree4.Position = new Vector2(24.0f, -22.5f);
                break;
            case MapNames.Airship:
                PurpleTeamState.Position = new Vector2(-10.3f, -5.9f);
                CyanTeamState.Position = new Vector2(33.5f, -1.5f);
                FireThiefState.Position = new Vector2(6.35f, 2.5f);
                SakuraTree1.Position = new Vector2(-8.9f, 12.2f);
                SakuraTree2.Position = new Vector2(16.3f, -8.8f);
                Tree1.Position = new Vector2(-23.5f, -1.6f);
                Tree2.Position = new Vector2(5.8f, -10.8f);
                Tree3.Position = new Vector2(20f, 10.5f);
                Tree4.Position = new Vector2(15.5f, 0f);
                break;
            case MapNames.Fungle:
                PurpleTeamState.Position = new Vector2(-16.9f, 5.5f);
                CyanTeamState.Position = new Vector2(12.5f, 9.6f);
                FireThiefState.Position = new Vector2(-4.2f, -7.9f);
                SakuraTree1.Position = new Vector2(2.3f, 4.3f);
                SakuraTree2.Position = new Vector2(20.9f, 13.4f);
                Tree1.Position = new Vector2(-17.8f, -7.3f);
                Tree2.Position = new Vector2(9.2f, -11.8f);
                Tree3.Position = new Vector2(21.8f, -7.2f);
                Tree4.Position = new Vector2(21.9f, 3.2f);
                break;
            case MapNames.Dleks:
                PurpleTeamState.Position = new Vector2(9.0f, -4.0f);
                CyanTeamState.Position = new Vector2(-4.0f, -15.5f);
                FireThiefState.Position = new Vector2(-4.5f, -7.9f);
                SakuraTree1.Position = new Vector2(-9.3f, 1.0f);
                SakuraTree2.Position = new Vector2(17.0f, -13.5f);
                Tree1.Position = new Vector2(20.5f, -5.5f);
                Tree2.Position = new Vector2(1.0f, 3.0f);
                Tree3.Position = new Vector2(7.5f, -8.8f);
                Tree4.Position = new Vector2(-16.5f, -4.8f);
                break;
        }
    }

    public override void Add()
    {
        StartedAt = GetTimeStamp();
        RpcSyncBonfireNightStates();
        _ = new LateTask(() =>
        {
            if (!GameStates.IsInGame || GameStates.IsEnded) return;
            PurpleTeamState.Bonfire = new(PurpleTeamState.Position, 1);
            CyanTeamState.Bonfire = new(CyanTeamState.Position, 2);
            if (FireThief) FireThiefState.Bonfire = new(FireThiefState.Position, 3);
            SakuraTree1.SakuraTree = new(SakuraTree1.Position);
            SakuraTree2.SakuraTree = new(SakuraTree2.Position);
            Tree1.Tree = new(Tree1.Position);
            Tree2.Tree = new(Tree2.Position);
            Tree3.Tree = new(Tree3.Position);
            Tree4.Tree = new(Tree4.Position);

            foreach (var pc in Main.EnumerateAlivePlayerControls())
            {
                if (pc.Is(CustomRoles.PWoodCollector))
                {
                    pc.RpcSetColorV2(8);
                    if (GetActiveMapName() is not MapNames.Airship) pc.RpcTeleport(PurpleTeamState.Position);
                }
                else if (pc.Is(CustomRoles.CWoodCollector))
                {
                    pc.RpcSetColorV2(10);
                    if (GetActiveMapName() is not MapNames.Airship) pc.RpcTeleport(CyanTeamState.Position);
                }
                else
                {
                    pc.RpcSetColorV2(15);
                    if (GetActiveMapName() is not MapNames.Airship) pc.RpcTeleport(FireThiefState.Position);
                }
                pc.SetKillCooldown(KillCooldown.GetFloat());
            }
        }, 3f, "BonfireNight Add");
    }

    public static void RpcSyncBonfireNightStates()
    {
        var writer = MessageWriter.Get(SendOption.Reliable);
        writer.Write(StartedAt.ToString());
        writer.Write(BonfireState.Item1);
        writer.Write(BonfireState.Item2);
        writer.Write(BonfireState.Item3);
        writer.Write(FireThief);
        var sender = new RpcSyncGameModeStates(PlayerControl.LocalPlayer.NetId, writer);
        RpcUtils.LateBroadcastReliableMessage(sender);
    }

    public override void ReceiveRPC(MessageReader reader)
    {
        var start = reader.ReadString();
        if (!long.TryParse(start, out StartedAt))
        {
            Logger.Error("Failed to parse StartedAt timestamp from " + start, "HandleSyncBonfireNightStates");
        }
        BonfireState.Item1 = reader.ReadInt32();
        BonfireState.Item2 = reader.ReadInt32();
        BonfireState.Item3 = reader.ReadInt32();
        FireThief = reader.ReadBoolean();
    }

    public override void SelectRoles()
    {
        var random = IRandom.Instance;
        var AllPlayers = Main.EnumeratePlayerControls().Shuffle(random).ToList();
        foreach (var player in Main.EnumeratePlayerControls())
        {
            if (Main.EnableGM.Value && player.IsHost())
            {
                RoleAssign.RoleResult[player.PlayerId] = CustomRoles.GM;
                AllPlayers.Remove(player);
                continue;
            }
            else if (TagManager.AssignGameMaster(player.FriendCode))
            {
                RoleAssign.RoleResult[player.PlayerId] = CustomRoles.GM;
                AllPlayers.Remove(player);
                Logger.Info($"Assign Game Master due to tag for [{player.PlayerId}]{player.GetRealName()}", "TagManager");
                continue;
            }
            else if (RoleAssign.SetRoles.TryGetValue(player.PlayerId, out var role) && role == CustomRoles.GM)
            {
                RoleAssign.RoleResult[player.PlayerId] = CustomRoles.GM;
                AllPlayers.Remove(player);
                Logger.Info($"Assign Game Master due to tag for [{player.PlayerId}]{player.GetRealName()}", "SetRoles");
                continue;
            }
        }
        var fireThief = AllPlayers.Count % 2 != 0 ? 1 : 0;
        var PurpleTeam = (int)(AllPlayers.Count * 0.5);
        foreach (var pc in AllPlayers)
        {
            if (fireThief > 0)
            {
                RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.FireThief;
                FireThief = true;
                fireThief--;
                continue;
            }
            else if (PurpleTeam > 0)
            {
                RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.PWoodCollector;
                PurpleTeam--;
                continue;
            }
            RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.CWoodCollector;
        }
    }

    public override void SetPredicate() => GameEndCheckerForNormal.predicate = new BonfireNightGameEndPredicate();

    public override string GetGameState(string taskText = null, bool forGameEnd = false)
    {
        StringBuilder builder = new();
        builder.Append(ColorString(GetRoleColor(CustomRoles.PWoodCollector), GetString("PurpleTeamWoodNum")) + $": {BonfireState.Item1}");
        builder.AppendLine();
        builder.Append(ColorString(GetRoleColor(CustomRoles.CWoodCollector), GetString("CyanTeamWoodNum")) + $": {BonfireState.Item2}");
        if (FireThief)
        {
            builder.AppendLine();
            builder.Append(ColorString(Color.gray, GetString("FireThiefWoodNum")) + $": {BonfireState.Item3}");
        }
        return $"\r\n\r\n<size=80%>{builder}</size>";
    }

    public override void AppendKcount(StringBuilder builder)
    {
        int PurpleCount = Main.AllAlivePlayerControls.Count(x => x.Is(CustomRoles.PWoodCollector));
        int CyanCount = Main.AllAlivePlayerControls.Count(x => x.Is(CustomRoles.CWoodCollector));
        int fireThiefCount = Main.AllAlivePlayerControls.Count(x => x.Is(CustomRoles.FireThief));

        builder.Append(string.Format(GetString("Remaining.BonfireNightPurple"), PurpleCount));
        builder.Append(string.Format("\n\r" + GetString("Remaining.BonfireNightCyan"), CyanCount));
        builder.Append(string.Format("\n\r" + GetString("Remaining.BonfireNightFireThief"), fireThiefCount));
    }

    public static void SetWinner(string a)
    {
        switch (a)
        {
            case "p":
                Draw.Item1 = GetString("PurpleTeam") + GetString("Wins");
                Draw.Item2 = "800080";
                CustomWinnerHolder.ResetAndSetWinner(CustomWinner.PurpleTeam);
                Main.EnumeratePlayerControls().Where(x => x.Is(CustomRoles.PWoodCollector)).Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
                break;
            case "c":
                Draw.Item1 = GetString("CyanTeam") + GetString("Wins");
                Draw.Item2 = "0094a3";
                CustomWinnerHolder.ResetAndSetWinner(CustomWinner.CyanTeam);
                Main.EnumeratePlayerControls().Where(x => x.Is(CustomRoles.CWoodCollector)).Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
                break;
            case "f":
                Draw.Item1 = GetString("FireThief") + GetString("Wins");
                Draw.Item2 = "a9a9a9";
                CustomWinnerHolder.ResetAndSetWinner(CustomWinner.FireThief);
                Main.EnumeratePlayerControls().Where(x => x.Is(CustomRoles.FireThief)).Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
                break;
            case "d":
                Draw.Item1 = GetString("Draw");
                Draw.Item2 = "808080";
                CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Draw);
                Main.EnumeratePlayerControls().Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
                break;
        }

        Main.DoBlockNameChange = true;
    }

    public struct TeamState
    {
        public Vector2 Position;
        internal Bonfire Bonfire;
    }

    public struct TreeState
    {
        public int Wood;
        public Vector2 Position;
        internal Tree Tree;
        public long Grow;
    }

    public struct SakuraTreeState
    {
        public int Wood;
        public Vector2 Position;
        internal SakuraTree SakuraTree;
        public long Grow;
    }

    public override void OnFixedUpdate(bool lowLoad, long nowTime, int timerLowLoad)
    {
        base.OnFixedUpdate(lowLoad, nowTime, timerLowLoad);

        if (!AmongUsClient.Instance.AmHost) return;

        if (LastStateUpdateTime == nowTime) return;
        LastStateUpdateTime = nowTime;

        if ((StartedAt + GameTime.GetInt() - nowTime) <= 60)
        {
            foreach (var player in Main.EnumeratePlayerControls())
            {
                if (!player.IsModded())
                    NotifyRoles(SpecifySeer: player, SpecifyTarget: player);
            }
        }

        var maxWood = CachedMaxWoodRefresh;
        var growTime = CachedWoodGrowthTime;

        Tree1 = UpdateTree(Tree1, maxWood, growTime, nowTime);
        Tree2 = UpdateTree(Tree2, maxWood, growTime, nowTime);
        Tree3 = UpdateTree(Tree3, maxWood, growTime, nowTime);
        Tree4 = UpdateTree(Tree4, maxWood, growTime, nowTime);

        var maxSakura = CachedMaxSakuraRefresh;
        var sakuraGrow = CachedSakuraGrowthTime;

        SakuraTree1 = UpdateSakuraTree(SakuraTree1, maxSakura, sakuraGrow, nowTime);
        SakuraTree2 = UpdateSakuraTree(SakuraTree2, maxSakura, sakuraGrow, nowTime);
    }

    private static TreeState UpdateTree(TreeState tree, int maxWood, int growTime, long nowTime)
    {
        if (tree.Wood >= maxWood) return tree;

        if (tree.Grow + growTime > nowTime) return tree;

        tree.Wood++;
        tree.Grow = nowTime;
        if (tree.Wood == 1)
            tree.Tree = new Tree(tree.Position);
        return tree;
    }

    private static SakuraTreeState UpdateSakuraTree(SakuraTreeState tree, int maxWood, int growTime, long nowTime)
    {
        if (tree.Wood >= maxWood) return tree;

        if (tree.Grow + growTime > nowTime) return tree;

        tree.Wood++;
        tree.Grow = nowTime;
        if (tree.Wood == 1)
            tree.SakuraTree = new SakuraTree(tree.Position);
        return tree;
    }
}

class BonfireNightGameEndPredicate : GameEndPredicate
{
    public override bool CheckForEndGame(out GameOverReason reason)
    {
        reason = GameOverReason.ImpostorsByKill;

        bool hasPerple = false, hasCyan = false, hasFireThief = false;
        foreach (var player in Main.EnumeratePlayerControls())
        {
            switch (player.GetCustomRole())
            {
                case CustomRoles.PWoodCollector: hasPerple = true; break;
                case CustomRoles.CWoodCollector: hasCyan = true; break;
                case CustomRoles.FireThief: hasFireThief = true; break;
            }
        }

        if (!hasCyan && !hasFireThief)
        {
            reason = GameOverReason.ImpostorDisconnect;
            BonfireNight.SetWinner("r");
            return true;
        }

        if (!hasPerple && !hasFireThief)
        {
            reason = GameOverReason.ImpostorDisconnect;
            BonfireNight.SetWinner("b");
            return true;
        }

        if (!hasCyan && !hasPerple)
        {
            reason = GameOverReason.ImpostorDisconnect;
            BonfireNight.SetWinner("f");
            return true;
        }

        if (BonfireNight.BonfireState.Item1 >= BonfireNight.WoodToWin.GetInt())
        {
            BonfireNight.SetWinner("r");
            return true;
        }

        if (BonfireNight.BonfireState.Item2 >= BonfireNight.WoodToWin.GetInt())
        {
            BonfireNight.SetWinner("b");
            return true;
        }

        if (BonfireNight.BonfireState.Item3 >= BonfireNight.WoodToWin.GetInt())
        {
            BonfireNight.SetWinner("f");
            return true;
        }

        if (GameModeBase.GetGameMode().GetGameModeClass().TimeEnded)
        {
            reason = GameOverReason.CrewmatesByTask;
            var (a, b, c) = BonfireNight.BonfireState;

            var maxIndex = (a, b, c) switch
            {
                var (x, y, z) when x > y && x > z => 0,
                var (x, y, z) when y > x && y > z => 1,
                var (x, y, z) when z > x && z > y => 2,
                _ => -1
            };

            switch (maxIndex)
            {
                case 0:
                    BonfireNight.SetWinner("p");
                    break;
                case 1:
                    BonfireNight.SetWinner("c");
                    break;
                case 2:
                    BonfireNight.SetWinner("f");
                    break;
                case -1:
                    BonfireNight.SetWinner("d");
                    break;
            }
            return true;
        }

        return false;
    }
}

public class FireThief : RoleBase
{
    public override CustomRoles Role => CustomRoles.FireThief;
    public override CustomRoles ThisRoleBase => CustomRoles.Shapeshifter;
    public override Custom_RoleType ThisRoleType => Custom_RoleType.None;

    public static readonly Dictionary<byte, int> WoodNum = [];
    public static readonly Dictionary<byte, int> MaxNum = [];
    private static readonly Dictionary<byte, (int Wood, int Max, string Text)> WoodMarks = [];
    public long ReviveTime = 0;

    public override bool CanUseSabotage(PlayerControl pc)
    {
        return false;
    }

    public override bool HasTasks(NetworkedPlayerInfo player, CustomRoles role, bool ForRecompute)
    {
        return false;
    }

    public override bool CanUseKillButton(PlayerControl pc) => WoodNum.TryGetValue(pc.PlayerId, out var wood) && wood == 0;

    public override bool CanUseImpostorVentButton(PlayerControl pc) => WoodNum.TryGetValue(pc.PlayerId, out var wood) && wood == 0;

    public override void SetKillCooldown(byte id) => Main.AllPlayerKillCooldown[id] = BonfireNight.KillCooldown.GetFloat();

    public override bool OnCheckReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo deadBody, PlayerControl killer)
    {
        return false;
    }

    public override void Init()
    {
        WoodNum.Clear();
        MaxNum.Clear();
        WoodMarks.Clear();
    }

    public override void Add(byte playerId)
    {
        var player = GetPlayerById(playerId);
        WoodNum.TryAdd(playerId, 0);
        MaxNum.TryAdd(playerId, player.Is(CustomRoles.FireThief) ? BonfireNight.FireThiefMaximumWoodHoldingQuantity.GetInt() : BonfireNight.MaximumWoodHoldingQuantity.GetInt());
        ReviveTime = 0;
    }

    public override void ApplyGameOptions(IGameOptions opt, byte playerId)
    {
        AURoleOptions.ShapeshifterCooldown = BonfireNight.PickUpWoodCooldown.GetFloat();
    }

    public override void OnFixedUpdate(PlayerControl player, bool lowLoad, long nowTime, int timerLowLoad)
    {
        if (lowLoad) return;

        if (!player.IsAlive())
        {
            if (ReviveTime + BonfireNight.ReviveCooldown.GetInt() < nowTime)
            {
                player.RpcRevive();
                switch (player.GetCustomRole())
                {
                    case CustomRoles.PWoodCollector:
                        player.RpcTeleport(BonfireNight.PurpleTeamState.Position, revive: true);
                        break;
                    case CustomRoles.CWoodCollector:
                        player.RpcTeleport(BonfireNight.CyanTeamState.Position, revive: true);
                        break;
                    case CustomRoles.FireThief:
                        player.RpcTeleport(BonfireNight.FireThiefState.Position, revive: true);
                        break;
                }
            }
            else return;
        }

        if (!WoodNum.TryGetValue(player.PlayerId, out var wood) || wood <= 0) return;

        var role = player.GetCustomRole();
        var bonfirePosition = role switch
        {
            CustomRoles.PWoodCollector => BonfireNight.PurpleTeamState.Position,
            CustomRoles.CWoodCollector => BonfireNight.CyanTeamState.Position,
            _ => BonfireNight.FireThiefState.Position
        };
        if ((player.GetCustomPosition() - bonfirePosition).sqrMagnitude > 1f) return;

        switch (role)
        {
            case CustomRoles.PWoodCollector: BonfireNight.BonfireState.Item1 += wood; break;
            case CustomRoles.CWoodCollector: BonfireNight.BonfireState.Item2 += wood; break;
            case CustomRoles.FireThief: BonfireNight.BonfireState.Item3 += wood; break;
            default: return;
        }

        WoodNum[player.PlayerId] = 0;
        SendRPC(player);
        BonfireNight.RpcSyncBonfireNightStates();
        NotifyRoles(SpecifyTarget: player);
    }

    public void SendRPC(PlayerControl player)
    {
        var writer = MessageWriter.Get(SendOption.Reliable);
        writer.Write(WoodNum[player.PlayerId]);
        RpcUtils.LateBroadcastReliableMessage(new RpcSyncRoleSkill(PlayerControl.LocalPlayer.NetId, player.NetId, writer));
    }

    public override void ReceiveRPC(MessageReader reader, PlayerControl pc)
    {
        WoodNum[pc.PlayerId] = reader.ReadInt32();
    }

    public override string GetMarkOthers(PlayerControl seer, PlayerControl seen, bool isForMeeting = false)
    {
        if (!WoodNum.TryGetValue(seen.PlayerId, out var wood) || !MaxNum.TryGetValue(seen.PlayerId, out var max)) return string.Empty;
        if (WoodMarks.TryGetValue(seen.PlayerId, out var mark) && mark.Wood == wood && mark.Max == max)
            return mark.Text;
        var color = new Color32(244, 164, 96, byte.MaxValue);
        var text = ColorString(color, $"({wood}/{max})");
        WoodMarks[seen.PlayerId] = (wood, max, text);
        return text;
    }

    public override void UnShapeShiftButton(PlayerControl player)
    {
        if (BonfireNight.StartedAt + 3 > TimeStamp) return;

        var oldWood = WoodNum[player.PlayerId];
        var oldBonfireState = BonfireNight.BonfireState;
        var max = MaxNum[player.PlayerId];
        if (oldWood >= max) return;
        var position = player.GetCustomPosition();

        BonfireNight.Tree1 = TryCollect(player, BonfireNight.Tree1, position, max);
        BonfireNight.Tree2 = TryCollect(player, BonfireNight.Tree2, position, max);
        BonfireNight.Tree3 = TryCollect(player, BonfireNight.Tree3, position, max);
        BonfireNight.Tree4 = TryCollect(player, BonfireNight.Tree4, position, max);
        BonfireNight.SakuraTree1 = TryCollect(player, BonfireNight.SakuraTree1, position, max);
        BonfireNight.SakuraTree2 = TryCollect(player, BonfireNight.SakuraTree2, position, max);

        if (player.Is(CustomRoles.FireThief) && BonfireNight.FireThiefCanStealWood.GetBool() && WoodNum[player.PlayerId] < max)
        {
            if ((BonfireNight.PurpleTeamState.Position - position).sqrMagnitude <= 1f && BonfireNight.BonfireState.Item1 > 0)
            {
                WoodNum[player.PlayerId]++;
                BonfireNight.BonfireState.Item1--;
            }

            if (WoodNum[player.PlayerId] < max && (BonfireNight.CyanTeamState.Position - position).sqrMagnitude <= 1f && BonfireNight.BonfireState.Item2 > 0)
            {
                WoodNum[player.PlayerId]++;
                BonfireNight.BonfireState.Item2--;
            }
        }

        if (WoodNum[player.PlayerId] == oldWood) return;
        SendRPC(player);
        if (BonfireNight.BonfireState != oldBonfireState)
            BonfireNight.RpcSyncBonfireNightStates();
        NotifyRoles(SpecifyTarget: player);
    }

    public override bool OnCheckMurderAsKiller(PlayerControl killer, PlayerControl target)
    {
        if (killer.GetCustomRole() == target.GetCustomRole()) return false;

        if (target.GetRoleClass() is FireThief ft)
        {
            if (ft.ReviveTime + BonfireNight.ReviveCooldown.GetInt() + BonfireNight.InvincibilityCooldownAfterRevive.GetInt() > TimeStamp) return false;
        }

        return true;
    }

    public override void OnMurderPlayerAsKiller(PlayerControl killer, PlayerControl target, bool inMeeting, bool isSuicide)
    {
        if (WoodNum.TryGetValue(target.PlayerId, out var num) && num > 0)
        {
            WoodNum[killer.PlayerId] += num;
            WoodNum[target.PlayerId] = 0;
            if (WoodNum[killer.PlayerId] > MaxNum[killer.PlayerId])
            {
                WoodNum[killer.PlayerId] = MaxNum[killer.PlayerId];
            }
            SendRPC(killer);
            SendRPC(target);
            NotifyRoles(SpecifyTarget: killer);
            NotifyRoles(SpecifyTarget: target);
        }
    }

    public override void OnMurderPlayerAsTarget(PlayerControl killer, PlayerControl target, bool inMeeting, bool isSuicide)
    {
        ReviveTime = GetTimeStamp();

        base.OnMurderPlayerAsTarget(killer, target, inMeeting, isSuicide);
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        if (seer.IsModded()) return string.Empty;

        var time = BonfireNight.StartedAt + BonfireNight.GameTime.GetInt() - GetTimeStamp();
        var timeText = $"{GetString("GameTime")}: {time}s";
        var gameState = CustomGameMode.BonfireNight.GetGameModeClass().GetGameState().TrimStart();

        return $"{gameState}\n{timeText}";
    }

    private BonfireNight.TreeState TryCollect(PlayerControl player, BonfireNight.TreeState tree, Vector2 pos, int max)
    {
        if (WoodNum[player.PlayerId] >= max) return tree;
        if (tree.Wood > 0 && (tree.Position - pos).sqrMagnitude <= 1f)
        {
            WoodNum[player.PlayerId]++;
            tree.Wood--;
            if (tree.Wood <= 0)
            {
                tree.Tree.Despawn();
            }
        }
        return tree;
    }
    private BonfireNight.SakuraTreeState TryCollect(PlayerControl player, BonfireNight.SakuraTreeState tree, Vector2 pos, int max)
    {
        if (WoodNum[player.PlayerId] >= max) return tree;
        if (tree.Wood > 0 && (tree.Position - pos).sqrMagnitude <= 1f)
        {
            WoodNum[player.PlayerId]++;
            tree.Wood--;
            if (tree.Wood <= 0)
            {
                tree.SakuraTree.Despawn();
            }
        }
        return tree;
    }

    public override void SetAbilityButtonText(HudManager hud, byte playerId)
    {
        hud.AbilityButton?.OverrideText(GetString("PickUp"));
        hud.AbilityButton.SetUsesRemaining(MaxNum[playerId] - WoodNum[playerId]);
    }
    public override bool KnowRoleTarget(PlayerControl seer, PlayerControl target) => seer.IsAlive();
    public override string PlayerKnowTargetColor(PlayerControl seer, PlayerControl target) => Main.roleColors[target.GetCustomRole()];
}
