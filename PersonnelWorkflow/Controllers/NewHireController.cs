using Microsoft.AspNetCore.Mvc;
using PersonnelWorkflow.Models;
using PersonnelWorkflow.Services;
using PersonnelWorkflow.ViewModels;
using System.Drawing.Printing;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace PersonnelWorkflow.Controllers
{
    public class NewHireController : BaseController
    {
        private readonly dbContext _db; // 全域宣告資料庫物件
        private readonly IFundingService _fundingService; // 全域宣告 FundingService 物件
        private readonly EmailService _emailService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        private string userCard;

        public NewHireController(dbContext context, IFundingService fundingService, EmailService emailService, IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
        {
            _db = context ?? throw new ArgumentNullException(nameof(context));
            _fundingService = fundingService ?? throw new ArgumentNullException(nameof(fundingService));
            _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            userCard = _httpContextAccessor.HttpContext?.Session.GetString("userCard") ?? "";
        }

        //GET，負責讀取
        public IActionResult partTimeAssistant(int? isLogin, int? isManager, string category)
        {
            ViewBag.usercard = userCard;
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            var model = new Models.PartTime_order
            {
                Application = "新聘",
                Category = category,
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult partTimeAssistant(Models.PartTime_order partTime_order, int? isLogin, int? isManager, string submitAction, string category)
        {

            ModelState.Remove(nameof(partTime_order.ApplicantName));
            ModelState.Remove(nameof(partTime_order.ApplicationOffice));
            ModelState.Remove(nameof(partTime_order.LeaderName));
            ModelState.Remove(nameof(partTime_order.Status));
            ModelState.Remove(nameof(partTime_order.StudyStatusMemo));
            ModelState.Remove(nameof(partTime_order.PartTime_orderNo));
            ModelState.Remove(nameof(partTime_order.PlanStartDate));
            ModelState.Remove(nameof(partTime_order.PlanEndDate));
            ModelState.Remove(nameof(partTime_order.PlanNo));
            ModelState.Remove(nameof(partTime_order.ResignDate));
            ModelState.Remove(nameof(partTime_order.SalaryChangeDate));
            ModelState.Remove(nameof(partTime_order.isApplyRenewal));
            ModelState.Remove(nameof(partTime_order.isApplyResignation));
            ModelState.Remove(nameof(partTime_order.isApplySalaryChange));
            ModelState.Remove(nameof(partTime_order.projtype));
            ModelState.Remove(nameof(partTime_order.CommissionName));


            int taiwanYear = DateTime.Now.Year - 1911;
            string type = category.StartsWith("勞僱型") ? "01" : category.StartsWith("學習型") ? "02" : "00";
            if (type == "00")
            {
                ModelState.AddModelError("", "無法辨識的類別。請確認類別是否正確。");
                return View(partTime_order);
            }
            int maxSerial = _db.FullTime_order
                .Where(o => o.FullTime_orderNo.ToString().StartsWith(taiwanYear.ToString() + type))
                .AsEnumerable()
                .Select(o => int.Parse(o.FullTime_orderNo.ToString().Substring(5)))
                .DefaultIfEmpty(0)
                .Max();

            maxSerial = Math.Max(maxSerial, _db.PartTime_order
                .Where(o => o.PartTime_orderNo.ToString().StartsWith(taiwanYear.ToString() + type))
                .AsEnumerable()
                .Select(o => int.Parse(o.PartTime_orderNo.ToString().Substring(5)))
                .DefaultIfEmpty(0)
                .Max());


            string newOrderID = $"{taiwanYear:D3}{type}{(maxSerial + 1):D5}";





            if (submitAction == "save")
            {
                partTime_order.Status = "未送出";
            }
            else if (submitAction == "submit")
            {
                partTime_order.Status = "待審核";
            }
            else
            {
                return RedirectToAction("UserIndex", "User");
            }

            string planStartDate = partTime_order.PlanStartDate;
            string planEndDate = partTime_order.PlanEndDate;
            string employedStartDate = partTime_order.EmployedStartDate;
            string employedEndDate = partTime_order.EmployedEndDate;


            if (!(string.Compare(employedStartDate, employedEndDate) == -1))
            {
                ModelState.AddModelError("EmployedEndDate", "約用開始日期晚於結束日期");
            }


            if (planStartDate != null && planEndDate != null)
            {
                if (!(string.Compare(planStartDate, employedStartDate) <= 0 && string.Compare(employedEndDate, planEndDate) <= 0))
                {
                    ModelState.AddModelError("EmployedEndDate", "約用時間不在計畫時間範圍內");
                }
            }

            if (partTime_order.StudyStatus != "本校學生" && partTime_order.StudyStatusMemo == null)
            {
                ModelState.AddModelError("studyStatus", "請輸入身分別資訊");
            }



            if (ModelState.IsValid)
            {
                var userCard = HttpContext.Session.GetString("userCard");
                // 從資料庫查詢登入帳號對應的 UserName
                var depHirer = _fundingService.GetDepHirerInfo(userCard);
                if (depHirer == null)
                {
                    // 如果找不到使用者資料，可以選擇回傳錯誤或其他處理
                    return RedirectToAction("Error", "Home");
                }

                // 將 UserName 傳遞到視圖
                ViewData["userName"] = depHirer.UserName;
                partTime_order.PartTime_orderNo = newOrderID;

                partTime_order.Application = "新聘";
                partTime_order.Category = category;
                partTime_order.ApplicantName = depHirer.UserName; //查詢當前使用者計畫
                partTime_order.ApplicationOffice = depHirer.DepName;
                partTime_order.ApplicationTime = DateTime.Now;


                _db.PartTime_order.Add(partTime_order);
                _db.SaveChanges();

                var emailBody = $@"
                <p>敬啟者：</p>
                <p>專任助理、獎助生、兼任助理及臨時工申請案已送至貴單位，請撥冗至系統進行審核。</p>
                <p>以下為申請資料：</p>
                <ul>
                    <li>申請人：{partTime_order.ApplicantName}老師</li>
                    <li>申請項目：{category}{partTime_order.Application}</li>
                    <li>約用人員姓名：{partTime_order.EmployedName}</li>
                    <li>計畫補助單位：{partTime_order.CommissionName}</li>
                    <li>計畫名稱：{partTime_order.PlanName}</li>
                </ul>
                <p>注意︰本郵件是由系統自動產生與發送，請勿直接回覆。</p>
                <p>---------------------------------</p>
                <p>研究發展處 敬上</p>
            ";
                var managerEmails = _db.ManagerAuthority
                                    .Where(o => o.Authority == "1")
                                    .Select(o => o.EMail)
                                    .ToList();
                var recipients = managerEmails
                    .Select(email => ("", email))
                    .ToList();

                // 使用注入的 EmailService 寄送郵件
                var emailSent = _emailService.SendEmail(
                    _configuration["Smtp:FromName"] ?? "國立高雄大學研發處",
                    _configuration["Smtp:FromEmail"] ?? "rd@nuk.edu.tw",
                    recipients,
                    $"[{partTime_order.AccountNo}]專任助理、獎助生、兼任助理及臨時工申請案送出通知",
                    "",
                    emailBody
                );

                if (!emailSent)
                {
                    TempData["Error"] = "郵件發送失敗！";
                }
                return RedirectToAction("UserIndex", "User", new { isLogin = isLogin, isManager = isManager });
            }



            ViewData["isManager"] = isManager;
            ViewData["isLogin"] = isLogin;

            var errors = ModelState.Values.SelectMany(v => v.Errors);
            foreach (var error in errors)
            {
                Console.WriteLine(error.ErrorMessage);
            }
            return View(partTime_order);
        }


        public IActionResult fullTimeAssistant(int? isLogin, int? isManager)
        {
            ViewBag.usercard = userCard;
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            var fullTimeOrder = new Models.FullTime_order
            {
                Application = "新聘",
                Category = "勞僱型-專任助理"
            };


            var viewModel = new FullTimeOrderViewModel
            {
                FullTimeOrder = fullTimeOrder

            };

            return View(viewModel);
        }


        //POST，負責寫入
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult fullTimeAssistant(FullTimeOrderViewModel fullTime_order, int? isLogin, int? isManager, string submitAction)
        {
            ModelState.Clear();

            int taiwanYear = DateTime.Now.Year - 1911;
            string type = "01";

            int maxSerial = _db.FullTime_order
                .Where(o => o.FullTime_orderNo.ToString().StartsWith(taiwanYear.ToString() + type))
                .AsEnumerable()
                .Select(o => int.Parse(o.FullTime_orderNo.ToString().Substring(5)))
                .DefaultIfEmpty(0)
                .Max();

            maxSerial = Math.Max(maxSerial, _db.PartTime_order
                .Where(o => o.PartTime_orderNo.ToString().StartsWith(taiwanYear.ToString() + type))
                .AsEnumerable()
                .Select(o => int.Parse(o.PartTime_orderNo.ToString().Substring(5)))
                .DefaultIfEmpty(0)
                .Max());


            string newOrderID = $"{taiwanYear:D3}{type}{(maxSerial + 1):D5}";


            string planStartDate = fullTime_order.FullTimeOrderDetails.Max(d => d.PlanStartDate); // 最晚開始時間
            string planEndDate = fullTime_order.FullTimeOrderDetails.Min(d => d.PlanEndDate);   // 最早結束時間
            string employedStartDate = fullTime_order.FullTimeOrder.EmployedStartDate;
            string employedEndDate = fullTime_order.FullTimeOrder.EmployedEndDate;
            if (!(string.Compare(employedStartDate, employedEndDate) == -1))
            {
                ModelState.AddModelError("FullTimeOrder.EmployedEndDate", "聘僱開始日期晚於結束日期");
            }
            if (planStartDate != null && planEndDate != null)
            {
                if (!(string.Compare(planStartDate, employedStartDate) <= 0 && string.Compare(employedEndDate, planEndDate) <= 0))
                {
                    ModelState.AddModelError("FullTimeOrder.EmployedEndDate", $"聘僱時間需在計畫時間範圍內({planStartDate} ~ {planEndDate})");
                }
            }


            if (ModelState.IsValid)
            {
                try
                {
                    var userCard = HttpContext.Session.GetString("userCard");
                    // 從資料庫查詢登入帳號對應的 UserName
                    var depHirer = _fundingService.GetDepHirerInfo(userCard);
                    if (depHirer == null)
                    {
                        // 如果找不到使用者資料，可以選擇回傳錯誤或其他處理
                        return RedirectToAction("Error", "Home");
                    }

                    // 將 UserName 傳遞到視圖
                    ViewData["userName"] = depHirer.UserName;

                    fullTime_order.FullTimeOrder.FullTime_orderNo = newOrderID;

                    fullTime_order.FullTimeOrder.ApplicantName = depHirer.UserName;
                    fullTime_order.FullTimeOrder.ApplicationOffice = depHirer.DepName;
                    fullTime_order.FullTimeOrder.ApplicationTime = DateTime.Now;
                    fullTime_order.FullTimeOrder.Category = "勞僱型-專任助理";
                    fullTime_order.FullTimeOrder.Status = submitAction == "save" ? "未送出" : "待審核";

                    _db.FullTime_order.Add(fullTime_order.FullTimeOrder);

                    var orderNo = fullTime_order.FullTimeOrder.FullTime_orderNo;

                    if (fullTime_order.FullTimeOrderDetails != null && fullTime_order.FullTimeOrderDetails.Any())
                    {
                        foreach (var detail in fullTime_order.FullTimeOrderDetails)
                        {
                            detail.FullTime_orderNo = orderNo;

                            _db.FullTime_order_detail.Add(detail);
                        }
                        _db.SaveChanges();
                    }



                    string ApplicantName = fullTime_order.FullTimeOrder.ApplicantName;
                    string Application = fullTime_order.FullTimeOrder.Application;
                    string EmployedName = fullTime_order.FullTimeOrder.EmployedName;



                    string CommissionName = string.Join("/", _db.FullTime_order_detail
                                                          .Where(o => o.FullTime_orderNo == orderNo)
                                                          .Select(o => o.CommissionName)
                                                          .ToList());

                    string PlanName = string.Join("/", _db.FullTime_order_detail
                                                   .Where(o => o.FullTime_orderNo == orderNo)
                                                   .Select(o => o.PlanName)
                                                   .ToList());
                    string AccountNo = string.Join("/", _db.FullTime_order_detail
                                                   .Where(o => o.FullTime_orderNo == orderNo)
                                                   .Select(o => o.AccountNo)
                                                   .ToList());

                    var emailBody = $@"
                        <p>敬啟者：</p>
                        <p>專任助理、獎助生、兼任助理及臨時工申請案已送至貴單位，請撥冗至系統進行審核。</p>
                        <p>以下為申請資料：</p>
                        <ul>
                            <li>申請人：{ApplicantName}老師</li>
                            <li>申請項目：勞僱型-專任助理{Application}</li>
                            <li>約用人員姓名：{EmployedName}</li>
                            <li>計畫補助單位：{CommissionName}</li>
                            <li>計畫名稱：{PlanName}</li>
                        </ul>
                        <p>注意︰本郵件是由系統自動產生與發送，請勿直接回覆。</p>
                        <p>---------------------------------</p>
                        <p>研究發展處 敬上</p>
                    ";
                    var managerEmails = _db.ManagerAuthority
                                    .Where(o => o.Authority == "1")
                                    .Select(o => o.EMail)
                                    .ToList();
                    var recipients = managerEmails
                    .Select(email => ("", email))
                    .ToList();

                    // 使用注入的 EmailService 寄送郵件
                    var emailSent = _emailService.SendEmail(
                        _configuration["Smtp:FromName"] ?? "國立高雄大學研發處",
                        _configuration["Smtp:FromEmail"] ?? "rd@nuk.edu.tw",
                        recipients,
                        $"[{AccountNo}]專任助理、獎助生、兼任助理及臨時工申請案送出通知",
                        "",
                        emailBody
                    );

                    if (!emailSent)
                    {
                        TempData["Error"] = "郵件發送失敗！";
                    }

                    return RedirectToAction("UserIndex", "User", new { isLogin, isManager });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "儲存資料時發生錯誤: " + ex.Message);
                    Console.WriteLine(ex.ToString());
                }
            }

            foreach (var modelState in ModelState)
            {
                var key = modelState.Key;
                var errors = modelState.Value.Errors;
                if (errors.Count > 0)
                {
                    Console.WriteLine($"Errors for '{key}':");
                    foreach (var error in errors)
                    {
                        Console.WriteLine(error.ErrorMessage);
                    }
                }
            }

            ViewData["isManager"] = isManager;
            ViewData["isLogin"] = isLogin;
            return View(fullTime_order);
        }

        [HttpGet]
        public JsonResult GetPlansByFundingSource(string fundingSource, string usercard)
        {
            var plans = _fundingService.GetPlansByFundingSource(fundingSource, usercard);
            return Json(plans);
        }

        [HttpGet]
        public JsonResult GetPlanDetail(string planName, string fundingSource, string usercard)
        {
            var PlanDetails = _fundingService.GetPlanDetail(planName, fundingSource, usercard);
            return Json(PlanDetails);
        }

        [HttpGet]
        public JsonResult GetStudentInfo(string studentid)
        {
            var StudentInfo = _fundingService.GetStudentInfo(studentid);
            return Json(StudentInfo);
        }

        [HttpGet]
        public IActionResult RenderAddPlanView(int index)
        {
            ViewData["Index"] = index;
            return PartialView("_AddPlan");
        }

        [HttpGet]
        public JsonResult GetDepHirerInfo(string usercard)
        {
            var depHirer = _fundingService.GetDepHirerInfo(usercard);
            return Json(depHirer);
        }

        // 檢查使用者是否已登入且非管理員
        private bool IsAuthorized(out IActionResult redirectResult)
        {
            var isLogin = HttpContext.Session.GetString("userCard") != null;
            var isManager = HttpContext.Session.GetInt32("isManager") == 1;
            var userCard = HttpContext.Session.GetString("userCard");

            if (!isLogin)
            {
                redirectResult = RedirectToAction("Login", "Home");
                return false;
            }

            // 從資料庫查詢登入帳號對應的 UserName
            var depHirer = _fundingService.GetDepHirerInfo(userCard);
            if (depHirer == null)
            {
                // 如果找不到使用者資料，可以選擇回傳錯誤或其他處理
                redirectResult = RedirectToAction("Error", "Home");
                return false;
            }

            // 將 UserName 傳遞到視圖
            ViewData["userName"] = depHirer.UserName;

            redirectResult = null;
            return true;
        }

        //另存新檔
        [HttpPost]
        public IActionResult FullTime_CopyOrder(string orderId)
        {
            var existingOrder = _db.FullTime_order
                .FirstOrDefault(o => o.FullTime_orderNo == orderId);
            return Json(existingOrder);

            if (existingOrder == null)
            {
                return NotFound("找不到該筆聘僱單");
            }

            int taiwanYear = DateTime.Now.Year - 1911;
            string type = "01";

            int maxSerial = _db.FullTime_order
                .Where(o => o.FullTime_orderNo.ToString().StartsWith(taiwanYear.ToString() + type))
                .AsEnumerable()
                .Select(o => int.Parse(o.FullTime_orderNo.ToString().Substring(5)))
                .DefaultIfEmpty(0)
                .Max();

            maxSerial = Math.Max(maxSerial, _db.PartTime_order
                .Where(o => o.PartTime_orderNo.ToString().StartsWith(taiwanYear.ToString() + type))
                .AsEnumerable()
                .Select(o => int.Parse(o.PartTime_orderNo.ToString().Substring(5)))
                .DefaultIfEmpty(0)
                .Max());


            string newOrderID = $"{taiwanYear:D3}{type}{(maxSerial + 1):D5}";


            // 複製舊的 FullTimeOrder 資料
            var newOrder = new FullTime_order
            {
                FullTime_orderNo = newOrderID, // 產生新單號
                ApplicationOffice = existingOrder.ApplicationOffice,
                ApplicantName = existingOrder.ApplicantName,
                Application = existingOrder.Application,
                ResignDate = existingOrder.ResignDate,
                SalaryChangeDate = existingOrder.SalaryChangeDate,
                Salary = existingOrder.Salary,
                EmployedName = existingOrder.EmployedName,
                Birthday = existingOrder.Birthday,
                ID = existingOrder.ID,
                Phone = existingOrder.Phone,
                EmployedStartDate = existingOrder.EmployedStartDate,
                EmployedEndDate = existingOrder.EmployedEndDate,
                EducationLevel = existingOrder.EducationLevel,
                JobTitle = existingOrder.JobTitle,
                SalaryGrade = existingOrder.SalaryGrade,
                SalaryChangeReason = existingOrder.SalaryChangeReason,
                Status = "未送出", // 設定新單狀態
                OrderDetails = existingOrder.OrderDetails
            };

            _db.FullTime_order.Add(newOrder);

            var orderNo = newOrder.FullTime_orderNo;

            if (newOrder.OrderDetails != null && newOrder.OrderDetails.Any())
            {
                foreach (var detail in newOrder.OrderDetails)
                {
                    detail.FullTime_orderNo = orderNo;

                    _db.FullTime_order_detail.Add(detail);
                }
                existingOrder.Status = "已退件(作廢)";
                _db.SaveChanges();
            }

            string userCard = HttpContext.Session.GetString("userCard");
            var isManager = _db.ManagerAuthority
               .FirstOrDefault(ma => ma.EmployeeNo == userCard);
            if (isManager != null && isManager.Authority == "1")
            {
                // 管理者權限，導向管理者頁面
                HttpContext.Session.SetInt32("isManager", 1);
                return Redirect(Url.Action("ManagerIndex", "Manager"));
            }
            else
            {
                // 一般使用者，導向使用者頁面
                HttpContext.Session.SetInt32("isManager", 0);
                return Redirect(Url.Action("UserIndex", "User"));
            }
        }
    }
}
