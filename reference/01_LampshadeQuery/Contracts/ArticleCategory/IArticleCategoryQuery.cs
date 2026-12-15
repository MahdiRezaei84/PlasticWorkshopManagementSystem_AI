namespace _01_LampshadeQuery.Contracts.ArticleCategory
{
    public interface IArticleCategoryQuery
    {
        ArticleCategoryQueryModel GetArticleCategoryDetails(string slug);
        List<ArticleCategoryQueryModel> GetArticleCategories();
    }
}
