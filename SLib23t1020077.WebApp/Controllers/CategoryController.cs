using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23t1020077.BusinessLayer;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.WebApp.Controllers
{
    [Authorize]
    /// <summary>
    /// Các chức năng quản lý phân loại sách
    /// </summary>
    public class CategoryController(CategoryService _categoryService) : Controller
    {
        /// <summary>
        /// Giao diện hiển thị danh sách phân loại sách
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var model = await _categoryService.ListAsync();
            return View(model);
        }

        /// <summary>
        /// Nạp danh sách phân loại cha cho ô chọn (loại trừ chính phân loại đang sửa)
        /// </summary>
        private async Task LoadParentsAsync(int currentId)
        {
            var all = await _categoryService.ListAsync();
            ViewBag.ParentCategories = all.Where(c => c.CategoryId != currentId).ToList();
        }

        /// <summary>
        /// Giao diện để nhập phân loại sách mới
        /// </summary>
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung phân loại sách mới";
            await LoadParentsAsync(0);
            var model = new Category()
            {
                CategoryId = 0
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Giao diện để sửa thông tin phân loại sách
        /// </summary>
        /// <param name="id">Mã cần sửa</param>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin phân loại sách";
            var model = await _categoryService.GetAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            await LoadParentsAsync(id);
            return View(model);
        }

        /// <summary>
        /// Lưu dữ liệu (bổ sung nếu mã bằng 0, ngược lại là cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(Category data)
        {
            try
            {
                if (data.CategoryId == 0)
                    await _categoryService.AddAsync(data);
                else
                    await _categoryService.UpdateAsync(data);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                // Hiển thị lại form kèm thông báo lỗi nghiệp vụ
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);
                ViewBag.Title = data.CategoryId == 0 ? "Bổ sung phân loại sách mới" : "Cập nhật thông tin phân loại sách";
                await LoadParentsAsync(data.CategoryId);
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Giao diện để hỏi xác nhận xóa (GET) và thực hiện xóa (POST)
        /// </summary>
        /// <param name="id">Mã cần xóa</param>
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                try
                {
                    await _categoryService.DeleteAsync(id);
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ViewBag.Error = ex.Message;
                }
            }

            var model = await _categoryService.GetAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }
    }
}
