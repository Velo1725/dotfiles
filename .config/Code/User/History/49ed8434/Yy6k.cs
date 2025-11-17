using Xunit;
using api.Model;
using System;
using System.Linq;
using System.Collections.Generic;

namespace api.tests
{
    public class GameServiceUnitTests
    {
        private static void NoOp(Robot r, string a, Position? p) { }
        [Fact]
        public void PlayerMat_FillsAllRegistersFromHand()
        {
            // Arrange
            var robot = new Robot("TestPlayer", "Model1");
            robot.PlayerMat.DrawPersonalCards(); // Draw 9 cards to hand

            // Manually select 5 cards for registers (simulating player choice)
            int[] selectedIndexes = { 1, 2, 3, 4, 5 }; // 1-based indexes
            robot.PlayerMat.setRegistersFromCardHandIndex(selectedIndexes);

            // Assert - all 5 registers should be filled
            for (int i = 0; i < 5; i++)
            {
                Assert.NotNull(robot.PlayerMat.Registers[i]);
            }

            // All registers should have cards from the hand
            var usedCards = new HashSet<NonUpgradeCard>(robot.PlayerMat.Registers);
            Assert.Equal(5, usedCards.Count); // No duplicate cards

            // All used cards should be from the original hand
            foreach (var card in robot.PlayerMat.Registers)
            {
                Assert.Contains(card, robot.PlayerMat.CardHand);
            }
        }

        [Fact]
        public void PlayerMat_DrawsNineCardsInHand()
        {
            // Arrange
            var robot = new Robot("TestPlayer", "Model1");

            // Act
            robot.PlayerMat.DrawPersonalCards();

            // Assert - should have 9 cards in hand
            Assert.Equal(9, robot.PlayerMat.CardHand.Length);

            // All cards should be non-null
            foreach (var card in robot.PlayerMat.CardHand)
            {
                Assert.NotNull(card);
            }
        }

        [Fact]
        public void PlayerMat_RegistersHaveFiveSlots()
        {
            // Arrange
            var robot = new Robot("TestPlayer", "Model1");

            // Assert - registers should have 5 slots
            Assert.Equal(5, robot.PlayerMat.Registers.Length);
        }

        [Fact]
        public void PlayerMat_SetRegistersFromCardHandIndex_AssignsCorrectCards()
        {
            // Arrange
            var robot = new Robot("TestPlayer", "Model1");
            robot.PlayerMat.DrawPersonalCards(); // Draw 9 cards to hand

            // Save reference to cards at specific positions
            var card0 = robot.PlayerMat.CardHand[0]; // index 1
            var card1 = robot.PlayerMat.CardHand[1]; // index 2
            var card2 = robot.PlayerMat.CardHand[2]; // index 3
            var card3 = robot.PlayerMat.CardHand[3]; // index 4
            var card4 = robot.PlayerMat.CardHand[4]; // index 5

            // Act - select cards using 1-based indexes (as used in the UI)
            int[] selectedIndexes = { 1, 2, 3, 4, 5 };
            robot.PlayerMat.setRegistersFromCardHandIndex(selectedIndexes);

            // Assert - registers should contain the selected cards
            Assert.Same(card0, robot.PlayerMat.Registers[0]);
            Assert.Same(card1, robot.PlayerMat.Registers[1]);
            Assert.Same(card2, robot.PlayerMat.Registers[2]);
            Assert.Same(card3, robot.PlayerMat.Registers[3]);
            Assert.Same(card4, robot.PlayerMat.Registers[4]);
        }
    }
}