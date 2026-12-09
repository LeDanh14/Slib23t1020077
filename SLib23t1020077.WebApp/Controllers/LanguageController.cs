using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23t1020077.BusinessLayer;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.WebApp.Controllers
{
    [Authorize]
    /// <summary>
    /// Các chức năng quản lý ngôn ngữ
    /// </summary>
    public class LanguageController(LanguageService _languageService) : Controller
    {
        /// <summary>
        /// Giao diện hiển thị danh sách ngôn ngữ
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var model = await _languageService.ListAsync();
            return View(model);
        }

        /// <summary>
        /// Giao diện để nhập ngôn ngữ mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung ngôn ngữ mới";
            var model = new Language()
            {
                LanguageId = 0
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Giao diện để sửa thông tin ngôn ngữ
        /// </summary>
        /// <param name="id">Mã cần sửa</param>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin ngôn ngữ";
            var model = await _languageService.GetAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        /// <summary>
        /// Lưu dữ liệu (bổ sung nếu mã bằng 0, ngược lại là cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(Language data)
        {
            try
            {
                if (data.LanguageId == 0)
                    await _languageService.AddAsync(data);
                else
                    await _languageService.UpdateAsync(data);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                // Hiển thị lại form kèm thông báo lỗi nghiệp vụ
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);
                ViewBag.Title = data.LanguageId == 0 ? "Bổ sung ngôn ngữ mới" : "Cập nhật thông tin ngôn ngữ";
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
                    await _languageService.DeleteAsync(id);
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ViewBag.Error = ex.Message;
                }
            }

            var model = await _languageService.GetAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }
    }
}
