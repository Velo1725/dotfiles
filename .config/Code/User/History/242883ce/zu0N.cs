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

    public class ProgrammingCardUnitTest
    {
        private readonly User _user;
        private readonly Course _course;
        private readonly Game _game;
        private readonly Robot _testPlayer;

        public ProgrammingCardUnitTest()
        {
            _user = new User("Alice");

            _course = new Course("Empty Course");

            var _userList = new List<User> { _user };

            _game = new Game(
                users: _userList,
                course: _course,
                id: Guid.NewGuid(),
                playerModels: new Dictionary<string, string> { }
            );

            _testPlayer = _game.Players[0];


            for (int x = 0; x < 10; x++)
            {
                for (int y = 0; y < 10; y++)
                {
                    _game.Course.AddObstacle(new Empty(new Position(x, y)));
                }
            }
        }


        /// <summary>
        /// Helper to ensure the robot never stands on a tile without an obstacle.
        /// Adds Empty obstacles on every tile along the straight-line path
        /// from 'from' to 'to' (inclusive).
        /// </summary>
        private void AddEmptyPath(Position from, Position to)
        {
            int dx = Math.Sign(to.X - from.X);
            int dy = Math.Sign(to.Y - from.Y);

            int x = from.X;
            int y = from.Y;

            _game.Course.AddObstacle(new Empty(new Position(x, y)));

            while (x != to.X || y != to.Y)
            {
                x += dx;
                y += dy;
                _game.Course.AddObstacle(new Empty(new Position(x, y)));
            }
        }

        //Test the different types of programming cards
        [Theory]
        [InlineData(Direction.Right, 0, 0, 1, 0, 3, 0, 6, 0)]
        [InlineData(Direction.Down, 0, 0, 0, 1, 0, 3, 0, 6)]
        [InlineData(Direction.Up, 9, 9, 9, 8, 9, 6, 9, 3)]
        [InlineData(Direction.Left, 9, 9, 8, 9, 6, 9, 3, 9)]
        public void Move_1_2_3_From_Register(
            Direction startDirection,
            int posX, int posY,
            int move1X, int move1Y,
            int move2X, int move2Y,
            int move3X, int move3Y
        )
        {
            _testPlayer.Direction = startDirection;
            _testPlayer.Position = new Position(posX, posY);

            _testPlayer.PlayerMat.Registers = [
                new ProgrammingCard(ProgrammingCardType.Move1),
                new ProgrammingCard(ProgrammingCardType.Move2),
                new ProgrammingCard(ProgrammingCardType.Move3),
                new ProgrammingCard(ProgrammingCardType.Move3),
                new ProgrammingCard(ProgrammingCardType.Move3),
            ];
            // Ensure every tile along the movement path has an Empty obstacle,
            // so the robot never stands on a tile without an obstacle.
            var startPos = new Position(posX, posY);
            var posAfterMove1 = new Position(move1X, move1Y);
            var posAfterMove2 = new Position(move2X, move2Y);
            var posAfterMove3 = new Position(move3X, move3Y);

            AddEmptyPath(startPos, posAfterMove1);
            AddEmptyPath(posAfterMove1, posAfterMove2);
            AddEmptyPath(posAfterMove2, posAfterMove3);

            ActionHandler.HandleRobotRegister(_game, _testPlayer, 0);
            AssertPosition(move1X, move1Y, _testPlayer.Position);

            ActionHandler.HandleRobotRegister(_game, _testPlayer, 1);
            AssertPosition(move2X, move2Y, _testPlayer.Position);

            ActionHandler.HandleRobotRegister(_game, _testPlayer, 2);
            AssertPosition(move3X, move3Y, _testPlayer.Position);
        }

        private static void AssertPosition(int x, int y, Position actual)
        {
            Assert.Equal(x, actual.X);
            Assert.Equal(y, actual.Y);
        }

        [Theory]
        [InlineData(Direction.Right, 3, 4)]
        [InlineData(Direction.Down, 4, 3)]
        [InlineData(Direction.Up, 4, 5)]
        [InlineData(Direction.Left, 5, 4)]
        public void Backup_From_register(Direction startDirection, int backX, int backY)
        {
            _testPlayer.Position = new Position(4, 4);
            _testPlayer.Direction = startDirection;

            // Backup is a single-step move; just ensure start and end have obstacles.
            var startPos = new Position(4, 4);
            var backPos = new Position(backX, backY);
            AddEmptyPath(startPos, backPos);

            _testPlayer.PlayerMat.Registers = [
                new ProgrammingCard(ProgrammingCardType.Backup),
                new ProgrammingCard(ProgrammingCardType.Backup),
                new ProgrammingCard(ProgrammingCardType.Backup),
                new ProgrammingCard(ProgrammingCardType.Backup),
                new ProgrammingCard(ProgrammingCardType.Backup),
            ];

            ActionHandler.HandleRobotRegister(_game, _testPlayer, 0);
            AssertPosition(backX, backY, _testPlayer.Position);
        }


        [Theory]
        [InlineData(Direction.Up, Direction.Right, Direction.Down, Direction.Left)]
        [InlineData(Direction.Right, Direction.Down, Direction.Left, Direction.Up)]
        [InlineData(Direction.Down, Direction.Left, Direction.Up, Direction.Right)]
        [InlineData(Direction.Left, Direction.Up, Direction.Right, Direction.Down)]
        public void TurnRight_From_Register(
            Direction startDirection,
            Direction turn1Direction,
            Direction turn2Direction,
            Direction turn3Direction
        )
        {
            _testPlayer.Direction = startDirection;
            _testPlayer.PlayerMat.Registers = [
                new ProgrammingCard(ProgrammingCardType.TurnRight),
                new ProgrammingCard(ProgrammingCardType.TurnRight),
                new ProgrammingCard(ProgrammingCardType.TurnRight),
                new ProgrammingCard(ProgrammingCardType.TurnRight),
                new ProgrammingCard(ProgrammingCardType.TurnRight),
            ];

            var orderedExpectedDirections = new[]
            {
                turn1Direction,
                turn2Direction,
                turn3Direction,
                startDirection
            };

            for (int i = 0; i < 4; i++)
            {
                ActionHandler.HandleRobotRegister(_game, _testPlayer, i);
                Assert.Equal(orderedExpectedDirections[i], _testPlayer.Direction);
            }
        }

        [Theory]
        [InlineData(Direction.Up, Direction.Left, Direction.Down, Direction.Right)]
        [InlineData(Direction.Right, Direction.Up, Direction.Left, Direction.Down)]
        [InlineData(Direction.Down, Direction.Right, Direction.Up, Direction.Left)]
        [InlineData(Direction.Left, Direction.Down, Direction.Right, Direction.Up)]
        public void TurnLeft_From_Register(
                    Direction startDirection,
                    Direction turn1Direction,
                    Direction turn2Direction,
                    Direction turn3Direction
                )
        {
            _testPlayer.Direction = startDirection;
            _testPlayer.PlayerMat.Registers = [

                new ProgrammingCard(ProgrammingCardType.TurnLeft),
                new ProgrammingCard(ProgrammingCardType.TurnLeft),
                new ProgrammingCard(ProgrammingCardType.TurnLeft),
                new ProgrammingCard(ProgrammingCardType.TurnLeft),
                new ProgrammingCard(ProgrammingCardType.TurnLeft),
            ];

            var orderedExpectedDirections = new[]
            {
                turn1Direction,
                turn2Direction,
                turn3Direction,
                startDirection
            };

            for (int i = 0; i < 4; i++)
            {
                ActionHandler.HandleRobotRegister(_game, _testPlayer, i);
                Assert.Equal(orderedExpectedDirections[i], _testPlayer.Direction);
            }
        }

        [Theory]
        [InlineData(Direction.Up, Direction.Down)]
        [InlineData(Direction.Right, Direction.Left)]
        [InlineData(Direction.Down, Direction.Up)]
        [InlineData(Direction.Left, Direction.Right)]
        public void Uturn_From_Register(
            Direction startDirection,
            Direction after1Utirn
        )
        {
            _testPlayer.Direction = startDirection;
            _testPlayer.PlayerMat.Registers = [
                new ProgrammingCard(ProgrammingCardType.UTurn),
                new ProgrammingCard(ProgrammingCardType.UTurn),
                new ProgrammingCard(ProgrammingCardType.UTurn),
                new ProgrammingCard(ProgrammingCardType.UTurn),
                new ProgrammingCard(ProgrammingCardType.UTurn)
            ];

            ActionHandler.HandleRobotRegister(_game, _testPlayer, 0);
            Assert.Equal(after1Utirn, _testPlayer.Direction);

            ActionHandler.HandleRobotRegister(_game, _testPlayer, 1);
            Assert.Equal(startDirection, _testPlayer.Direction);
        }

        [Fact]
        public void PowerUp_From_Register()
        {
            Assert.Equal(0, _testPlayer.PlayerMat.EnergyReserve);
            _testPlayer.PlayerMat.Registers = [
                new ProgrammingCard(ProgrammingCardType.PowerUp),
                new ProgrammingCard(ProgrammingCardType.PowerUp),
                new ProgrammingCard(ProgrammingCardType.PowerUp),
                new ProgrammingCard(ProgrammingCardType.PowerUp),
                new ProgrammingCard(ProgrammingCardType.PowerUp),
            ];

            // Robot is not moving in this test, but still ensure its tile is valid.
            var pos = new Position(0, 0);
            _testPlayer.Position = pos;
            AddEmptyPath(pos, pos);

            for (int i = 0; i < 5; i++)
            {
                ActionHandler.HandleRobotRegister(_game, _testPlayer, i);
                Assert.Equal(i + 1, _testPlayer.PlayerMat.EnergyReserve);
            }
        }

        [Theory]
        [InlineData(ProgrammingCardType.Move1, 2, 3, Direction.Down, 0)]
        [InlineData(ProgrammingCardType.Move2, 2, 4, Direction.Down, 0)]
        [InlineData(ProgrammingCardType.Move3, 2, 5, Direction.Down, 0)]
        [InlineData(ProgrammingCardType.Backup, 2, 1, Direction.Down, 0)]
        [InlineData(ProgrammingCardType.TurnLeft, 2, 2, Direction.Right, 0)]
        [InlineData(ProgrammingCardType.TurnRight, 2, 2, Direction.Left, 0)]
        [InlineData(ProgrammingCardType.UTurn, 2, 2, Direction.Up, 0)]
        [InlineData(ProgrammingCardType.PowerUp, 2, 2, Direction.Down, 1)]
        [InlineData(ProgrammingCardType.Again, 2, 2, Direction.Down, 1)]
        public void Again_From_Register_With_Programming_Card_As_Previous(
            ProgrammingCardType pCardType,
            int excptedX, int expectedY,
            Direction expectedDirection,
            int expectedEnergy
        )
        {
            //ERROR HVIS FÆRSTE REGISTER ER AGAIN
            _testPlayer.Direction = Direction.Down;
            _testPlayer.Position = new Position(2, 2);
            _testPlayer.PlayerMat.Registers = new[]
            {
                //reg[0] = powerup is used to test when 'again' is used
                //with previous card also being 'again'
                //PowerUp should only executed in this case
                new ProgrammingCard(ProgrammingCardType.PowerUp),
                new ProgrammingCard(pCardType),
                new ProgrammingCard(ProgrammingCardType.Again),
                new ProgrammingCard(ProgrammingCardType.Again),
                new ProgrammingCard(ProgrammingCardType.Again)
            };

            var startPos = new Position(2, 2);
            var endPos = new Position(excptedX, expectedY);

            // Ensure every tile that might be stepped on has an Empty obstacle.
            AddEmptyPath(startPos, endPos);

            ActionHandler.HandleRobotRegister(_game, _testPlayer, 1);
            AssertPosition(excptedX, expectedY, _testPlayer.Position);
            Assert.Equal(expectedDirection, _testPlayer.Direction);
            Assert.Equal(expectedEnergy, _testPlayer.PlayerMat.EnergyReserve);
        }

        [Theory]
        [InlineData()]
        public void Again_From_Register_With_Damage_Card_As_Previous()
        {
            //TODO: this is not implemented in the backend yet
        }
    }
}
