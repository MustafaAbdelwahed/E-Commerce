using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Dtos.producsDto
{
    public class ProductQueryParams
    {
        public string? SearchName { get; set; }
        public int? CategoryId { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }

        [RegularExpression("^(name|price|newest)$")]
        public string SortBy { get; set; } = "name";

        [RegularExpression("^(asc|desc)$")]
        public string SortDir { get; set; } = "asc";

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } =10;
    }
}
