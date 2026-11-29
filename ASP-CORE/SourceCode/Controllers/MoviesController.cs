using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using _31241026322_SachThiPhuongTrinh.Data;
using _31241026322_SachThiPhuongTrinh.Extension;
using _31241026322_SachThiPhuongTrinh.Models;

namespace _31241026322_SachThiPhuongTrinh.Controllers
{
    public class MoviesController : Controller
    {
        private const string DefaultPicturePath = "/images/no-image.jpg";
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _config;

        public MoviesController(ApplicationDbContext context, IWebHostEnvironment env, IConfiguration config)
        {
            _context = context;
            _env = env;
            _config = config;
        }

        // Lưu ảnh trong wwwroot/images và trả về đường dẫn để lưu trong CSDL.
        private async Task<string> SaveImageAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return null;
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }.Contains(ext))
            {
                return null;
            }

            var folder = Path.Combine(_env.WebRootPath, "images");
            Directory.CreateDirectory(folder);

            var fileName = Guid.NewGuid().ToString("N") + ext;
            await using var stream = System.IO.File.Create(Path.Combine(folder, fileName));
            await file.CopyToAsync(stream);
            return "/images/" + fileName;
        }

        // GET: Movies
        public async Task<IActionResult> Index()
        {
            var applicationDbContext = _context.Movies.Include(m => m.GenreObj);
            return View(await applicationDbContext.ToListAsync());
        }

        public async Task<IActionResult> AddToCart(int id)
        {
            var movie = await _context.Movies.AsNoTracking().SingleOrDefaultAsync(item => item.ID == id);
            if (movie == null)
            {
                return RedirectToAction(nameof(Index));
            }

            await HttpContext.Session.LoadAsync();
            var hoaDon = HttpContext.Session.Get<HoaDon>("HoaDon");
            var chiTiet = hoaDon.ChiTietHoaDons.FirstOrDefault(item => item.MaMovie == id);
            if (chiTiet == null)
            {
                hoaDon.ChiTietHoaDons.Add(new ChiTietHoaDon
                {
                    MaMovie = id,
                    MovieObj = movie,
                    SoLuong = 1
                });
            }
            else
            {
                chiTiet.SoLuong++;
            }

            hoaDon.TongTien = hoaDon.ChiTietHoaDons.Sum(item => item.SoLuong * item.MovieObj.Price);
            HttpContext.Session.Set("HoaDon", hoaDon);
            return View(hoaDon);
        }

        public async Task<IActionResult> RemoveFromCart(int maMovies)
        {
            await HttpContext.Session.LoadAsync();
            var hoaDon = HttpContext.Session.Get<HoaDon>("HoaDon");
            var chiTiet = hoaDon.ChiTietHoaDons.FirstOrDefault(item => item.MaMovie == maMovies);
            if (chiTiet != null)
            {
                hoaDon.ChiTietHoaDons.Remove(chiTiet);
            }

            hoaDon.TongTien = hoaDon.ChiTietHoaDons.Sum(item => item.SoLuong * item.MovieObj.Price);
            HttpContext.Session.Set("HoaDon", hoaDon);
            return View("AddToCart", hoaDon);
        }

        [HttpGet]
        public IActionResult Checkout()
        {
            return View(new ShippingDetail());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(
            [Bind("Name,Address,Email,Mobile")] ShippingDetail detail)
        {
            await HttpContext.Session.LoadAsync();
            var hoaDon = HttpContext.Session.Get<HoaDon>("HoaDon");

            if (hoaDon.ChiTietHoaDons.Count == 0)
            {
                ModelState.AddModelError("", "Sorry, your cart is empty!");
            }

            if (!ModelState.IsValid)
            {
                return View(detail);
            }

            var order = new HoaDon { NgayLap = DateTime.Now, TongTien = hoaDon.TongTien };
            foreach (var item in hoaDon.ChiTietHoaDons)
            {
                order.ChiTietHoaDons.Add(new ChiTietHoaDon
                {
                    MaMovie = item.MaMovie,
                    SoLuong = item.SoLuong
                });
            }

            _context.HoaDons.Add(order);
            _context.ShippingDetails.Add(detail);
            await _context.SaveChangesAsync();
            HttpContext.Session.Remove("HoaDon");

            var gmail = _config["Email:Address"];
            var appPassword = _config["Email:AppPassword"];
            if (!string.IsNullOrWhiteSpace(gmail) && !string.IsNullOrWhiteSpace(appPassword))
            {
                Func<string, string> enc = System.Net.WebUtility.HtmlEncode;
                var body = new StringBuilder()
                    .AppendLine("<p>A new order has been submitted</p><hr />")
                    .AppendLine("<p>Items:</p><ul>");
                foreach (var item in hoaDon.ChiTietHoaDons)
                {
                    var subtotal = item.MovieObj.Price * item.SoLuong;
                    body.AppendLine($"<li>{item.SoLuong} x {enc(item.MovieObj.Title)} (subtotal: {subtotal:N0})</li>");
                }

                body.AppendLine("</ul>")
                    .AppendLine($"<p>Total order value: {order.TongTien:N0}</p><hr />")
                    .AppendLine($"<p>Ship to:<br/>{enc(detail.Name)}<br/>{enc(detail.Address)}<br/>{enc(detail.Mobile)}</p>");

                await EmailServiceNew.SendMailGoogleSmtp(
                    gmail, detail.Email, "New order submitted!", body.ToString(), gmail, appPassword);
            }

            return View("CheckoutCompleted");
        }

        // GET: Movies/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movie = await _context.Movies
                .Include(m => m.GenreObj)
                .FirstOrDefaultAsync(m => m.ID == id);
            if (movie == null)
            {
                return NotFound();
            }

            return View(movie);
        }

        // GET: Movies/Create
        public IActionResult Create()
        {
            ViewData["GenreID"] = new SelectList(_context.Genres, "ID", "Name");
            return View();
        }

        // POST: Movies/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Movie movie)
        {
            if (ModelState.IsValid)
            {
                movie.ID = 0;
                movie.GenreObj = null;
                movie.PicturePath = await SaveImageAsync(movie.PictureUpload) ?? DefaultPicturePath;
                _context.Add(movie);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["GenreID"] = new SelectList(_context.Genres, "ID", "Name", movie.GenreID);
            return View(movie);
        }

        // GET: Movies/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movie = await _context.Movies.FindAsync(id);
            if (movie == null)
            {
                return NotFound();
            }
            ViewData["GenreID"] = new SelectList(_context.Genres, "ID", "Name", movie.GenreID);
            return View(movie);
        }

        // POST: Movies/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Movie movie)
        {
            if (id != movie.ID)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var existingMovie = await _context.Movies.FindAsync(id);
                if (existingMovie == null)
                {
                    return NotFound();
                }

                try
                {
                    existingMovie.Title = movie.Title;
                    existingMovie.Summary = movie.Summary;
                    existingMovie.ReleaseDate = movie.ReleaseDate;
                    existingMovie.Genre = movie.Genre;
                    existingMovie.GenreID = movie.GenreID;
                    existingMovie.Price = movie.Price;
                    existingMovie.Rated = movie.Rated;

                    var newPath = await SaveImageAsync(movie.PictureUpload);
                    if (newPath != null || string.IsNullOrEmpty(existingMovie.PicturePath))
                    {
                        existingMovie.PicturePath = newPath ?? DefaultPicturePath;
                    }

                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MovieExists(movie.ID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["GenreID"] = new SelectList(_context.Genres, "ID", "Name", movie.GenreID);
            return View(movie);
        }

        // GET: Movies/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movie = await _context.Movies
                .Include(m => m.GenreObj)
                .FirstOrDefaultAsync(m => m.ID == id);
            if (movie == null)
            {
                return NotFound();
            }

            return View(movie);
        }

        // POST: Movies/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _context.Movies.FindAsync(id);
            if (movie != null)
            {
                _context.Movies.Remove(movie);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MovieExists(int id)
        {
            return _context.Movies.Any(e => e.ID == id);
        }
    }
}
