using System.Text;
using Hazel;
using TONE.Modules.Rpc;
using TONE.Roles.Core;
using TONE.Roles.Core.AssignManager;
using UnityEngine;
using static TONE.RoleBase;
using static TONE.Translator;
using static TONE.Utils;

namespace TONE;

internal class KingOfTheHill : GameModeBase
{
    public override CustomGameMode GameMode => CustomGameMode.KingOfTheHill;
    public const int Id = 67_229_001;
    public override bool ShowTimerBar => true;
    public override int TotalTime => GameTime.GetInt();
    public override bool OpeningHours => ShouldActive(GameMode);

    public static OptionItem GameTime;
    public static OptionItem PointsToWin;
    public static OptionItem KillCooldown;
    public static OptionItem ReviveCooldown;
    public static OptionItem InvincibilityCooldownAfterRevive;

    public static TeamState YellowTeamState;
    public static TeamState GreenTeamState;
    public static Vector2 UsurperState;

    public static HashSet<SystemTypes> Hills = [];
    public static readonly Dictionary<SystemTypes, HashSet<PlayerControl>> HillsState = [];
    private static long LastFixedUpdate;

    public override void SetupCustomOption()
    {
        TextOptionItem.Create(10000038, "MenuTitle.KingOfTheHill", TabGroup.ModSettings)
            .SetGameMode(CustomGameMode.KingOfTheHill)
            .SetColor(new Color32(222, 252, 177, byte.MaxValue));

        GameTime = IntegerOptionItem.Create(Id + 2, "GameTime", (60, 600, 15), 300, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.KingOfTheHill)
            .SetColor(new Color32(222, 252, 177, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds)
            .SetHeader(true);
        PointsToWin = IntegerOptionItem.Create(Id + 3, "KingOfTheHill_PointsToWin", (60, 300, 10), 200, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.KingOfTheHill)
            .SetColor(new Color32(222, 252, 177, byte.MaxValue));

        KillCooldown = FloatOptionItem.Create(Id + 4, GeneralOption.KillCooldown, (2.5f, 300f, 2.5f), 15f, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.KingOfTheHill)
            .SetColor(new Color32(222, 252, 177, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds)
            .SetHeader(true);
        ReviveCooldown = FloatOptionItem.Create(Id + 5, "ReviveCooldown", (2.5f, 300f, 2.5f), 10f, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.KingOfTheHill)
            .SetColor(new Color32(222, 252, 177, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
        InvincibilityCooldownAfterRevive = IntegerOptionItem.Create(Id + 6, "InvincibilityCooldownAfterRevive", (0, 300, 1), 5, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.KingOfTheHill)
            .SetColor(new Color32(222, 252, 177, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
    }

    public override void Init()
    {
        YellowTeamState.Points = 0;
        GreenTeamState.Points = 0;
        Hills.Clear();
        HillsState.Clear();

        switch (GetActiveMapName())
        {
            case MapNames.Skeld:
            case MapNames.Dleks:
                YellowTeamState.Position = new Vector2(GameStates.SkeldIsActive ? 6.5f : -6.5f, -3.8f);
                GreenTeamState.Position = new Vector2(GameStates.SkeldIsActive ? -7.5f : 7.5f, -8.8f);
                UsurperState = new Vector2(GameStates.SkeldIsActive ? -1.0f : 1.0f, 3.0f);
                Hills = [SystemTypes.Admin, SystemTypes.Comms, SystemTypes.MedBay];
                break;
            case MapNames.MiraHQ:
                YellowTeamState.Position = new Vector2(19.5f, 4.0f);
                GreenTeamState.Position = new Vector2(-4.5f, 2.0f);
                UsurperState = new Vector2(2.5f, 10.5f);
                Hills = [SystemTypes.Comms, SystemTypes.Laboratory, SystemTypes.Office];
                break;
            case MapNames.Polus:
                YellowTeamState.Position = new Vector2(36.5f, -7.5f);
                GreenTeamState.Position = new Vector2(2.3f, -24.0f);
                UsurperState = new Vector2(20.5f, -12.0f);
                Hills = [SystemTypes.Admin, SystemTypes.Dropship, SystemTypes.Electrical];
                break;
            case MapNames.Airship:
                YellowTeamState.Position = new Vector2(33.5f, -1.5f);
                GreenTeamState.Position = new Vector2(-13.7f, -12.6f);
                UsurperState = new Vector2(15.5f, 0.0f);
                Hills = [SystemTypes.Electrical, SystemTypes.Records, SystemTypes.VaultRoom];
                break;
            case MapNames.Fungle:
                YellowTeamState.Position = new Vector2(21.8f, -7.2f);
                GreenTeamState.Position = new Vector2(-16.9f, 5.5f);
                UsurperState = new Vector2(-4.2f, -7.9f);
                Hills = [SystemTypes.Greenhouse, SystemTypes.Kitchen, SystemTypes.MiningPit];
                break;
        }

        foreach (var room in Hills)
        {
            HillsState.TryAdd(room, []);
        }
    }

    public override void Add()
    {
        if (Main.LIMap && GetGameMode() == CustomGameMode.KingOfTheHill)
        {
            Hills = [.. ShipStatus.Instance.AllRooms.Select(x => x.RoomId).Shuffle(IRandom.Instance).Take(3)];
            foreach (var room in Hills)
            {
                HillsState.TryAdd(room, []);
            }
            RpcSyncKingOfTheHillStates();
        }

        foreach (var pc in Main.EnumerateAlivePlayerControls())
        {
            if (pc.Is(CustomRoles.GM)) continue;

            if (pc.Is(CustomRoles.YellowWarrior))
            {
                if (GetActiveMapName() is not MapNames.Airship)
                {
                    if (Main.LIMap)
                    {
                        pc.RpcRandomVentTeleport(true);
                    }
                    else
                    {
                        pc.RpcTeleport(YellowTeamState.Position);
                    }
                }
            }
            else if (pc.Is(CustomRoles.GreenWarrior))
            {
                if (GetActiveMapName() is not MapNames.Airship)
                {
                    if (Main.LIMap)
                    {
                        pc.RpcRandomVentTeleport(true);
                    }
                    else
                    {
                        pc.RpcTeleport(GreenTeamState.Position);
                    }
                }
            }
            else
            {
                if (GetActiveMapName() is not MapNames.Airship)
                {
                    if (Main.LIMap)
                    {
                        pc.RpcRandomVentTeleport(true);
                    }
                    else
                    {
                        pc.RpcTeleport(UsurperState);
                    }
                }
            }
            pc.SetKillCooldown(KillCooldown.GetFloat());
        }
    }

    public static void RpcSyncKingOfTheHillStates()
    {
        var writer = MessageWriter.Get(SendOption.Reliable);
        writer.Write(Hills.Count);
        foreach (var hill in Hills)
        {
            writer.Write((byte)hill);
        }
        var sender = new RpcSyncGameModeStates(PlayerControl.LocalPlayer.NetId, writer);
        RpcUtils.LateBroadcastReliableMessage(sender);
    }

    public override void ReceiveRPC(MessageReader reader)
    {
        var num = reader.ReadInt32();
        for (var i = 0; i < num; i++)
        {
            var hill = (SystemTypes)reader.ReadByte();
            Hills.Add(hill);
            HillsState.TryAdd(hill, []);
        }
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
        var usurper = AllPlayers.Count % 2 != 0 ? 1 : 0;
        var yellowTeam = (int)(AllPlayers.Count * 0.5);
        foreach (var pc in AllPlayers)
        {
            if (usurper > 0)
            {
                RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.Usurper;
                usurper--;
                continue;
            }
            else if (yellowTeam > 0)
            {
                RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.YellowWarrior;
                yellowTeam--;
                continue;
            }
            RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.GreenWarrior;
        }
    }

    public override void SetPredicate() => GameEndCheckerForNormal.predicate = new KingOfTheHillGameEndPredicate();

    public override string GetGameState(string taskText = null, bool forGameEnd = false)
    {
        StringBuilder builder = new();

        int YellowPoints = YellowTeamState.Points;
        int GreenPoints = GreenTeamState.Points;

        if (!forGameEnd)
        {
            builder.AppendLine();
            builder.AppendLine();
            builder.Append("<size=80%>");
        }
        else
        {
            builder.AppendLine();
        }

        builder.Append(string.Format(GetString("Remaining.KingOfTheHill.YellowPoints"), YellowPoints));
        builder.AppendLine();
        builder.Append(string.Format(GetString("Remaining.KingOfTheHill.GreenPoints"), GreenPoints));

        if (!forGameEnd) builder.Append("</size>");

        return builder.ToString();
    }

    public override void SummaryText(StringBuilder sb, List<byte> cloneRoles, bool sendMessage = false)
    {
        base.SummaryText(sb, cloneRoles, sendMessage);
        sb.Append(GetGameState(null, true));
    }

    public override void AppendKcount(StringBuilder builder)
    {
        int YellowCount = Main.AllAlivePlayerControls.Count(x => x.Is(CustomRoles.YellowWarrior));
        int GreenCount = Main.AllAlivePlayerControls.Count(x => x.Is(CustomRoles.GreenWarrior));
        int UsurperCount = Main.AllAlivePlayerControls.Count(x => x.Is(CustomRoles.Usurper));

        builder.Append(string.Format(GetString("Remaining.KingOfTheHillYellow"), YellowCount));
        builder.Append(string.Format("\n\r" + GetString("Remaining.KingOfTheHillGreen"), GreenCount));
        builder.Append(string.Format("\n\r" + GetString("Remaining.KingOfTheHillUsurper"), UsurperCount));
    }

    public override void OnFixedUpdate(bool lowLoad, long nowTime, int timerLowLoad)
    {
        base.OnFixedUpdate(lowLoad, nowTime, timerLowLoad);

        //if (!AmongUsClient.Instance.AmHost) return;

        if (LastFixedUpdate == nowTime) return;
        LastFixedUpdate = nowTime;

        foreach (var occupants in HillsState.Values)
            occupants.Clear();

        foreach (var player in Main.EnumerateAlivePlayerControls())
        {
            if (!player.Is(CustomRoles.YellowWarrior) && !player.Is(CustomRoles.GreenWarrior)) continue;

            var room = player.GetPlainShipRoom();
            if (room && HillsState.TryGetValue(room.RoomId, out var occupants))
                occupants.Add(player);
        }

        foreach (var hill in Hills)
        {
            var team = GetOccupyingTeam(hill);
            if (team == CustomRoles.YellowWarrior)
                YellowTeamState.Points++;
            else if (team == CustomRoles.GreenWarrior)
                GreenTeamState.Points++;
        }
    }

    public static CustomRoles? GetOccupyingTeam(SystemTypes hill)
    {
        if (!HillsState.TryGetValue(hill, out var occupants) || occupants.Count == 0) return null;
        if (occupants.All(player => player.Is(CustomRoles.YellowWarrior))) return CustomRoles.YellowWarrior;
        if (occupants.All(player => player.Is(CustomRoles.GreenWarrior))) return CustomRoles.GreenWarrior;
        return null;
    }

    public struct TeamState
    {
        public Vector2 Position;
        public int Points;
    }
}

class KingOfTheHillGameEndPredicate : GameEndPredicate
{
    public override bool CheckForEndGame(out GameOverReason reason)
    {
        reason = GameOverReason.ImpostorsByKill;

        if (!Main.AllPlayerControls.Any(x => x.Is(CustomRoles.GreenWarrior)) || KingOfTheHill.YellowTeamState.Points >= KingOfTheHill.PointsToWin.GetInt() ||
            GameModeBase.GetGameMode().GetGameModeClass().TimeEnded && KingOfTheHill.YellowTeamState.Points > KingOfTheHill.GreenTeamState.Points)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.YellowTeam);
            Main.EnumeratePlayerControls().Where(x => x.Is(CustomRoles.YellowWarrior)).Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
            Main.DoBlockNameChange = true;
            return true;
        }

        if (!Main.AllPlayerControls.Any(x => x.Is(CustomRoles.YellowWarrior)) || KingOfTheHill.GreenTeamState.Points >= KingOfTheHill.PointsToWin.GetInt() ||
            GameModeBase.GetGameMode().GetGameModeClass().TimeEnded && KingOfTheHill.GreenTeamState.Points > KingOfTheHill.YellowTeamState.Points)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.GreenTeam);
            Main.EnumeratePlayerControls().Where(x => x.Is(CustomRoles.GreenWarrior)).Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
            Main.DoBlockNameChange = true;
            return true;
        }

        if (GameModeBase.GetGameMode().GetGameModeClass().TimeEnded && KingOfTheHill.YellowTeamState.Points == KingOfTheHill.GreenTeamState.Points)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Draw);
            Main.EnumeratePlayerControls().Where(x => x.Is(CustomRoles.YellowWarrior) || x.Is(CustomRoles.GreenWarrior)).Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
            Main.DoBlockNameChange = true;
            return true;
        }

        return false;
    }
}

