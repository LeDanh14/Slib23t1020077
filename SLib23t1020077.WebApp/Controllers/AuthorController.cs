using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23t1020077.BusinessLayer;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.WebApp.Controllers
{
    [Authorize]
    /// <summary>
    /// Các chức năng quản lý tác giả
    /// </summary>
    public class AuthorController(AuthorService _authorService) : Controller
    {
        /// <summary>
        /// Giao diện hiển thị danh sách tác giả
        /// </summary>
        public async Task<IActionResult> Index()
        {
            try
            {
                var model = await _authorService.ListAsync();
                return View(model);
            }
            catch (Exception ex)
            {
                // Không lấy được dữ liệu: hiển thị thông báo lỗi cùng danh sách rỗng
                TempData["Error"] = ex.Message;
                return View(new List<Author>());
            }
        }

        /// <summary>
        /// Giao diện để nhập tác giả mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung tác giả mới";
            var model = new Author()
            {
                AuthorId = 0
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Giao diện để sửa thông tin tác giả
        /// </summary>
        /// <param name="id">Mã cần sửa</param>
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin tác giả";
                var model = await _authorService.GetAsync(id);
                if (model == null)
                    return RedirectToAction("Index");
                return View(model);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Lưu dữ liệu (bổ sung nếu mã bằng 0, ngược lại là cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(Author data)
        {
            try
            {
                if (data.AuthorId == 0)
                    await _authorService.AddAsync(data);
                else
                    await _authorService.UpdateAsync(data);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                // Hiển thị lại form kèm thông báo lỗi nghiệp vụ
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);
                ViewBag.Title = data.AuthorId == 0 ? "Bổ sung tác giả mới" : "Cập nhật thông tin tác giả";
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Giao diện để hỏi xác nhận xóa (GET) và thực hiện xóa (POST)
        /// </summary>
        /// <param name="id">Mã cần xóa</param>
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (Request.Method == "POST")
                {
                    try
                    {
                        await _authorService.DeleteAsync(id);
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        // Không xóa được (ví dụ đang được sử dụng): ở lại trang xác nhận và báo lỗi
                        ViewBag.Error = ex.Message;
                    }
                }

                var model = await _authorService.GetAsync(id);
                if (model == null)
                    return RedirectToAction("Index");
                return View(model);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Index");
            }
        }
    }
}
//làm bài thi phải có try catch 