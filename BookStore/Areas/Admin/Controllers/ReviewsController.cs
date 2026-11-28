
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using BookStore.Models;

namespace BookStore.Areas.Admin.Controllers
{
    public class ReviewsController : Controller
    {
        private BookStoreEntities db = new BookStoreEntities();

        // GET: Admin/Reviews
        public ActionResult Index(string searchString, int page = 1)
        {
            int pageSize = 10;

            // Tổng số đánh giá trong hệ thống
            ViewBag.ReviewCount = db.Reviews.Count();

            // Lấy danh sách đánh giá
            var reviews = db.Reviews
                .Include(r => r.Book)
                .Include(r => r.User);

            // Tìm theo mã đánh giá, tên sách hoặc số sao
            if (!String.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();

                int searchNumber;
                bool isNumber = int.TryParse(searchString, out searchNumber);

                reviews = reviews.Where(r =>
                    (isNumber && r.ReviewID == searchNumber) ||
                    (r.Book != null && r.Book.Title.Contains(searchString)) ||
                    (isNumber && r.Rating == searchNumber)
                );
            }

            // Tổng số đánh giá sau khi tìm kiếm
            int totalReviews = reviews.Count();

            // Tổng số trang
            int totalPages = (int)Math.Ceiling(
                (double)totalReviews / pageSize);

            // Kiểm tra số trang hợp lệ
            if (page < 1)
            {
                page = 1;
            }

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            // Lấy danh sách đánh giá của trang hiện tại
            var reviewList = reviews
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.ReviewID)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Lưu thông tin tìm kiếm và phân trang
            ViewBag.SearchString = searchString;
            ViewBag.TotalReviews = totalReviews;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(reviewList);
        }

        // GET: Admin/Reviews/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Review review = db.Reviews
                .Include(r => r.Book)
                .Include(r => r.User)
                .FirstOrDefault(r => r.ReviewID == id);

            if (review == null)
            {
                return HttpNotFound();
            }

            return View(review);
        }

        // GET: Admin/Reviews/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Review review = db.Reviews
                .Include(r => r.Book)
                .Include(r => r.User)
                .FirstOrDefault(r => r.ReviewID == id);

            if (review == null)
            {
                return HttpNotFound();
            }

            return View(review);
        }

        // POST: Admin/Reviews/Delete/5
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Review review = db.Reviews.Find(id);

            if (review == null)
            {
                return HttpNotFound();
            }

            db.Reviews.Remove(review);
            db.SaveChanges();

            return RedirectToAction("Index");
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
