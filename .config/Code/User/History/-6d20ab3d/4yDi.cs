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
    public class ConveyorBeltUnitTests
    {
        private static void NoOp(Robot r, string a, Position? p) { }
        private readonly User _user1;
        private readonly User _user2;
        private readonly Course _course;
        private readonly Game _game;
        private readonly Robot _testPlayer;

        public ConveyorBeltUnitTests()
        {
            _user1 = new User("Alice", "pswd");
            _user2 = new User("Bob", "pswd");

            _course = new Course("Empty Course");

            var _userList = new List<User> { _user1, _user2 };

            // Fill board with Empty tiles
            for (int x = 0; x < 12; x++)
            {
                for (int y = 0; y < 12; y++)
                {
                    _course.AddObstacle(new Empty(new Position(x, y)));
                }
            }

            _game = new Game(
                users: _userList,
                course: _course,
                id: Guid.NewGuid(),
                playerModels: new Dictionary<string, string>()
            );

            _testPlayer = _game.Players[0];
        }

        [Fact]
        public void conveyorBeltShouldMoveRobotForward()
        {
            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(0, 0), Direction.Right));

            var obstaclesList = _game.Course.Obstacles;
            var doubleConveyorBelts = obstaclesList
            .OfType<DirectedObstacle>()
            .Where(o => o.Type == ObstacleType.BlueConveyorBelt)
            .ToList();


            _testPlayer.Position.X = 0;
            _testPlayer.Position.Y = 0;
            BoardElementHandler.HandleBoardElements(_game.Course, _game.Players, 1, NoOp);
            Assert.Equal(1, _testPlayer.Position.X);
            Assert.Equal(0, _testPlayer.Position.Y);

            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(1, 0), Direction.Right));
            var singleConveyorBelts = obstaclesList
            .OfType<DirectedObstacle>()
            .Where(o => o.Type == ObstacleType.BlueConveyorBelt)
            .ToList();

            BoardElementHandler.HandleBoardElements(_game.Course, _game.Players, 2, NoOp);
            Assert.Equal(2, _testPlayer.Position.X);
            Assert.Equal(0, _testPlayer.Position.Y);
        }

        [Fact]
        public void conveyorBeltShouldTurnRobot()
        {
            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(0, 0), Direction.Right));
            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(1, 0), Direction.Down));
            var obstaclesList = _game.Course.Obstacles;
            var doubleConveyorBelts = obstaclesList
            .OfType<DirectedObstacle>()
            .Where(o => o.Type == ObstacleType.BlueConveyorBelt)
            .ToList();

            _testPlayer.Position.X = 0;
            _testPlayer.Position.Y = 0;
            _testPlayer.Direction = Direction.Right;
            BoardElementHandler.HandleBoardElements(_game.Course, _game.Players, 1, NoOp);
            Assert.Equal(1, _testPlayer.Position.X);
            Assert.Equal(1, _testPlayer.Position.Y);
            Assert.Equal(Direction.Down, _testPlayer.Direction);

            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(2, 2), Direction.Right));
            _game.Course.AddObstacle(new SingleConveyorBelt(new Position(3, 2), Direction.Up));
            _testPlayer.Position.X = 2;
            _testPlayer.Position.Y = 2;
            _testPlayer.Direction = Direction.Right;
            BoardElementHandler.HandleBoardElements(_game.Course, _game.Players, 1, NoOp);
            Assert.Equal(3, _testPlayer.Position.X);
            Assert.Equal(1, _testPlayer.Position.Y);
            Assert.Equal(Direction.Up, _testPlayer.Direction);



        }

        [Fact]
        public void DoubleFirstThenSingle()
        {
            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(0, 0), Direction.Right));
            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(1, 0), Direction.Down));
            _game.Course.AddObstacle(new SingleConveyorBelt(new Position(1, 1), Direction.Down));
            var obstaclesList = _game.Course.Obstacles;
            var doubleConveyorBelts = obstaclesList
            .OfType<DirectedObstacle>()
            .Where(o => o.Type == ObstacleType.BlueConveyorBelt)
            .ToList();

            _testPlayer.Position.X = 0;
            _testPlayer.Position.Y = 0;
            _testPlayer.Direction = Direction.Right;

            BoardElementHandler.HandleBoardElements(_game.Course, _game.Players, 1, NoOp);
            Assert.Equal(1, _testPlayer.Position.X);
            Assert.Equal(2, _testPlayer.Position.Y);
            Assert.Equal(Direction.Down, _testPlayer.Direction);


            _game.Course.AddObstacle(new SingleConveyorBelt(new Position(3, 3), Direction.Right));
            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(4, 3), Direction.Down));

            _testPlayer.Position.X = 3;
            _testPlayer.Position.Y = 3;
            _testPlayer.Direction = Direction.Right;

            BoardElementHandler.HandleBoardElements(_game.Course, _game.Players, 1, NoOp);
            Assert.Equal(4, _testPlayer.Position.X);
            Assert.Equal(3, _testPlayer.Position.Y);
            Assert.Equal(Direction.Down, _testPlayer.Direction); // ROBOT SHOULD TURN BUT NOT MOVE
        }

        [Fact]
        public void RobotAheadBlocksConveyorPush()
        {
            _game.Course.AddObstacle(new SingleConveyorBelt(new Position(0, 0), Direction.Right));
            var obstaclesList = _game.Course.Obstacles;
            var doubleConveyorBelts = obstaclesList
            .OfType<DirectedObstacle>()
            .Where(o => o.Type == ObstacleType.BlueConveyorBelt)
            .ToList();

            _testPlayer.Position.X = 0;
            _testPlayer.Position.Y = 0;
            Robot _player2 = _game.Players[1];
            _player2.Position.X = 1;
            _player2.Position.Y = 0;

            BoardElementHandler.HandleBoardElements(_game.Course, _game.Players, 1, NoOp);
            Assert.Equal(0, _testPlayer.Position.X);
            Assert.Equal(0, _testPlayer.Position.Y);

            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(1, 1), Direction.Right));
            obstaclesList = _game.Course.Obstacles;
            doubleConveyorBelts = obstaclesList
            .OfType<DirectedObstacle>()
            .Where(o => o.Type == ObstacleType.BlueConveyorBelt)
            .ToList();

            _testPlayer.Position.X = 1;
            _testPlayer.Position.Y = 1;
            _player2.Position.X = 2;
            _player2.Position.Y = 1;

            BoardElementHandler.HandleBoardElements(_game.Course, _game.Players, 1, NoOp);
            Assert.Equal(1, _testPlayer.Position.X);
            Assert.Equal(1, _testPlayer.Position.Y);
        }

        [Fact]
        public void TwoRobotsSameTileBlocked()
        {
            _game.Course.AddObstacle(new SingleConveyorBelt(new Position(0, 0), Direction.Right));
            _game.Course.AddObstacle(new SingleConveyorBelt(new Position(1, 0), Direction.Right));
            _game.Course.AddObstacle(new SingleConveyorBelt(new Position(1, 1), Direction.Up));

            _testPlayer.Position.X = 0;
            _testPlayer.Position.Y = 0;
            Robot _player2 = _game.Players[1];
            _player2.Position.X = 1;
            _player2.Position.Y = 1;

            BoardElementHandler.HandleBoardElements(_game.Course, _game.Players, 1, NoOp);

            Assert.Equal(0, _testPlayer.Position.X);
            Assert.Equal(0, _testPlayer.Position.Y);
            Assert.Equal(1, _player2.Position.X);
            Assert.Equal(1, _player2.Position.Y);

            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(0, 7), Direction.Right));
            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(1, 7), Direction.Right));
            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(2, 7), Direction.Right));
            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(2, 8), Direction.Up));
            _game.Course.AddObstacle(new DoubleConveyorBelt(new Position(2, 9), Direction.Up));


            _testPlayer.Position.X = 0;
            _testPlayer.Position.Y = 7;
            _player2.Position.X = 2;
            _player2.Position.Y = 9;

            BoardElementHandler.HandleBoardElements(_game.Course, _game.Players, 1, NoOp);

            Assert.Equal(1, _testPlayer.Position.X);
            Assert.Equal(7, _testPlayer.Position.Y);
            Assert.Equal(2, _player2.Position.X);
            Assert.Equal(8, _player2.Position.Y);

        }
    }

}
