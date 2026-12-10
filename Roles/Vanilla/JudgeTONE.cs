using AmongUs.GameOptions;
using TONE.Modules;

namespace TONE.Roles.Vanilla;

internal class JudgeTONE : RoleBase
{
    //===========================SETUP================================\\
    public override CustomRoles Role => CustomRoles.JudgeTONE;
    private const int Id = 34600;
    public override CustomRoles ThisRoleBase => CustomRoles.Judge;
    public override Custom_RoleType ThisRoleType => Custom_RoleType.CrewmateVanilla;
    //==================================================================\\

    public static OptionItem JudgeTaskRequirementPercentage;
    private static OptionItem AbilityLimit;
    private static OptionItem CanTrialMadmate;
    private static OptionItem CanTrialCharmed;
    private static OptionItem CanTrialSidekick;
    private static OptionItem CanTrialInfected;
    private static OptionItem CanTrialContagious;
    private static OptionItem CanTrialEnchanted;
    private static OptionItem CanTrialCrewKilling;
    private static OptionItem CanTrialNeutralB;
    private static OptionItem CanTrialNeutralK;
    private static OptionItem CanTrialNeutralE;
    private static OptionItem CanTrialNeutralC;
    private static OptionItem CanTrialNeutralA;
    private static OptionItem CanTrialCoven;
    private static OptionItem CanTrialAdmired;
    enum OptionName
    {
        JusticeCanTrialMadmate,
        JusticeCanTrialCharmed,
        JusticeCanTrialSidekick,
        JusticeCanTrialInfected,
        JusticeCanTrialContagious,
        JusticeCanTrialEnchanted,
        JusticeCanTrialnCrewKilling,
        JusticeCanTrialNeutralB,
        JusticeCanTrialNeutralE,
        JusticeCanTrialNeutralC,
        JusticeCanTrialNeutralK,
        JusticeCanTrialNeutralA,
        JusticeCanTrialCoven,
        JusticeCanTrialAdmired
    }

    public override void SetupCustomOption()
    {
        Options.SetupRoleOptions(Id, TabGroup.CrewmateRoles, CustomRoles.JudgeTONE);
        JudgeTaskRequirementPercentage = IntegerOptionItem.Create(Role, Id + 2, GeneralOption.JudgeBase_JudgeTaskRequirementPercentage, new(0, 100, 5), 50, false)
            .SetValueFormat(OptionFormat.Percent);
        AbilityLimit = IntegerOptionItem.Create(Role, Id + 3, GeneralOption.SkillLimitTimes, new(1, 15, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);
        CanTrialMadmate = BooleanOptionItem.Create(Role, Id + 4, OptionName.JusticeCanTrialMadmate, true, false);
        CanTrialCharmed = BooleanOptionItem.Create(Role, Id + 5, OptionName.JusticeCanTrialCharmed, true, false);
        CanTrialSidekick = BooleanOptionItem.Create(Role, Id + 6, OptionName.JusticeCanTrialSidekick, true, false);
        CanTrialInfected = BooleanOptionItem.Create(Role, Id + 7, OptionName.JusticeCanTrialInfected, true, false);
        CanTrialContagious = BooleanOptionItem.Create(Role, Id + 8, OptionName.JusticeCanTrialContagious, true, false);
        CanTrialEnchanted = BooleanOptionItem.Create(Role, Id + 9, OptionName.JusticeCanTrialEnchanted, true, false);
        CanTrialCrewKilling = BooleanOptionItem.Create(Role, Id + 10, OptionName.JusticeCanTrialnCrewKilling, false, false);
        CanTrialNeutralB = BooleanOptionItem.Create(Role, Id + 11, OptionName.JusticeCanTrialNeutralB, true, false);
        CanTrialNeutralE = BooleanOptionItem.Create(Role, Id + 12, OptionName.JusticeCanTrialNeutralE, true, false);
        CanTrialNeutralC = BooleanOptionItem.Create(Role, Id + 13, OptionName.JusticeCanTrialNeutralC, true, false);
        CanTrialNeutralK = BooleanOptionItem.Create(Role, Id + 14, OptionName.JusticeCanTrialNeutralK, true, false);
        CanTrialNeutralA = BooleanOptionItem.Create(Role, Id + 15, OptionName.JusticeCanTrialNeutralA, true, false);
        CanTrialCoven = BooleanOptionItem.Create(Role, Id + 16, OptionName.JusticeCanTrialCoven, true, false);
        CanTrialAdmired = BooleanOptionItem.Create(Role, Id + 17, OptionName.JusticeCanTrialAdmired, false, false);
    }

    public override void Add(byte playerId)
    {
        playerId.SetAbilityUseLimit(AbilityLimit.GetInt());
    }

    public override void ApplyGameOptions(IGameOptions opt, byte playerId)
    {
        AURoleOptions.JudgeTaskRequirementPercentage = JudgeTaskRequirementPercentage.GetInt();
    }

    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (_Player && _Player.IsAlive())
        {
            if (_Player.GetAbilityUseLimit() >= 1) _Player.RpcSetRoleDesync(RoleTypes.Judge, _Player.GetClientId());
            else _Player.RpcSetRoleDesync(RoleTypes.Crewmate, _Player.GetClientId());
        }
    }

    public static bool CanTrialTarget(PlayerControl target)
    {
        if (target.Is(CustomRoles.Trickster)) return false;
        if (target.Is(CustomRoles.Rascal)) return true;
        if (target.Is(CustomRoles.Narc)) return false;
        if (target.Is(CustomRoles.Admired) && !CanTrialAdmired.GetBool()) return false;

        if ((target.Is(CustomRoles.Sidekick) || target.Is(CustomRoles.Recruit)) && CanTrialSidekick.GetBool())
            return true;

        if ((target.GetCustomRole().IsMadmate() || target.Is(CustomRoles.Madmate)) && CanTrialMadmate.GetBool())
            return true;

        if (target.Is(CustomRoles.Infected) && CanTrialInfected.GetBool()) return true;
        if (target.Is(CustomRoles.Contagious) && CanTrialContagious.GetBool()) return true;
        if (target.Is(CustomRoles.Charmed) && CanTrialCharmed.GetBool()) return true;
        if (target.Is(CustomRoles.Enchanted) && CanTrialEnchanted.GetBool()) return true;

        var role = target.GetCustomRole();
        if (role.IsCrewKiller() && CanTrialCrewKilling.GetBool()) return true;
        if (role.IsNK() && CanTrialNeutralK.GetBool()) return true;
        if (role.IsNB() && CanTrialNeutralB.GetBool()) return true;
        if (role.IsNE() && CanTrialNeutralE.GetBool()) return true;
        if (role.IsNC() && CanTrialNeutralC.GetBool()) return true;
        if (role.IsNA() && CanTrialNeutralA.GetBool()) return true;
        if (role.IsCoven() && CanTrialCoven.GetBool()) return true;

        if (role.IsImpostor()) return true;

        return false;
    }

    [HarmonyPatch(typeof(JudgeRole), nameof(JudgeRole.OnMeetingStart))]
    class JudgeRoleOnMeetingStartPatch
    {
        public static void Postfix(JudgeRole __instance)
        {
            if (__instance.Player.AmOwner && __instance.Player.Is(CustomRoles.JudgeTONE))
                __instance.HasAnOverruleUse = __instance.Player.GetAbilityUseLimit() >= 1;
        }
    }
}
