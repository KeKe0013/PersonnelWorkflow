using Microsoft.AspNetCore.Mvc;
using PersonnelWorkflow.Models;
using System.Diagnostics;
using System.Text;
using System.Security.Cryptography;
using System.Xml;

namespace PersonnelWorkflow.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ILogger<HomeController> _logger;
        private readonly dbContext _db;
        private readonly IConfiguration _configuration;

        public HomeController(ILogger<HomeController> logger, dbContext context, IConfiguration configuration)
        {
            _logger = logger;
            _db = context ?? throw new ArgumentNullException(nameof(context));
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Login()
        {
            // 如果 Session 中的登入狀態已清空，返回登入頁面
            if (HttpContext.Session.GetString("userName") == null)
            {
                ViewData["isLogin"] = 0;
            }
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [HttpPost]
        [Route("api/Home/ValidateLogin")]
        public async Task<IActionResult> ValidateLogin([FromBody] UserAccount loginRequest)
        {
            // 取得帳號與密碼
            var account = loginRequest.Account;
            var password = loginRequest.Password;

            // 密碼經 MD5 加密
            var md5Password = ComputeMD5Hash(password);
            var baseUrl = _configuration["ExternalAuth:BaseUrl"];
            var clientId = _configuration["ExternalAuth:ClientId"];
            string url = $"{baseUrl}?id={clientId}&a={account}&p={md5Password}";

            // 發送 HTTP 請求
            var result = await CallWebService(url);

            // 處理回傳結果
            if (result == "N" || result == "")
            {
                return Json(new { result = "N", message = "帳號或密碼錯誤" });
            }

            // 登入成功後，將 userCard 寫入 Session
            HttpContext.Session.SetString("userCard", result);

            // 檢查權限
            var isManager = _db.ManagerAuthority
               .FirstOrDefault(ma => ma.EmployeeNo == result);

            if (isManager != null && isManager.Authority == "1")
            {
                // 管理者權限，導向管理者頁面
                HttpContext.Session.SetInt32("isManager", 1);
                return Json(new
                {
                    result = "Y",
                    message = "登入成功，進入管理者頁面",
                    isManager = 1,
                    isLogin = 1
                });
            }
            else
            {
                // 一般使用者，導向使用者頁面
                HttpContext.Session.SetInt32("isManager", 0);
                return Json(new { result = "Y", redirectUrl = Url.Action("UserIndex", "User"), message = "登入成功，進入使用者頁面" });
            }
        }
        // MD5 加密方法
        private string ComputeMD5Hash(string input)
        {
            using (var md5 = MD5.Create())
            {
                var inputBytes = Encoding.UTF8.GetBytes(input);
                var hashBytes = md5.ComputeHash(inputBytes);
                var sb = new StringBuilder();
                foreach (var b in hashBytes)
                {
                    sb.Append(b.ToString("x2")); // 轉換為十六進位
                }
                return sb.ToString();
            }
        }

        // 呼叫 WebService 並取得回傳結果
        private async Task<string> CallWebService(string url)
        {
            using (var httpClient = new HttpClient())
            {
                var response = await httpClient.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    var xmlContent = await response.Content.ReadAsStringAsync();

                    // 解析 XML 回傳結果
                    var xmlDoc = new XmlDocument();
                    xmlDoc.LoadXml(xmlContent);
                    var resultNode = xmlDoc.SelectSingleNode("//result");
                    if (resultNode != null)
                    {
                        return resultNode.InnerText;
                    }
                }
                return "N"; // 發生錯誤時，回傳 "N"
            }
        }

        [HttpGet]
        public IActionResult Logout()
        {
            // 清除 Session
            HttpContext.Session.Clear();

            // 清除 Cookies
            Response.Cookies.Delete(".AspNetCore.Session");

            // 導向登入頁面
            return RedirectToAction("Login", "Home");
        }
    }
}