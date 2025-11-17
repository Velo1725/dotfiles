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
    public class GameUnitTest
    {
        private static void NoOp(Robot r, string a, Position? p) { }
        [Fact]
        public void Path_test()
        {
            //Assert.Equal("hej", GameboardsPathTest.PrintBoardPath());
        }
    }
}