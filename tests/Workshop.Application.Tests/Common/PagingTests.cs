using Workshop.Application.Common;

namespace Workshop.Application.Tests.Common;

public class PagingTests
{
    private sealed class TestSearchModel : SearchModelBase
    {
    }

    [Fact]
    public void SearchModel_HasDefaults()
    {
        var model = new TestSearchModel();

        Assert.Equal(PagingDefaults.FirstPage, model.Page);
        Assert.Equal(PagingDefaults.PageSize, model.PageSize);
        Assert.Equal(0, model.Skip);
    }

    [Theory]
    [InlineData(0, PagingDefaults.FirstPage)]
    [InlineData(-3, PagingDefaults.FirstPage)]
    [InlineData(4, 4)]
    public void SearchModel_PageBelowFirst_IsCorrected(int page, int expected)
    {
        var model = new TestSearchModel { Page = page };

        Assert.Equal(expected, model.Page);
    }

    [Theory]
    [InlineData(0, PagingDefaults.PageSize)]
    [InlineData(10_000, PagingDefaults.MaxPageSize)]
    [InlineData(50, 50)]
    public void SearchModel_InvalidPageSize_IsCorrected(int pageSize, int expected)
    {
        var model = new TestSearchModel { PageSize = pageSize };

        Assert.Equal(expected, model.PageSize);
    }

    [Fact]
    public void SearchModel_Skip_IsBasedOnPageAndPageSize()
    {
        var model = new TestSearchModel { Page = 3, PageSize = 25 };

        Assert.Equal(50, model.Skip);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(20, 1)]
    [InlineData(21, 2)]
    public void PagedResult_TotalPages_RoundsUp(int totalCount, int expected)
    {
        var result = new PagedResult<int>([], totalCount, 1, 20);

        Assert.Equal(expected, result.TotalPages);
    }

    [Fact]
    public void PagedResult_HasNextPage_OnlyBeforeLastPage()
    {
        Assert.True(new PagedResult<int>([], 41, 2, 20).HasNextPage);
        Assert.False(new PagedResult<int>([], 41, 3, 20).HasNextPage);
    }
}
