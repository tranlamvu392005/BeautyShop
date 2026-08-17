using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace BeautyShop.Controllers
{
    public class ChatController : Controller
    {
        private readonly IConfiguration _config;
        private readonly HttpClient _http;

        public ChatController(IConfiguration config, IHttpClientFactory httpFactory)
        {
            _config = config;
            _http = httpFactory.CreateClient();
        }

        [HttpPost]
        public async Task<IActionResult> Ask([FromBody] ChatRequest req)
        {
            if (string.IsNullOrWhiteSpace(req?.Message))
                return Json(new { reply = "Vui long nhap cau hoi." });

            var apiKey = _config["Groq:ApiKey"];

            // Groq API - OpenAI-compatible format
            var url = "https://api.groq.com/openai/v1/chat/completions";

            var body = new
            {
                model = "llama3-8b-8192",
                messages = new[]
                {
                    new {
                        role = "system",
                        content = "Ban la tro ly tu van my pham chuyen nghiep cua BeautyShop - cua hang my pham chinh hang. Nhiem vu: tu van san pham lam dep, duong da, trang diem, cham soc toc. Goi y san pham phu hop voi loai da va nhu cau. Huong dan cach su dung san pham. Tra loi cau hoi ve chinh sach doi tra, van chuyen. Tra loi ngan gon, than thien, chuyen nghiep bang tieng Viet. Neu cau hoi khong lien quan den my pham, nhe nhang huong khach ve chu de nay."
                    },
                    new {
                        role = "user",
                        content = req.Message
                    }
                },
                temperature = 0.7,
                max_tokens = 512
            };

            var json = JsonSerializer.Serialize(body);
            var httpContent = new StringContent(json, Encoding.UTF8, "application/json");
            _http.DefaultRequestHeaders.Clear();
            _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

            try
            {
                var response = await _http.PostAsync(url, httpContent);
                var responseStr = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                    return Json(new { reply = $"[DEBUG] HTTP {(int)response.StatusCode}: {responseStr}" });

                var doc = JsonDocument.Parse(responseStr);
                var reply = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

                return Json(new { reply = reply ?? "Xin loi, toi chua hieu cau hoi." });
            }
            catch (Exception ex)
            {
                return Json(new { reply = $"[DEBUG] Loi: {ex.Message}" });
            }
        }
    }

    public class ChatRequest
    {
        public string? Message { get; set; }
    }
}

