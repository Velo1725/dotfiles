using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace api.Model;

public static class ProgrammingCardHandler
{
    public static void ExecuteRobotMove(Game game, ProgrammingCard pCard, Robot robot, Dictionary<Robot, (List<string>, List<Position>)> AffectedRobots, int rindex)
    {
        AddAffectedRobots(AffectedRobots, robot, pCard.Type.ToString());
        switch (pCard.Type)
        {
            case ProgrammingCardType.Move1:
                handleForwardMove(robot.Direction, game.Course, robot, game.Players, AffectedRobots, null);
                break;
            case ProgrammingCardType.Move2:
                repeatForwardMove(robot.Direction, game.Course, robot, game.Players, AffectedRobots, 2);
                break;
            case ProgrammingCardType.Move3:
                repeatForwardMove(robot.Direction, game.Course, robot, game.Players, AffectedRobots, 3);
                break;
            case ProgrammingCardType.TurnRight:
                Movement.TurnRight(robot);
                break;
            case ProgrammingCardType.TurnLeft:
                Movement.TurnLeft(robot);
                break;
            case ProgrammingCardType.UTurn:
                Movement.UTurn(robot);
                break;
            case ProgrammingCardType.Backup:
                handleBackwardMove(game.Course, robot, game.Players, AffectedRobots);
                break;
            case ProgrammingCardType.PowerUp:
                robot.PlayerMat.UpdateEnergy(1);
                break;
            case ProgrammingCardType.Again:
                if (rindex == 0)
                {
                    throw new Exception("Again card cannot be placed in first register");
                }
                NonUpgradeCard previousProgramming = robot.PlayerMat.GetRegister()[rindex - 1];
                switch (previousProgramming)
                {
                    case ProgrammingCard p:
                        ExecuteRobotMove(game, p, robot, AffectedRobots, rindex);
                        break;
                    case SpecialProgrammingCard p:

                    case DamageCard d:
                        DamageCardHandler.DrawTopOfCard(game, robot, AffectedRobots, rindex);
                        break;
                }
                break;
        }
    }

    public static void AddAffectedRobots(Dictionary<Robot, (List<string>, List<Position>)> AffectedRobots, Robot robot, string action)
    {
        if (!AffectedRobots.ContainsKey(robot))
        {
            AffectedRobots[robot] = (new List<string>(), new List<Position>());
        }
        AffectedRobots[robot].Item1.Add(action);
    }
    public static void AddAffectedRobotsPosition(
        Dictionary<Robot, (List<string>, List<Position>)> AffectedRobots,
        Robot robot,
        Position position)
    {
        if (!AffectedRobots.ContainsKey(robot))
        {
            AffectedRobots[robot] = (new List<string>(), new List<Position>());
        }

        // store a copy of the position, not the reference
        AffectedRobots[robot].Item2.Add(new Position(position.X, position.Y));
    }

    //Return true if robot can be moved forward.
    public static bool handleForwardMove(Direction dir, Course course, Robot robot, List<Robot> robots, Dictionary<Robot, (List<string>, List<Position>)> affectedRobots, Action<Robot, string, Position?>? recordObstacleAction)
    {
        if (WallAhead(course, robot.Position, dir))
        {
            return false;
        }
        // find robot ahead (if any)
        Robot? playerAhead = PlayerAhead(robot.Position, dir, robots);
        if (playerAhead != null)
        {
            // before pushing, check if THAT robot is blocked by wall or another robot blocked by wall
            if (!handleForwardMove(dir, course, playerAhead, robots, affectedRobots, recordObstacleAction))
                return false;
        }

        var newPos = Movement.NextTile(robot.Position, dir);
        robot.Position = newPos;

        if (recordObstacleAction != null)
        {
            recordObstacleAction(robot, "move", robot.Position);
            if (!WithinBounds(course, robot.Position))
                handleReboot(robot, course, robots, affectedRobots);
            handleDitch(course, robot, robots, affectedRobots);
            return true;
        }

        AddAffectedRobots(affectedRobots, robot, "move");
        AddAffectedRobotsPosition(affectedRobots, robot, newPos);
        if (!WithinBounds(course, robot.Position))
            handleReboot(robot, course, robots, affectedRobots);

        handleDitch(course, robot, robots, affectedRobots);
        return true;
    }

