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
    public class PushPanelUnitTests
    {
        private static void NoOp(Robot r, string a, Position? p) { }

        private readonly User _user1;
        private readonly User _user2;
        private readonly Course _course;
        private readonly Game game;
        private readonly Robot player1;
        private readonly Robot player2;
        public PushPanelUnitTests()
        {
            _user1 = new User("Alice", "pswd");
            _user2 = new User("Bob", "pswd");

            _course = new Course("Empty Course");

            var _userList = new List<User> { _user1, _user2 };

            game = new Game(
                users: _userList,
                course: _course,
                id: Guid.NewGuid(),
                playerModels: new Dictionary<string, string> { }
            );

            player1 = game.Players[0];
            player2 = game.Players[1];
        }

        // ---- panel tests ----
        [Fact]
        public void PushPanelsShouldPushOnTurn()
        {
            game.Course.AddObstacle(new PushPanel(new Position(0, 0), Direction.Right, [2, 4]));
            player1.Position.X = 0;
            player1.Position.Y = 0;
            player1.Direction = Direction.Right;
            game.Course.AddObstacle(new Empty(new Position(0, 0))); // start
            game.Course.AddObstacle(new Empty(new Position(1, 0))); // target push

            // Turn 1 - no push
            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 1, NoOp);
            Assert.Equal(0, player1.Position.X);
            Assert.Equal(0, player1.Position.Y);

            // Turn 2 - push
            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 2, NoOp);
            Assert.Equal(1, player1.Position.X);
            Assert.Equal(0, player1.Position.Y);

            // Turn 3 - no push
            player1.Position.X = 0;
            player1.Position.Y = 0;

            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 3, NoOp);
            Assert.Equal(0, player1.Position.X);
            Assert.Equal(0, player1.Position.Y);

            // Turn 4 - push
            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 4, NoOp);
            Assert.Equal(1, player1.Position.X);
            Assert.Equal(0, player1.Position.Y);

            // Turn 5 - no push
            player1.Position.X = 0;
            player1.Position.Y = 0;
            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 5, NoOp);
            Assert.Equal(0, player1.Position.X);
            Assert.Equal(0, player1.Position.Y);
        }

        [Fact]
        public void PushPanelCannotPushThroughWall()
        {
            game.Course.AddObstacle(new PushPanel(new Position(0, 0), Direction.Right, [1])); // new List<int> { 1 }
            game.Course.AddObstacle(new Wall(new Position(1, 0), Direction.Left));
            player1.Position.X = 0;
            player1.Position.Y = 0;
            game.Course.AddObstacle(new Empty(new Position(0, 0)));
            game.Course.AddObstacle(new Empty(new Position(1, 0)));


            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 1, NoOp);
            Assert.Equal(0, player1.Position.X);
            Assert.Equal(0, player1.Position.Y);


            // TODO: FIX COURSE.OBSTACLEAT and then run this code
            // game.Course.AddObstacle(new PushPanel(new Position(2, 0), Direction.Right, [1]));
            // game.Course.AddObstacle(new Wall(new Position(2, 0), Direction.Right));
            // player1.Position.X = 2;
            // player1.Position.Y = 0;

            // BoardElementHandler.HandleBoardElements(game.Course, game.Players, 1);
            // Assert.Equal(2, player1.Position.X);
            // Assert.Equal(0, player1.Position.Y);
        }

        [Fact]
        public void PushPanelPushesRobotsInLine()
        {
            game.Course.AddObstacle(new PushPanel(new Position(0, 0), Direction.Right, [1]));

            // create a line of two robots
            player1.Position = new Position(0, 0);
            player2.Position = new Position(1, 0);
            game.Course.AddObstacle(new Empty(new Position(0, 0))); // player1 start
            game.Course.AddObstacle(new Empty(new Position(1, 0))); // player2 start
            game.Course.AddObstacle(new Empty(new Position(2, 0))); // pushed target


            // Run register 1 
            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 1, NoOp);

            // Expect: everyone pushed right by 1
            Assert.Equal(new Position(1, 0), player1.Position);
            Assert.Equal(new Position(2, 0), player2.Position);
        }

        [Fact]
        public void PushPanelPushBlockedByWallAtEndOfLineOfRobots()
        {
            // Push panel pushes right from (0,0)
            game.Course.AddObstacle(new PushPanel(new Position(0, 0), Direction.Right, [1]));
            game.Course.AddObstacle(new Wall(new Position(1, 0), Direction.Right)); // wall on last square blocks chain
            game.Course.AddObstacle(new Empty(new Position(0, 0)));
            game.Course.AddObstacle(new Empty(new Position(1, 0)));


            player1.Position = new Position(0, 0);
            player2.Position = new Position(1, 0);

            // Should not push since chain blocked
            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 1, NoOp);

            Assert.Equal(new Position(0, 0), player1.Position);
            Assert.Equal(new Position(1, 0), player2.Position);
        }


        [Fact]
        public void OpposingPushPanelsBlockEachOther()
        {
            // make sure every in-bounds tile is a valid floor (no NoOp → no reboot)
            for (int x = 0; x < 10; x++)
            {
                for (int y = 0; y < 10; y++)
                {
                    game.Course.AddObstacle(new Empty(new Position(x, y)));
                }
            }

            // (0,0) pushes right
            game.Course.AddObstacle(new PushPanel(new Position(0, 0), Direction.Right, new List<int> { 1 }));
            // (1,0) pushes left 
            game.Course.AddObstacle(new PushPanel(new Position(1, 0), Direction.Left, new List<int> { 1 }));

            // one robot each panel
            player1.Position = new Position(0, 0);
            player2.Position = new Position(1, 0);

            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 1, NoOp);

            Assert.Equal(new Position(0, 0), player1.Position);
            Assert.Equal(new Position(1, 0), player2.Position);

            // one robot in the sandwich
            player1.Position = new Position(0, 0);
            player2.Position = new Position(5, 5); // move out of the way

            BoardElementHandler.HandleBoardElements(game.Course, game.Players, 1, NoOp);
            Assert.Equal(new Position(1, 0), player1.Position);
        }


    }
}