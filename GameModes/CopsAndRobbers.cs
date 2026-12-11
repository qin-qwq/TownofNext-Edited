using AmongUs.GameOptions;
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

namespace TONE;

internal class CopsAndRobbers : GameModeBase
{
    public override CustomGameMode GameMode => CustomGameMode.CopsAndRobbers;
    public const int Id = 67_230_001;
    public override bool ShowTimerBar => true;
    public override int TotalTime => GameTime.GetInt();
    public override bool OpeningHours => ShouldActive(GameMode);

    public static OptionItem GameTime;
    public static OptionItem ShowChatInGame;

    public static OptionItem NumCops;
    public static OptionItem CaptureCooldown;
    public static OptionItem CaptureDuration;
    public static OptionItem CopVision;
    public static OptionItem CopCanKillRobber;
    public static OptionItem CopReviveCooldown;
    public static OptionItem CopInvincibilityCooldownAfterRevive;

    public static OptionItem RobberJewels;
    public static OptionItem InitialJewels;
    public static OptionItem RobberVision;
    public static OptionItem RobberCanKillCop;
    public static OptionItem RobberKillCooldown;
    public static OptionItem RobberReviveCooldown;
    public static OptionItem RobberInvincibilityCooldownAfterRevive;
    public static OptionItem JewelSpawnCooldown;
    public static OptionItem RobberJailbreakCooldown;

    public const int MaxJewels = 6;
    public static long StartedAt = 0;
    public static int NumJewels;
    public static int RefreshTime;
    public static readonly List<byte> CaptureList = [];
    public static readonly List<byte> JewelList = [];
    public static readonly List<JewelState> Jewel = [];
    public static readonly List<Vector2> AllLocation = [];
    public static long LastSpawnTime = 0;
    private long LastTimeNotify = -1;
    public static PrisonState Prison;
    public static BagState Bag;

    public override void SetupCustomOption()
    {
        TextOptionItem.Create(10000040, "MenuTitle.C&R", TabGroup.ModSettings)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(135, 206, 250, byte.MaxValue));

        GameTime = IntegerOptionItem.Create(Id + 1, "GameTime", (60, 600, 15), 300, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(135, 206, 250, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds)
            .SetHeader(true);
        ShowChatInGame = BooleanOptionItem.Create(Id + 2, "C&R_ShowChatInGame", false, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(135, 206, 250, byte.MaxValue));

        /*********** Cops ***********/
        TextOptionItem.Create(Id + 10, "MenuTitle.Cop", TabGroup.ModSettings)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(0, 123, 255, byte.MaxValue));

