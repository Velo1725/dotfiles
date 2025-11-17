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
using System.Drawing;
using System.Security.Cryptography;

namespace api.tests
{
    public class ObstacleUnitTest
    {
        private static void NoOp(Robot r, string a, Position? p) { }
        private readonly User user1;
        private readonly User user2;
        private readonly Course course;
        private readonly Game game;
        private readonly Robot player1;
        private readonly Robot player2;


        public ObstacleUnitTest()
        {
            user1 = new User("Alice", "pswd");
            user2 = new User("Bob", "pswd");

            course = new Course("Empty Course");

            List<User> userList = new List<User> { user1, user2 };

            game = new Game(
                users: userList,
                course: course,
                id: Guid.NewGuid(),
                playerModels: new Dictionary<string, string> { }
            );
            player1 = game.Players[0];
            player2 = game.Players[1];
        }

        // ---- gear tests ----
        [Fact]
        public void GearsShouldTurnRobot()
        {
            game.Course.AddObstacle(new Gear(new Position(0, 0), Direction.Left));
            game.Course.AddObstacle(new Gear(new Position(1, 0), Direction.Right));
            player1.Position.X = 0;
            player1.Position.Y = 0;
            player1.Direction = Direction.Right;

            player2.Position.X = 1;
            player2.Position.Y = 0;
            player2.Direction = Direction.Right;

            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 1, null);
            Assert.Equal(Direction.Up, player1.Direction);
            Assert.Equal(Direction.Down, player2.Direction);
        }

        // ---- battery tests ----
        [Fact]
        public void BatteriesShouldUpdateEnergy()
        {
            game.Course.AddObstacle(new Batteries(new Position(0, 0)));
            player1.Position.X = 0;
            player1.Position.Y = 0;
            player1.Direction = Direction.Right;
            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 1, null);
            Assert.Equal(1, player1.PlayerMat.EnergyReserve);

            // make sure cannot exceed 10
            player1.PlayerMat.UpdateEnergy(9); // set energy to 10
            Assert.Equal(10, player1.PlayerMat.EnergyReserve);
            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 2, null);
            Assert.Equal(10, player1.PlayerMat.EnergyReserve);

        }





        // test til handleForwardMove med chain push og walls
        // [Fact]
        // public void ChainPushBlockedByWall_ShouldNotMoveAnyRobots()
        // {
        //     // Arrange: game with 3 robots on a line facing a wall
        //     var u1 = new User("A");
        //     var u2 = new User("B");
        //     var u3 = new User("C");
        //     var course = new Course("Test")
        // ;
        //     var users = new List<User> { u1, u2, u3 };
        //     var game = new Game(users, course, Guid.NewGuid(), new Dictionary<string, string>());

        //     // A at (0,0), B at (1,0), C at (2,0); wall in front of C at (3,0) facing Right
        //     game.Players[0].Position = new Position(0, 0);
        //     game.Players[1].Position = new Position(1, 0);
        //     game.Players[2].Position = new Position(2, 0);
        //     game.Players.ForEach(r => r.Direction = Direction.Right);

        //     course.AddObstacle(new Wall(new Position(3, 0), Direction.Right));

        //     var affected = new Dictionary<Robot, List<string>>();

        //     // Act: try to move A forward (which would push B, then C into a wall)
        //     bool moved = ProgrammingCardHandler.handleForwardMove(
        //         Direction.Right, game.Course, game.Players[0], game.Players, affected);

        //     // Assert: movement is blocked for the whole chain
        //     Assert.False(moved);
        //     Assert.Equal(new Position(0, 0), game.Players[0].Position);
        //     Assert.Equal(new Position(1, 0), game.Players[1].Position);
        //     Assert.Equal(new Position(2, 0), game.Players[2].Position);
        // }

    }
}
