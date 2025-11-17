
namespace api.Model;

public static class ActionHandler
{
    public static List<(Robot, (List<string>, List<Position>))> HandleRobotRegister(Game game, Robot robot, int rindex, string? choice = null)
    {
        var AffectedRobots = new Dictionary<Robot, (List<string>, List<Position>)>();
        var register = robot.PlayerMat.GetRegister();

        NonUpgradeCard card = register[rindex];
        switch (card)
        {
            case ProgrammingCard p:
                ProgrammingCardHandler.ExecuteRobotMove(game, p, robot, AffectedRobots, rindex);
                break;
            case SpecialProgrammingCard p:
                SpecialProgrammingCardHandler.ExecuteSpecialProgrammingCard(game, p, robot, AffectedRobots, rindex, choice);
                break;
            case DamageCard d:
                DamageCardHandler.ExecuteDamageCard(game, d, robot, AffectedRobots, rindex);
                break;
        }
        List<(Robot robot, (List<string> actions, List<Position> positions))> affectedList = AffectedRobots
        .Select(kvp => (kvp.Key, kvp.Value))
        .ToList();
        return affectedList;
    }
}