using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using System.Text;
using TONE.Modules;
using TONE.Modules.Rpc;
using TONE.Roles.Core;
using TONE.Roles.Core.AssignManager;
using UnityEngine;
using static TONE.RoleBase;
using static TONE.Translator;
using static TONE.Utils;

namespace TONE;

internal class CaptureTheFlag : GameModeBase
{
    public override CustomGameMode GameMode => CustomGameMode.CaptureTheFlag;
    public const int Id = 67_231_001;
    public Color32 Color = new(255, 3, 169, byte.MaxValue);
    public override bool ShowTimerBar => true;
    public override int TotalTime => GameTime.GetInt();
    public override bool OpeningHours => ShouldActive(GameMode);

    public static OptionItem GameTime;
    public static OptionItem PointsToWin;
    public static OptionItem KillCooldown;
    public static OptionItem ReviveCooldown;
    public static OptionItem InvincibilityCooldownAfterRevive;

    public static TeamState RedTeamState;
    public static TeamState BlueTeamState;
    public static Vector2 FlagThiefState;

    public override void SetupCustomOption()
    {
        TextOptionItem.Create(10000043, "MenuTitle.CaptureTheFlag", TabGroup.ModSettings)
            .SetGameMode(GameMode)
            .SetColor(Color);

        GameTime = IntegerOptionItem.Create(Id + 2, "GameTime", (60, 600, 15), 300, TabGroup.ModSettings, false)
            .SetGameMode(GameMode)
            .SetColor(Color)
            .SetValueFormat(OptionFormat.Seconds)
            .SetHeader(true);
        PointsToWin = IntegerOptionItem.Create(Id + 3, "KingOfTheHill_PointsToWin", (1, 10, 1), 3, TabGroup.ModSettings, false)
            .SetGameMode(GameMode)
            .SetColor(Color);

        KillCooldown = FloatOptionItem.Create(Id + 4, GeneralOption.KillCooldown, (2.5f, 300f, 2.5f), 15f, TabGroup.ModSettings, false)
            .SetGameMode(GameMode)
            .SetColor(Color)
            .SetValueFormat(OptionFormat.Seconds)
            .SetHeader(true);
        ReviveCooldown = FloatOptionItem.Create(Id + 5, "ReviveCooldown", (2.5f, 300f, 2.5f), 10f, TabGroup.ModSettings, false)
            .SetGameMode(GameMode)
            .SetColor(Color)
            .SetValueFormat(OptionFormat.Seconds);
        InvincibilityCooldownAfterRevive = IntegerOptionItem.Create(Id + 6, "InvincibilityCooldownAfterRevive", (0, 300, 1), 5, TabGroup.ModSettings, false)
            .SetGameMode(GameMode)
            .SetColor(Color)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public override void Init()
    {
        RedTeamState.Points = 0;
        BlueTeamState.Points = 0;
        RedTeamState.PlayerId = byte.MaxValue;
        BlueTeamState.PlayerId = byte.MaxValue;

        switch (GetActiveMapName())
        {
            case MapNames.Skeld:
            case MapNames.Dleks:
                RedTeamState.Position = new Vector2(GameStates.SkeldIsActive ? -20.5f : 20.5f, -5.5f);
                BlueTeamState.Position = new Vector2(GameStates.SkeldIsActive ? 16.5f : -16.5f, -4.8f);
                FlagThiefState = new Vector2(GameStates.SkeldIsActive ? 4.5f : -4.5f, -7.9f);
                break;
            case MapNames.MiraHQ:
                RedTeamState.Position = new Vector2(2.5f, 10.5f);
                BlueTeamState.Position = new Vector2(25.5f, 2.0f);
                FlagThiefState = new Vector2(17.8f, 23.0f);
                break;
            case MapNames.Polus:
                RedTeamState.Position = new Vector2(36.5f, -22.0f);
                BlueTeamState.Position = new Vector2(9.5f, -12.5f);
                FlagThiefState = new Vector2(31.75f, -13f);
                break;
            case MapNames.Airship:
                RedTeamState.Position = new Vector2(-23.5f, -1.6f);
                BlueTeamState.Position = new Vector2(33.5f, -1.5f);
                FlagThiefState = new Vector2(5.8f, -10.8f);
                break;
            case MapNames.Fungle:
                RedTeamState.Position = new Vector2(-21.3f, 3.0f);
                BlueTeamState.Position = new Vector2(21.9f, 3.2f);
                FlagThiefState = new Vector2(4.2f, -5.3f);
                break;
        }
    }

    public override void Add()
    {
        _ = new LateTask(() =>
        {
            if (!GameStates.IsInGame || GameStates.IsEnded) return;

            RedTeamState.Flag = new(RedTeamState.Position, 1);
            BlueTeamState.Flag = new(BlueTeamState.Position, 2);

            foreach (var pc in Main.EnumerateAlivePlayerControls())
            {
                if (pc.Is(CustomRoles.GM)) continue;

                if (pc.Is(CustomRoles.RFlagCapturer))
                {
                    if (GetActiveMapName() is not MapNames.Airship) pc.RpcTeleport(RedTeamState.Position);
                }
                else if (pc.Is(CustomRoles.BFlagCapturer))
                {
                    if (GetActiveMapName() is not MapNames.Airship) pc.RpcTeleport(BlueTeamState.Position);
                }
                else
                {
                    if (GetActiveMapName() is not MapNames.Airship) pc.RpcTeleport(FlagThiefState);
                }
                pc.SetKillCooldown(KillCooldown.GetFloat());
            }
        }, 3f, "CaptureTheFlag Add");
    }

    public static void RpcSyncCaptureTheFlagStates()
    {
        var writer = MessageWriter.Get(SendOption.Reliable);
        writer.Write(RedTeamState.Points);
        writer.Write(BlueTeamState.Points);
        writer.Write(RedTeamState.PlayerId);
        writer.Write(BlueTeamState.PlayerId);
        var sender = new RpcSyncGameModeStates(PlayerControl.LocalPlayer.NetId, writer);
        RpcUtils.LateBroadcastReliableMessage(sender);
    }

    public override void ReceiveRPC(MessageReader reader)
    {
        RedTeamState.Points = reader.ReadInt32();
        BlueTeamState.Points = reader.ReadInt32();
        RedTeamState.PlayerId = reader.ReadByte();
        BlueTeamState.PlayerId = reader.ReadByte();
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
        var flagThief = AllPlayers.Count % 2 != 0 ? 1 : 0;
        var redTeam = (int)(AllPlayers.Count * 0.5);
        foreach (var pc in AllPlayers)
        {
            if (flagThief > 0)
            {
                RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.FlagThief;
                flagThief--;
                continue;
            }
            else if (redTeam > 0)
            {
                RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.RFlagCapturer;
                redTeam--;
                continue;
            }
            RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.BFlagCapturer;
        }
    }

    public override void SetPredicate() => GameEndCheckerForNormal.predicate = new CaptureTheFlagGameEndPredicate();

    public override string GetGameState(string taskText = null, bool forGameEnd = false)
    {
        StringBuilder builder = new();

        int RedPoints = RedTeamState.Points;
        int BluePoints = BlueTeamState.Points;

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

        builder.Append(string.Format(GetString("Remaining.CaptureTheFlag.RedPoints"), RedPoints));
        builder.AppendLine();
        builder.Append(string.Format(GetString("Remaining.CaptureTheFlag.BluePoints"), BluePoints));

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
        int RedCount = Main.AllAlivePlayerControls.Count(x => x.Is(CustomRoles.RFlagCapturer));
        int BlueCount = Main.AllAlivePlayerControls.Count(x => x.Is(CustomRoles.BFlagCapturer));
        int FlagThiefCount = Main.AllAlivePlayerControls.Count(x => x.Is(CustomRoles.FlagThief));

        builder.Append(string.Format(GetString("Remaining.CaptureTheFlagRed"), RedCount));
        builder.Append(string.Format("\n\r" + GetString("Remaining.CaptureTheFlagBlue"), BlueCount));
        builder.Append(string.Format("\n\r" + GetString("Remaining.CaptureTheFlagFlagThief"), FlagThiefCount));
    }

    public override void OnFixedUpdate(bool lowLoad, long nowTime, int timerLowLoad)
    {
        base.OnFixedUpdate(lowLoad, nowTime, timerLowLoad);

        if (!AmongUsClient.Instance.AmHost) return;

        foreach (var player in Main.EnumerateAlivePlayerControls())
        {
            if (!player.Is(CustomRoles.RFlagCapturer) && !player.Is(CustomRoles.BFlagCapturer)) continue;

            if (player.PlayerId == RedTeamState.PlayerId)
            {
                RedTeamState.Flag.TP(player.GetCustomPosition());
            }

            if (player.PlayerId == BlueTeamState.PlayerId)
            {
                BlueTeamState.Flag.TP(player.GetCustomPosition());
            }
        }
    }

    public struct TeamState
    {
        public Vector2 Position;
        internal TeamFlag Flag;
        public int Points;
        public byte PlayerId;
    }
}

class CaptureTheFlagGameEndPredicate : GameEndPredicate
{
    public override bool CheckForEndGame(out GameOverReason reason)
    {
        reason = GameOverReason.ImpostorsByKill;

        if (!Main.AllPlayerControls.Any(x => x.Is(CustomRoles.BFlagCapturer)) || CaptureTheFlag.RedTeamState.Points >= CaptureTheFlag.PointsToWin.GetInt() ||
            GameModeBase.GetGameMode().GetGameModeClass().TimeEnded && CaptureTheFlag.RedTeamState.Points > CaptureTheFlag.BlueTeamState.Points)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.RedTeam);
            Main.EnumeratePlayerControls().Where(x => x.Is(CustomRoles.RFlagCapturer)).Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
            Main.DoBlockNameChange = true;
            return true;
        }

