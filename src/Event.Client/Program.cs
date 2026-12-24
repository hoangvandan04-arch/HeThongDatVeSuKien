using System.Net;
using System.Net.Http.Json;
using Event.Contracts.DTOs;

Console.InputEncoding = System.Text.Encoding.UTF8;
Console.OutputEncoding = System.Text.Encoding.UTF8;

using var http = new HttpClient
{
    BaseAddress = new Uri("http://localhost:5000"),
    Timeout = TimeSpan.FromSeconds(30)
};

while (true)
{
    Console.Clear();

    Console.WriteLine("==============================================");
    Console.WriteLine("          HỆ THỐNG ĐẶT VÉ SỰ KIỆN");
    Console.WriteLine("==============================================");
    Console.WriteLine("  1. Xem danh sách sự kiện");
    Console.WriteLine("  2. Xem chi tiết sự kiện");
    Console.WriteLine("  3. Đặt vé sự kiện");
    Console.WriteLine("  4. Tra cứu trạng thái đặt vé");
    Console.WriteLine("  0. Thoát chương trình");
    Console.WriteLine("==============================================");
    Console.Write("Nhập lựa chọn: ");

    var choice = Console.ReadLine();

    try
    {
        switch (choice)
        {
            case "1":
                await ShowEvents();
                break;

            case "2":
                await ShowEventDetail();
                break;

            case "3":
                await CreateBooking();
                break;

            case "4":
                await CheckBooking();
                break;

            case "0":
                Console.WriteLine("Cảm ơn bạn đã sử dụng chương trình!");
                return;

            default:
                Console.WriteLine("Lựa chọn không hợp lệ.");
                break;
        }
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Không thể kết nối API: {ex.Message}");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine("Yêu cầu quá thời gian chờ.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Đã xảy ra lỗi: {ex.Message}");
    }

    Console.WriteLine();
    Console.Write("Nhấn Enter để quay lại menu...");
    Console.ReadLine();
}

async Task ShowEvents()
{
    Console.Clear();
    Console.WriteLine("========== DANH SÁCH SỰ KIỆN ==========");

    var events = await http.GetFromJsonAsync<List<EventDto>>(
        "/api/events");

    if (events == null || events.Count == 0)
    {
        Console.WriteLine("Hiện chưa có sự kiện nào.");
        return;
    }

    foreach (var e in events)
    {
        Console.WriteLine("----------------------------------------------");
        Console.WriteLine($"Mã sự kiện: {e.Id}");
        Console.WriteLine($"Tên sự kiện: {e.Name}");
        Console.WriteLine($"Thời gian: {e.EventDate:dd/MM/yyyy HH:mm}");
        Console.WriteLine($"Giá vé: {e.Price:N0} VNĐ");
        Console.WriteLine($"Tổng số vé: {e.TotalTickets}");
        Console.WriteLine($"Vé còn lại: {e.AvailableTickets}");
    }

    Console.WriteLine("----------------------------------------------");
}

async Task ShowEventDetail()
{
    Console.Clear();
    Console.WriteLine("========== CHI TIẾT SỰ KIỆN ==========");

    Console.Write("Nhập mã sự kiện: ");

    if (!int.TryParse(Console.ReadLine(), out var id) || id <= 0)
    {
        Console.WriteLine("Mã sự kiện không hợp lệ.");
        return;
    }

    var response = await http.GetAsync($"/api/events/{id}");

    if (response.StatusCode == HttpStatusCode.NotFound)
    {
        Console.WriteLine("Không tìm thấy sự kiện.");
        return;
    }

    response.EnsureSuccessStatusCode();

    var e = await response.Content.ReadFromJsonAsync<EventDto>();

    if (e == null)
    {
        Console.WriteLine("Không đọc được thông tin sự kiện.");
        return;
    }

    Console.WriteLine("----------------------------------------------");
    Console.WriteLine($"Mã sự kiện: {e.Id}");
    Console.WriteLine($"Tên sự kiện: {e.Name}");
    Console.WriteLine($"Mô tả: {e.Description}");
    Console.WriteLine($"Thời gian: {e.EventDate:dd/MM/yyyy HH:mm}");
    Console.WriteLine($"Giá vé: {e.Price:N0} VNĐ");
    Console.WriteLine($"Tổng số vé: {e.TotalTickets}");
    Console.WriteLine($"Vé còn lại: {e.AvailableTickets}");
    Console.WriteLine("----------------------------------------------");
}

