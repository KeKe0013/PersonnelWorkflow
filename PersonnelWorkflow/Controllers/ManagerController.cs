using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using OfficeOpenXml;
using PersonnelWorkflow.Models;
using PersonnelWorkflow.Services;
using PersonnelWorkflow.ViewModels;
using System.Linq;
using X.PagedList;

namespace PersonnelWorkflow.Controllers
{
    public class ManagerController : BaseController
    {
        private readonly dbContext _db;//先在全域宣告資料庫物件
        private readonly IFundingService _fundingService; // 全域宣告 FundingService 物件
        private readonly EmailService _emailService;
        private readonly IConfiguration _configuration;

        public ManagerController(dbContext context, IFundingService fundingService, EmailService emailService, IConfiguration configuration)
        {
            _db = context ?? throw new ArgumentNullException(nameof(context));
            _fundingService = fundingService ?? throw new ArgumentNullException(nameof(fundingService));
            _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
            _configuration = configuration;
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)] //不緩存回應資料
        public IActionResult ManagerIndex(int? isLogin, int? isManager, int? page, bool? newHire, bool? renewal, bool? resignation, bool? salaryChange, bool? fullTimeAssistant, bool? partTimeAssistant, bool? temporaryWorker,
                bool? researchAssistant, bool? teachAssistant, bool? serviceAssistant, string projectName, string projectLeader, string employedPerson, DateTime? searchDate)
        {
            // 假設你有登入狀態的 Session 或其他驗證邏輯
            bool isLoggedIn = HttpContext.Session.GetString("userCard") != null;
            bool isManagerIn = HttpContext.Session.GetInt32("isManager") == 1;
            var userCard = HttpContext.Session.GetString("userCard");

            // 設置 ViewData
            ViewData["isLogin"] = isLoggedIn ? 1 : 0;
            ViewData["isManager"] = isManagerIn ? 1 : 0;
            ViewData["userCard"] = HttpContext.Session.GetString("userCard") ?? "未命名使用者";

            // 檢查是否登入
            if (!isLoggedIn)
            {
                return RedirectToAction("Login", "Home");
            }

            // 檢查是否有管理者權限
            if (!isManagerIn)
            {
                return RedirectToAction("Index", "Home");
            }

            // 從資料庫查詢登入帳號對應的 UserName
            var depHirer = _fundingService.GetDepHirerInfo(userCard);
            if (depHirer == null)
            {
                // 如果找不到使用者資料，可以選擇回傳錯誤或其他處理
                return RedirectToAction("Error", "Home");
            }

            // 將 UserName 傳遞到視圖
            ViewData["userName"] = depHirer.UserName;


            int pageSize = 10; // 每頁顯示的申請單數量
            int pageNumber = page ?? 1; // 如果 page 為 null，則設置為第 1 頁

            var fullTimeOrdersQuery = _db.FullTime_order
                .Where(o => o.Status != "未送出")
                .Select(o => new FullTimeOrderViewModel
                {
                    FullTimeOrder = o,
                    FullTimeOrderDetails = _db.FullTime_order_detail
                                             .Where(d => d.FullTime_orderNo == o.FullTime_orderNo)
                                             .ToList()
                });


            var partTimeOrdersQuery = _db.PartTime_order
                .Where(o => o.Status != "未送出");


            var selectedCategories = new List<string>();
            if (fullTimeAssistant == true) selectedCategories.Add("勞僱型-專任助理");
            if (partTimeAssistant == true) selectedCategories.Add("勞僱型-兼任助理");
            if (temporaryWorker == true) selectedCategories.Add("勞僱型-臨時工(工讀生)");
            if (researchAssistant == true) selectedCategories.Add("學習型-研究獎助生");
            if (teachAssistant == true) selectedCategories.Add("學習型-教學獎助生");
            if (serviceAssistant == true) selectedCategories.Add("學習型-附服務負擔助學金");


            if (newHire == true || renewal == true || resignation == true || salaryChange == true)
            {
                fullTimeOrdersQuery = fullTimeOrdersQuery.Where(o =>
                    (newHire == true && o.FullTimeOrder.Application == "新聘") ||
                    (renewal == true && o.FullTimeOrder.Application == "續聘") ||
                    (resignation == true && o.FullTimeOrder.Application == "離職") ||
                    (salaryChange == true && o.FullTimeOrder.Application == "薪資變更")
                );

                partTimeOrdersQuery = partTimeOrdersQuery.Where(o =>
                    (newHire == true && o.Application == "新聘") ||
                    (renewal == true && o.Application == "續聘") ||
                    (resignation == true && o.Application == "離職") ||
                    (salaryChange == true && o.Application == "薪資變更")
                );
            }


            if (selectedCategories.Any())
            {
                fullTimeOrdersQuery = fullTimeOrdersQuery.Where(o => selectedCategories.Contains(o.FullTimeOrder.Category));
                partTimeOrdersQuery = partTimeOrdersQuery.Where(o => selectedCategories.Contains(o.Category));
            }

            if (!string.IsNullOrEmpty(projectName))
            {
                fullTimeOrdersQuery = fullTimeOrdersQuery.Where(o => o.FullTimeOrderDetails.Any(detail => detail.PlanName.Contains(projectName)));
                partTimeOrdersQuery = partTimeOrdersQuery.Where(o => o.PlanName.Contains(projectName));
            }

            if (!string.IsNullOrEmpty(projectLeader))
            {
                fullTimeOrdersQuery = fullTimeOrdersQuery.Where(o => o.FullTimeOrderDetails.Any(detail => detail.LeaderName.Contains(projectLeader)));
                partTimeOrdersQuery = partTimeOrdersQuery.Where(o => o.LeaderName.Contains(projectLeader));
            }

            if (!string.IsNullOrEmpty(employedPerson))
            {
                fullTimeOrdersQuery = fullTimeOrdersQuery.Where(o => o.FullTimeOrder.EmployedName.Contains(employedPerson));
                partTimeOrdersQuery = partTimeOrdersQuery.Where(o => o.EmployedName.Contains(employedPerson));
            }


            if (searchDate.HasValue)
            {
                var rocYear = searchDate.Value.Year - 1911;
                var searchDateROC = $"{rocYear}{searchDate.Value:MMdd}";

                fullTimeOrdersQuery = fullTimeOrdersQuery.Where(o =>
                    string.Compare(searchDateROC, o.FullTimeOrder.EmployedStartDate) >= 0 &&
                    string.Compare(searchDateROC, o.FullTimeOrder.EmployedEndDate) <= 0
                );

                partTimeOrdersQuery = partTimeOrdersQuery.Where(o =>
                    string.Compare(searchDateROC, o.EmployedStartDate) >= 0 &&
                    string.Compare(searchDateROC, o.EmployedEndDate) <= 0
                );
            }


            var fullTimeOrders = fullTimeOrdersQuery.ToList();
            var partTimeOrders = partTimeOrdersQuery.ToList();

            var combinedOrders = new List<object>();
            combinedOrders.AddRange(fullTimeOrders);
            combinedOrders.AddRange(partTimeOrders);

            // 按 ApplicationTime 排序
            var sortedCombinedOrders = combinedOrders.OrderBy(o =>
            {
                if (o is FullTimeOrderViewModel fullTimeOrder)
                {
                    return fullTimeOrder.FullTimeOrder.ApplicationTime;
                }
                else if (o is PartTime_order partTimeOrder)
                {
                    return partTimeOrder.ApplicationTime;
                }
                return DateTime.MaxValue;
            }).ToList();

            // 使用 X.PagedList 進行分頁
            var pagedOrders = sortedCombinedOrders.ToPagedList(pageNumber, pageSize);

            // 保存篩選條件至 ViewData
            ViewData["NewHire"] = newHire;
            ViewData["Renewal"] = renewal;
            ViewData["Resignation"] = resignation;
            ViewData["SalaryChange"] = salaryChange;
            ViewData["FullTimeAssistant"] = fullTimeAssistant;
            ViewData["PartTimeAssistant"] = partTimeAssistant;
            ViewData["TemporaryWorker"] = temporaryWorker;
            ViewData["ResearchAssistant"] = researchAssistant;
            ViewData["TeachAssistant"] = teachAssistant;
            ViewData["ServiceAssistant"] = serviceAssistant;
            ViewData["ProjectName"] = projectName;
            ViewData["ProjectLeader"] = projectLeader;
            ViewData["EmployedPerson"] = employedPerson;
            ViewData["SearchDate"] = searchDate;

            //將篩選條件保存到 Session 
            HttpContext.Session.SetString("ExportFilters", JsonConvert.SerializeObject(new
            {
                NewHire = newHire,
                Renewal = renewal,
                Resignation = resignation,
                SalaryChange = salaryChange,
                FullTimeAssistant = fullTimeAssistant,
                PartTimeAssistant = partTimeAssistant,
                TemporaryWorker = temporaryWorker,
                ResearchAssistant = researchAssistant,
                TeachAssistant = teachAssistant,
                ServiceAssistant = serviceAssistant,
                ProjectName = projectName,
                ProjectLeader = projectLeader,
                EmployedPerson = employedPerson,
                SearchDate = searchDate
            }));

            return View(pagedOrders);
        }