        if (!Main.AllPlayerControls.Any(x => x.Is(CustomRoles.RFlagCapturer)) || CaptureTheFlag.BlueTeamState.Points >= CaptureTheFlag.PointsToWin.GetInt() ||
            GameModeBase.GetGameMode().GetGameModeClass().TimeEnded && CaptureTheFlag.BlueTeamState.Points > CaptureTheFlag.RedTeamState.Points)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.BlueTeam);
            Main.EnumeratePlayerControls().Where(x => x.Is(CustomRoles.BFlagCapturer)).Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
            Main.DoBlockNameChange = true;
            return true;
        }

        if (GameModeBase.GetGameMode().GetGameModeClass().TimeEnded && CaptureTheFlag.RedTeamState.Points == CaptureTheFlag.BlueTeamState.Points)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Draw);
            Main.EnumeratePlayerControls().Where(x => x.Is(CustomRoles.RFlagCapturer) || x.Is(CustomRoles.BFlagCapturer)).Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
            Main.DoBlockNameChange = true;
            return true;
        }

        return false;
    }
}

public class FlagThief : RoleBase
{
    public override CustomRoles Role => CustomRoles.FlagThief;
    public override CustomRoles ThisRoleBase => CustomRoles.Shapeshifter;
    public override Custom_RoleType ThisRoleType => Custom_RoleType.None;

