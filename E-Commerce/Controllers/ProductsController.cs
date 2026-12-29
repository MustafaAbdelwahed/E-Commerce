using E_Commerce.Data;
using E_Commerce.Dtos;
using E_Commerce.Dtos.producsDto;
using E_Commerce.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _dbContext;
        public ProductsController(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }




        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            List<GetProductDto> products = await _dbContext.Products.AsNoTracking().Where(p => p.IsActive)
                .Select(p => new GetProductDto
                {
                    Id = p.Id,
                    ProductName = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    StockQuantity = p.StockQuantity,
                    ImageUrl = p.ImageUrl,
                    IsActive = p.IsActive,
                    CreatedAt = p.CreatedAt,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category.Name
                }).ToListAsync();

            return Ok(products);
        }

        // New endpoint: filtering, sorting and pagination
        [HttpGet("search")]
        public async Task<IActionResult> GetProducts([FromQuery] ProductQueryParams query)
        {
            // CHANGED: new check, a clear error instead of a silent empty result
            if (query.MinPrice.HasValue && query.MaxPrice.HasValue && query.MinPrice > query.MaxPrice)
            {
                return BadRequest("MinPrice cannot be greater than MaxPrice");
            }

            IQueryable<Product> products = _dbContext.Products.AsNoTracking().Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(query.SearchName)) // CHANGED: IsNullOrWhiteSpace instead of IsNullOrEmpty
            {
                products = products.Where(p => p.Name.Contains(query.SearchName));
            }
            if (query.CategoryId.HasValue)
            {
                products = products.Where(p => p.CategoryId == query.CategoryId.Value);
            }
            if (query.MinPrice.HasValue)
            {
                products = products.Where(p => p.Price >= query.MinPrice.Value);
            }
            if (query.MaxPrice.HasValue)
            {
                products = products.Where(p => p.Price <= query.MaxPrice.Value);
            }

            bool asc = query.SortDir.ToLower() == "asc"; // CHANGED: computed once instead of in every case

            IOrderedQueryable<Product> ordered = query.SortBy.ToLower() switch // CHANGED: IOrderedQueryable so ThenBy works
            {
                "price" => asc ? products.OrderBy(p => (double)p.Price): products.OrderByDescending(p => (double)p.Price),  
                "newest" => asc ? products.OrderBy(p => p.CreatedAt) : products.OrderByDescending(p => p.CreatedAt),
                _ => asc ? products.OrderBy(p => p.Name) : products.OrderByDescending(p => p.Name)
            };

            products = ordered.ThenBy(p => p.Id); // CHANGED: tie-breaker so page 2 never repeats or skips a product

            List<GetProductDto> items = await products
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(p => new GetProductDto
                {
                    Id = p.Id,
                    ProductName = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    StockQuantity = p.StockQuantity,
                    ImageUrl = p.ImageUrl,
                    IsActive = p.IsActive,
                    CreatedAt = p.CreatedAt,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category.Name
                })
                .ToListAsync();

            int totalCount = await products.CountAsync();

            PagedResult<GetProductDto> pagedResult = new PagedResult<GetProductDto>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };
            return Ok(pagedResult);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetProductById(int id)
        {
            GetProductDto? product = await _dbContext.Products.AsNoTracking().Where(p => p.Id == id)
                .Select(p => new GetProductDto
                {
                    Id = p.Id,
                    ProductName = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    StockQuantity = p.StockQuantity,
                    ImageUrl = p.ImageUrl,
                    IsActive = p.IsActive,
                    CreatedAt = p.CreatedAt,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category.Name
                })
                .FirstOrDefaultAsync();

            if (product == null)
            {
                return NotFound("Product not found");
            }

            return Ok(product);
        }

        [HttpPost]
        public async Task<IActionResult> CreateProduct([FromBody] CreateProductDto productDto)
        {
            Category? category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == productDto.CategoryId);
            if (category == null)
            {
                return BadRequest("There is no Category with this Id " + productDto.CategoryId);
            }

            Product product = new Product
            {
                Name = productDto.Name.Trim(),
                Description = productDto.Description,
                Price = productDto.Price,
                StockQuantity = productDto.StockQuantity,
                ImageUrl = productDto.ImageUrl,
                CategoryId = productDto.CategoryId
            };
            _dbContext.Products.Add(product);
            await _dbContext.SaveChangesAsync();

            GetProductDto result = new GetProductDto
            {
                Id = product.Id,
                ProductName = product.Name,
                Description = product.Description,
                Price = product.Price,
                StockQuantity = product.StockQuantity,
                ImageUrl = product.ImageUrl,
                IsActive = product.IsActive,
                CreatedAt = product.CreatedAt,
                CategoryId = product.CategoryId,
                CategoryName = category.Name
            };
            return CreatedAtAction(nameof(GetProductById), new { id = product.Id }, result);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateProduct(int id, [FromBody] UpdateProductDto productDto)
        {
            Product? product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null)
            {
                return NotFound("Product not found");
            }

            if (!await _dbContext.Categories.AnyAsync(c => c.Id == productDto.CategoryId))
            {
                return BadRequest("There is no Category with this Id " + productDto.CategoryId);
            }

            product.Name = productDto.Name.Trim();
            product.Description = productDto.Description;
            product.Price = productDto.Price;
            product.StockQuantity = productDto.StockQuantity;
            product.ImageUrl = productDto.ImageUrl;
            product.IsActive = productDto.IsActive;
            product.CategoryId = productDto.CategoryId;

            await _dbContext.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            Product? product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null)
            {
                return NotFound("Product not found");
            }

            product.IsActive = false;
            await _dbContext.SaveChangesAsync();
            return NoContent();
        }
    }
}
