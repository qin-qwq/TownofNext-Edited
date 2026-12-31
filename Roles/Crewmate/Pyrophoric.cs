using AmongUs.GameOptions;
using TONE.Modules;
using TONE.Roles.AddOns.Common;
using UnityEngine;
using static TONE.Options;
using static TONE.Translator;

namespace TONE.Roles.Crewmate;

internal partial class Pyrophoric : RoleBase
{
    //===========================SETUP================================\\
    public override CustomRoles Role => CustomRoles.Pyrophoric;
    private const int Id = 31900;
    public override CustomRoles ThisRoleBase => UsePets.GetBool() ? CustomRoles.Crewmate : CustomRoles.Engineer;
    public override Custom_RoleType ThisRoleType => Custom_RoleType.CrewmateSupport;
    public override bool BlockMoveInVent(PlayerControl pc) => true;
    //==================================================================\\

    public static OptionItem PyrophoricSkillCooldown;
    private static OptionItem PyrophoricVision;
    private static OptionItem PyrophoricKilledMeetings;
    private static OptionItem PyrophoricCanKill;
    private static OptionItem PyrophoricCanRevenge;

    private bool InPyrophoric;
    private bool Revenge;

    public override void SetupCustomOption()
    {
        SetupSingleRoleOptions(Id, TabGroup.CrewmateRoles, CustomRoles.Pyrophoric, 1, zeroOne: false);
        PyrophoricSkillCooldown = FloatOptionItem.Create(Id + 10, "PyrophoricSkillCooldown", new(5f, 180f, 2.5f), 25f, TabGroup.CrewmateRoles, false).SetParent(CustomRoleSpawnChances[CustomRoles.Pyrophoric])
            .SetValueFormat(OptionFormat.Seconds);
        PyrophoricVision = FloatOptionItem.Create(Id + 11, "PyrophoricVision", new(0f, 5f, 0.25f), 2.0f, TabGroup.CrewmateRoles, false).SetParent(CustomRoleSpawnChances[CustomRoles.Pyrophoric])
            .SetValueFormat(OptionFormat.Multiplier);
        PyrophoricKilledMeetings = IntegerOptionItem.Create(Id + 12, "PyrophoricKilledMeetings", new(1, 10, 1), 3, TabGroup.CrewmateRoles, false).SetParent(CustomRoleSpawnChances[CustomRoles.Pyrophoric])
            .SetValueFormat(OptionFormat.Times);
        PyrophoricCanKill = BooleanOptionItem.Create(Id + 13, "PyrophoricCanKill", true, TabGroup.CrewmateRoles, false).SetParent(CustomRoleSpawnChances[CustomRoles.Pyrophoric]);
        PyrophoricCanRevenge = BooleanOptionItem.Create(Id + 14, "PyrophoricCanRevenge", true, TabGroup.CrewmateRoles, false).SetParent(CustomRoleSpawnChances[CustomRoles.Pyrophoric]);
    }
    public override void Init()
    {
        InPyrophoric = false;
        Revenge = false;
    }
    public override void Add(byte playerId)
    {
        playerId.SetAbilityUseLimit(PyrophoricKilledMeetings.GetInt());
    }
    public override void ApplyGameOptions(IGameOptions opt, byte playerId)
    {
        AURoleOptions.EngineerCooldown = PyrophoricSkillCooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1;
        if (InPyrophoric)
        {
            opt.SetVision(false);
            opt.SetFloat(FloatOptionNames.CrewLightMod, PyrophoricVision.GetFloat());
            opt.SetFloat(FloatOptionNames.ImpostorLightMod, PyrophoricVision.GetFloat());
        }
        else
        {
            opt.SetVision(true);
            opt.SetFloat(FloatOptionNames.CrewLightMod, Main.DefaultCrewmateVision);
            opt.SetFloat(FloatOptionNames.ImpostorLightMod, Main.DefaultImpostorVision);
        }
    }
    public override void OnPet(PlayerControl pc)
    {
        OnEnterVent(pc, null);
    }
    public override void OnEnterVent(PlayerControl pc, Vent vent)
    {
        if (!InPyrophoric)
        {
            InPyrophoric = true;
            if (!DisableShieldAnimations.GetBool()) pc.RpcGuardAndKill(pc);
            pc.Notify(GetString("AbilityInUse"), 5f);
            pc.MarkDirtySettings();
        }
        else
        {
            pc.Notify(GetString("InPyrophoric"));
        }
    }
    public override void SetAbilityButtonText(HudManager hud, byte id)
    {
        hud.ReportButton.OverrideText(GetString("ReportButtonText"));
        if (!UsePets.GetBool())
        {
            hud.AbilityButton.buttonLabelText.text = GetString("PyrophoricVentButtonText");
        }
        else
        {
            hud.PetButton.buttonLabelText.text = GetString("PyrophoricVentButtonText");
        }
    }
    public override Sprite GetAbilityButtonSprite(PlayerControl player, bool shapeshifting)
    {
        if (!UsePets.GetBool()) return CustomButton.Get("Ignite");
        return null;
    }
    public override Sprite GetPetButtonSprite(PlayerControl player)
    {
        if (UsePets.GetBool()) return CustomButton.Get("Ignite");
        return null;
    }
    public override void OnCheckForEndVoting(PlayerState.DeathReason deathReason, params byte[] exileIds)
    {
        if (Revenge)
        {
            var pcList = Main.EnumerateAlivePlayerControls().Where(pc => pc.PlayerId != _Player.PlayerId && !Medic.IsProtected(pc.PlayerId) && !pc.GetCustomRole().IsTNA() &&
                !pc.Is(CustomRoles.Necromancer) && !pc.Is(CustomRoles.PunchingBag) && !pc.Is(CustomRoles.Solsticer) && !(pc.Is(CustomRoles.Mini) && Mini.Age < 18) &&
                !Main.AfterMeetingDeathPlayers.ContainsKey(pc.PlayerId)).ToList();

            if (pcList.Any())
            {
                PlayerControl re = pcList.RandomElement();
                re.SetRealKiller(_Player);
                CheckForEndVotingPatch.TryAddAfterMeetingDeathPlayers(PlayerState.DeathReason.Revenge, [re.PlayerId]);
                Revenge = false;
            }
        }
    }
    public override void AfterMeetingTasks()
    {
        if (InPyrophoric)
        {
            if (_Player && _Player.IsAlive())
            {
                _Player.RpcRemoveAbilityUse();
                if (_Player.GetAbilityUseLimit() <= 0)
                {
                    _Player.SetDeathReason(PlayerState.DeathReason.Torched);
                    _Player.SetRealKiller(_Player);
                    _Player.RpcExileV3();
                }
            }
        }
    }
    public override void OnMurderPlayerAsTarget(PlayerControl killer, PlayerControl target, bool inMeeting, bool isSuicide)
    {
        if (inMeeting) return;
        if (target.IsDisconnected()) return;
        if (!PyrophoricCanKill.GetBool()) return;
        if (!InPyrophoric) return;
        if (isSuicide || !killer || !target) return;

        killer.SetDeathReason(PlayerState.DeathReason.Torched);
        killer.RpcMurderPlayer(killer);
        killer.SetRealKiller(target);
    }
    public override void CheckExile(NetworkedPlayerInfo exiled, ref bool DecidedWinner, bool isMeetingHud, ref string name)
    {
        if (!PyrophoricCanRevenge.GetBool()) return;
        if (!InPyrophoric) return;
        if (!isMeetingHud) return;

        name += string.Format(GetString("SomeoneMissing"));
        Revenge = true;
    }
}
