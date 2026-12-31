using AmongUs.GameOptions;
using static TONE.Options;

namespace TONE.Roles._Ghosts_.Crewmate;

internal class NoiseAngel : RoleBase
{
    //===========================SETUP================================\\
    public override CustomRoles Role => CustomRoles.NoiseAngel;
    private const int Id = 35100;
    public override bool IsExperimental => true;
    public override CustomRoles ThisRoleBase => CustomRoles.GuardianAngel;
    public override Custom_RoleType ThisRoleType => Custom_RoleType.CrewmateGhosts;
    //==================================================================\\

    private static OptionItem AbilityCooldown;
    public static OptionItem AbilityDuration;

    public static readonly Dictionary<byte, long> NoiseTimer = [];

    public override void SetupCustomOption()
    {
        SetupRoleOptions(Id, TabGroup.CrewmateRoles, Role);
        AbilityCooldown = FloatOptionItem.Create(Role, Id + 10, GeneralOption.AbilityCooldown, new(2.5f, 120f, 2.5f), 35f, false)
            .SetValueFormat(OptionFormat.Seconds);
        AbilityDuration = IntegerOptionItem.Create(Role, Id + 11, GeneralOption.AbilityDuration, new(1, 120, 1), 10, false)
            .SetValueFormat(OptionFormat.Seconds);
    }
    public override void Init()
    {
        NoiseTimer.Clear();
    }
    public override void ApplyGameOptions(IGameOptions opt, byte playerId)
    {
        AURoleOptions.GuardianAngelCooldown = AbilityCooldown.GetFloat();
    }
    public override bool OnCheckProtect(PlayerControl angel, PlayerControl target)
    {
        angel.RpcResetAbilityCooldown();
        NoiseTimer[target.PlayerId] = Utils.GetTimeStamp();
        return false;
    }
    public override void OnReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        NoiseTimer.Clear();
    }
    public static bool HasNoise(PlayerControl target) => NoiseTimer.TryGetValue(target.PlayerId, out var time) && time + AbilityDuration.GetInt() > Utils.GetTimeStamp();
}
