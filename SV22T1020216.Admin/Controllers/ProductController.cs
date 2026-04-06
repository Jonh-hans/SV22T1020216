using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Catalog;
using System.Globalization;

namespace SV22T1020216.Admin.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class ProductController : Controller
    {
        private const int PAGE_SIZE = 20;
        private const string SEARCH_CONDITION = "ProductSearchCondition";

        // =========================================================
        // 1. DANH SÁCH & TÌM KIẾM
        // =========================================================

        public async Task<IActionResult> Index()
        {
            var condition = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_CONDITION);
            if (condition == null)
                condition = new ProductSearchInput
                {
                    Page        = 1,
                    PageSize    = PAGE_SIZE,
                    SearchValue = "",
                    CategoryID  = 0,
                    SupplierID  = 0,
                    MinPrice    = 0,
                    MaxPrice    = 0
                };

            var (cats, sups) = await SelectListHelper.CategoriesAndSuppliers();
            ViewBag.Categories = cats;
            ViewBag.Suppliers  = sups;
            return View(condition);
        }

        public async Task<IActionResult> Search(ProductSearchInput condition)
        {
            ApplicationContext.SetSessionData(SEARCH_CONDITION, condition);
            var result = await CatalogDataService.ListProductsAsync(condition);
            return View(result);
        }

        // =========================================================
        // 2. BỔ SUNG / CẬP NHẬT THÔNG TIN CHUNG
        // =========================================================

        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung Mặt hàng";
            var (cats, sups) = await SelectListHelper.CategoriesAndSuppliers();
            ViewBag.Categories = cats;
            ViewBag.Suppliers  = sups;
            var model = new Product { ProductID = 0, IsSelling = true };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Title = "Cập nhật Mặt hàng";
            var (cats, sups) = await SelectListHelper.CategoriesAndSuppliers();
            ViewBag.Categories = cats;
            ViewBag.Suppliers  = sups;
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            ViewBag.Title = data.ProductID == 0 ? "Bổ sung Mặt hàng" : "Cập nhật Mặt hàng";
            var (cats, sups) = await SelectListHelper.CategoriesAndSuppliers();
            ViewBag.Categories = cats;
            ViewBag.Suppliers  = sups;

            // Parse Price bằng InvariantCulture (tránh lỗi do Culture vi-VN)
            var priceStr = Request.Form["Price"].FirstOrDefault() ?? "";
            if (decimal.TryParse(priceStr, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price))
                data.Price = price;

            // Đọc IsSelling trực tiếp từ Request.Form
            // (hidden field + checkbox cùng tên khiến model binder lấy nhầm giá trị đầu tiên)
            data.IsSelling = Request.Form["IsSelling"].Any(v => v == "true");

            // Validate
            if (string.IsNullOrWhiteSpace(data.ProductName))
                ModelState.AddModelError(nameof(data.ProductName), "Tên mặt hàng không được để trống");
            else if (await CatalogDataService.IsProductNameDuplicateAsync(data.ProductName, data.ProductID))
                ModelState.AddModelError(nameof(data.ProductName),
                    $"Tên mặt hàng \"{data.ProductName}\" đã tồn tại, vui lòng chọn tên khác");

            if (string.IsNullOrWhiteSpace(data.Unit))
                ModelState.AddModelError(nameof(data.Unit), "Đơn vị tính không được để trống");

            if (data.Price <= 0)
                ModelState.AddModelError(nameof(data.Price), "Giá bán phải lớn hơn 0");

            if (!ModelState.IsValid)
                return View("Edit", data);

            try
            {
                if (uploadPhoto != null && uploadPhoto.Length > 0)
                {
                    string ext      = Path.GetExtension(uploadPhoto.FileName).ToLower();
                    string fileName = $"{Guid.NewGuid()}{ext}";
                    string filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await uploadPhoto.CopyToAsync(stream);
                    data.Photo = fileName;
                }

                if (string.IsNullOrEmpty(data.Photo))             data.Photo              = "nophoto.png";
                if (string.IsNullOrEmpty(data.ProductDescription)) data.ProductDescription = "";

                if (data.ProductID == 0)
                {
                    int newId = await CatalogDataService.AddProductAsync(data);
                    TempData["SuccessMessage"] = "Bổ sung mặt hàng thành công!";
                    return RedirectToAction("Edit", new { id = newId });
                }
                else
                {
                    await CatalogDataService.UpdateProductAsync(data);
                    TempData["SuccessMessage"] = "Cập nhật mặt hàng thành công!";
                    return RedirectToAction("Edit", new { id = data.ProductID });
                }
            }
            catch
            {
                ModelState.AddModelError("", "Lưu dữ liệu thất bại, vui lòng thử lại");
                return View("Edit", data);
            }
        }

        // =========================================================
        // 3. XÓA MẶT HÀNG
        // =========================================================

        public async Task<IActionResult> Delete(int id = 0)
        {
            ViewBag.Title = "Xóa Mặt hàng";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteConfirm(int id = 0)
        {
            bool isUsed = await CatalogDataService.IsUsedProductAsync(id);
            if (isUsed)
            {
                TempData["ErrorMessage"] = "Không thể xóa mặt hàng này vì đã có trong đơn hàng";
                return RedirectToAction("Index");
            }
            await CatalogDataService.DeleteProductAsync(id);
            TempData["SuccessMessage"] = "Đã xóa mặt hàng thành công!";
            return RedirectToAction("Index");
        }

        // =========================================================
        // 4. THUỘC TÍNH MẶT HÀNG
        // =========================================================

        public IActionResult CreateAttribute(int id = 0)
        {
            ViewBag.Title = "Bổ sung Thuộc tính";
            var model = new ProductAttribute
            {
                AttributeID  = 0,
                ProductID    = id,
                DisplayOrder = 1
            };
            return View("EditAttribute", model);
        }

        public async Task<IActionResult> EditAttribute(int id = 0, long attributeId = 0)
        {
            ViewBag.Title = "Cập nhật Thuộc tính";
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null)
                return RedirectToAction("Edit", new { id });
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            ViewBag.Title = data.AttributeID == 0 ? "Bổ sung Thuộc tính" : "Cập nhật Thuộc tính";

            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Tên thuộc tính không được để trống");
            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Giá trị thuộc tính không được để trống");
            if (data.DisplayOrder <= 0)
                data.DisplayOrder = 1;

            if (!ModelState.IsValid)
                return View("EditAttribute", data);

            try
            {
                if (data.AttributeID == 0)
                {
                    await CatalogDataService.AddAttributeAsync(data);
                    TempData["SuccessMessage"] = "Bổ sung thuộc tính thành công!";
                }
                else
                {
                    await CatalogDataService.UpdateAttributeAsync(data);
                    TempData["SuccessMessage"] = "Cập nhật thuộc tính thành công!";
                }
                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch
            {
                ModelState.AddModelError("", "Lưu dữ liệu thất bại, vui lòng thử lại");
                return View("EditAttribute", data);
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAttribute(int id = 0, long attributeId = 0)
        {
            await CatalogDataService.DeleteAttributeAsync(attributeId);
            TempData["SuccessMessage"] = "Đã xóa thuộc tính thành công!";
            return RedirectToAction("Edit", new { id });
        }

        // =========================================================
        // 5. THƯ VIỆN ẢNH MẶT HÀNG
        // =========================================================

        public IActionResult CreatePhoto(int id = 0)
        {
            ViewBag.Title = "Bổ sung Ảnh cho Mặt hàng";
            var model = new ProductPhoto
            {
                PhotoID      = 0,
                ProductID    = id,
                DisplayOrder = 1,
                IsHidden     = false
            };
            return View("EditPhoto", model);
        }

        public async Task<IActionResult> EditPhoto(int id = 0, long photoId = 0)
        {
            ViewBag.Title = "Cập nhật Ảnh Mặt hàng";
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null)
                return RedirectToAction("Edit", new { id });
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            ViewBag.Title = data.PhotoID == 0 ? "Bổ sung Ảnh cho Mặt hàng" : "Cập nhật Ảnh Mặt hàng";

            if (data.DisplayOrder <= 0) data.DisplayOrder = 1;
            if (string.IsNullOrEmpty(data.Description)) data.Description = "";

            // Đọc IsHidden trực tiếp từ Request.Form (cùng lý do như IsSelling)
            data.IsHidden = Request.Form["IsHidden"].Any(v => v == "true");

            if (uploadPhoto != null && uploadPhoto.Length > 0)
            {
                string ext      = Path.GetExtension(uploadPhoto.FileName).ToLower();
                string fileName = $"{Guid.NewGuid()}{ext}";
                string filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                using var stream = new FileStream(filePath, FileMode.Create);
                await uploadPhoto.CopyToAsync(stream);
                data.Photo = fileName;
            }

            if (data.PhotoID == 0 && string.IsNullOrEmpty(data.Photo))
            {
                ModelState.AddModelError("", "Vui lòng chọn file ảnh để tải lên");
                return View("EditPhoto", data);
            }

            try
            {
                if (data.PhotoID == 0)
                {
                    await CatalogDataService.AddPhotoAsync(data);
                    TempData["SuccessMessage"] = "Bổ sung ảnh thành công!";
                }
                else
                {
                    await CatalogDataService.UpdatePhotoAsync(data);
                    TempData["SuccessMessage"] = "Cập nhật ảnh thành công!";
                }
                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch
            {
                ModelState.AddModelError("", "Lưu ảnh thất bại, vui lòng thử lại");
                return View("EditPhoto", data);
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeletePhoto(int id = 0, long photoId = 0)
        {
            await CatalogDataService.DeletePhotoAsync(photoId);
            TempData["SuccessMessage"] = "Đã xóa ảnh thành công!";
            return RedirectToAction("Edit", new { id });
        }
    }
}
