using TONE.Roles.AddOns.Common;
using TONE.Roles.Core;
using static TONE.Translator;

namespace TONE.Roles.Neutral;

internal class Revenant : RoleBase
{
    //===========================SETUP================================\\
    public override CustomRoles Role => CustomRoles.Revenant;
    private const int Id = 30200;
    public static bool HasEnabled => CustomRoleManager.HasEnabled(CustomRoles.Revenant);
    public override CustomRoles ThisRoleBase => CustomRoles.Crewmate;
    public override Custom_RoleType ThisRoleType => Custom_RoleType.NeutralBenign;
    //==================================================================\\

    public override void SetupCustomOption()
    {
        Options.SetupRoleOptions(Id, TabGroup.NeutralRoles, CustomRoles.Revenant);
    }

    public override bool OnCheckMurderAsTarget(PlayerControl killer, PlayerControl target)
    {
        var addon = killer.GetBetrayalAddon(true);
        var role = killer.GetCustomRole();
        if (role.IsTNA()) return false;

        target.GetRoleClass()?.OnRemove(target.PlayerId);
        target.RpcSetCustomRole(role);
        if (Lovers.GetLoverId(target) != killer.PlayerId) target.RpcChangeRoleBasis(role);
        target.GetRoleClass()?.OnAdd(target.PlayerId);

        if (killer.GetBetrayalAddon() != CustomRoles.NotAssigned)
            target.RpcSetCustomRole(addon);

        target.Notify(string.Format(GetString("RevenantTargeted"), Utils.GetRoleName(role)));

        killer.RpcMurderPlayer(killer);
        killer.SetRealKiller(target);

        target.ResetKillCooldown();
        target.SetKillCooldown(forceAnime: true);

        return false;
    }
}