        public IActionResult ManagerReview(int? isLogin, int? isManager, string? order_id, string? category)
        {
            // 假設你有登入狀態的 Session 或其他驗證邏輯
            bool isLoggedIn = HttpContext.Session.GetString("userCard") != null;
            bool isManagerIn = HttpContext.Session.GetInt32("isManager") == 1;
            var userCard = HttpContext.Session.GetString("userCard");

            // 設置 ViewData
            ViewData["isLogin"] = isLoggedIn ? 1 : 0;
            ViewData["isManager"] = isManagerIn ? 1 : 0;
            ViewData["userCard"] = HttpContext.Session.GetString("userCard") ?? "未命名使用者";

            // 檢查是否登入
            if (!isLoggedIn)
            {
                return RedirectToAction("Login", "Home");
            }

            // 檢查是否有管理者權限
            if (!isManagerIn)
            {
                return RedirectToAction("Index", "Home");
            }

            // 從資料庫查詢登入帳號對應的 UserName
            var depHirer = _fundingService.GetDepHirerInfo(userCard);
            if (depHirer == null)
            {
                // 如果找不到使用者資料，可以選擇回傳錯誤或其他處理
                return RedirectToAction("Error", "Home");
            }

            // 將 UserName 傳遞到視圖
            ViewData["userName"] = depHirer.UserName;

            if (order_id == null)
            {
                return NotFound();
            }

            // 根據 category 決定使用哪一個訂單類型
            if (category == "勞僱型-專任助理")
            {
                FullTimeOrderViewModel fullTimeOrderViewModel = new FullTimeOrderViewModel
                {
                    FullTimeOrder = _db.FullTime_order.Find(order_id),
                    FullTimeOrderDetails = _db.FullTime_order_detail
                                             .Where(d => d.FullTime_orderNo == order_id)
                                             .ToList()
                };

                if (fullTimeOrderViewModel.FullTimeOrder == null)
                {
                    return NotFound();
                }

                return View("FullTime_Review", fullTimeOrderViewModel);
            }
            else
            {
                PartTime_order pt_orders = _db.PartTime_order.Find(order_id);

                if (pt_orders == null)
                {
                    return NotFound();
                }

                return View("PartTime_Review", pt_orders);
            }
        }


