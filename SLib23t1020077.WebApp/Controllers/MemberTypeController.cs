using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23t1020077.BusinessLayer;
using SLib23t1020077.Models.Entities;

namespace SLib23t1020077.WebApp.Controllers
{
    [Authorize]
    /// <summary>
    /// Các chức năng quản lý phân loại độc giả
    /// </summary>
    public class MemberTypeController(MemberTypeService _memberTypeService) : Controller
    {
        /// <summary>
        /// Giao diện hiển thị danh sách phân loại độc giả
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var model = await _memberTypeService.ListAsync();
            return View(model);
        }

        /// <summary>
        /// Giao diện để nhập phân loại độc giả mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung phân loại độc giả mới";
            var model = new MemberType()
            {
                MemberTypeId = 0
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Giao diện để sửa thông tin phân loại độc giả
        /// </summary>
        /// <param name="id">Mã cần sửa</param>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin phân loại độc giả";
            var model = await _memberTypeService.GetAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        /// <summary>
        /// Lưu dữ liệu (bổ sung nếu mã bằng 0, ngược lại là cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(MemberType data)
        {
            try
            {
                if (data.MemberTypeId == 0)
                    await _memberTypeService.AddAsync(data);
                else
                    await _memberTypeService.UpdateAsync(data);
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                // Hiển thị lại form kèm thông báo lỗi nghiệp vụ
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, ex.Message);
                ViewBag.Title = data.MemberTypeId == 0 ? "Bổ sung phân loại độc giả mới" : "Cập nhật thông tin phân loại độc giả";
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
                    await _memberTypeService.DeleteAsync(id);
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ViewBag.Error = ex.Message;
                }
            }

            var model = await _memberTypeService.GetAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }
    }
}
