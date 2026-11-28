using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using BookStore.Models;

namespace BookStore.Areas.Admin.Controllers
{
    public class OrdersController : Controller
    {
        private BookStoreEntities db = new BookStoreEntities();
        
        // GET: Admin/Orders
        public ActionResult Index(string searchString, int page = 1)
        {
            int pageSize = 10;

            // Tổng số đơn hàng trong hệ thống
            ViewBag.OrderCount = db.Orders.Count();

            // Lấy danh sách đơn hàng
            var orders = db.Orders.Include(o => o.User);

            // Tìm theo mã đơn hàng, email hoặc trạng thái
            if (!String.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();

                int orderId;
                bool isOrderId = int.TryParse(searchString, out orderId);

                orders = orders.Where(o =>
                    (isOrderId && o.OrderID == orderId) ||
                    (o.User != null && o.User.Email.Contains(searchString)) ||
                    (o.Status != null && o.Status.Contains(searchString))
                );
            }

            // Tổng số đơn hàng sau khi tìm kiếm
            int totalOrders = orders.Count();

            // Tổng số trang
            int totalPages = (int)Math.Ceiling(
                (double)totalOrders / pageSize);

            // Kiểm tra số trang hợp lệ
            if (page < 1)
            {
                page = 1;
            }

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            // Lấy danh sách đơn hàng của trang hiện tại
            var orderList = orders
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.OrderID)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Lưu thông tin tìm kiếm và phân trang
            ViewBag.SearchString = searchString;
            ViewBag.TotalOrders = totalOrders;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(orderList);
        }

        // GET: Admin/Orders/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Order order = db.Orders
                .Include(o => o.OrderDetails.Select(od => od.Book))
                .FirstOrDefault(o => o.OrderID == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            return View(order);
        }

        // GET: Admin/Orders/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Order order = db.Orders.Find(id);
            if (order == null)
            {
                return HttpNotFound();
            }
            ViewBag.UserID = new SelectList(db.Users, "UserID", "Email", order.UserID);
            return View(order);
        }

        // POST: Admin/Orders/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "OrderID,Status,Notes")] Order formOrder)
        {
            Order order = db.Orders.Find(formOrder.OrderID);

            if (order == null)
            {
                return HttpNotFound();
            }

            if (ModelState.IsValid)
            {
                string currentStatus = order.Status;
                string newStatus = formOrder.Status;

                // Kiểm tra trạng thái được phép chuyển
                bool isValidTransition = false;

                if (currentStatus == "Chờ xác nhận" &&
                    (newStatus == "Đang chuẩn bị" || newStatus == "Đã hủy"))
                {
                    isValidTransition = true;
                }
                else if (currentStatus == "Đang chuẩn bị" &&
                    (newStatus == "Đang giao hàng" || newStatus == "Đã hủy"))
                {
                    isValidTransition = true;
                }
                else if (currentStatus == "Đang giao hàng" &&
                    newStatus == "Đã nhận hàng")
                {
                    isValidTransition = true;
                }                

                if (!isValidTransition)
                {
                    ModelState.AddModelError("Status",
                        "Trạng thái chuyển đổi không hợp lệ.");

                    formOrder.OrderDate = order.OrderDate;
                    formOrder.TotalAmount = order.TotalAmount;

                    return View(formOrder);
                }

                // Cập nhật trạng thái đơn hàng
                order.Status = newStatus;
                order.Notes = formOrder.Notes;

                // Tự động cập nhật trạng thái thanh toán
                if (newStatus == "Đã nhận hàng" &&
                    order.PaymentStatus == "Chưa thanh toán")
                {
                    order.PaymentStatus = "Đã thanh toán";
                }                

                db.SaveChanges();

                return RedirectToAction("Index");
            }

            formOrder.OrderDate = order.OrderDate;
            formOrder.TotalAmount = order.TotalAmount;

            return View(formOrder);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
