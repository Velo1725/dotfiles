namespace api.Model;

using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

public static class BoardElementHandler
{

    public static void HandleBoardElements(Course course, List<Robot> robots, int registerIndex, Action<Robot, string, Position?> recordObstacleAction)
    {
        var obstaclesList = course.Obstacles;
        var doubleConveyorBelts = obstaclesList
    .OfType<DirectedObstacle>()
    .Where(o => o.Type == ObstacleType.BlueConveyorBelt)
    .ToList();

        var singleConveyorBelts = obstaclesList
            .OfType<DirectedObstacle>()
            .Where(o => o.Type == ObstacleType.GreenConveyorBelt)
            .ToList();

        var pushPanels = obstaclesList
            .OfType<PushPanel>()
            .Where(o => o.Type == ObstacleType.PushPanel)
            .ToList();

        var gears = obstaclesList
            .OfType<Gear>()
            .Where(o => o.Type == ObstacleType.Gear)
            .ToList();

        var boardLasers = obstaclesList
            .OfType<Laser>()
            .Where(o => o.Type == ObstacleType.BoardLaser)
            .ToList();

        var batteries = obstaclesList
            .Where(o => o.Type == ObstacleType.Batteries)
            .ToList();

        var affectedRobots = new Dictionary<Robot, (List<string>, List<Position>)>();



        Console.WriteLine($"[OBSTACLES] Reg {registerIndex} starting board elements");
        ActivateConveyorBelts(course, robots, doubleConveyorBelts, recordObstacleAction, registerIndex); // only moves one space
        ActivateConveyorBelts(course, robots, doubleConveyorBelts, recordObstacleAction, registerIndex); // moves the other space
        ActivateConveyorBelts(course, robots, singleConveyorBelts, recordObstacleAction, registerIndex);
        ActivatePushPanels(course, pushPanels, robots, registerIndex, affectedRobots, recordObstacleAction);
        ActivateGears(gears, robots, recordObstacleAction);
        ActivateBoardLasers(course, robots, boardLasers);
        ActivateRobotWeapons(course, robots);
        ActivateBatteries(batteries, robots);
        // ActivateCheckpoints();
    }

    private static void ActivateGears(List<Gear> gears, List<Robot> robots, Action<Robot, string, Position?> recordObstacleAction)
    {
        foreach (Gear gear in gears)
        {
            foreach (Robot robot in robots)
            {
                if (robot.Position.Equals(gear.Position))
                {
                    Direction turn = gear.Turn;
                    if (turn == Direction.Left)
                    {
                        Movement.TurnLeft(robot);
                        recordObstacleAction(robot, "turnLeft", null);
                    }
                    else if (turn == Direction.Right)
                    {
                        Movement.TurnRight(robot);
                        recordObstacleAction(robot, "turnRight", null);
                    }
                }
            }
        }
    }

    // ----- Push Panel functions -----
    private static Direction Opposite(Direction d)
    {
        return d switch
        {
            Direction.Left => Direction.Right,
            Direction.Right => Direction.Left,
            Direction.Up => Direction.Down,
            Direction.Down => Direction.Up,
            _ => d
        };
    }


    public static void ActivatePushPanels(Course course, List<PushPanel> pushPanels, List<Robot> robots, int registerIndex, Dictionary<Robot,
    (List<string>, List<Position>)> affectedRobots, Action<Robot, string, Position?> recordObstacleAction)
    {
        var activePanels = pushPanels.Where(p => p.RegIdx.Contains(registerIndex)).ToList();
        if (activePanels.Count == 0) return;

        // collect robots first
        var robotsToPush = new List<(Robot robot, Direction dir)>();
        foreach (var panel in activePanels)
        {
            var robot = robots.FirstOrDefault(r => r.Position.Equals(panel.Position));
            if (robot != null)
                robotsToPush.Add((robot, Opposite(panel.Direction)));
        }

        // then move them
        foreach (var (robot, dir) in robotsToPush
            .OrderByDescending(x => x.dir == Direction.Right ? x.robot.Position.X
                      : x.dir == Direction.Up ? -x.robot.Position.Y
                      : x.dir == Direction.Left ? -x.robot.Position.X
                      : x.robot.Position.Y)) // Down
        {
            // skip if wall directly in front
            if (ProgrammingCardHandler.WallAhead(course, robot.Position, dir))
                continue;

            ProgrammingCardHandler.handleForwardMove(dir, course, robot, robots, affectedRobots, recordObstacleAction);
        }
    }


    // ----- Laser -----
    public static void ActivateBoardLasers(Course course, List<Robot> robots, List<Laser> boardLasers)
    {
        foreach (var laser in boardLasers)
        {
            Robot? hitRobot = TraceLaser(course, robots, laser.Position, laser.Direction);
            if (hitRobot != null)
            {
                for (int i = 0; i < laser.LaserStrength; i++)
                    hitRobot.AddDamageCard(InfiniteDamageCardDecks.DrawSpamCard());
            }
        }
    }

    public static void ActivateRobotWeapons(Course course, List<Robot> robots) // no clue if it works
    {
        var hits = new Dictionary<Robot, int>(); // target -> number of hits

        foreach (var shooter in robots)
        {
            if (shooter.Rebooting) continue; // rebooting robots can't shoot

            Position start = Movement.NextTile(shooter.Position, shooter.Direction);
            Robot? target = TraceLaser(course, robots, start, shooter.Direction);

            if (target != null && target != shooter)
            {
                if (hits.ContainsKey(target))
                    hits[target]++;
                else
                    hits[target] = 1;
            }
        }

        foreach (var kvp in hits)
        {
            kvp.Key.AddDamageCard(InfiniteDamageCardDecks.DrawSpamCard()); // TODO: laser strength only set two 1
        }
    }


