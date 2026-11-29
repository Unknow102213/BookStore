using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using BookStore.Models;
using System.IO;

namespace BookStore.Areas.Admin.Controllers
{
    public class BooksController : Controller
    {
        private BookStoreEntities db = new BookStoreEntities();

        // GET: Admin/Books
        public ActionResult Index(string searchString, int page = 1)
        {
            // Số sách hiển thị trên mỗi trang
            int pageSize = 10;

            // Lấy danh sách sách
            var books = db.Books.Include(b => b.Category);

            // Tìm kiếm sách
            if (!String.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();

                books = books.Where(b =>
                    b.BookID.ToString().Contains(searchString) ||
                    b.Title.Contains(searchString) ||
                    (b.AuthorName != null && b.AuthorName.Contains(searchString)) ||
                    b.Category.CategoryName.Contains(searchString)
                );
            }

            // Đếm tổng số sách sau khi tìm kiếm
            int totalBooks = books.Count();

            // Tính tổng số trang
            int totalPages = (int)Math.Ceiling(
                (double)totalBooks / pageSize
            );

            // Kiểm tra trang hợp lệ
            if (page < 1)
            {
                page = 1;
            }

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            // Sắp xếp và lấy sách của trang hiện tại
            var bookList = books
                .OrderBy(b => b.BookID)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Lưu thông tin để hiển thị trên View
            ViewBag.BookCount = db.Books.Count();
            ViewBag.TotalBooks = totalBooks;
            ViewBag.SearchString = searchString;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(bookList);
        }


        // GET: Admin/Books/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Book book = db.Books.Include(b => b.Category).FirstOrDefault(b => b.BookID == id);
            if (book == null)
            {
                return HttpNotFound();
            }
            return View(book);
        }

        // Kiểm tra định dạng và dung lượng ảnh
        private bool IsValidImage(HttpPostedFileBase imageFile)
        {
            if (imageFile == null || imageFile.ContentLength == 0)
                return false;

            string extension = Path.GetExtension(imageFile.FileName)
                .ToLower();

            string[] allowedExtensions =
            {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    };

            if (!allowedExtensions.Contains(extension))
                return false;

            // Giới hạn dung lượng 5 MB
            if (imageFile.ContentLength > 5 * 1024 * 1024)
                return false;

            return true;
        }

        // Lưu ảnh vào thư mục Books
        private string SaveBookImage(HttpPostedFileBase imageFile)
        {
            string folderPath = Server.MapPath("~/Content/img/");

            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            string extension = Path.GetExtension(imageFile.FileName).ToLower();
            string fileName = Guid.NewGuid().ToString() + extension;
            string filePath = Path.Combine(folderPath, fileName);

            imageFile.SaveAs(filePath);

            return "~/Content/img/" + fileName;
        }

        // GET: Admin/Books/Create
        public ActionResult Create()
        {
            ViewBag.CategoryID = new SelectList(db.Categories, "CategoryID", "CategoryName");
            return View();
        }

