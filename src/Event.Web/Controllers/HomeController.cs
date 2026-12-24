using Event.Contracts.DTOs;
using Event.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;

namespace Event.Web.Controllers;

public class HomeController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;

    public HomeController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<IActionResult> Index()
    {
        var events = new List<EventViewModel>();

        try
        {
            var client = _httpClientFactory.CreateClient("EventApi");
            events = await client.GetFromJsonAsync<List<EventViewModel>>("api/events")
                     ?? new List<EventViewModel>();
        }
        catch (Exception ex)
        {
            ViewBag.ApiError = "Không thể kết nối Event.Api: " + ex.Message;
        }

        return View(events);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("EventApi");
            var item = await client.GetFromJsonAsync<EventViewModel>($"api/events/{id}");

            if (item == null)
                return NotFound();

            return View(item);
        }
        catch (Exception ex)
        {
            ViewBag.ApiError = "Không thể kết nối Event.Api: " + ex.Message;
            return View("Error");
        }
    }

    [HttpGet]
    public async Task<IActionResult> Booking(int id)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("EventApi");
            var item = await client.GetFromJsonAsync<EventViewModel>($"api/events/{id}");

            if (item == null)
                return NotFound();

            return View(item);
        }
        catch (Exception ex)
        {
            ViewBag.ApiError = "Không thể kết nối Event.Api: " + ex.Message;
            return View("Error");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(int eventId, string userId, int quantity)
    {
        if (string.IsNullOrWhiteSpace(userId) || quantity <= 0 || eventId <= 0)
        {
            TempData["BookingError"] = "Vui lòng kiểm tra thông tin đặt vé.";
            return RedirectToAction(nameof(Booking), new { id = eventId });
        }

        try
        {
            var client = _httpClientFactory.CreateClient("EventApi");

            var request = new CreateBookingRequest
            {
                EventId = eventId,
                UserId = userId.Trim(),
                Quantity = quantity
            };

            var response = await client.PostAsJsonAsync("api/bookings", request);

            if (!response.IsSuccessStatusCode)
            {
                TempData["BookingError"] =
                    "Không thể đặt vé: " + await response.Content.ReadAsStringAsync();

                return RedirectToAction(nameof(Booking), new { id = eventId });
            }

            var booking = await response.Content.ReadFromJsonAsync<BookingDto>();

            if (booking == null)
            {
                TempData["BookingError"] = "API không trả về thông tin booking.";
                return RedirectToAction(nameof(Booking), new { id = eventId });
            }

            TempData["BookingId"] = booking.Id;
            TempData["BookingMessage"] =
                $"Đã gửi yêu cầu đặt {booking.Quantity} vé. Trạng thái: {booking.Status}.";
        }
        catch (Exception ex)
        {
            TempData["BookingError"] = "Lỗi kết nối API: " + ex.Message;
        }

        return RedirectToAction(nameof(Confirmation));
    }

    [HttpGet]
    public IActionResult Confirmation()
    {
        ViewBag.BookingId = TempData["BookingId"];
        ViewBag.BookingMessage = TempData["BookingMessage"];
        ViewBag.BookingError = TempData["BookingError"];

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> BookingStatus(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "Mã booking không hợp lệ." });

        try
        {
            var client = _httpClientFactory.CreateClient("EventApi");
            var response = await client.GetAsync($"api/bookings/{id}");
            var content = await response.Content.ReadAsStringAsync();

            return new ContentResult
            {
                Content = content,
                ContentType = "application/json",
                StatusCode = (int)response.StatusCode
            };
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { message = ex.Message });
        }
    }
    [HttpGet]
    public async Task<IActionResult> BookingList()
    {
        try
        {
            var client = _httpClientFactory.CreateClient("EventApi");
            var events = await client.GetFromJsonAsync<List<EventViewModel>>("api/events")
                         ?? new List<EventViewModel>();

            return View(events);
        }
        catch (Exception ex)
        {
            ViewBag.ApiError = "Không thể kết nối Event.Api: " + ex.Message;
            return View(new List<EventViewModel>());
        }
    }
}
