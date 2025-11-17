using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using api.Model;
using Moq;
using Microsoft.Net.Http.Headers;
using System.Diagnostics.Contracts;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;

namespace api.tests
{
    public class LaserUnitTests
    {
        private static void NoOp(Robot r, string a, Position? p) { }
        private readonly User _user1;
        private readonly User _user2;
        private readonly Course _course;
        private readonly Game _game;
        private readonly Robot player1;
        private readonly Robot player2;
        public LaserUnitTests()
        {
            _user1 = new User("Alice", "pswd");
            _user2 = new User("Bob", "pswd");

            _course = new Course("Empty Course");
            _course.AddObstacle(new RebootToken(new Position(5, 5), Direction.Up));
            var _userList = new List<User> { _user1, _user2 };

            _game = new Game(
                users: _userList,
                course: _course,
                id: Guid.NewGuid(),
                playerModels: new Dictionary<string, string> { }
            );

            player1 = _game.Players[0];
            player2 = _game.Players[1];
        }

        // ----- laser tests -----
        [Fact]
        public void SingleLaser_HitsRobot_AddsOneDamageCard()
        {
            var course = new Course();
            var robot = new Robot { Position = new Position(1, 0), Direction = Direction.Right };
            var robots = new List<Robot> { robot };
            var laser = new Laser(new Position(0, 0), Direction.Right, 1);
            course.AddObstacle(new Empty(new Position(0, 0)));
            course.AddObstacle(new Empty(new Position(1, 0)));
            course.AddObstacle(new Empty(new Position(2, 0)));
            course.AddObstacle(new Empty(new Position(3, 0))); // if needed

            int before = robot.PlayerMat.DiscardsPile.Count;
            BoardElementHandler.ActivateBoardLasers(course, robots, new List<Laser> { laser });
            int after = robot.PlayerMat.DiscardsPile.Count;

            Assert.Equal(before + 1, after);
        }

        [Fact]
        public void DoubleLaser_HitsRobot_AddsTwoDamageCards()
        {
            var course = new Course();
            var robot = new Robot { Position = new Position(1, 0), Direction = Direction.Right };
            var robots = new List<Robot> { robot };
            var laser = new Laser(new Position(0, 0), Direction.Right, 2);
            course.AddObstacle(new Empty(new Position(0, 0)));
            course.AddObstacle(new Empty(new Position(1, 0)));
            course.AddObstacle(new Empty(new Position(2, 0)));
            course.AddObstacle(new Empty(new Position(3, 0))); // if needed


            int before = robot.PlayerMat.DiscardsPile.Count;
            BoardElementHandler.ActivateBoardLasers(course, robots, new List<Laser> { laser });
            int after = robot.PlayerMat.DiscardsPile.Count;

            Assert.Equal(before + 2, after);
        }

        [Fact]
        public void MultipleLasers_HitSameRobot_StackDamage()
        {
            var course = new Course();
            var robot = new Robot { Position = new Position(2, 0), Direction = Direction.Right };
            var robots = new List<Robot> { robot };
            course.AddObstacle(new Empty(new Position(0, 0)));
            course.AddObstacle(new Empty(new Position(1, 0)));
            course.AddObstacle(new Empty(new Position(2, 0)));
            course.AddObstacle(new Empty(new Position(3, 0))); // if needed


            var lasers = new List<Laser>
    {
        new Laser(new Position(0, 0), Direction.Right, 1),
        new Laser(new Position(1, 0), Direction.Right, 1)
    };

            int before = robot.PlayerMat.DiscardsPile.Count;
            BoardElementHandler.ActivateBoardLasers(course, robots, lasers);
            int after = robot.PlayerMat.DiscardsPile.Count;

            Assert.Equal(before + 2, after);
        }

        [Fact]
        public void Laser_BlockedByWall_NoDamage()
        {
            var course = new Course();
            var robot = new Robot { Position = new Position(2, 0), Direction = Direction.Right };
            var robots = new List<Robot> { robot };
            course.AddObstacle(new Empty(new Position(0, 0)));
            course.AddObstacle(new Empty(new Position(1, 0)));
            course.AddObstacle(new Empty(new Position(2, 0)));
            course.AddObstacle(new Empty(new Position(3, 0))); // if needed


            course.AddObstacle(new Wall(new Position(1, 0), Direction.Right));
            var laser = new Laser(new Position(0, 0), Direction.Right, 1);

            int before = robot.PlayerMat.DiscardsPile.Count;
            BoardElementHandler.ActivateBoardLasers(course, robots, new List<Laser> { laser });
            int after = robot.PlayerMat.DiscardsPile.Count;

            Assert.Equal(before, after);
        }

        [Fact]
        public void RobotWeaponLaser_HitsOtherRobot_AddsOneDamageCard()
        {
            var course = new Course();
            var shooter = new Robot { Position = new Position(0, 0), Direction = Direction.Right };
            var target = new Robot { Position = new Position(1, 0), Direction = Direction.Right };
            var robots = new List<Robot> { shooter, target };
            course.AddObstacle(new Empty(new Position(0, 0)));
            course.AddObstacle(new Empty(new Position(1, 0)));
            course.AddObstacle(new Empty(new Position(2, 0)));
            course.AddObstacle(new Empty(new Position(3, 0))); // if needed


            int before = target.PlayerMat.DiscardsPile.Count;
            BoardElementHandler.ActivateRobotWeapons(course, robots);
            int after = target.PlayerMat.DiscardsPile.Count;

            Assert.Equal(before + 1, after);
        }

        [Fact]
        public void RobotWeaponLaser_BlockedByWall_NoDamage()
        {
            var course = new Course();
            var shooter = new Robot { Position = new Position(0, 0), Direction = Direction.Right };
            var target = new Robot { Position = new Position(2, 0), Direction = Direction.Right };
            var robots = new List<Robot> { shooter, target };

            course.AddObstacle(new Wall(new Position(1, 0), Direction.Right));
            course.AddObstacle(new Empty(new Position(0, 0)));
            course.AddObstacle(new Empty(new Position(1, 0)));
            course.AddObstacle(new Empty(new Position(2, 0)));
            course.AddObstacle(new Empty(new Position(3, 0))); // if needed


            int before = target.PlayerMat.DiscardsPile.Count;
            BoardElementHandler.ActivateRobotWeapons(course, robots);
            int after = target.PlayerMat.DiscardsPile.Count;

            Assert.Equal(before, after);
        }


        [Fact]
        public void WallLaserStackWithRobotLaser()
        {
            // double damage
            var course = new Course();
            var shooter = new Robot { Position = new Position(0, 0), Direction = Direction.Right };
            var target = new Robot { Position = new Position(2, 0), Direction = Direction.Right };
            var robots = new List<Robot> { shooter, target };
            var laser = new Laser(new Position(1, 0), Direction.Right, 1);
            course.AddObstacle(new Empty(new Position(0, 0)));
            course.AddObstacle(new Empty(new Position(1, 0)));
            course.AddObstacle(new Empty(new Position(2, 0)));
            course.AddObstacle(new Empty(new Position(3, 0))); // if needed


            int before = target.PlayerMat.DiscardsPile.Count;
            BoardElementHandler.ActivateRobotWeapons(course, robots);
            BoardElementHandler.ActivateBoardLasers(course, robots, new List<Laser> { laser });
            int after = target.PlayerMat.DiscardsPile.Count;

            Assert.Equal(before + 2, after);
        }

    }
}