namespace Omaga1
{
    public enum SpecialTeamKind
    {
        None = 0,
        HammerDown = 1,
        LawLeftHand = 2,
    }

    public enum SpecialMemberRank
    {
        None = 0,
        Commander = 1,
        Sergeant = 2,
        Soldier = 3,
    }

    public sealed class SpecialMemberState
    {
        public SpecialMemberState(SpecialTeamKind team, SpecialMemberRank rank)
        {
            Team = team;
            Rank = rank;
        }

        public SpecialTeamKind Team { get; private set; }

        public SpecialMemberRank Rank { get; private set; }

        public bool CommanderSkillUsed { get; set; }
    }
}