        public IActionResult ExportToExcel()
        {
            // 從 Session 中讀取篩選條件
            var filtersJson = HttpContext.Session.GetString("ExportFilters");
            if (string.IsNullOrEmpty(filtersJson))
            {
                // 如果篩選條件不存在，返回一個錯誤訊息
                return Content("無法匯出，因為篩選條件不存在。");
            }

            // 解析篩選條件
            var filters = JsonConvert.DeserializeObject<dynamic>(filtersJson);
            bool? newHire = filters.NewHire;
            bool? renewal = filters.Renewal;
            bool? resignation = filters.Resignation;
            bool? salaryChange = filters.SalaryChange;
            bool? fullTimeAssistant = filters.FullTimeAssistant;
            bool? partTimeAssistant = filters.PartTimeAssistant;
            bool? temporaryWorker = filters.TemporaryWorker;
            bool? researchAssistant = filters.ResearchAssistant;
            bool? teachAssistant = filters.TeachAssistant;
            bool? serviceAssistant = filters.ServiceAssistant;
            string projectName = filters.ProjectName;
            string projectLeader = filters.ProjectLeader;
            string employedPerson = filters.EmployedPerson;
            DateTime? searchDate = filters.SearchDate;

            // 初始化查詢
            var fullTimeOrdersQuery = _db.FullTime_order
                .Where(o => o.Status != "未送出")
                .Select(o => new
                {
                    o.Application,
                    o.Category,
                    o.ApplicantName,
                    o.EmployedName,
                    o.EmployedStartDate,
                    o.EmployedEndDate,
                    o.EducationLevel,
                    o.Salary,
                    o.FullTime_orderNo
                });
            var fullTimeOrdersDetailQuery = _db.FullTime_order_detail
                .Select(fullTimeOrdersDetail => new
                {
                    fullTimeOrdersDetail.FullTime_orderNo,
                    fullTimeOrdersDetail.PlanName,
                    fullTimeOrdersDetail.AccountNo,
                    fullTimeOrdersDetail.CommissionName,
                    fullTimeOrdersDetail.PlanStartDate,
                    fullTimeOrdersDetail.PlanEndDate,
                    fullTimeOrdersDetail.PlanNo,
                    fullTimeOrdersDetail.projtype
                });
            // 使用 Join 方法結合兩個查詢
            var combinedQuery = fullTimeOrdersQuery.Join(
                fullTimeOrdersDetailQuery, // 要結合的第二個查詢
                fullTimeOrder => fullTimeOrder.FullTime_orderNo, // 第一個查詢的鍵
                fullTimeOrdersDetail => fullTimeOrdersDetail.FullTime_orderNo, // 第二個查詢的鍵
                (fullTimeOrder, fullTimeOrdersDetail) => new // 結合後的結果
                {
                    fullTimeOrder.Application,
                    fullTimeOrder.Category,
                    fullTimeOrder.ApplicantName,
                    fullTimeOrder.EmployedName,
                    fullTimeOrder.EmployedStartDate,
                    fullTimeOrder.EmployedEndDate,
                    fullTimeOrder.EducationLevel,
                    fullTimeOrder.Salary,
                    fullTimeOrder.FullTime_orderNo,
                    fullTimeOrdersDetail.PlanName,
                    fullTimeOrdersDetail.PlanNo,
                    fullTimeOrdersDetail.AccountNo,
                    fullTimeOrdersDetail.CommissionName,
                    fullTimeOrdersDetail.PlanStartDate,
                    fullTimeOrdersDetail.PlanEndDate,
                    fullTimeOrdersDetail.projtype
                }
            );
            var partTimeOrdersQuery = _db.PartTime_order
                .Where(o => o.Status != "未送出")
                .Select(o => new
                {
                    o.PlanName,
                    o.PlanNo,
                    o.AccountNo,
                    o.CommissionName,
                    o.PlanStartDate,
                    o.PlanEndDate,
                    o.Application,
                    o.Category,
                    o.ApplicantName,
                    o.EmployedName,
                    o.studentID,
                    o.EmployedStartDate,
                    o.EmployedEndDate,
                    o.EducationLevel,
                    o.Salary,
                    o.projtype,
                    o.PartTime_orderNo
                });

            // 根據篩選條件應用篩選邏輯
            if (newHire == true || renewal == true || resignation == true || salaryChange == true)
            {
                combinedQuery = combinedQuery.Where(o =>
                    (newHire == true && o.Application == "新聘") ||
                    (renewal == true && o.Application == "續聘") ||
                    (resignation == true && o.Application == "離職") ||
                    (salaryChange == true && o.Application == "薪資變更")
                );

                partTimeOrdersQuery = partTimeOrdersQuery.Where(o =>
                    (newHire == true && o.Application == "新聘") ||
                    (renewal == true && o.Application == "續聘") ||
                    (resignation == true && o.Application == "離職") ||
                    (salaryChange == true && o.Application == "薪資變更")
                );
            }

            var selectedCategories = new List<string>();
            if (fullTimeAssistant == true) selectedCategories.Add("勞僱型-專任助理");
            if (partTimeAssistant == true) selectedCategories.Add("勞僱型-兼任助理");
            if (temporaryWorker == true) selectedCategories.Add("勞僱型-臨時工(工讀生)");
            if (researchAssistant == true) selectedCategories.Add("學習型-研究獎助生");
            if (teachAssistant == true) selectedCategories.Add("學習型-教學獎助生");
            if (serviceAssistant == true) selectedCategories.Add("學習型-附服務負擔助學金");

            if (selectedCategories.Any())
            {
                combinedQuery = combinedQuery.Where(o => selectedCategories.Contains(o.Category));
                partTimeOrdersQuery = partTimeOrdersQuery.Where(o => selectedCategories.Contains(o.Category));
            }

            if (!string.IsNullOrEmpty(projectName))
            {
                combinedQuery = combinedQuery.Where(o => o.ApplicantName.Contains(projectName));
                partTimeOrdersQuery = partTimeOrdersQuery.Where(o => o.ApplicantName.Contains(projectName));
            }

            if (!string.IsNullOrEmpty(projectLeader))
            {
                combinedQuery = combinedQuery.Where(o => o.EmployedName.Contains(projectLeader));
                partTimeOrdersQuery = partTimeOrdersQuery.Where(o => o.EmployedName.Contains(projectLeader));
            }

            if (!string.IsNullOrEmpty(employedPerson))
            {
                combinedQuery = combinedQuery.Where(o => o.EmployedName.Contains(employedPerson));
                partTimeOrdersQuery = partTimeOrdersQuery.Where(o => o.EmployedName.Contains(employedPerson));
            }

            if (searchDate.HasValue)
            {
                combinedQuery = combinedQuery.Where(o =>
                    string.Compare(o.EmployedStartDate, searchDate.Value.ToString("yyyyMMdd")) <= 0 &&
                    string.Compare(o.EmployedEndDate, searchDate.Value.ToString("yyyyMMdd")) >= 0
                );

                partTimeOrdersQuery = partTimeOrdersQuery.Where(o =>
                    string.Compare(o.EmployedStartDate, searchDate.Value.ToString("yyyyMMdd")) <= 0 &&
                    string.Compare(o.EmployedEndDate, searchDate.Value.ToString("yyyyMMdd")) >= 0
                );
            }

            // 獲取篩選後的結果
            var combinedQuerys = combinedQuery.ToList();
            var partTimeOrders = partTimeOrdersQuery.ToList();

            var allOrders = combinedQuerys.Select(o => new
            {
                o.PlanName,
                o.PlanNo,
                o.AccountNo,
                o.CommissionName,
                o.PlanStartDate,
                o.PlanEndDate,
                o.Application,
                o.Category,
                o.ApplicantName,
                o.EmployedName,
                studentID = (string)null,
                o.EmployedStartDate,
                o.EmployedEndDate,
                o.EducationLevel,
                o.Salary,
                o.projtype,
                OrderNo = o.FullTime_orderNo
            })
            .Concat(partTimeOrders.Select(o => new
            {
                o.PlanName,
                o.PlanNo,
                o.AccountNo,
                o.CommissionName,
                o.PlanStartDate,
                o.PlanEndDate,
                o.Application,
                o.Category,
                o.ApplicantName,
                o.EmployedName,
                o.studentID,
                o.EmployedStartDate,
                o.EmployedEndDate,
                o.EducationLevel,
                o.Salary,
                o.projtype,
                OrderNo = o.PartTime_orderNo
            }))
            .ToList();

            // 將資料分組並導出到壓縮檔案
            var groupedOrders = allOrders
                .GroupBy(o => $"{o.Category.Substring(0, 3)}-{o.Application}")
                .ToDictionary(g => g.Key, g => g.ToList());

            var zipStream = new MemoryStream();
            using (var archive = new System.IO.Compression.ZipArchive(zipStream, System.IO.Compression.ZipArchiveMode.Create, true))
            {
                foreach (var group in groupedOrders)
                {
                    using (var package = new ExcelPackage())
                    {
                        var worksheet = package.Workbook.Worksheets.Add("Orders");
                        worksheet.Cells[1, 1].Value = "訂單編號";
                        worksheet.Cells[1, 2].Value = "申請事項";
                        worksheet.Cells[1, 3].Value = "計畫名稱";
                        worksheet.Cells[1, 4].Value = "委託/補助單位";
                        worksheet.Cells[1, 5].Value = "會計編號";
                        worksheet.Cells[1, 6].Value = "計畫編號";
                        worksheet.Cells[1, 7].Value = "計畫類別";
                        worksheet.Cells[1, 8].Value = "計畫執行開始時間";
                        worksheet.Cells[1, 9].Value = "計畫執行結束時間";
                        worksheet.Cells[1, 10].Value = "聘僱人員";
                        worksheet.Cells[1, 11].Value = "學號";
                        worksheet.Cells[1, 12].Value = "薪資";
                        worksheet.Cells[1, 13].Value = "聘僱開始時間";
                        worksheet.Cells[1, 14].Value = "聘僱結束時間";
                        worksheet.Cells[1, 15].Value = "學歷";

                        int row = 2;
                        foreach (var order in group.Value)
                        {
                            worksheet.Cells[row, 1].Value = order.OrderNo;
                            worksheet.Cells[row, 2].Value = order.Application;
                            worksheet.Cells[row, 3].Value = order.PlanName;
                            worksheet.Cells[row, 4].Value = order.CommissionName;
                            worksheet.Cells[row, 5].Value = order.AccountNo;
                            worksheet.Cells[row, 6].Value = order.PlanNo;
                            worksheet.Cells[row, 7].Value = order.projtype;
                            worksheet.Cells[row, 8].Value = order.PlanStartDate;
                            worksheet.Cells[row, 9].Value = order.PlanEndDate;
                            worksheet.Cells[row, 10].Value = order.EmployedName;
                            worksheet.Cells[row, 11].Value = order.studentID;
                            worksheet.Cells[row, 12].Value = order.Salary;
                            worksheet.Cells[row, 13].Value = order.EmployedStartDate;
                            worksheet.Cells[row, 14].Value = order.EmployedEndDate;
                            worksheet.Cells[row, 15].Value = order.EducationLevel;
                            row++;
                        }

                        worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                        var stream = new MemoryStream();
                        package.SaveAs(stream);
                        var fileBytes = stream.ToArray();

                        var fileName = $"{group.Key}-{DateTime.Now:yyyyMMdd}.xlsx";
                        var zipEntry = archive.CreateEntry(fileName);
                        using (var zipEntryStream = zipEntry.Open())
                        {
                            zipEntryStream.Write(fileBytes, 0, fileBytes.Length);
                        }
                    }
                }
            }

            zipStream.Position = 0;
            return File(zipStream.ToArray(), "application/zip", $"FilteredOrders-{DateTime.Now:yyyyMMdd}.zip");
        }