    public long ReviveTime = 0;
    private long LastSelfNotify = -1;

    public override bool CanUseSabotage(PlayerControl pc) => false;

    public override bool HasTasks(NetworkedPlayerInfo player, CustomRoles role, bool ForRecompute) => false;

    public override bool CanUseKillButton(PlayerControl pc) => pc.PlayerId != CaptureTheFlag.RedTeamState.PlayerId && pc.PlayerId != CaptureTheFlag.BlueTeamState.PlayerId;

    public override bool CanUseImpostorVentButton(PlayerControl pc) => pc.PlayerId != CaptureTheFlag.RedTeamState.PlayerId && pc.PlayerId != CaptureTheFlag.BlueTeamState.PlayerId;

    public override void SetKillCooldown(byte id) => Main.AllPlayerKillCooldown[id] = CaptureTheFlag.KillCooldown.GetFloat();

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
            case CustomRoles.RFlagCapturer:
                player.RpcSetColorV2(0);
                break;
            case CustomRoles.BFlagCapturer:
                player.RpcSetColorV2(1);
                break;
            case CustomRoles.FlagThief:
                player.RpcSetColorV2(15);
                break;
        }
    }

    public override void ApplyGameOptions(IGameOptions opt, byte playerId)
    {
        AURoleOptions.ShapeshifterCooldown = 3f;
    }

    public override void OnFixedUpdate(PlayerControl player, bool lowLoad, long nowTime, int timerLowLoad)
    {
        if (lowLoad) return;

        if (!player.IsModded() && LastSelfNotify != nowTime)
        {
            LastSelfNotify = nowTime;
            NotifyRoles(SpecifySeer: player, SpecifyTarget: player, ForceLoop: false, SendOption: SendOption.None);
        }

        if (!player.IsAlive())
        {
            if (ReviveTime + CaptureTheFlag.ReviveCooldown.GetInt() < nowTime)
            {
                player.RpcRevive();
                switch (player.GetCustomRole())
                {
                    case CustomRoles.RFlagCapturer:
                        player.RpcTeleport(CaptureTheFlag.RedTeamState.Position, revive: true);
                        break;
                    case CustomRoles.BFlagCapturer:
                        player.RpcTeleport(CaptureTheFlag.BlueTeamState.Position, revive: true);
                        break;
                    case CustomRoles.FlagThief:
                        player.RpcTeleport(CaptureTheFlag.FlagThiefState, revive: true);
                        break;
                }
            }
        }
        else if (player.Is(CustomRoles.RFlagCapturer) && player.PlayerId == CaptureTheFlag.BlueTeamState.PlayerId && GetDistance(player.GetCustomPosition(), CaptureTheFlag.RedTeamState.Position) <= 1f)
        {
            var r = string.Format(GetString("CTF.PrefabScored"), GetString("RedTeam"));
            CaptureTheFlag.BlueTeamState.PlayerId = byte.MaxValue;
            CaptureTheFlag.BlueTeamState.Flag.TP(CaptureTheFlag.BlueTeamState.Position);
            CaptureTheFlag.RedTeamState.Points++;
            Main.EnumeratePlayerControls().Where(x => !x.IsModded()).Do(x => x.Notify(r));
            CreateNewPopup(player, r);
            SendRPC(player, r);
            CaptureTheFlag.RpcSyncCaptureTheFlagStates();
        }
        else if (player.Is(CustomRoles.BFlagCapturer) && player.PlayerId == CaptureTheFlag.RedTeamState.PlayerId && GetDistance(player.GetCustomPosition(), CaptureTheFlag.BlueTeamState.Position) <= 1f)
        {
            var b = string.Format(GetString("CTF.PrefabScored"), GetString("BlueTeam"));
            CaptureTheFlag.RedTeamState.PlayerId = byte.MaxValue;
            CaptureTheFlag.RedTeamState.Flag.TP(CaptureTheFlag.RedTeamState.Position);
            CaptureTheFlag.BlueTeamState.Points++;
            Main.EnumeratePlayerControls().Where(x => !x.IsModded()).Do(x => x.Notify(b));
            CreateNewPopup(player, b);
            SendRPC(player, b);
            CaptureTheFlag.RpcSyncCaptureTheFlagStates();
        }
    }

    public override void UnShapeShiftButton(PlayerControl player)
    {
        if (!player.Is(CustomRoles.FlagThief))
        {
            if (player.Is(CustomRoles.BFlagCapturer) && CaptureTheFlag.RedTeamState.PlayerId == byte.MaxValue && GetDistance(player.GetCustomPosition(), CaptureTheFlag.RedTeamState.Position) <= 1f)
            {
                var r = string.Format(GetString("CTF.PrefabCapture"), GetString("RedTeam"));
                CaptureTheFlag.RedTeamState.PlayerId = player.PlayerId;
                Main.EnumeratePlayerControls().Where(x => !x.IsModded()).Do(x => x.Notify($"{player.PlayerId.ColoredPlayerName()} {r}"));
                CreateNewPopup(player, r);
                SendRPC(player, r);
                CaptureTheFlag.RpcSyncCaptureTheFlagStates();
            }

            if (player.Is(CustomRoles.RFlagCapturer) && CaptureTheFlag.BlueTeamState.PlayerId == byte.MaxValue && GetDistance(player.GetCustomPosition(), CaptureTheFlag.BlueTeamState.Position) <= 1f)
            {
                var b = string.Format(GetString("CTF.PrefabCapture"), GetString("BlueTeam"));
                CaptureTheFlag.BlueTeamState.PlayerId = player.PlayerId;
                Main.EnumeratePlayerControls().Where(x => !x.IsModded()).Do(x => x.Notify($"{player.PlayerId.ColoredPlayerName()} {b}"));
                CreateNewPopup(player, b);
                SendRPC(player, b);
                CaptureTheFlag.RpcSyncCaptureTheFlagStates();
            }
        }
    }

    public override bool OnCheckMurderAsKiller(PlayerControl killer, PlayerControl target)
    {
        if (killer.GetCustomRole() == target.GetCustomRole()) return false;

        if (target.GetRoleClass() is FlagThief ft)
        {
            if (ft.ReviveTime + CaptureTheFlag.ReviveCooldown.GetInt() + CaptureTheFlag.InvincibilityCooldownAfterRevive.GetInt() > TimeStamp) return false;
        }

        var r = CaptureTheFlag.RedTeamState.PlayerId;
        var b = CaptureTheFlag.BlueTeamState.PlayerId;
        if (target.PlayerId == r || target.PlayerId == b)
        {
            if (killer.Is(CustomRoles.FlagThief))
            {
                killer.RpcSetCustomRoleV2(target.GetCustomRole(), add: true);
                target.RpcSetCustomRole(CustomRoles.FlagThief);
                target.GetRoleClass()?.OnAdd(target.PlayerId);
            }

            if (target.PlayerId == r)
            {
                CaptureTheFlag.RedTeamState.PlayerId = byte.MaxValue;
                CaptureTheFlag.RedTeamState.Flag.TP(CaptureTheFlag.RedTeamState.Position);
                Main.EnumeratePlayerControls().Where(x => !x.IsModded()).Do(x => x.Notify($"{target.PlayerId.ColoredPlayerName()} {GetString(StringNames.HasBeenKilled)}"));
                CreateNewPopup(target, GetString(StringNames.HasBeenKilled));
                SendRPC(target, GetString(StringNames.HasBeenKilled));
            }
            else
            {
                CaptureTheFlag.BlueTeamState.PlayerId = byte.MaxValue;
                CaptureTheFlag.BlueTeamState.Flag.TP(CaptureTheFlag.BlueTeamState.Position);
                Main.EnumeratePlayerControls().Where(x => !x.IsModded()).Do(x => x.Notify($"{target.PlayerId.ColoredPlayerName()} {GetString(StringNames.HasBeenKilled)}"));
                CreateNewPopup(target, GetString(StringNames.HasBeenKilled));
                SendRPC(target, GetString(StringNames.HasBeenKilled));
            }

            CaptureTheFlag.RpcSyncCaptureTheFlagStates();
        }

        return true;
    }

    public override void OnMurderPlayerAsTarget(PlayerControl killer, PlayerControl target, bool inMeeting, bool isSuicide)
    {
        if (target.IsDisconnected() || isSuicide)
        {
            var r = CaptureTheFlag.RedTeamState.PlayerId;
            var b = CaptureTheFlag.BlueTeamState.PlayerId;
            if (target.PlayerId == r || target.PlayerId == b)
            {
                if (target.PlayerId == r)
                {
                    CaptureTheFlag.RedTeamState.PlayerId = byte.MaxValue;
                    CaptureTheFlag.RedTeamState.Flag.TP(CaptureTheFlag.RedTeamState.Position);
                    Main.EnumeratePlayerControls().Where(x => !x.IsModded()).Do(x => x.Notify($"{target.PlayerId.ColoredPlayerName()} {GetString(StringNames.HasBeenKilled)}"));
                    CreateNewPopup(target, GetString(StringNames.HasBeenKilled));
                    SendRPC(target, GetString(StringNames.HasBeenKilled));
                }
                else
                {
                    CaptureTheFlag.BlueTeamState.PlayerId = byte.MaxValue;
                    CaptureTheFlag.BlueTeamState.Flag.TP(CaptureTheFlag.BlueTeamState.Position);
                    Main.EnumeratePlayerControls().Where(x => !x.IsModded()).Do(x => x.Notify($"{target.PlayerId.ColoredPlayerName()} {GetString(StringNames.HasBeenKilled)}"));
                    CreateNewPopup(target, GetString(StringNames.HasBeenKilled));
                    SendRPC(target, GetString(StringNames.HasBeenKilled));
                }

                CaptureTheFlag.RpcSyncCaptureTheFlagStates();
            }
            if (target.IsDisconnected()) return;
        }

        ReviveTime = GetTimeStamp();

        base.OnMurderPlayerAsTarget(killer, target, inMeeting, isSuicide);
    }

    public void SendRPC(PlayerControl player, string text)
    {
        var writer = MessageWriter.Get(SendOption.Reliable);
        writer.WriteNetObject(player);
        writer.Write(text);
        RpcUtils.LateBroadcastReliableMessage(new RpcSyncRoleSkill(PlayerControl.LocalPlayer.NetId, _Player.NetId, writer));
    }

    public override void ReceiveRPC(MessageReader reader, PlayerControl pc)
    {
        var player = reader.ReadNetObject<PlayerControl>();
        if (player) CreateNewPopup(player, reader.ReadString());
    }

    private static readonly string[] Arrows = ["↑", "↗", "→", "↘", "↓", "↙", "←", "↖", "・"];

    private static string GetFlagArrow(PlayerControl seer, CaptureTheFlag.TeamState team)
    {
        Vector2 targetPos;
        if (team.PlayerId != byte.MaxValue)
        {
            if (seer.PlayerId == team.PlayerId) return string.Empty;
            var carrier = team.PlayerId.GetPlayer();
            targetPos = carrier ? carrier.GetCustomPosition() : team.Position;
        }
        else
        {
            targetPos = team.Position;
        }

        var dir = targetPos - seer.GetCustomPosition();
        if (dir.magnitude < 2f) return Arrows[8];

        var angle = Vector3.SignedAngle(Vector3.down, dir, Vector3.back) + 180 + 22.5;
        int index = ((int)(angle / 45)) % 8;
        return Arrows[index];
    }

    public static string GetFlagSuffix(PlayerControl seer)
    {
        var redArrow = GetFlagArrow(seer, CaptureTheFlag.RedTeamState);
        var blueArrow = GetFlagArrow(seer, CaptureTheFlag.BlueTeamState);

        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(redArrow))
            sb.Append(ColorString(GetRoleColor(CustomRoles.RFlagCapturer), redArrow));
        if (!string.IsNullOrEmpty(blueArrow))
            sb.Append(ColorString(GetRoleColor(CustomRoles.BFlagCapturer), blueArrow));

        return sb.ToString();
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        var suffix = GetFlagSuffix(seer);
        var time = Mathf.CeilToInt(CustomGameMode.CaptureTheFlag.GetGameModeClass().CurrentTime);
        var timeText = $"{GetString("GameTime")}: {time}s";
        var gameState = CustomGameMode.CaptureTheFlag.GetGameModeClass().GetGameState().TrimStart();

        return seer.IsModded() ? $"<color=#ffffff>{suffix}</color>" : $"<color=#ffffff>{suffix}\n{gameState}\n{timeText}</color>";
    }

    public override bool KnowRoleTarget(PlayerControl seer, PlayerControl target) => seer.IsAlive();
    public override string PlayerKnowTargetColor(PlayerControl seer, PlayerControl target) => Main.roleColors[target.GetCustomRole()];
}