using Xunit;
using api.Model;
using System;

namespace api.tests
{
    public class RobotUnitTests
    {
        [Fact]
        public void Constructor_Sets_Username_And_Model()
        {
            var robot = new Robot("Alice", "ModelA");

            Assert.Equal("Alice", robot.Username);
            Assert.Equal("ModelA", robot.model);
        }

        [Fact]
        public void Defaults_Are_Correct()
        {
            var robot = new Robot("Test", "ModelX");

            // Assert.Equal(Direction.Right, robot.Direction); TODO: incorporate when startmat finiished
            Assert.False(robot.Rebooting);
            Assert.Equal(0, robot.CheckpointsReached);
            Assert.NotNull(robot.PlayerMat);
            Assert.False(robot.isReady);
        }

        [Fact]
        public void Die_Sets_Rebooting_True()
        {
            var robot = new Robot("Test", "ModelX");

            robot.Die();

            Assert.True(robot.Rebooting);

            robot.Revive();

            Assert.False(robot.Rebooting);
        }

        [Fact]
        public void PlayerMat_Draws_Cards_And_Refreshes_Hand()
        {
            var robot = new Robot("Test", "ModelX");

            robot.PlayerMat.DrawPersonalCards();
            Assert.Equal(9, robot.PlayerMat.CardHand.Length);
            //THIS IS PRIVATE. Lad os bare lave en metode så man kan se hvor mange kort der er
            //Inde i playermatt Klassen
            //Assert.Equal(11, robot.PlayerMat.PersonalDeck.getDeckSize()); // 20 - 9 drawn

            robot.PlayerMat.DiscardHandAndRegister();
            for (int i = 0; i < 9; i++)
            {
                Assert.Null(robot.PlayerMat.CardHand[i]);
            }

        }

    }
}
