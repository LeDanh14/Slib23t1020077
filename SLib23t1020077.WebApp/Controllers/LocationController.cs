using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23t1020077.BusinessLayer;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.WebApp.Controllers
{
    [Authorize]
    /// <summary>
    /// Các chức năng quản lý nơi lưu trữ sách
    /// </summary>
    public class LocationController(LocationService _locationService) : Controller
    {
        /// <summary>
        /// Giao diện hiển thị danh sách nơi lưu trữ sách
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var model = await _locationService.ListAsync();
            return View(model);
        }

        /// <summary>
        /// Giao diện để nhập nơi lưu trữ sách mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nơi lưu trữ sách mới";
            var model = new Location()
            {
                LocationId = 0
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Giao diện để sửa thông tin nơi lưu trữ sách
        /// </summary>
        /// <param name="id">Mã cần sửa</param>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nơi lưu trữ sách";
            var model = await _locationService.GetAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        /// <summary>
        /// Lưu dữ liệu (bổ sung nếu mã bằng 0, ngược lại là cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(Location data)
        {
            try
            {
                if (data.LocationId == 0)
                    await _locationService.AddAsync(data);
                else
                    await _locationService.UpdateAsync(data);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                // Hiển thị lại form kèm thông báo lỗi nghiệp vụ
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);
                ViewBag.Title = data.LocationId == 0 ? "Bổ sung nơi lưu trữ sách mới" : "Cập nhật thông tin nơi lưu trữ sách";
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
                    await _locationService.DeleteAsync(id);
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ViewBag.Error = ex.Message;
                }
            }

            var model = await _locationService.GetAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }
    }
}
