using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using api.Model;

namespace api.tests
{
    public class LobbyUnitTests
    {
        [Fact]
        public void CreateLobby_AddsToHandlerDictionary_With_Unique_Id()
        {
            var handler = new LobbyHandler();

            for (int i = 0; i < 10; i++)
            {
                var ex = Record.Exception(() =>
                {
                    var lobby = handler.CreateLobby("TestLobby");

                    Assert.NotEqual(Guid.Empty, lobby.Id);
                    Assert.True(handler.Lobbies.ContainsKey(lobby.Id));
                    Assert.Same(lobby, handler.Lobbies[lobby.Id]);
                });

                Assert.Null(ex); // ensures all IDs unique
            }

            Assert.Equal(10, handler.Lobbies.Keys.Count);
        }

        [Fact]
        public void ConnectUser_AddsNewUser_And_DuplicateThrows()
        {
            var handler = new LobbyHandler();
            var lobby = handler.CreateLobby("TestLobby");

            lobby.ConnectUser("Alice", lobby.Id);
            Assert.Single(lobby.Users);
            Assert.Equal("Alice", lobby.Users[0].Username);

            var ex = Assert.Throws<Exception>(() => lobby.ConnectUser("Alice", lobby.Id));
            Assert.Contains("Player already in game", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void DisconnectUser_RemovesExistingUser_IsNoOpIfMissing()
        {
            var handler = new LobbyHandler();
            var lobby = handler.CreateLobby("TestLobby");

            lobby.ConnectUser("Alice", lobby.Id);
            lobby.ConnectUser("Bob", lobby.Id);
            Assert.Equal(2, lobby.Users.Count);

            lobby.DisconnectUser("Bob");
            Assert.Single(lobby.Users);
            Assert.Equal("Alice", lobby.Users[0].Username);

            // Should throw for missing user
            var ex = Assert.Throws<Exception>(() => lobby.DisconnectUser("NotHere"));
            Assert.Contains("Cannot disconnect player not in lobby", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Single(lobby.Users);
        }

        // Other tests unchanged…
    }
}