        NumCops = IntegerOptionItem.Create(Id + 11, "C&R_NumCops", new(1, 10, 1), 6, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(0, 123, 255, byte.MaxValue))
            .SetValueFormat(OptionFormat.Players);
        CaptureCooldown = FloatOptionItem.Create(Id + 12, "C&R_CaptureCooldown", new(5f, 60f, 2.5f), 10f, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(0, 123, 255, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
        CaptureDuration = FloatOptionItem.Create(Id + 13, "C&R_CaptureDuration", new(0f, 60f, 1f), 3f, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(0, 123, 255, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
        CopVision = FloatOptionItem.Create(Id + 14, "C&R_CopVision", new(0.25f, 5f, 0.25f), 0.75f, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(0, 123, 255, byte.MaxValue))
            .SetValueFormat(OptionFormat.Multiplier);
        CopCanKillRobber = BooleanOptionItem.Create(Id + 15, "C&R_CopCanKillRobber", true, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(0, 123, 255, byte.MaxValue));
        CopReviveCooldown = IntegerOptionItem.Create(Id + 16, "C&R_CopReviveCooldown", new(0, 60, 1), 5, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(0, 123, 255, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
        CopInvincibilityCooldownAfterRevive = IntegerOptionItem.Create(Id + 17, "C&R_CopInvincibilityCooldownAfterRevive", new(0, 60, 1), 5, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(0, 123, 255, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);

        /*********** Robbers ***********/
        TextOptionItem.Create(Id + 20, "MenuTitle.Robber", TabGroup.ModSettings)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue));

        RobberJewels = IntegerOptionItem.Create(Id + 21, "C&R_RobberJewels", new(1, 50, 1), 18, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Pieces);
        InitialJewels = IntegerOptionItem.Create(Id + 22, "C&R_InitialJewels", new(1, 6, 1), 6, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Pieces);
        RobberVision = FloatOptionItem.Create(Id + 23, "C&R_RobberVision", new(0.25f, 5f, 0.25f), 0.75f, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Multiplier);
        RobberCanKillCop = BooleanOptionItem.Create(Id + 24, "C&R_RobberCanKillCop", true, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue));
        RobberKillCooldown = FloatOptionItem.Create(Id + 25, GeneralOption.KillCooldown, new(5f, 60f, 2.5f), 25f, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds)
            .SetParent(RobberCanKillCop);
        RobberReviveCooldown = IntegerOptionItem.Create(Id + 26, "C&R_RobberReviveCooldown", new(0, 60, 1), 5, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
        RobberInvincibilityCooldownAfterRevive = IntegerOptionItem.Create(Id + 27, "C&R_RobberInvincibilityCooldownAfterRevive", new(0, 60, 1), 5, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
        JewelSpawnCooldown = IntegerOptionItem.Create(Id + 28, "C&R_JewelSpawnCooldown", new(5, 100, 5), 10, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
        RobberJailbreakCooldown = IntegerOptionItem.Create(Id + 29, "C&R_RobberJailbreakCooldown", new(5, 100, 5), 20, TabGroup.ModSettings, false)
            .SetGameMode(CustomGameMode.CopsAndRobbers)
            .SetColor(new Color32(255, 140, 0, byte.MaxValue))
            .SetValueFormat(OptionFormat.Seconds);
    }

    public override void Init()
    {
        StartedAt = GetTimeStamp();
        NumJewels = 0;
        RefreshTime = JewelSpawnCooldown.GetInt();
        CaptureList.Clear();
        JewelList.Clear();
        Jewel.Clear();
        AllLocation.Clear();
        LastSpawnTime = 0;
        LastTimeNotify = -1;

        var map = GetActiveMapName();
        (Prison.Position, Bag.Position) = map switch
        {
            MapNames.Skeld => (new Vector2(-10.2f, 1.18f), new Vector2(-1.31f, -16.25f)),
            MapNames.MiraHQ => (new Vector2(1.8f, -1f), new Vector2(17.75f, 11.5f)),
            MapNames.Polus => (new Vector2(8.18f, -7.4f), new Vector2(30f, -15.75f)),
            MapNames.Airship => (new Vector2(-18.5f, 0.75f), new Vector2(7.15f, -14.5f)),
            MapNames.Fungle => (new Vector2(-22.5f, -0.5f), new Vector2(20f, 11f)),
            MapNames.Dleks => (new Vector2(10.2f, 1.18f), new Vector2(1.31f, -16.25f)),
            _ => (Vector2.zero, Vector2.zero)
        };
    }

    public override void Add()
    {
        StartedAt = GetTimeStamp();
        NumJewels = 0;
        Jewel.Clear();
        _ = new LateTask(() =>
        {
            if (!GameStates.IsInGame || GameStates.IsEnded) return;
            LastSpawnTime = GetTimeStamp();
            Prison.Prison = new(Prison.Position);
            Bag.Bag = new(Bag.Position);
            AllLocation.AddRange(GetAllRandomSpawnLocation());

            for (var i = 0; i < InitialJewels.GetInt(); i++)
            {
                var location = AllLocation.RandomElement();
                Jewel.Add(new JewelState { Position = location, Jewel = new(location) });
                AllLocation.Remove(location);
            }

            foreach (var pc in Main.EnumerateAlivePlayerControls())
            {
                if (pc.Is(CustomRoles.GM)) continue;

                if (pc.GetRoleClass() is Cop)
                {
                    pc.RpcSetColorV2(1);
                    if (GetActiveMapName() is not MapNames.Airship) pc.RpcTeleport(Prison.Position);
                }
                else if (pc.GetRoleClass() is Robber)
                {
                    pc.RpcSetColorV2(6);
                    if (GetActiveMapName() is not MapNames.Airship) pc.RpcTeleport(Bag.Position);
                }
                if (pc.GetRoleClass() is Cop)
                    pc.SetKillCooldown(CaptureCooldown.GetFloat());
                else if (pc.GetRoleClass() is Robber)
                    pc.SetKillCooldown(RobberKillCooldown.GetFloat());
            }
        }, 3f, "C&R Add");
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
        var cops = NumCops.GetInt();
        var disguiser = random.Next(1, 101) <= CustomRoles.Disguiser.GetMode() ? CustomRoles.Disguiser.GetCount() : 0;
        var cGrenadier = random.Next(1, 101) <= CustomRoles.CGrenadier.GetMode() ? CustomRoles.CGrenadier.GetCount() : 0;
        foreach (var pc in AllPlayers)
        {
            if (cops > 0)
            {
                RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.Cop;
                if (cGrenadier > 0)
                {
                    RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.CGrenadier;
                    cGrenadier--;
                }
                cops--;
                continue;
            }
            if (disguiser > 0)
            {
                RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.Disguiser;
                disguiser--;
                continue;
            }
            RoleAssign.RoleResult[pc.PlayerId] = CustomRoles.Robber;
        }
    }

    public override string GetGameState(string taskText = null, bool forGameEnd = false)
    {
        StringBuilder builder = new();

        int RobberCount = Main.EnumeratePlayerControls().Count(x => x.Is(CustomRoles.Robber) || x.Is(CustomRoles.Disguiser));
        int JewelCount = NumJewels;
        int CapturedCount = CaptureList.Count;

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

        builder.Append(string.Format(GetString("Remaining.C&R.Jewel"), JewelCount, RobberJewels.GetInt()));
        builder.AppendLine();
        builder.Append(string.Format(GetString("Remaining.C&R.Capture"), CapturedCount, RobberCount));

        if (!forGameEnd) builder.Append("</size>");

        return builder.ToString();
    }

    public override void SummaryText(StringBuilder sb, List<byte> cloneRoles, bool sendMessage = false)
    {
        base.SummaryText(sb, cloneRoles, sendMessage);
        sb.Append(GetGameState(null, true));
    }

    public override void SetPredicate() => GameEndCheckerForNormal.predicate = new CopsAndRobbersGameEndPredicate();

    public override void AppendKcount(StringBuilder builder)
    {
        int CopCount = Main.AllPlayerControls.Count(x => x.Is(CustomRoles.Cop) || x.Is(CustomRoles.CGrenadier));
        int RobberCount = Main.AllPlayerControls.Count(x => x.Is(CustomRoles.Robber) || x.Is(CustomRoles.Disguiser));

        builder.Append(string.Format(GetString("Remaining.C&R.Cop"), CopCount));
        builder.Append(string.Format("\n\r" + GetString("Remaining.C&R.Robber"), RobberCount));
        builder.Append(string.Format("\n\r" + GetString("Remaining.C&R.Jewel"), NumJewels, RobberJewels.GetInt()));
        builder.Append(string.Format("\n\r" + GetString("Remaining.C&R.Capture"), CaptureList.Count, RobberCount));
    }

    public static void OnPlayerLeft(byte playerId)
    {
        if (CaptureList.Contains(playerId)) CaptureList.Remove(playerId);
    }

    public struct JewelState
    {
        public Vector2 Position;
        internal Jewel Jewel;
    }

    public struct PrisonState
    {
        public Vector2 Position;
        internal Prison Prison;
    }

    public struct BagState
    {
        public Vector2 Position;
        internal Bag Bag;
    }

    public override void OnFixedUpdate(bool lowLoad, long nowTime, int timerLowLoad)
    {
        base.OnFixedUpdate(lowLoad, nowTime, timerLowLoad);

        if (lowLoad) return;

        if (!AmongUsClient.Instance.AmHost) return;

        var time = StartedAt + GameTime.GetInt() - nowTime;
        if (time > 0 && time <= 60 && time % 10 == 0 && LastTimeNotify != nowTime)
        {
            LastTimeNotify = nowTime;
            foreach (var player in Main.EnumeratePlayerControls())
            {
                if (!player.IsModded())
                    NotifyRoles(SpecifySeer: player, SpecifyTarget: player, ForceLoop: false, SendOption: SendOption.None);
            }
        }

        if (LastSpawnTime == 0) return;
        if (Jewel.Count >= MaxJewels) return;

        if (LastSpawnTime + RefreshTime < nowTime)
        {
            LastSpawnTime = nowTime;
            if (!AllLocation.Any())
            {
                var allPossible = GetAllRandomSpawnLocation();
                var occupiedPositions = Jewel.Select(j => j.Position).ToHashSet();
                var available = allPossible.Where(p => !occupiedPositions.Contains(p)).ToList();
                AllLocation.AddRange(available);
            }
            var location = AllLocation.RandomElement();
            Jewel.Add(new JewelState { Position = location, Jewel = new(location) });
            AllLocation.Remove(location);
        }
    }
}

class CopsAndRobbersGameEndPredicate : GameEndPredicate
{
    public override bool CheckForEndGame(out GameOverReason reason)
    {
        reason = GameOverReason.ImpostorsByKill;

        if (Main.AllPlayerControls.Count(x => x.Is(CustomRoles.Robber) || x.Is(CustomRoles.Disguiser)) == CopsAndRobbers.CaptureList.Count ||
            !Main.AllPlayerControls.Any(x => x.Is(CustomRoles.Robber) || x.Is(CustomRoles.Disguiser)) ||
            GameModeBase.GetGameMode().GetGameModeClass().TimeEnded)
        {
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Cop);
            Main.EnumeratePlayerControls().Where(x => x.Is(CustomRoles.Cop) || x.Is(CustomRoles.CGrenadier)).Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
            Main.DoBlockNameChange = true;
            return true;
        }

        if (CopsAndRobbers.NumJewels >= CopsAndRobbers.RobberJewels.GetInt() ||
            !Main.AllPlayerControls.Any(x => x.Is(CustomRoles.Cop) || x.Is(CustomRoles.CGrenadier)))
        {
            reason = GameOverReason.CrewmatesByTask;
            CustomWinnerHolder.ResetAndSetWinner(CustomWinner.Robber);
            Main.EnumeratePlayerControls().Where(x => x.Is(CustomRoles.Robber) || x.Is(CustomRoles.Disguiser)).Select(x => x.PlayerId).Do(x => CustomWinnerHolder.WinnerIds.Add(x));
            Main.DoBlockNameChange = true;
            return true;
        }

        return false;
    }
}

public class Cop : RoleBase
{
    public override CustomRoles Role => CustomRoles.Cop;
    public override CustomRoles ThisRoleBase => CustomRoles.Shapeshifter;
    public override Custom_RoleType ThisRoleType => Custom_RoleType.None;

    public (bool, long, PlayerControl) CaptureState = (false, 0, null);
    public bool CaptureMode = true;
    public long ReviveTime = 0;

    public override void Add(byte playerId)
    {
        CaptureState = (false, 0, null);
        CaptureMode = true;
        ReviveTime = 0;
    }

    public override void ApplyGameOptions(IGameOptions opt, byte playerId)
    {
        opt.SetVision(false);
        opt.SetFloat(FloatOptionNames.ImpostorLightMod, CopsAndRobbers.CopVision.GetFloat());

        AURoleOptions.ShapeshifterCooldown = 1f;
    }

    public override bool CanUseSabotage(PlayerControl pc) => false;

    public override bool HasTasks(NetworkedPlayerInfo player, CustomRoles role, bool ForRecompute) => false;

    public override bool CanUseKillButton(PlayerControl pc) => true;

    public override bool CanUseImpostorVentButton(PlayerControl pc) => false;

    public override void SetKillCooldown(byte id) => Main.AllPlayerKillCooldown[id] = CopsAndRobbers.CaptureCooldown.GetFloat();

    public override bool OnCheckReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo deadBody, PlayerControl killer)
    {
        return false;
    }

    public override void UnShapeShiftButton(PlayerControl player)
    {
        if (!CopsAndRobbers.CopCanKillRobber.GetBool()) return;
        CaptureMode = !CaptureMode;
        if (player.IsNonHostModdedClient()) SendRPC(player, 0);
        NotifyRoles(SpecifySeer: player, SpecifyTarget: player, ForceLoop: false);
    }

    public override bool OnCheckMurderAsKiller(PlayerControl killer, PlayerControl target)
    {
        if (CopsAndRobbers.CaptureList.Contains(target.PlayerId) || target.Is(CustomRoles.Cop) || target.Is(CustomRoles.CGrenadier) || CaptureState.Item1) return false;

        if (target.GetRoleClass() is Robber r)
        {
            if (r.ReviveTime + CopsAndRobbers.RobberReviveCooldown.GetInt() + CopsAndRobbers.RobberInvincibilityCooldownAfterRevive.GetInt() > TimeStamp) return false;
        }

        if (CaptureMode)
        {
            killer.SetKillCooldown(CopsAndRobbers.CaptureDuration.GetInt());
            CaptureState = (true, GetTimeStamp(), target);
            SendRPC(target, 3);
            NotifyRoles(SpecifySeer: killer, SpecifyTarget: target, ForceLoop: false, SendOption: SendOption.None);
            return false;
        }

        if (CopsAndRobbers.JewelList.Remove(target.PlayerId))
        {
            SendRPC(target, 2);
        }

        return true;
    }

    public override void OnFixedUpdate(PlayerControl player, bool lowLoad, long nowTime, int timerLowLoad)
    {
        if (!player.IsAlive())
        {
            if (ReviveTime + CopsAndRobbers.CopReviveCooldown.GetInt() < nowTime)
            {
                player.RpcRevive();
                player.RpcTeleport(CopsAndRobbers.Prison.Position, revive: true);
            }
        }

        if (CaptureState.Item1 && player.IsAlive())
        {
            var target = CaptureState.Item3;
            if (!target.IsAlive())
            {
                CaptureState = (false, 0, null);
                SendRPC(null, 3);
                NotifyRoles(SpecifySeer: player, SpecifyTarget: target, ForceLoop: false, SendOption: SendOption.None);
            }
            else
            {
                float range = ExtendedPlayerControl.GetKillDistances() + 0.5f;
                float distance = GetDistance(player.GetCustomPosition(), CaptureState.Item3.GetCustomPosition());

                if (distance <= range && target.CanBeTeleported())
                {
                    if (CaptureState.Item2 + CopsAndRobbers.CaptureDuration.GetInt() < nowTime)
                    {
                        CapturePlayer(player, target);
                        CaptureState = (false, 0, null);
                        SendRPC(null, 3);
                        NotifyRoles(SpecifySeer: player, SpecifyTarget: target, ForceLoop: false, SendOption: SendOption.None);
                    }
                }
                else
                {
                    CaptureState = (false, 0, null);
                    SendRPC(null, 3);
                    NotifyRoles(SpecifySeer: player, SpecifyTarget: target, ForceLoop: false, SendOption: SendOption.None);
                    Logger.Info($"Canceled: {player.GetNameWithRole()}", "Cop");
                }
            }
        }
    }

    public override void OnMurderPlayerAsTarget(PlayerControl killer, PlayerControl target, bool inMeeting, bool isSuicide)
    {
        ReviveTime = GetTimeStamp();

        base.OnMurderPlayerAsTarget(killer, target, inMeeting, isSuicide);
    }

    public void CapturePlayer(PlayerControl killer, PlayerControl target)
    {
        if (CopsAndRobbers.CaptureList.Contains(target.PlayerId)) return;

        CopsAndRobbers.CaptureList.Add(target.PlayerId);

        if (CopsAndRobbers.JewelList.Contains(target.PlayerId))
        {
            CopsAndRobbers.JewelList.Remove(target.PlayerId);
        }

        target.MarkDirtySettings();
        target.RpcTeleport(CopsAndRobbers.Prison.Position);
        var CapturedSkin = new NetworkedPlayerInfo.PlayerOutfit();
        CapturedSkin.Set(target.GetRealName(isMeeting: true),
                    5, //yellow
                    "hat_tombstone", //hat
                    "skin_prisoner", //skin 
                    "visor_pk01_DumStickerVisor", //visor
                    target.CurrentOutfit.PetId,
                    target.CurrentOutfit.NamePlateId);
        killer.SetKillCooldown(CopsAndRobbers.CaptureCooldown.GetFloat(), target, true);
        killer.ResetKillCooldown();
        killer.Notify(GetString("C&R.CaptureTarget"));

        CreateNewPopup(target, GetString("C&R.PrefabCaptureTarget"));

        SendRPC(target, 1);

        target.SetNewOutfit(CapturedSkin);
    }

    public void SendRPC(PlayerControl target, int id = 0)
    {
        var writer = MessageWriter.Get(SendOption.Reliable);
        writer.Write(target.PlayerId);
        writer.Write(id);
        RpcUtils.LateBroadcastReliableMessage(new RpcSyncRoleSkill(PlayerControl.LocalPlayer.NetId, _Player.NetId, writer));
    }

    public override void ReceiveRPC(MessageReader reader, PlayerControl pc)
    {
        var targetId = reader.ReadByte();
        var id = reader.ReadInt32();

        switch (id)
        {
            case 0:
                CaptureMode = !CaptureMode;
                break;

            case 1:
                CopsAndRobbers.JewelList.Remove(targetId);
                if (!CopsAndRobbers.CaptureList.Contains(targetId))
                {
                    CopsAndRobbers.CaptureList.Add(targetId);

                    CreateNewPopup(targetId, GetString("C&R.PrefabCaptureTarget"));
                }
                break;

            case 2:
                CopsAndRobbers.JewelList.Remove(targetId);
                break;

            case 3:
                var target = targetId == byte.MaxValue ? null : targetId.GetPlayer();
                CaptureState = (targetId.GetPlayer(), 0, target);
                break;
        }
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        var sb = new StringBuilder();
        if (!seer.IsModded())
        {
            sb.Append(new CopsAndRobbers().GetGameState(null, false).Trim());
            sb.AppendLine();
            sb.Append("<size=80%>");
        }
        if (seer.Is(CustomRoles.Cop)) sb.Append(CaptureMode ? GetString("C&R.CopCaptureMode") : GetString("C&R.CopKillMode"));
        else sb.Append(GetAbilityTimeDisplay(seer, seen));
        if (!seer.IsModded()) sb.Append("</size>");
        return sb.ToString();
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        if (!seen) return string.Empty;

        if (!isForMeeting && CaptureState.Item1 && CaptureState.Item3 == seen)
            return ColorString(GetRoleColor(CustomRoles.Cop), "△");

        return string.Empty;
    }

    public override void SetAbilityButtonText(HudManager hud, byte playerId)
    {
        hud.AbilityButton?.OverrideText(GetString("ChangeButtonText"));
        if (CaptureMode) hud.KillButton?.OverrideText($"{GetString("CopButtonText")}");
        else hud.KillButton?.OverrideText($"{GetString("KillButtonText")}");
    }

    public override string PlayerKnowTargetColor(PlayerControl seer, PlayerControl target)
    {
        if (target.Is(CustomRoles.CGrenadier)) return Main.roleColors[CustomRoles.CGrenadier];

        if (target.Is(CustomRoles.Cop) || target.GetRoleClass() is Disguiser d && d.AbilityTime.Item1) return Main.roleColors[CustomRoles.Cop];

        return Main.roleColors[CustomRoles.Robber];
    }
}

public class CGrenadier : Cop
{
    public override CustomRoles Role => CustomRoles.CGrenadier;
    private const int Id = CopsAndRobbers.Id + 60;

    public static OptionItem AbilityCooldown;
    public static OptionItem AbilityDuration;
    public static OptionItem AbilityLimit;
    public static OptionItem AbilityRadius;

    public static readonly Dictionary<byte, long> flashTrigger = [];

    public override void SetupCustomOption()
    {
        Options.SetupRoleOptions(Id, TabGroup.CrewmateRoles, Role, CustomGameMode.CopsAndRobbers);
        AbilityCooldown = FloatOptionItem.Create(Id + 10, GeneralOption.AbilityCooldown, new(0f, 180f, 2.5f), 30f, TabGroup.CrewmateRoles, false)
            .SetParent(Options.CustomRoleSpawnChances[Role])
            .SetValueFormat(OptionFormat.Seconds);
        AbilityDuration = FloatOptionItem.Create(Id + 11, GeneralOption.AbilityDuration, new(0f, 180f, 2.5f), 15f, TabGroup.CrewmateRoles, false)
            .SetParent(Options.CustomRoleSpawnChances[Role])
            .SetValueFormat(OptionFormat.Seconds);
        AbilityLimit = IntegerOptionItem.Create(Id + 12, GeneralOption.SkillLimitTimes, new(0, 15, 1), 3, TabGroup.CrewmateRoles, false)
            .SetParent(Options.CustomRoleSpawnChances[Role])
            .SetValueFormat(OptionFormat.Times);
        AbilityRadius = FloatOptionItem.Create(Id + 13, "AbilityRadius", new(0.5f, 100f, 0.5f), 4f, TabGroup.CrewmateRoles, false)
            .SetParent(Options.CustomRoleSpawnChances[Role])
            .SetValueFormat(OptionFormat.Multiplier);
    }

    public override void Init()
    {
        flashTrigger.Clear();
    }

    public override void Add(byte playerId)
    {
        CaptureState = (false, 0, null);
        CaptureMode = true;
        ReviveTime = 0;
        playerId.SetAbilityUseLimit(AbilityLimit.GetInt());
    }

    public override void UnShapeShiftButton(PlayerControl player)
    {
        if (player.HasAbilityCD()) return;
        if (player.GetAbilityUseLimit() < 1) return;

        player.RpcRemoveAbilityUse();
        player.RpcAddAbilityCD(includeDuration: true);

        foreach (var target in Main.EnumerateAlivePlayerControls())
        {
            if (target.PlayerId == player.PlayerId) continue;

            if (target.Is(CustomRoles.Cop) || target.Is(CustomRoles.CGrenadier) || target.inVent) continue;

            var pos = player.transform.position;
            var dis = GetDistance(pos, target.transform.position);
            if (dis > AbilityRadius.GetFloat()) continue;

            flashTrigger[target.PlayerId] = GetTimeStamp();
            target.MarkDirtySettings();
        }
    }

    public override void OnFixedUpdate(PlayerControl player, bool lowLoad, long nowTime, int timerLowLoad)
    {
        foreach (var target in Main.EnumerateAlivePlayerControls())
        {
            if (flashTrigger.ContainsKey(target.PlayerId) && nowTime - flashTrigger[target.PlayerId] > AbilityDuration.GetFloat())
            {
                flashTrigger.Remove(target.PlayerId);
                target.MarkDirtySettings();
            }
        }
        base.OnFixedUpdate(player, lowLoad, nowTime, timerLowLoad);
    }

    public override void SetAbilityButtonText(HudManager hud, byte playerId)
    {
        hud.AbilityButton?.OverrideText(GetString("GrenadierVentButtonText"));
        hud.KillButton?.OverrideText($"{GetString("CopButtonText")}");
    }
}

public class Robber : RoleBase
{
    public override CustomRoles Role => CustomRoles.Robber;
    public override CustomRoles ThisRoleBase => CustomRoles.Shapeshifter;
    public override Custom_RoleType ThisRoleType => Custom_RoleType.None;

    public long ReviveTime = 0;

    public override void Add(byte playerId)
    {
        ReviveTime = 0;
    }

    public override void ApplyGameOptions(IGameOptions opt, byte playerId)
    {
        opt.SetVision(false);
        opt.SetFloat(FloatOptionNames.ImpostorLightMod, CGrenadier.flashTrigger.ContainsKey(playerId) ? 0.05f : CopsAndRobbers.RobberVision.GetFloat());

        Main.AllPlayerSpeed[playerId] = CopsAndRobbers.CaptureList.Contains(playerId) ? Main.MinSpeed : Main.RealOptionsData.GetFloat(FloatOptionNames.PlayerSpeedMod);
        AURoleOptions.PlayerSpeedMod = CopsAndRobbers.CaptureList.Contains(playerId) ? Main.MinSpeed : Main.RealOptionsData.GetFloat(FloatOptionNames.PlayerSpeedMod);

        AURoleOptions.ShapeshifterCooldown = 1f;
    }

    public override bool CanUseSabotage(PlayerControl pc) => false;

    public override bool HasTasks(NetworkedPlayerInfo player, CustomRoles role, bool ForRecompute) => false;

    public override bool CanUseKillButton(PlayerControl pc) => CopsAndRobbers.RobberCanKillCop.GetBool() && !CopsAndRobbers.JewelList.Contains(pc.PlayerId) && !CopsAndRobbers.CaptureList.Contains(pc.PlayerId);

    public override void SetKillCooldown(byte id) => Main.AllPlayerKillCooldown[id] = CopsAndRobbers.RobberKillCooldown.GetFloat();

    public override bool CanUseImpostorVentButton(PlayerControl pc) => !CopsAndRobbers.JewelList.Contains(pc.PlayerId) && !CopsAndRobbers.CaptureList.Contains(pc.PlayerId);

    public override bool OnCheckReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo deadBody, PlayerControl killer)
    {
        return false;
    }

    public override void OnFixedUpdate(PlayerControl player, bool lowLoad, long nowTime, int timerLowLoad)
    {
        if (lowLoad) return;

        if (!player.IsAlive())
        {
            if (ReviveTime + CopsAndRobbers.RobberReviveCooldown.GetInt() < nowTime)
            {
                player.RpcRemoveAbilityCD();
                player.RpcAddAbilityCD();
                player.RpcRevive();
                player.RpcTeleport(CopsAndRobbers.Bag.Position, revive: true);
            }
        }
    }

    public override void UnShapeShiftButton(PlayerControl player)
    {
        if (CopsAndRobbers.CaptureList.Contains(player.PlayerId)) return;

        var index = CopsAndRobbers.Jewel.FindIndex(location => !CopsAndRobbers.JewelList.Contains(player.PlayerId) && GetDistance(player.GetCustomPosition(), location.Position) <= 1f);

        if (index >= 0)
        {
            var location = CopsAndRobbers.Jewel[index];
            CopsAndRobbers.JewelList.Add(player.PlayerId);
            location.Jewel.Despawn();
            player.Notify(GetString("C&R.FindJewel"));
            SendRPC(player, 1);
            NotifyRoles(SpecifyTarget: player, ForceLoop: false, SendOption: SendOption.None);
            CopsAndRobbers.Jewel.RemoveAt(index);
            return;
        }

        if (CopsAndRobbers.JewelList.Contains(player.PlayerId) && GetDistance(player.GetCustomPosition(), CopsAndRobbers.Bag.Position) <= 1f)
        {
            CopsAndRobbers.JewelList.Remove(player.PlayerId);
            CopsAndRobbers.NumJewels++;
            player.Notify(GetString("C&R.StealJewel"));

            CreateNewPopup(player, GetString("C&R.PrefabStealJewel"));

            SendRPC(player, 2);
            NotifyRoles(SpecifyTarget: player, ForceLoop: false, SendOption: SendOption.None);
            return;
        }

        if (player.Is(CustomRoles.Robber) && CopsAndRobbers.CaptureList.Any() && !CopsAndRobbers.CaptureList.Contains(player.PlayerId) && !player.HasAbilityCD() && GetDistance(player.GetCustomPosition(), CopsAndRobbers.Prison.Position) <= 1f)
        {
            var targetId = CopsAndRobbers.CaptureList[0];
            var target = targetId.GetPlayer();
            CopsAndRobbers.CaptureList.Remove(targetId);
            player.RpcAddAbilityCD();
            player.Notify(GetString("HelpJailbreak"));
            target.Notify(GetString("YouJailbreak"));
            target.MarkDirtySettings();
            Camouflage.PlayerSkins[targetId].ColorId = 6;
            target.SetNewOutfit(Camouflage.PlayerSkins[targetId]);
            target.RpcTeleport(CopsAndRobbers.Bag.Position);

            CreateNewPopup(target, GetString("C&R.PrefabJailbreak"));

            SendRPC(player, 3, targetId);
        }
    }

    public override bool OnCheckMurderAsKiller(PlayerControl killer, PlayerControl target)
    {
        if (target.GetRoleClass() is Cop c)
        {
            if (c.ReviveTime + CopsAndRobbers.CopReviveCooldown.GetInt() + CopsAndRobbers.CopInvincibilityCooldownAfterRevive.GetInt() > TimeStamp) return false;
        }
        if (target.Is(CustomRoles.Robber) || target.Is(CustomRoles.Disguiser)) return false;
        if (CopsAndRobbers.RobberCanKillCop.GetBool()) return true;
        else return false;
    }

    public override void OnMurderPlayerAsTarget(PlayerControl killer, PlayerControl target, bool inMeeting, bool isSuicide)
    {
        ReviveTime = GetTimeStamp();

        base.OnMurderPlayerAsTarget(killer, target, inMeeting, isSuicide);
    }

    public void SendRPC(PlayerControl player, int id = 0, byte targetId = 255)
    {
        var writer = MessageWriter.Get(SendOption.Reliable);
        writer.Write(player.PlayerId);
        writer.Write(id);
        writer.Write(targetId);
        RpcUtils.LateBroadcastReliableMessage(new RpcSyncRoleSkill(PlayerControl.LocalPlayer.NetId, _Player.NetId, writer));
    }

    public override void ReceiveRPC(MessageReader reader, PlayerControl pc)
    {
        var playerId = reader.ReadByte();
        var id = reader.ReadInt32();
        var targetId = reader.ReadByte();

        var player = playerId.GetPlayer();
        var target = targetId.GetPlayer();

        switch (id)
        {
            case 1:
                CopsAndRobbers.JewelList.Add(player.PlayerId);
                break;
            case 2:
                CopsAndRobbers.JewelList.Remove(player.PlayerId);
                CopsAndRobbers.NumJewels++;
                CreateNewPopup(player, GetString("C&R.PrefabStealJewel"));
                break;
            case 3:
                CopsAndRobbers.CaptureList.Remove(targetId);
                if (targetId != 255)
                {
                    CreateNewPopup(target, GetString("C&R.PrefabJailbreak"));
                }
                break;
        }
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen, bool isForMeeting = false)
    {
        if (seer.PlayerId == seen.PlayerId && CopsAndRobbers.JewelList.Contains(seer.PlayerId))
        {
            return ColorString(new Color32(80, 200, 120, byte.MaxValue), "◆");
        }

        return "";
    }

    public override string GetMarkOthers(PlayerControl seer, PlayerControl seen, bool isForMeeting = false)
    {
        if (seer.PlayerId == seen.PlayerId) return "";

        if (CopsAndRobbers.JewelList.Contains(seen.PlayerId))
        {
            return ColorString(new Color32(80, 200, 120, byte.MaxValue), "◆");
        }

        return "";
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        var sb = new StringBuilder();
        if (!seer.IsModded())
        {
            sb.Append(new CopsAndRobbers().GetGameState(null, false).Trim());
            sb.AppendLine();
        }
        sb.Append(GetAbilityTimeDisplay(seer, seen));
        return sb.ToString();
    }

    public override void SetAbilityButtonText(HudManager hud, byte playerId)
    {
        hud.AbilityButton?.OverrideText(GetString("ArchaeologistVentButtonText"));
    }

    public override string PlayerKnowTargetColor(PlayerControl seer, PlayerControl target) => Main.roleColors[target.GetCustomRole()];
}

public class Disguiser : Robber
{
    public override CustomRoles Role => CustomRoles.Disguiser;
    private const int Id = CopsAndRobbers.Id + 40;

    public static OptionItem AbilityCooldown;
    public static OptionItem AbilityDuration;
    public static OptionItem AbilityLimit;

    public (bool, float) AbilityTime = (false, 0f);

    public override void SetupCustomOption()
    {
        Options.SetupRoleOptions(Id, TabGroup.ImpostorRoles, CustomRoles.Disguiser, CustomGameMode.CopsAndRobbers);
        AbilityCooldown = FloatOptionItem.Create(Id + 10, GeneralOption.AbilityCooldown, new(0f, 180f, 2.5f), 30f, TabGroup.ImpostorRoles, false)
            .SetParent(Options.CustomRoleSpawnChances[CustomRoles.Disguiser])
            .SetValueFormat(OptionFormat.Seconds);
        AbilityDuration = FloatOptionItem.Create(Id + 11, GeneralOption.AbilityDuration, new(0f, 180f, 2.5f), 15f, TabGroup.ImpostorRoles, false)
            .SetParent(Options.CustomRoleSpawnChances[CustomRoles.Disguiser])
            .SetValueFormat(OptionFormat.Seconds);
        AbilityLimit = IntegerOptionItem.Create(Id + 12, GeneralOption.SkillLimitTimes, new(0, 15, 1), 3, TabGroup.ImpostorRoles, false)
            .SetParent(Options.CustomRoleSpawnChances[CustomRoles.Disguiser])
            .SetValueFormat(OptionFormat.Times);
    }

    public override void Add(byte playerId)
    {
        ReviveTime = 0;
        playerId.SetAbilityUseLimit(AbilityLimit.GetInt());
        AbilityTime = (false, 0f);
    }

    public override void UnShapeShiftButton(PlayerControl player)
    {
        if (CopsAndRobbers.CaptureList.Contains(player.PlayerId)) return;

        var index = CopsAndRobbers.Jewel.FindIndex(location => !CopsAndRobbers.JewelList.Contains(player.PlayerId) && GetDistance(player.GetCustomPosition(), location.Position) <= 1f);

        if (index >= 0)
        {
            var location = CopsAndRobbers.Jewel[index];
            CopsAndRobbers.JewelList.Add(player.PlayerId);
            location.Jewel.Despawn();
            player.Notify(GetString("C&R.FindJewel"));
            SendRPC(player, 1);
            NotifyRoles(SpecifyTarget: player, ForceLoop: false, SendOption: SendOption.None);
            CopsAndRobbers.Jewel.RemoveAt(index);
            return;
        }

        if (CopsAndRobbers.JewelList.Contains(player.PlayerId) && GetDistance(player.GetCustomPosition(), CopsAndRobbers.Bag.Position) <= 1f)
        {
            CopsAndRobbers.JewelList.Remove(player.PlayerId);
            CopsAndRobbers.NumJewels++;
            player.Notify(GetString("C&R.StealJewel"));

            CreateNewPopup(player, GetString("C&R.PrefabStealJewel"));

            SendRPC(player, 2);
            NotifyRoles(SpecifyTarget: player, ForceLoop: false, SendOption: SendOption.None);
            return;
        }

        if (player.GetAbilityUseLimit() > 0 && !player.HasAbilityCD())
        {
            player.RpcSetColorV2(1);
            AbilityTime = (true, AbilityDuration.GetFloat());
            SendRPC(player, 4);
            NotifyRoles(SpecifyTarget: player, ForceLoop: false, SendOption: SendOption.None);
            player.RpcRemoveAbilityUse();
            player.RpcAddAbilityCD(includeDuration: true);
        }
    }

    public override void OnFixedUpdate(PlayerControl player, bool lowLoad, long nowTime, int timerLowLoad)
    {
        if (AbilityTime.Item1)
        {
            AbilityTime.Item2 -= Time.fixedDeltaTime;
            if (AbilityTime.Item2 <= 0)
            {
                if (!CopsAndRobbers.CaptureList.Contains(player.PlayerId))
                {
                    player.RpcSetColorV2(6);
                }
                AbilityTime = (false, 0f);
                SendRPC(player, 4);
                NotifyRoles(SpecifyTarget: player, ForceLoop: false, SendOption: SendOption.None);
            }
        }
        base.OnFixedUpdate(player, lowLoad, nowTime, timerLowLoad);
    }

    public new void SendRPC(PlayerControl player, int id = 0, byte targetId = 255)
    {
        var writer = MessageWriter.Get(SendOption.Reliable);
        writer.Write(player.PlayerId);
        writer.Write(id);
        writer.Write(targetId);
        writer.Write(AbilityTime.Item1);
        writer.Write(AbilityTime.Item2);
        RpcUtils.LateBroadcastReliableMessage(new RpcSyncRoleSkill(PlayerControl.LocalPlayer.NetId, _Player.NetId, writer));
    }

    public override void ReceiveRPC(MessageReader reader, PlayerControl pc)
    {
        var playerId = reader.ReadByte();
        var id = reader.ReadInt32();
        var targetId = reader.ReadByte();

        var player = playerId.GetPlayer();
        var target = targetId.GetPlayer();

        switch (id)
        {
            case 1:
                CopsAndRobbers.JewelList.Add(player.PlayerId);
                break;
            case 2:
                CopsAndRobbers.JewelList.Remove(player.PlayerId);
                CopsAndRobbers.NumJewels++;
                CreateNewPopup(player, GetString("C&R.PrefabStealJewel"));
                break;
            case 3:
                CopsAndRobbers.CaptureList.Remove(targetId);
                if (targetId != 255)
                {
                    CreateNewPopup(target, GetString("C&R.PrefabJailbreak"));
                }
                break;
            case 4:
                AbilityTime = (reader.ReadBoolean(), reader.ReadSingle());
                break;
        }
    }
}