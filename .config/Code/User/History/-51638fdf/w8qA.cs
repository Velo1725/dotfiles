using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using api.Model;
using Microsoft.Net.Http.Headers;

namespace api.tests
{
    public class LobbyUnitTests
    {
        [Fact]
        public void CreateLobby_AddsToHandlerDictionar_With_Unique_Id()
        {
            var handler = new LobbyHandler();

            for (int i = 0; i < 10; i++)
            {
                var ex = Record.Exception(() =>
                {
                    LobbyHandler.CreateLobby("TestLobby");

                    Assert.NotEqual(Guid.Empty, lobby.Id);
                    Assert.True(handler.Lobbies.ContainsKey(lobby.Id));
                    Assert.Same(lobby, handler.Lobbies[lobby.Id]);
                });

                Assert.Null(ex); //This ensures that all id's are unique

            }
            Assert.Equal(10, handler.Lobbies.Keys.Count);
        }

        [Fact]
        public void ConnectUser_AddsNewUser_And_DuplicateThrows()
        {
            var handler = new LobbyHandler();
            LobbyHandler.CreateLobby("TestLobby");


            lobby.ConnectUser("Alice");
            Assert.Single(lobby.Users);
            Assert.Equal("Alice", lobby.Users[0].Username);

            var ex = Assert.Throws<Exception>(() => lobby.ConnectUser("Alice"));
            Assert.Contains("Player already in game", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void DisconnectUser_RemovesExistingUser_IsNoOpIfMissing()
        {
            var handler = new LobbyHandler();
            LobbyHandler.CreateLobby("TestLobby");


            lobby.ConnectUser("Alice");
            lobby.ConnectUser("Bob");
            Assert.Equal(2, lobby.Users.Count);

            lobby.DisconnectUser("Bob");
            Assert.Single(lobby.Users);
            Assert.Equal("Alice", lobby.Users[0].Username);

            // No throw if user not present
            var ex = Assert.Throws<Exception>(() => lobby.DisconnectUser("NotHere"));
            Assert.Contains("Cannot disconnect player not in lobby", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Single(lobby.Users);
        }

        [Fact]
        public void StartGame_Throws_If_Less_Than_Two_Users()
        {
            var lobby = new GameLobby();
            lobby.ConnectUser("Alice");

            var ex = Assert.Throws<Exception>(() => lobby.StartGame());
            Assert.Contains("Not enough players", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.False(lobby.GameStarted);
            Assert.Null(lobby.Game);
        }

        [Fact]
        public void StartGame_SetsGameStarted_BuildsGame_And_AppliesModels()
        {
            // TODO: models not implemented

        }


    }
}