        public IActionResult DeleteOrder(int? isLogin, int? isManager, string? order_id, string? category)
        {
            ViewData["isLogin"] = isLogin ?? 0;
            ViewData["isManager"] = isManager ?? 0;

            if (category == "勞僱型-專任助理")
            {
                var order = _db.FullTime_order.Find(order_id);
                if (order == null) return NotFound();

                order.Status = "已撤銷";
                _db.SaveChanges();

                return RedirectToAction("ManagerIndex");
            }
            else
            {
                var pt_order = _db.PartTime_order.Find(order_id);
                if (pt_order == null) return NotFound();

                pt_order.Status = "已撤銷";
                _db.SaveChanges();

                return RedirectToAction("ManagerIndex");
            }
        }

        public IActionResult ApproveOrder(int? isLogin, int? isManager, string? order_id, string? category)
        {
            ViewData["isLogin"] = isLogin ?? 0;
            ViewData["isManager"] = isManager ?? 0;

            string ApplicantName, Application, EmployedName, CommissionName, PlanName;


            if (category == "勞僱型-專任助理")
            {
                FullTimeOrderViewModel order = new FullTimeOrderViewModel
                {
                    FullTimeOrder = _db.FullTime_order.Find(order_id),
                    FullTimeOrderDetails = _db.FullTime_order_detail
                                             .Where(d => d.FullTime_orderNo == order_id)
                                             .ToList()
                };

                if (order.FullTimeOrder == null)
                {
                    return NotFound();
                }
                ApplicantName = order.FullTimeOrder.ApplicantName;
                Application = order.FullTimeOrder.Application;
                EmployedName = order.FullTimeOrder.EmployedName;



                CommissionName = string.Join("/", _db.FullTime_order_detail
                                                      .Where(o => o.FullTime_orderNo == order_id)
                                                      .Select(o => o.CommissionName)
                                                      .ToList());

                PlanName = string.Join("/", _db.FullTime_order_detail
                                               .Where(o => o.FullTime_orderNo == order_id)
                                               .Select(o => o.PlanName)
                                               .ToList());

                order.FullTimeOrder.Status = "已通過";
                _db.SaveChanges();


            }
            else
            {
                var order = _db.PartTime_order.Find(order_id);
                if (order == null) return NotFound();

                ApplicantName = order.LeaderName;
                Application = order.Application;
                EmployedName = order.EmployedName;
                CommissionName = order.CommissionName;
                PlanName = order.PlanName;

                order.Status = "已通過";
                _db.SaveChanges();
            }


            var emailBody = $@"
                <p>{ApplicantName}老師惠鑒：</p>
                <p>您所申請專任助理、獎助生、兼任助理及臨時工申請案已審核通過。</p>
                <p>以下為申請資料：</p>
                <ul>
                    <li>申請項目：{category}{Application}</li>
                    <li>約用人員姓名：{EmployedName}</li>
                    <li>計畫補助單位：{CommissionName}</li>
                    <li>計畫名稱：{PlanName}</li>
                </ul>
                <p>如有任何問題，請洽研究發展處承辦人：07-5919101（非國家科學及技術委員會計畫）或 07-5919102（國家科學及技術委員會計畫），謝謝。</p>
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
                "專任助理、獎助生、兼任助理及臨時工申請案審核通過通知(系統自動產生與發送，請勿直接回覆)",
                "",
                emailBody
            );

