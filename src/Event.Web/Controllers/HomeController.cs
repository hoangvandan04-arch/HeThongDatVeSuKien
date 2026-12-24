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
        catch (HttpRequestException)
        {
            ViewBag.ApiError = "Không thể kết nối Event.Api. Hãy kiểm tra API tại localhost:5000.";
        }
        catch (System.Text.Json.JsonException)
        {
            ViewBag.ApiError = "Dữ liệu trả về từ API không hợp lệ.";
        }

        return View(events);
    }
}
