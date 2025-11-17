using api.Model;

namespace api.tests;

using System;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using api.Data;
using Xunit;

public class SqliteDbFixture : IDisposable
{
    public DbConnection Connection { get; }
    public DbContextOptions<AppDbContext> Options { get; }

    public SqliteDbFixture()
    {
        Connection = new SqliteConnection("Filename=:memory:");
        Connection.Open();

        Options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(Connection)
            .Options;

        using var ctx = new AppDbContext(Options);
        ctx.Database.EnsureCreated();
    }

    public void Dispose() => Connection.Dispose();
}

public class UserUnitTest : IClassFixture<SqliteDbFixture>
{
    private readonly DbContextOptions<AppDbContext> _options;

    public UserUnitTest(SqliteDbFixture fixture)
    {
        _options = fixture.Options;
    }

    private static async Task ClearUsersAsync(DbContextOptions<AppDbContext> options)
    {
        using var ctx = new AppDbContext(options);
        ctx.Users.RemoveRange(ctx.Users);
        await ctx.SaveChangesAsync();
    }

    [Fact]
    public async Task Can_Create_And_Store_Four_Users()
    {
        await ClearUsersAsync(_options);
        using var ctx = new AppDbContext(_options);
        var testUsernames = new[] { "Alice", "Bob", "Charlie", "Dennis" };
        var testUserPw = new[] { "Apw", "Bpw", "Cpw", "Dpw" };
        var service = new UserService(ctx);

        for (int i = 0; i < testUsernames.Length; i++)
        {
            var ok = await service.ValidateRegisterAsync(testUsernames[i], testUserPw[i], CancellationToken.None);
            Assert.True(ok);
        }
        using var viricationCtx = new AppDbContext(_options);
        var users = await viricationCtx.Users.AsNoTracking().OrderBy(u => u.Username).ToListAsync();
        Assert.Equal(4, users.Count);

        Assert.Collection(users,
            u => { Assert.Equal("Alice", u.Username); },
            u => { Assert.Equal("Bob", u.Username); },
            u => { Assert.Equal("Charlie", u.Username); },
            u => { Assert.Equal("Dennis", u.Username); }
        );

        Assert.True(BCrypt.Net.BCrypt.Verify("Apw", users.Single(u => u.Username == "Alice").PasswordHash));
        Assert.True(BCrypt.Net.BCrypt.Verify("Bpw", users.Single(u => u.Username == "Bob").PasswordHash));
        Assert.True(BCrypt.Net.BCrypt.Verify("Cpw", users.Single(u => u.Username == "Charlie").PasswordHash));
        Assert.True(BCrypt.Net.BCrypt.Verify("Dpw", users.Single(u => u.Username == "Dennis").PasswordHash));
    }

    [Fact]
    public async Task Duplicate_Usernames_Not_Allowed()
    {
        await ClearUsersAsync(_options);
        using var ctx = new AppDbContext(_options);
        var service = new UserService(ctx);

        var ok1 = await service.ValidateRegisterAsync("Alice", "pw", CancellationToken.None);
        Assert.True(ok1);
        var ok2 = await service.ValidateRegisterAsync("Alice", "pw", CancellationToken.None);
        Assert.False(ok2);
    }

    [Fact]
    public async Task Can_Only_Login_With_Correct_Password_And_If_User_Is_Registered()
    {
        await ClearUsersAsync(_options);
        using var ctx = new AppDbContext(_options);
        var service = new UserService(ctx);

        var users = await ctx.Users.AsNoTracking().OrderBy(u => u.Username).ToListAsync();
        Assert.Empty(users);

        string correctPw = "CorrectPassword123";

        var ok1 = await service.ValidateRegisterAsync("Alice", correctPw, CancellationToken.None);
        Assert.True(ok1);

        var ok2 = await service.ValidateLoginAsync("Alice", "WrongPassword321", CancellationToken.None);
        Assert.False(ok2);
        var ok3 = await service.ValidateLoginAsync("Bob", "@alsoWr0ng-.", CancellationToken.None);
        Assert.False(ok3);
        var ok4 = await service.ValidateLoginAsync("Bob", correctPw, CancellationToken.None);
        Assert.False(ok4);
        var ok5 = await service.ValidateLoginAsync("Alice", correctPw, CancellationToken.None);
        Assert.True(ok5);
    }
}