            if (!emailSent)
            {
                TempData["Error"] = "郵件發送失敗！";
            }


            return RedirectToAction("ManagerIndex");
        }

        public IActionResult RejectOrder(int? isLogin, int? isManager, string? order_id, string? category, string rejectReason)
        {
            ViewData["isLogin"] = isLogin ?? 0;
            ViewData["isManager"] = isManager ?? 0;


            string ApplicantName, Application, EmployedName, CommissionName, PlanName;


            if (category == "勞僱型-專任助理")
            {
                FullTimeOrderViewModel order = new FullTimeOrderViewModel
                {
                    FullTimeOrder = _db.FullTime_order.Find(order_id),
                    FullTimeOrderDetails = _db.FullTime_order_detail
                                             .Where(d => d.FullTime_orderNo == order_id)
                                             .ToList()
                };

                if (order.FullTimeOrder == null)
                {
                    return NotFound();
                }
                ApplicantName = order.FullTimeOrder.ApplicantName;
                Application = order.FullTimeOrder.Application;
                EmployedName = order.FullTimeOrder.EmployedName;

                CommissionName = string.Join("/", _db.FullTime_order_detail
                                                      .Where(o => o.FullTime_orderNo == order_id)
                                                      .Select(o => o.CommissionName)
                                                      .ToList());

                PlanName = string.Join("/", _db.FullTime_order_detail
                                               .Where(o => o.FullTime_orderNo == order_id)
                                               .Select(o => o.PlanName)
                                               .ToList());

                order.FullTimeOrder.Status = "已退件(作廢)";
                _db.SaveChanges();


            }
            else
            {
                var order = _db.PartTime_order.Find(order_id);
                if (order == null) return NotFound();

                ApplicantName = order.LeaderName;
                Application = order.Application;
                EmployedName = order.EmployedName;
                CommissionName = order.CommissionName;
                PlanName = order.PlanName;


                order.Status = "已退件(作廢)";
                _db.SaveChanges();
            }


            var emailBody = $@"
                <p>敬啟者：</p>
                <p>專任助理、獎助生、兼任助理及臨時工申請案已退還申請人，請撥冗至系統修正申請案內容再送出。</p>                
                <ul>
                    <li>申請項目：{category}{Application}</li>
                    <li>約用人員姓名：{EmployedName}</li>
                    <li>計畫補助單位：{CommissionName}</li>
                    <li>計畫名稱：{PlanName}</li>
                    <li>退件原因：{rejectReason}</li>
                </ul>
                <p>如有任何問題，請洽研究發展處承辦人：07-5919101（非國家科學及技術委員會計畫）或 07-5919102（國家科學及技術委員會計畫），謝謝。</p>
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
                "專任助理、獎助生、兼任助理及臨時工申請案退件通知(系統自動產生與發送，請勿直接回覆)",
                "",
                emailBody
            );

            if (!emailSent)
            {
                TempData["Error"] = "郵件發送失敗！";
            }


            return RedirectToAction("ManagerIndex");
        }

        [HttpGet]
        public JsonResult GetDepHirerInfo(string usercard)
        {
            var depHirer = _fundingService.GetDepHirerInfo(usercard);
            return Json(depHirer);
        }
        private bool IsAuthorized(out IActionResult redirectResult)
        {
            if (HttpContext.Session.GetString("userName") == null)
            {
                redirectResult = RedirectToAction("Login", "Home");
                return false;
            }

            redirectResult = null;
            return true;
        }
        private bool IsManagerAuthorized(out IActionResult redirectResult)
        {
            if (!IsAuthorized(out redirectResult))
            {
                return false;
            }

            if (HttpContext.Session.GetInt32("isManager") != 1)
            {
                redirectResult = RedirectToAction("UserIndex");
                return false;
            }

            redirectResult = null;
            return true;
        }
    }
}