        // POST: Admin/Books/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(
            [Bind(Include = "BookID,CategoryID,Title,AuthorName,Description,Price,StockQuantity")] Book book,
            HttpPostedFileBase imageFile)
        {
            // Bắt buộc chọn ảnh khi thêm sách
            if (imageFile == null || imageFile.ContentLength == 0)
            {
                ModelState.AddModelError("imageFile", "Vui lòng chọn ảnh bìa sách.");
            }
            else if (!IsValidImage(imageFile))
            {
                ModelState.AddModelError(
                    "imageFile",
                    "Chỉ chấp nhận ảnh JPG, JPEG, PNG, WEBP và dung lượng tối đa 5 MB."
                );
            }

            // Không kiểm tra ImageURL vì đường dẫn được tạo sau khi tải ảnh lên
            ModelState.Remove("ImageURL");

            if (ModelState.IsValid)
            {
                book.ImageURL = SaveBookImage(imageFile);
                book.IsActive = true;
                book.CreatedAt = DateTime.Now;

                db.Books.Add(book);
                db.SaveChanges();

                return RedirectToAction("Index");
            }

            ViewBag.CategoryID = new SelectList(
                db.Categories,
                "CategoryID",
                "CategoryName",
                book.CategoryID
            );

            return View(book);
        }


        // GET: Admin/Books/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Book book = db.Books.Find(id);
            if (book == null)
            {
                return HttpNotFound();
            }
            ViewBag.CategoryID = new SelectList(db.Categories, "CategoryID", "CategoryName", book.CategoryID);
            return View(book);
        }

        // POST: Admin/Books/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(
            [Bind(Include = "BookID,CategoryID,Title,AuthorName,Description,Price,StockQuantity,IsActive")] Book book,
            HttpPostedFileBase imageFile)
        {
            Book bookInDatabase = db.Books.Find(book.BookID);

            if (bookInDatabase == null)
            {
                return HttpNotFound();
            }

            // Chỉ kiểm tra ảnh khi Admin chọn ảnh mới
            if (imageFile != null && imageFile.ContentLength > 0)
            {
                if (!IsValidImage(imageFile))
                {
                    ModelState.AddModelError(
                        "imageFile",
                        "Chỉ chấp nhận ảnh JPG, JPEG, PNG, WEBP và dung lượng tối đa 5 MB."
                    );
                }
            }

            ModelState.Remove("ImageURL");

            if (ModelState.IsValid)
            {
                bookInDatabase.CategoryID = book.CategoryID;
                bookInDatabase.Title = book.Title;
                bookInDatabase.AuthorName = book.AuthorName;
                bookInDatabase.Description = book.Description;
                bookInDatabase.Price = book.Price;
                bookInDatabase.StockQuantity = book.StockQuantity;
                // Kiểm tra sách chuyển từ đang kinh doanh sang ngừng kinh doanh
                if (bookInDatabase.IsActive && !book.IsActive)
                {
                    // Lấy sách này khỏi tất cả giỏ hàng
                    var cartItems = db.CartItems
                        .Where(ci => ci.BookID == book.BookID)
                        .ToList();

                    db.CartItems.RemoveRange(cartItems);
                }

                // Cập nhật trạng thái kinh doanh
                bookInDatabase.IsActive = book.IsActive;

                // Chỉ cập nhật ảnh nếu Admin chọn ảnh mới
                if (imageFile != null && imageFile.ContentLength > 0)
                {
                    bookInDatabase.ImageURL = SaveBookImage(imageFile);
                }

                db.SaveChanges();

                return RedirectToAction("Index");
            }

            ViewBag.CategoryID = new SelectList(
                db.Categories,
                "CategoryID",
                "CategoryName",
                book.CategoryID
            );

            return View(book);
        }


        // GET: Admin/Books/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            Book book = db.Books.Find(id);

            if (book == null)
            {
                return HttpNotFound();
            }

            // Kiểm tra sách đã từng được mua chưa
            bool hasOrder = db.OrderDetails.Any(
                od => od.BookID == id
            );

            // Kiểm tra sách đã có đánh giá chưa
            bool hasReview = db.Reviews.Any(
                r => r.BookID == id
            );

            ViewBag.CanDelete = !hasOrder && !hasReview;

            if (hasOrder)
            {
                ViewBag.DeleteMessage =
                    "Không thể xóa sách vì sách đã phát sinh đơn hàng.";
            }
            else if (hasReview)
            {
                ViewBag.DeleteMessage =
                    "Không thể xóa sách vì sách đã có đánh giá.";
            }

            return View(book);
        }


        // POST: Admin/Books/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Book book = db.Books.Find(id);

            if (book == null)
            {
                return HttpNotFound();
            }

            // Kiểm tra lịch sử mua hàng
            bool hasOrder = db.OrderDetails.Any(
                od => od.BookID == id
            );

            // Kiểm tra đánh giá
            bool hasReview = db.Reviews.Any(
                r => r.BookID == id
            );
            
            // Không cho phép xóa sách đã bán hoặc có đánh giá
            if (hasOrder || hasReview)
            {
                return RedirectToAction("Delete", new { id = id });
            }

            // Lấy tất cả sản phẩm này trong giỏ hàng của khách
            var cartItems = db.CartItems
                .Where(ci => ci.BookID == id)
                .ToList();

            // Xóa sách khỏi tất cả giỏ hàng
            db.CartItems.RemoveRange(cartItems);

            // Xóa sách khỏi database
            db.Books.Remove(book);

            // Lưu thay đổi
            db.SaveChanges();

            TempData["Success"] = "Xóa sách thành công.";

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
