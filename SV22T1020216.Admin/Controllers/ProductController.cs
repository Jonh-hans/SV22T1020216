using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Models.Catalog;

namespace SV22T1020216.Admin.Controllers
{
    [Authorize]
    public class ProductController : Controller
    {
        private const int PAGE_SIZE = 20;
        private const string SEARCH_CONDITION = "ProductSearchCondition";

        // =========================================================
        // 1. QUẢN LÝ THÔNG TIN CHUNG CỦA MẶT HÀNG
        // =========================================================

        public IActionResult Index()
        {
            var condition = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_CONDITION);
            if (condition == null)
                condition = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = PAGE_SIZE,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            return View(condition);
        }

        public async Task<IActionResult> Search(ProductSearchInput condition)
        {
            ApplicationContext.SetSessionData(SEARCH_CONDITION, condition);
            var result = await CatalogDataService.ListProductsAsync(condition);
            return View(result);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung Mặt hàng";
            var (cats, sups) = await SelectListHelper.CategoriesAndSuppliers();
            ViewBag.Categories = cats;
            ViewBag.Suppliers  = sups;
            var model = new Product() { ProductID = 0, IsSelling = true };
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

            if (string.IsNullOrWhiteSpace(data.ProductName))
                ModelState.AddModelError(nameof(data.ProductName), "Tên mặt hàng không được để trống");
            if (string.IsNullOrWhiteSpace(data.Unit))
                ModelState.AddModelError(nameof(data.Unit), "Đơn vị tính không được để trống");
            if (data.Price <= 0)
                ModelState.AddModelError(nameof(data.Price), "Giá bán phải lớn hơn 0");

            if (!ModelState.IsValid)
                return View("Edit", data);

            try
            {
                // Upload ảnh
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";
                if (string.IsNullOrEmpty(data.ProductDescription)) data.ProductDescription = "";

                if (data.ProductID == 0)
                {
                    int newId = await CatalogDataService.AddProductAsync(data);
                    return RedirectToAction("Edit", new { id = newId });
                }
                else
                {
                    await CatalogDataService.UpdateProductAsync(data);
                    return RedirectToAction("Edit", new { id = data.ProductID });
                }
            }
            catch
            {
                ModelState.AddModelError("", "Lưu dữ liệu thất bại, vui lòng thử lại");
                return View("Edit", data);
            }
        }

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
            var result = await CatalogDataService.DeleteProductAsync(id);
            if (!result)
                TempData["ErrorMessage"] = "Không thể xóa mặt hàng này vì có dữ liệu liên quan";
            return RedirectToAction("Index");
        }

        // =========================================================
        // 2. QUẢN LÝ THUỘC TÍNH MẶT HÀNG (ATTRIBUTE)
        // =========================================================

        public async Task<IActionResult> ListAttributes(int id = 0)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");
            var attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.ProductID = id;
            return View(attributes);
        }

        public IActionResult CreateAttribute(int id = 0)
        {
            ViewBag.Title = "Bổ sung Thuộc tính";
            var model = new ProductAttribute()
            {
                AttributeID = 0,
                ProductID = id,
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
                    await CatalogDataService.AddAttributeAsync(data);
                else
                    await CatalogDataService.UpdateAttributeAsync(data);

                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch
            {
                ModelState.AddModelError("", "Lưu dữ liệu thất bại, vui lòng thử lại");
                return View("EditAttribute", data);
            }
        }

        public async Task<IActionResult> DeleteAttribute(int id = 0, long attributeId = 0)
        {
            await CatalogDataService.DeleteAttributeAsync(attributeId);
            return RedirectToAction("Edit", new { id });
        }

        // =========================================================
        // 3. QUẢN LÝ THƯ VIỆN ẢNH MẶT HÀNG (PHOTO)
        // =========================================================

        public async Task<IActionResult> ListPhotos(int id = 0)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");
            var photos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.ProductID = id;
            return View(photos);
        }

        public IActionResult CreatePhoto(int id = 0)
        {
            ViewBag.Title = "Bổ sung Ảnh cho Mặt hàng";
            var model = new ProductPhoto()
            {
                PhotoID = 0,
                ProductID = id,
                DisplayOrder = 1,
                IsHidden = false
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

            // Upload file ảnh (bắt buộc khi tạo mới)
            if (uploadPhoto != null)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                data.Photo = fileName;
            }

            if (data.PhotoID == 0 && string.IsNullOrEmpty(data.Photo))
            {
                ModelState.AddModelError("", "Vui lòng chọn file ảnh");
                return View("EditPhoto", data);
            }

            try
            {
                if (data.PhotoID == 0)
                    await CatalogDataService.AddPhotoAsync(data);
                else
                    await CatalogDataService.UpdatePhotoAsync(data);

                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch
            {
                ModelState.AddModelError("", "Lưu ảnh thất bại, vui lòng thử lại");
                return View("EditPhoto", data);
            }
        }

        public async Task<IActionResult> DeletePhoto(int id = 0, long photoId = 0)
        {
            await CatalogDataService.DeletePhotoAsync(photoId);
            return RedirectToAction("Edit", new { id });
        }
    }
}