async Task CreateBooking()
{
    Console.Clear();
    Console.WriteLine("========== ĐẶT VÉ SỰ KIỆN ==========");

    Console.Write("Nhập mã sự kiện: ");

    if (!int.TryParse(Console.ReadLine(), out var eventId) || eventId <= 0)
    {
        Console.WriteLine("Mã sự kiện không hợp lệ.");
        return;
    }

    Console.Write("Nhập mã người dùng: ");
    var userId = Console.ReadLine()?.Trim();

    if (string.IsNullOrWhiteSpace(userId))
    {
        Console.WriteLine("Mã người dùng không được để trống.");
        return;
    }

    Console.Write("Nhập số lượng vé: ");

    if (!int.TryParse(Console.ReadLine(), out var quantity) || quantity <= 0)
    {
        Console.WriteLine("Số lượng vé phải lớn hơn 0.");
        return;
    }

    var request = new CreateBookingRequest
    {
        EventId = eventId,
        UserId = userId,
        Quantity = quantity
    };

    var response = await http.PostAsJsonAsync(
        "/api/bookings", request);

    if (!response.IsSuccessStatusCode)
    {
        var error = await response.Content.ReadAsStringAsync();
        Console.WriteLine("Không thể gửi yêu cầu đặt vé.");
        Console.WriteLine($"Chi tiết: {error}");
        return;
    }

    var booking = await response.Content.ReadFromJsonAsync<BookingDto>();

    if (booking == null)
    {
        Console.WriteLine("Không đọc được kết quả đặt vé.");
        return;
    }

    Console.WriteLine("----------------------------------------------");
    Console.WriteLine("ĐÃ GỬI YÊU CẦU ĐẶT VÉ THÀNH CÔNG!");
    Console.WriteLine($"Mã booking: {booking.Id}");
    Console.WriteLine($"Người đặt: {booking.UserId}");
    Console.WriteLine($"Mã sự kiện: {booking.EventId}");
    Console.WriteLine($"Số lượng vé: {booking.Quantity}");
    Console.WriteLine($"Trạng thái hiện tại: {booking.Status}");
    Console.WriteLine("----------------------------------------------");
    Console.WriteLine("Hệ thống đang xử lý yêu cầu đặt vé.");
    Console.WriteLine("Hãy sử dụng chức năng 4 để tra cứu kết quả.");
}

async Task CheckBooking()
{
    Console.Clear();
    Console.WriteLine("========== TRA CỨU ĐẶT VÉ ==========");

    Console.Write("Nhập mã booking: ");

    if (!int.TryParse(Console.ReadLine(), out var id) || id <= 0)
    {
        Console.WriteLine("Mã booking không hợp lệ.");
        return;
    }

    var response = await http.GetAsync($"/api/bookings/{id}");

    if (response.StatusCode == HttpStatusCode.NotFound)
    {
        Console.WriteLine("Không tìm thấy đơn đặt vé.");
        return;
    }

    response.EnsureSuccessStatusCode();

    var booking =
        await response.Content.ReadFromJsonAsync<BookingStatusDto>();

    if (booking == null)
    {
        Console.WriteLine("Không đọc được thông tin booking.");
        return;
    }

    Console.WriteLine("----------------------------------------------");
    Console.WriteLine($"Mã booking: {booking.BookingId}");
    Console.WriteLine($"Trạng thái: {booking.Status}");
    Console.WriteLine($"Thông báo: {booking.Message}");
    Console.WriteLine("----------------------------------------------");
}