    public static Robot? TraceLaser(Course course, List<Robot> robots, Position start, Direction dir)
    {
        Position current = start;

        while (ProgrammingCardHandler.WithinBounds(course, current))
        {
            var hit = robots.FirstOrDefault(r => r.Position.Equals(current));
            if (hit != null)
                return hit;

            if (ProgrammingCardHandler.WallAhead(course, current, dir))
                return null;

            Position next = Movement.NextTile(current, dir);
            current = next;
        }

        return null;
    }

    // ----- Conveyor -----
    public static void ActivateConveyorBelts(Course course, List<Robot> robots, List<DirectedObstacle> conveyorBelts, Action<Robot, string, Position?> recordObstacleAction, int RegIdx)
    {
        // TODO: Refactor and add subfunctions

        var moves = new List<(Robot robot, Position target, DirectedObstacle belt)>();
        foreach (DirectedObstacle belt in conveyorBelts)
        {
            foreach (Robot robot in robots)
            {
                if (robot.Position.Equals(belt.Position))
                {
                    Position nextTile = Movement.NextTile(robot.Position, belt.Direction!);
                    if (ProgrammingCardHandler.WallAhead(course, robot.Position, belt.Direction!))
                    {
                        continue;
                    }
                    else if (!course.ObstaclesAt(nextTile).Any(o => o.Type == ObstacleType.BlueConveyorBelt || o.Type == ObstacleType.GreenConveyorBelt))
                    {
                        if (robots.FirstOrDefault(r => r.Position.Equals(nextTile)) != null)
                        {
                            continue;
                        }
                    }
                    moves.Add((robot, nextTile, belt));
                }
            }
        }

        // Detect collisions (two robots targeting the same tile)
        var duplicateTargets = moves
            .GroupBy(m => new { m.target.X, m.target.Y })
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        // Execute valid moves
        foreach (var move in moves)
        {
            bool isDuplicate = duplicateTargets.Any(d => d.X == move.target.X && d.Y == move.target.Y);
            if (!isDuplicate)
            {
                Movement.Move1(move.robot, (Direction)move.belt.Direction!);

                recordObstacleAction(move.robot, "move", move.robot.Position);
                if (!ProgrammingCardHandler.WithinBounds(course, move.robot.Position))
                {
                    // TODO: dictionary tomt
                    ProgrammingCardHandler.handleReboot(move.robot, course, robots, new Dictionary<Robot, (List<string>, List<Position>)>());
                }
                // turn robot logic
                List<Obstacle> nextObstacle = course.ObstaclesAt(move.robot.Position);

                var nextDirectedObs = nextObstacle.OfType<DirectedObstacle>().FirstOrDefault();

                if (nextDirectedObs != null
                    && (nextDirectedObs.Type == ObstacleType.BlueConveyorBelt
                        || nextDirectedObs.Type == ObstacleType.GreenConveyorBelt)
                    && nextDirectedObs.Direction != move.belt.Direction)
                {
                    switch (nextDirectedObs.Direction)
                    {
                        case Direction.Up:
                            if (move.belt.Direction == Direction.Left)
                            {
                                Movement.TurnRight(move.robot);
                                recordObstacleAction(move.robot, "turnRight", null);
                            }

                            else if (move.belt.Direction == Direction.Right)
                            {
                                Movement.TurnLeft(move.robot);
                                recordObstacleAction(move.robot, "turnLeft", null);
                            }
                            break;
                        case Direction.Down:
                            if (move.belt.Direction == Direction.Left)
                            {
                                Movement.TurnLeft(move.robot);
                                recordObstacleAction(move.robot, "turnLeft", null);
                            }
                            else if (move.belt.Direction == Direction.Right)
                            {
                                Movement.TurnRight(move.robot);
                                recordObstacleAction(move.robot, "turnRight", null);
                            }
                            break;
                        case Direction.Left:
                            if (move.belt.Direction == Direction.Up)
                            {
                                Movement.TurnLeft(move.robot);
                                recordObstacleAction(move.robot, "turnLeft", null);
                            }
                            else if (move.belt.Direction == Direction.Down)
                            {
                                Movement.TurnRight(move.robot);
                                recordObstacleAction(move.robot, "turnRight", null);
                            }
                            break;
                        case Direction.Right:
                            if (move.belt.Direction == Direction.Up)
                            {
                                Movement.TurnRight(move.robot);
                                recordObstacleAction(move.robot, "turnRight", null);
                            }
                            else if (move.belt.Direction == Direction.Down)
                            {
                                Movement.TurnLeft(move.robot);
                                recordObstacleAction(move.robot, "turnLeft", null);
                            }
                            break;
                    }
                }
            }
        }
    }

    // ----- Battery -----
    public static void ActivateBatteries(List<Obstacle> batteries, List<Robot> robots)
    {
        foreach (Obstacle bat in batteries)
        {
            foreach (Robot r in robots)
            {
                if (r.Position.Equals(bat.Position))
                {
                    r.PlayerMat.UpdateEnergy(1);
                }
            }
        }
    }
}