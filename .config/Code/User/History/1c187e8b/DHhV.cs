namespace api.Model;

public static class DamageCardHandler
{
    public static void ExecuteDamageCard
    (Game game, DamageCard dCard, Robot robot, Dictionary<Robot, (List<string>, List<Position>)> AffectedRobots, int rindex)
    {
        ProgrammingCardHandler.AddAffectedRobots(AffectedRobots, robot, dCard.Type.ToString());
        robot.UseDamageCard(dCard, rindex);
        switch (dCard.Type)
        {
            case DamageCardType.Spam:
                Spam(game, robot, AffectedRobots, rindex);
                break;
            case DamageCardType.TrojanHorse:
                TrojanHorse(game, robot, AffectedRobots, rindex);
                break;
            case DamageCardType.Worm:
                Worm(robot, game.Course, game.Players, AffectedRobots);
                break;
            case DamageCardType.Virus:
                Virus(game, robot, AffectedRobots, rindex);
                break;
        }
    }
    public static void Spam(Game game, Robot robot, Dictionary<Robot, (List<string>, List<Position>)> AffectedRobots, int rindex)
    {
        DrawTopOfCard(game, robot, AffectedRobots, rindex);
    }

    public static void Virus(Game game, Robot robot, Dictionary<Robot, (List<string>, List<Position>)> AffectedRobots, int rindex)
    {
        foreach (var r in game.Players)
        {
            if (r != robot)
            {
                if (r.Rebooting == false && robot.Position.ManhattanDistance(r.Position) <= 6)
                {
                    r.AddDamageCard(InfiniteDamageCardDecks.DrawVirusCard());
                    ProgrammingCardHandler.AddAffectedRobots(AffectedRobots, r, DamageCardType.Virus.ToString());
                }
            }
        }
        DrawTopOfCard(game, robot, AffectedRobots, rindex);
    }

    public static void Worm(Robot robot, Course course, List<Robot> robots, Dictionary<Robot, (List<string>, List<Position>)> affectedRobots)
    {
        ProgrammingCardHandler.handleReboot(robot, course, robots, affectedRobots);
    }
    public static void TrojanHorse(Game game, Robot robot, Dictionary<Robot, (List<string>, List<Position>)> AffectedRobots, int rindex)
    {
        robot.AddDamageCard(InfiniteDamageCardDecks.DrawSpamCard());
        robot.AddDamageCard(InfiniteDamageCardDecks.DrawSpamCard());
        DrawTopOfCard(game, robot, AffectedRobots, rindex);
    }
    public static void DrawTopOfCard(Game game, Robot robot, Dictionary<Robot, (List<string>, List<Position>)> AffectedRobots, int rindex)
    {
        var card = robot.DrawTopOfDeckCard();
        switch (card)
        {
            case ProgrammingCard p:
                ProgrammingCardHandler.ExecuteRobotMove(game, p, robot, AffectedRobots, rindex);
                break;
            case DamageCard d:
                ExecuteDamageCard(game, d, robot, AffectedRobots, rindex);
                break;
        }
    }
}