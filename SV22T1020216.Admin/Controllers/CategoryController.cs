using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Catalog;
using SV22T1020216.Models.Common;

namespace SV22T1020216.Admin.Controllers
{
    [Authorize]
    public class CategoryController : Controller
    {
        private const int PAGE_SIZE = 20;
        private const string SEARCH_CONDITION = "CategorySearchCondition";

        // 1. Danh sách
        public IActionResult Index()
        {
            var condition = ApplicationContext.GetSessionData<PaginationSearchInput>(SEARCH_CONDITION);
            if (condition == null)
                condition = new PaginationSearchInput() { Page = 1, PageSize = PAGE_SIZE, SearchValue = "" };
            return View(condition);
        }

        // Action Search (trả về PartialView cho AJAX)
        public async Task<IActionResult> Search(PaginationSearchInput condition)
        {
            ApplicationContext.SetSessionData(SEARCH_CONDITION, condition);
            var result = await CatalogDataService.ListCategoriesAsync(condition);
            return View(result);
        }

        // 2. Giao diện Bổ sung
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Loại hàng";
            var model = new Category() { CategoryID = 0 };
            return View("Edit", model);
        }

        // 3. Giao diện Cập nhật
        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Title = "Cập nhật Loại hàng";
            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        // 4. Lưu dữ liệu (bổ sung hoặc cập nhật)
        [HttpPost]
        public async Task<IActionResult> SaveData(Category data, IFormFile? uploadPhoto)
        {
            ViewBag.Title = data.CategoryID == 0 ? "Bổ sung Loại hàng" : "Cập nhật Loại hàng";

            if (string.IsNullOrWhiteSpace(data.CategoryName))
                ModelState.AddModelError(nameof(data.CategoryName), "Tên loại hàng không được để trống");

            if (!ModelState.IsValid)
                return View("Edit", data);

            try
            {
                // Xử lý upload ảnh (tương tự Product)
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/categories", fileName);

                    // Tạo thư mục nếu chưa có
                    Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";
                if (string.IsNullOrEmpty(data.Description)) data.Description = "";

                if (data.CategoryID == 0)
                    await CatalogDataService.AddCategoryAsync(data);
                else
                    await CatalogDataService.UpdateCategoryAsync(data);

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("", "Lưu dữ liệu thất bại, vui lòng thử lại");
                return View("Edit", data);
            }
        }

        // 5. Giao diện Xóa
        public async Task<IActionResult> Delete(int id = 0)
        {
            ViewBag.Title = "Xóa Loại hàng";
            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        // 6. Thực hiện Xóa
        [HttpPost]
        public async Task<IActionResult> DeleteConfirm(int id = 0)
        {
            var result = await CatalogDataService.DeleteCategoryAsync(id);
            if (!result)
                TempData["ErrorMessage"] = "Không thể xóa loại hàng này vì có dữ liệu liên quan";
            return RedirectToAction("Index");
        }
    }
}