    public static bool WallAhead(Course course, Position pos, Direction dir)
    {
        var current = course.ObstaclesAt(pos);
        var nextTile = Movement.NextTile(pos, dir);
        var next = course.ObstaclesAt(nextTile);

        // Check if current tile has a wall facing same way // TODO: spørg joschka
        DirectedObstacle? currentObstacle = (DirectedObstacle?)current.FirstOrDefault(o => o.Type == ObstacleType.Wall || o.Type == ObstacleType.BoardLaser || o.Type == ObstacleType.PushPanel);
        if (currentObstacle != null && (currentObstacle.Type == ObstacleType.Wall || currentObstacle.Type == ObstacleType.BoardLaser || currentObstacle.Type == ObstacleType.PushPanel)
            && ((DirectedObstacle)currentObstacle).Direction == dir)
            return true;

        Direction oppositeDir = dir switch
        {
            Direction.Up => Direction.Down,
            Direction.Down => Direction.Up,
            Direction.Left => Direction.Right,
            Direction.Right => Direction.Left,
            _ => throw new ArgumentOutOfRangeException()
        };

        // Check if next tile has a wall facing opposite way or antenna
        DirectedObstacle? nextObstacle = (DirectedObstacle?)next.FirstOrDefault(o => o.Type == ObstacleType.Wall || o.Type == ObstacleType.BoardLaser || o.Type == ObstacleType.PushPanel);
        if (nextObstacle != null && (nextObstacle.Type == ObstacleType.Wall || nextObstacle.Type == ObstacleType.BoardLaser || nextObstacle.Type == ObstacleType.PushPanel)
                && nextObstacle.Direction == oppositeDir)
            return true;
        if (next.Any(o => o.Type == ObstacleType.Antenna)) return true;

        return false;
    }
    public static void repeatForwardMove(Direction dir, Course course, Robot robot, List<Robot> robots, Dictionary<Robot, (List<string>, List<Position>)> affectedRobots, int times)
    {
        for (int i = 0; i < times; i++)
        {
            if (robot.Rebooting == true)
            {
                break;
            }
            if (!handleForwardMove(dir, course, robot, robots, affectedRobots, null))
            {
                break;
            }
        }
    }
    public static void handleBackwardMove(Course course, Robot robot, List<Robot> robots, Dictionary<Robot, (List<string>, List<Position>)> affectedRobots)
    {
        Movement.UTurn(robot);
        handleForwardMove(robot.Direction, course, robot, robots, affectedRobots, null);
        Movement.UTurn(robot);
    }


    public static Robot? PlayerAhead(Position pos, Direction dir, List<Robot> robots)
    {
        // Determine the position directly in front of pos
        Position nextPos = Movement.NextTile(pos, dir);

        // Look for a robot whose position matches nextPos
        foreach (Robot r in robots)
        {
            if (r.Position.X == nextPos.X && r.Position.Y == nextPos.Y)
            {
                return r;
            }
        }

        return null;
    }

    public static void handleDitch(Course course, Robot robot, List<Robot> robots, Dictionary<Robot, (List<string>, List<Position>)> affectedRobots)
    {
        List<Obstacle> obstacles = course.ObstaclesAt(robot.Position);

        if (obstacles.Any(o => o.Type == ObstacleType.Ditch))
        {
            handleReboot(robot, course, robots, affectedRobots);
        }
    }
    public static bool WithinBounds(Course course, Position pos)
    {
        return course.Obstacles.Any(o =>
            o.Position.X == pos.X &&
            o.Position.Y == pos.Y);
    }


    public static void handleReboot(Robot robot, Course course, List<Robot> robots, Dictionary<Robot, (List<string>, List<Position>)> affectedRobots)
    {
        if (!robot.Rebooting)
        {
            robot.Die();
            robot.AddDamageCard(InfiniteDamageCardDecks.DrawSpamCard());
            robot.AddDamageCard(InfiniteDamageCardDecks.DrawSpamCard());
        }
        DirectedObstacle rebootToken = GetNearestRebootToken(course, robot);
        foreach (Robot r in robots)
        {
            if (r.Position == rebootToken.Position)
            {
                if (!handleForwardMove(rebootToken.Direction, course, r, robots, affectedRobots, null))
                {
                    RandomDirectionPusher(r, course, robots, affectedRobots);
                }
                break;
            }
        }
        robot.Position = rebootToken.Position;
        robot.Direction = rebootToken.Direction;
        AddAffectedRobots(affectedRobots, robot, "Died");
        AddAffectedRobotsPosition(affectedRobots, robot, rebootToken.Position);
    }

    public static void RandomDirectionPusher(Robot robot, Course course, List<Robot> robots, Dictionary<Robot, (List<string>, List<Position>)> affectedRobots)
    {
        var directions = new List<Direction> { Direction.Up, Direction.Down, Direction.Left, Direction.Right };
        var random = new Random();
        directions = directions.OrderBy(_ => random.Next()).ToList();
        foreach (var dir in directions)
        {
            if (handleForwardMove(dir, course, robot, robots, affectedRobots, null))
            {
                return;
            }
        }
    }

    public static DirectedObstacle GetNearestRebootToken(Course course, Robot robot)
    {
        List<DirectedObstacle> rebootTokens = new List<DirectedObstacle>();
        foreach (var obstacle in course.Obstacles)
        {
            if (obstacle.Type == ObstacleType.RebootToken)
            {
                rebootTokens.Add((DirectedObstacle)obstacle);
            }
        }
        return rebootTokens.OrderBy(o => o.Position.ManhattanDistance(robot.Position)).First();
    }
}