public class Usurper : RoleBase
{
    public override CustomRoles Role => CustomRoles.Usurper;
    public override CustomRoles ThisRoleBase => CustomRoles.Impostor;
    public override Custom_RoleType ThisRoleType => Custom_RoleType.None;

    public long ReviveTime = 0;
    private long LastSelfNotify = -1;

    public override bool CanUseSabotage(PlayerControl pc) => false;

    public override bool HasTasks(NetworkedPlayerInfo player, CustomRoles role, bool ForRecompute) => false;

    public override bool CanUseKillButton(PlayerControl pc) => true;

    public override bool CanUseImpostorVentButton(PlayerControl pc) => false;

    public override void SetKillCooldown(byte id) => Main.AllPlayerKillCooldown[id] = KingOfTheHill.KillCooldown.GetFloat();

    public override bool OnCheckReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo deadBody, PlayerControl killer)
    {
        return false;
    }

    public override void Init()
    {
        ReviveTime = 0;
        LastSelfNotify = -1;
    }

    public override void Add(byte playerId)
    {
        var player = GetPlayerById(playerId);
        switch (player.GetCustomRole())
        {
            case CustomRoles.YellowWarrior:
                player.RpcSetColorV2(5);
                break;
            case CustomRoles.GreenWarrior:
                player.RpcSetColorV2(2);
                break;
            case CustomRoles.Usurper:
                player.RpcSetColorV2(15);
                break;
        }
    }

    public override void OnFixedUpdate(PlayerControl player, bool lowLoad, long nowTime, int timerLowLoad)
    {
        if (lowLoad) return;

        if (!player.IsModded() && LastSelfNotify != nowTime)
        {
            LastSelfNotify = nowTime;
            NotifyRoles(SpecifySeer: player, SpecifyTarget: player, ForceLoop: false, SendOption: Hazel.SendOption.None);
        }

        if (!player.IsAlive())
        {
            if (ReviveTime + KingOfTheHill.ReviveCooldown.GetInt() < nowTime)
            {
                player.RpcRevive();
                switch (player.GetCustomRole())
                {
                    case CustomRoles.YellowWarrior:
                        if (Main.LIMap)
                        {
                            player.RpcRandomVentTeleport(true);
                        }
                        else
                        {
                            player.RpcTeleport(KingOfTheHill.YellowTeamState.Position, revive: true);
                        }
                        break;
                    case CustomRoles.GreenWarrior:
                        if (Main.LIMap)
                        {
                            player.RpcRandomVentTeleport(true);
                        }
                        else
                        {
                            player.RpcTeleport(KingOfTheHill.GreenTeamState.Position, revive: true);
                        }
                        break;
                    case CustomRoles.Usurper:
                        if (Main.LIMap)
                        {
                            player.RpcRandomVentTeleport(true);
                        }
                        else
                        {
                            player.RpcTeleport(KingOfTheHill.UsurperState, revive: true);
                        }
                        break;
                }
            }
            else return;
        }
    }

    public override bool OnCheckMurderAsKiller(PlayerControl killer, PlayerControl target)
    {
        if (killer.GetCustomRole() == target.GetCustomRole()) return false;

        if (target.GetRoleClass() is Usurper u)
        {
            if (u.ReviveTime + KingOfTheHill.ReviveCooldown.GetInt() + KingOfTheHill.InvincibilityCooldownAfterRevive.GetInt() > TimeStamp) return false;
        }

        if (killer.Is(CustomRoles.Usurper))
        {
            var room = target.GetPlainShipRoom();
            if (!room || !KingOfTheHill.Hills.Contains(room.RoomId)) return true;

            var enemyTeam = target.GetCustomRole() == CustomRoles.YellowWarrior ? CustomRoles.GreenWarrior : CustomRoles.YellowWarrior;
            if (Main.EnumerateAlivePlayerControls().Any(pc => pc.Is(enemyTeam) && pc.GetPlainShipRoom()?.RoomId == room.RoomId)) return true;

            killer.RpcSetCustomRoleV2(target.GetCustomRole(), add: true);
            target.RpcSetCustomRole(CustomRoles.Usurper);
            target.GetRoleClass()?.OnAdd(target.PlayerId);
        }

        return true;
    }

    public override void OnMurderPlayerAsTarget(PlayerControl killer, PlayerControl target, bool inMeeting, bool isSuicide)
    {
        ReviveTime = GetTimeStamp();

        base.OnMurderPlayerAsTarget(killer, target, inMeeting, isSuicide);
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        var room = seer.GetPlainShipRoom();
        var hillNames = new List<string>();
        foreach (var hill in KingOfTheHill.Hills)
        {
            var name = GetString(hill.ToString());
            if (!seer.Is(CustomRoles.Usurper) && room && room.RoomId == hill) name = "★ " + name;
            if (KingOfTheHill.GetOccupyingTeam(hill) is CustomRoles team)
                name = ColorString(GetRoleColor(team), name);
            hillNames.Add(name);
        }

        var sb = new StringBuilder();
        sb.Append("<color=#ffffff>");
        sb.Append(string.Format(GetString("KingOfTheHill.Hills"), string.Join(" | ", hillNames)));
        if (!seer.IsModded())
        {
            sb.AppendLine();
            sb.Append(string.Format(GetString("KingOfTheHill.Points"), ColorString(GetRoleColor(CustomRoles.YellowWarrior), $"{KingOfTheHill.YellowTeamState.Points}"), ColorString(GetRoleColor(CustomRoles.GreenWarrior), $"{KingOfTheHill.GreenTeamState.Points}")));
            sb.AppendLine();
            sb.Append($"{GetString("GameTime")}: {Mathf.CeilToInt(CustomGameMode.KingOfTheHill.GetGameModeClass().CurrentTime)}s");
        }
        sb.Append("</color>");
        return sb.ToString();
    }

    public override bool KnowRoleTarget(PlayerControl seer, PlayerControl target) => seer.IsAlive();
    public override string PlayerKnowTargetColor(PlayerControl seer, PlayerControl target) => Main.roleColors[target.GetCustomRole()];
}
