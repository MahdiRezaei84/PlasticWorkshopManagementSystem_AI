using _0_Framework.Application;

namespace Workshop.Application.Tests.Common
{
    public class PagedResultTests
    {
        [Theory]
        [InlineData(0, 0)]
        [InlineData(20, 1)]
        [InlineData(21, 2)]
        public void TotalPages_RoundsUp(int totalCount, int expected)
        {
            var result = new PagedResult<int>(new List<int>(), totalCount, 1, 20);

            Assert.Equal(expected, result.TotalPages);
        }

        [Fact]
        public void HasNextPage_OnlyBeforeLastPage()
        {
            Assert.True(new PagedResult<int>(new List<int>(), 41, 2, 20).HasNextPage);
            Assert.False(new PagedResult<int>(new List<int>(), 41, 3, 20).HasNextPage);
        }
    }
}
