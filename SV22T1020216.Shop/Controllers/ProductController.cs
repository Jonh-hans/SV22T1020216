using Microsoft.AspNetCore.Mvc;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Catalog;
using SV22T1020216.Shop.Models;

namespace SV22T1020216.Shop.Controllers
{
    public class ProductController : Controller
    {
        private const int PAGE_SIZE      = 12;
        private const string SESSION_KEY = "ShopProductSearch";

        // ── Full page (load lần đầu) ───────────────────────────────────────
        public async Task<IActionResult> Index(
            string? searchValue = null, int categoryId = 0,
            decimal minPrice = 0, decimal maxPrice = 0,
            int page = 1, string viewMode = "grid")
        {
            ProductSearchInput input;
            bool isNewSearch = Request.Query.Count > 0;

            if (isNewSearch)
            {
                input = new ProductSearchInput
                {
                    Page        = page < 1 ? 1 : page,
                    PageSize    = PAGE_SIZE,
                    SearchValue = searchValue?.Trim() ?? "",
                    CategoryID  = categoryId,
                    MinPrice    = minPrice,
                    MaxPrice    = maxPrice
                };
                HttpContext.Session.SetString(SESSION_KEY + "_viewMode", viewMode);
            }
            else
            {
                input    = HttpContext.Session.GetObject<ProductSearchInput>(SESSION_KEY)
                           ?? new ProductSearchInput { Page = 1, PageSize = PAGE_SIZE };
                viewMode = HttpContext.Session.GetString(SESSION_KEY + "_viewMode") ?? "grid";
            }

            HttpContext.Session.SetObject(SESSION_KEY, input);

            var (products, categories) =
                await CatalogDataService.ListProductsWithCategoriesAsync(input);

            return View(new ProductListViewModel
            {
                SearchInput = input,
                Result      = products,
                Categories  = categories,
                ViewMode    = viewMode
            });
        }

        // ── AJAX Filter — trả JSON data, JS tự dựng HTML ──────────────────
        // Không dùng View/PartialView để tránh _ViewStart áp Layout
        [HttpGet]
        public async Task<IActionResult> Filter(
            string? searchValue = null, int categoryId = 0,
            decimal minPrice = 0, decimal maxPrice = 0,
            int page = 1, string viewMode = "grid")
        {
            var input = new ProductSearchInput
            {
                Page        = page < 1 ? 1 : page,
                PageSize    = PAGE_SIZE,
                SearchValue = searchValue?.Trim() ?? "",
                CategoryID  = categoryId,
                MinPrice    = minPrice,
                MaxPrice    = maxPrice
            };

            HttpContext.Session.SetObject(SESSION_KEY, input);
            HttpContext.Session.SetString(SESSION_KEY + "_viewMode", viewMode);

            var result = await CatalogDataService.ListProductsAsync(input);

            // Trả JSON — JS nhận và render HTML, không dính _ViewStart/_Layout
            var items = result.DataItems.Select(p => new
            {
                productID   = p.ProductID,
                productName = p.ProductName,
                unit        = p.Unit,
                price       = p.Price,
                priceText   = p.Price.ToString("N0"),
                photo       = string.IsNullOrEmpty(p.Photo) ? "nophoto.png" : p.Photo
            }).ToList();

            return Json(new
            {
                items,
                totalCount  = result.RowCount,
                pageCount   = result.PageCount,
                currentPage = result.Page,
                viewMode,
                searchValue = input.SearchValue,
                categoryId  = input.CategoryID,
                minPrice    = input.MinPrice,
                maxPrice    = input.MaxPrice
            });
        }

        public async Task<IActionResult> Detail(int id = 0)
        {
            if (id <= 0) return RedirectToAction(nameof(Index));
            var detail = await CatalogDataService.GetProductDetailAsync(id);
            return detail == null ? View("NotFound") : View(detail);
        }

        public IActionResult ByCategory(int id = 0)
            => RedirectToAction(nameof(Index), new { categoryId = id, page = 1 });
    }
}
