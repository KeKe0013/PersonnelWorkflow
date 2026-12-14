using Microsoft.AspNetCore.Mvc;
using PersonnelWorkflow.Models;
using PersonnelWorkflow.ViewModels;
using System.IO.Compression;
using Xceed.Document.NET;
using Xceed.Words.NET;

namespace PersonnelWorkflow.Controllers
{
    public class DownloadController : Controller
    {
        private readonly dbContext _db; // 全域宣告資料庫物件
        private readonly IWebHostEnvironment _hostingEnvironment; // 宣告 IWebHostEnvironment

        public DownloadController(dbContext context, IWebHostEnvironment hostingEnvironment)
        {
            _db = context ?? throw new ArgumentNullException(nameof(context));
            _hostingEnvironment = hostingEnvironment ?? throw new ArgumentNullException(nameof(hostingEnvironment));
        }

        public ActionResult GenerateWordDocuments(string? order_id, string? category)
        {
            if (order_id == null)
            {
                return NotFound();
            }

            string tempDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(tempDir);

            try
            {
                List<string> documentPaths = new List<string>();

                string doc1Path = GenerateDocument1(order_id, category, tempDir);
                if (doc1Path != null)
                {
                    documentPaths.Add(doc1Path);
                }

                string doc2Path = GenerateDocument2(order_id, category, tempDir);
                if (doc2Path != null)
                {
                    documentPaths.Add(doc2Path);
                }

                string doc3Path = GenerateDocument3(order_id, category, tempDir);
                if (doc3Path != null)
                {
                    documentPaths.Add(doc3Path);
                }

                if (!documentPaths.Any())
                {
                    return NotFound();
                }

                string zipPath = Path.Combine(tempDir, $"Documents_{order_id}.zip");
                using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                {
                    foreach (var docPath in documentPaths)
                    {
                        archive.CreateEntryFromFile(docPath, Path.GetFileName(docPath));
                    }
                }

                byte[] zipBytes = System.IO.File.ReadAllBytes(zipPath);
                return File(zipBytes, "application/zip", $"Documents_{order_id}.zip");
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        private string? GenerateDocument1(string order_id, string category, string tempDir)
        {
            if (category == "勞僱型-專任助理")
            {
                var fullTimeOrderViewModel = new FullTimeOrderViewModel
                {
                    FullTimeOrder = _db.FullTime_order.Find(order_id),
                    FullTimeOrderDetails = _db.FullTime_order_detail
                                             .Where(d => d.FullTime_orderNo == order_id)
                                             .ToList()
                };

                if (fullTimeOrderViewModel.FullTimeOrder == null)
                {
                    return null;
                }

                int planCount = fullTimeOrderViewModel.FullTimeOrderDetails.Count;
                string templateFileName = planCount switch
                {
                    1 => "專任人員聘僱申請單_1.docx",
                    2 => "專任人員聘僱申請單_2.docx",
                    3 => "專任人員聘僱申請單_3.docx",
                    4 => "專任人員聘僱申請單_4.docx",
                    5 => "專任人員聘僱申請單_5.docx"
                };

                string templatePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Templates", templateFileName);
                string outputPath = Path.Combine(tempDir, $"專任人員聘僱申請單.docx");

                using (DocX document = DocX.Load(templatePath))
                {
                    if (fullTimeOrderViewModel.FullTimeOrder.Application == "離職")
                    {
                        string ResignDate = fullTimeOrderViewModel.FullTimeOrder.ResignDate;
                        document.ReplaceText("{Application}", fullTimeOrderViewModel.FullTimeOrder.Application + "(自" +
                            ResignDate.Substring(0, 3) + "年" + ResignDate.Substring(3, 2) + "月" +
                            ResignDate.Substring(5, 2) + "日起離職)");
                    }
                    else if (fullTimeOrderViewModel.FullTimeOrder.Application == "薪資變更")
                    {
                        string salaryChangeDate = fullTimeOrderViewModel.FullTimeOrder.SalaryChangeDate;
                        string salary = fullTimeOrderViewModel.FullTimeOrder.Salary;
                        document.ReplaceText("{Application}", fullTimeOrderViewModel.FullTimeOrder.Application + "自" +
                            salaryChangeDate.Substring(0, 3) + "年" + salaryChangeDate.Substring(3, 2) + "月" +
                            salaryChangeDate.Substring(5, 2) + "日起調整薪資)");
                    }
                    else
                    {
                        document.ReplaceText("{Application}", fullTimeOrderViewModel.FullTimeOrder.Application);
                    }


                    document.ReplaceText("{EmployedName}", fullTimeOrderViewModel.FullTimeOrder.EmployedName);
                    document.ReplaceText("{ID}", fullTimeOrderViewModel.FullTimeOrder.ID);
                    document.ReplaceText("{Phone}", fullTimeOrderViewModel.FullTimeOrder.Phone);
                    document.ReplaceText("{JobTitle}", fullTimeOrderViewModel.FullTimeOrder.JobTitle);
                    document.ReplaceText("{SalaryGrade}", fullTimeOrderViewModel.FullTimeOrder.SalaryGrade);
                    document.ReplaceText("{Salary}", fullTimeOrderViewModel.FullTimeOrder.Salary);

                    document.ReplaceText("{ES.Y}", fullTimeOrderViewModel.FullTimeOrder.EmployedStartDate.Substring(0, 3));
                    document.ReplaceText("{ES.M}", fullTimeOrderViewModel.FullTimeOrder.EmployedStartDate.Substring(3, 2));
                    document.ReplaceText("{ES.D}", fullTimeOrderViewModel.FullTimeOrder.EmployedStartDate.Substring(5, 2));
                    document.ReplaceText("{EE.Y}", fullTimeOrderViewModel.FullTimeOrder.EmployedEndDate.Substring(0, 3));
                    document.ReplaceText("{EE.M}", fullTimeOrderViewModel.FullTimeOrder.EmployedEndDate.Substring(3, 2));
                    document.ReplaceText("{EE.D}", fullTimeOrderViewModel.FullTimeOrder.EmployedEndDate.Substring(5, 2));

                    document.ReplaceText("{B.Y}", fullTimeOrderViewModel.FullTimeOrder.Birthday.Substring(0, 3));
                    document.ReplaceText("{B.M}", fullTimeOrderViewModel.FullTimeOrder.Birthday.Substring(3, 2));
                    document.ReplaceText("{B.D}", fullTimeOrderViewModel.FullTimeOrder.Birthday.Substring(5, 2));

                    document.ReplaceText("{EducationLevel}", fullTimeOrderViewModel.FullTimeOrder.EducationLevel);





                    // 假設需要根據每個 FullTimeOrderDetail 進行處理，可以用迴圈
                    int index = 1;
                    foreach (var detail in fullTimeOrderViewModel.FullTimeOrderDetails)
                    {

                        document.ReplaceText($"{{PlanName_{index}}}", detail?.PlanName ?? "");
                        document.ReplaceText($"{{PlanNo_{index}}}", detail?.PlanNo ?? "");
                        document.ReplaceText($"{{CommissionName_{index}}}", detail?.CommissionName ?? "");

                        document.ReplaceText($"{{PS.Y_{index}}}", detail?.PlanStartDate?.Substring(0, 3) ?? "__");
                        document.ReplaceText($"{{PS.M_{index}}}", detail?.PlanStartDate?.Substring(3, 2) ?? "__");
                        document.ReplaceText($"{{PS.D_{index}}}", detail?.PlanStartDate?.Substring(5, 2) ?? "__");

                        document.ReplaceText($"{{PE.Y_{index}}}", detail?.PlanEndDate?.Substring(0, 3) ?? "__");
                        document.ReplaceText($"{{PE.M_{index}}}", detail?.PlanEndDate?.Substring(3, 2) ?? "__");
                        document.ReplaceText($"{{PE.D_{index}}}", detail?.PlanEndDate?.Substring(5, 2) ?? "__");

                        index++;
                    }


                    if (fullTimeOrderViewModel.FullTimeOrder.SalaryChangeReason == null)
                    {
                        document.ReplaceText("{SalaryChangeReason}", "");
                    }
                    else
                    {
                        document.ReplaceText("{SalaryChangeReason}", fullTimeOrderViewModel.FullTimeOrder.SalaryChangeReason);
                    }

                    document.SaveAs(outputPath);
                }

                return outputPath;
            }
            else
            {
                string templatePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Templates", "獎助生、兼任助理及臨時工申請表.docx");
                var pt_orders = _db.PartTime_order.Find(order_id);

                if (pt_orders == null)
                {
                    return null;
                }

                string outputPath = Path.Combine(tempDir, $"獎助生、兼任助理及臨時工申請表.docx");

                using (DocX document = DocX.Load(templatePath))
                {
                    if (pt_orders.Application == "離職")
                    {
                        string ResignDate = pt_orders.ResignDate;
                        document.ReplaceText("{Application}", pt_orders.Application + "(自" +
                            ResignDate.Substring(0, 3) + "年" + ResignDate.Substring(3, 2) + "月" +
                            ResignDate.Substring(5, 2) + "日起離職)");
                    }
                    else if (pt_orders.Application == "薪資變更")
                    {
                        string salaryChangeDate = pt_orders.SalaryChangeDate;
                        string salary = pt_orders.Salary;
                        string salaryCategory = pt_orders.SalaryCategory;
                        document.ReplaceText("{Application}", pt_orders.Application + "(原薪資為" +
                            salaryCategory + " " + salary + "元，自" +
                            salaryChangeDate.Substring(0, 3) + "年" + salaryChangeDate.Substring(3, 2) + "月" +
                            salaryChangeDate.Substring(5, 2) + "日起調整薪資)");
                    }
                    else
                    {
                        document.ReplaceText("{Application}", pt_orders.Application);
                    }


                    document.ReplaceText("{Category}", pt_orders.Category);
                    document.ReplaceText("{PlanNo}", pt_orders.PlanNo);
                    document.ReplaceText("{PlanName}", pt_orders.PlanName);
                    document.ReplaceText("{AccountNo}", pt_orders.AccountNo);
                    document.ReplaceText("{EmployedName}", pt_orders.EmployedName);
                    document.ReplaceText("{Phone}", pt_orders.phone);
                    document.ReplaceText("{Phone}", pt_orders.phone);
                    document.ReplaceText("{ID}", pt_orders.ID);


                    document.ReplaceText($"{{PS.Y}}", pt_orders?.PlanStartDate?.Substring(0, 3) ?? "__");
                    document.ReplaceText($"{{PS.M}}", pt_orders?.PlanStartDate?.Substring(3, 2) ?? "__");
                    document.ReplaceText($"{{PS.D}}", pt_orders?.PlanStartDate?.Substring(5, 2) ?? "__");

                    document.ReplaceText($"{{PE.Y}}", pt_orders?.PlanEndDate?.Substring(0, 3) ?? "__");
                    document.ReplaceText($"{{PE.M}}", pt_orders?.PlanEndDate?.Substring(3, 2) ?? "__");
                    document.ReplaceText($"{{PE.D}}", pt_orders?.PlanEndDate?.Substring(5, 2) ?? "__");

                    document.ReplaceText("{ES.Y}", pt_orders.EmployedStartDate.Substring(0, 3));
                    document.ReplaceText("{ES.M}", pt_orders.EmployedStartDate.Substring(3, 2));
                    document.ReplaceText("{ES.D}", pt_orders.EmployedStartDate.Substring(5, 2));
                    document.ReplaceText("{EE.Y}", pt_orders.EmployedEndDate.Substring(0, 3));
                    document.ReplaceText("{EE.M}", pt_orders.EmployedEndDate.Substring(3, 2));
                    document.ReplaceText("{EE.D}", pt_orders.EmployedEndDate.Substring(5, 2));

                    document.ReplaceText("{B.Y}", pt_orders.Birthday.Substring(0, 3));
                    document.ReplaceText("{B.M}", pt_orders.Birthday.Substring(3, 2));
                    document.ReplaceText("{B.D}", pt_orders.Birthday.Substring(5, 2));


                    document.ReplaceText("{CommissionName}", pt_orders.CommissionName);

                    if (pt_orders.StudyStatus == "他校學生")
                    {
                        string studyStatusMemo = pt_orders.StudyStatusMemo;
                        document.ReplaceText("{StudyStatus}", pt_orders.StudyStatus + " (就讀學校：" +
                            studyStatusMemo.Split("/")[0] + "，系所：" + studyStatusMemo.Split("/")[1] + ")");
                    }
                    else if (pt_orders.StudyStatus == "非在學人員")
                    {
                        document.ReplaceText("{StudyStatus}", pt_orders.StudyStatus + " (" +
                            pt_orders.StudyStatusMemo + ")");
                    }
                    else
                    {
                        document.ReplaceText("{StudyStatus}", pt_orders.StudyStatus);
                    }

                    document.ReplaceText("{EducationLevel}", pt_orders.EducationLevel);

                    document.ReplaceText("{Salary}", pt_orders.SalaryCategory + "，" + pt_orders.Salary + "元整");

                    if (pt_orders.IsTechPerson == "是")
                    {
                        document.ReplaceText("{□Y}", "■");
                        document.ReplaceText("{□F}", "□");
                    }
                    else
                    {
                        document.ReplaceText("{□Y}", "□");
                        document.ReplaceText("{□F}", "■");
                    }

                    document.SaveAs(outputPath);
                }

                return outputPath;
            }
        }

        private string? GenerateDocument2(string order_id, string category, string tempDir)
        {
            if (category == "勞僱型-專任助理")
            {
                var fullTimeOrderViewModel = new FullTimeOrderViewModel
                {
                    FullTimeOrder = _db.FullTime_order.Find(order_id),
                    FullTimeOrderDetails = _db.FullTime_order_detail
                                             .Where(d => d.FullTime_orderNo == order_id)
                                             .ToList()
                };

                if (fullTimeOrderViewModel.FullTimeOrder == null)
                {
                    return null;
                }

                int planCount = fullTimeOrderViewModel.FullTimeOrderDetails.Count;
                string templateFileName = planCount switch
                {
                    1 => "國立高雄大學計畫專任人員契約書_1.docx",
                    2 => "國立高雄大學計畫專任人員契約書_2.docx",
                    3 => "國立高雄大學計畫專任人員契約書_3.docx",
                    4 => "國立高雄大學計畫專任人員契約書_4.docx",
                    5 => "國立高雄大學計畫專任人員契約書_5.docx"
                };

                string templatePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Templates", templateFileName);
                string outputPath = Path.Combine(tempDir, $"國立高雄大學計畫專任人員契約書.docx");

                using (DocX document = DocX.Load(templatePath))
                {
                    document.ReplaceText("{EmployedName}", fullTimeOrderViewModel.FullTimeOrder.EmployedName);
                    document.ReplaceText("{JobTitle}", fullTimeOrderViewModel.FullTimeOrder.JobTitle);


                    document.ReplaceText("{ID}", fullTimeOrderViewModel.FullTimeOrder.ID);
                    document.ReplaceText("{Phone}", fullTimeOrderViewModel.FullTimeOrder.Phone);

                    document.ReplaceText("{ES.Y}", fullTimeOrderViewModel.FullTimeOrder.EmployedStartDate.Substring(0, 3));
                    document.ReplaceText("{ES.M}", fullTimeOrderViewModel.FullTimeOrder.EmployedStartDate.Substring(3, 2));
                    document.ReplaceText("{ES.D}", fullTimeOrderViewModel.FullTimeOrder.EmployedStartDate.Substring(5, 2));
                    document.ReplaceText("{EE.Y}", fullTimeOrderViewModel.FullTimeOrder.EmployedEndDate.Substring(0, 3));
                    document.ReplaceText("{EE.M}", fullTimeOrderViewModel.FullTimeOrder.EmployedEndDate.Substring(3, 2));
                    document.ReplaceText("{EE.D}", fullTimeOrderViewModel.FullTimeOrder.EmployedEndDate.Substring(5, 2));

                    document.ReplaceText("{B.Y}", fullTimeOrderViewModel.FullTimeOrder.Birthday.Substring(0, 3));
                    document.ReplaceText("{B.M}", fullTimeOrderViewModel.FullTimeOrder.Birthday.Substring(3, 2));
                    document.ReplaceText("{B.D}", fullTimeOrderViewModel.FullTimeOrder.Birthday.Substring(5, 2));





                    // 假設需要根據每個 FullTimeOrderDetail 進行處理，可以用迴圈
                    int index = 1;
                    foreach (var detail in fullTimeOrderViewModel.FullTimeOrderDetails)
                    {

                        document.ReplaceText($"{{LeaderName_{index}}}", detail?.LeaderName ?? "");                      

                        document.ReplaceText($"{{PlanName_{index}}}", detail?.PlanName ?? "");
                        document.ReplaceText($"{{PlanNo_{index}}}", detail?.PlanNo ?? "");
                        document.ReplaceText($"{{CommissionName_{index}}}", detail?.CommissionName ?? "");

                        document.ReplaceText($"{{PS.Y_{index}}}", detail?.PlanStartDate?.Substring(0, 3) ?? "");
                        document.ReplaceText($"{{PS.M_{index}}}", detail?.PlanStartDate?.Substring(3, 2) ?? "");
                        document.ReplaceText($"{{PS.D_{index}}}", detail?.PlanStartDate?.Substring(5, 2) ?? "");

                        document.ReplaceText($"{{PE.Y_{index}}}", detail?.PlanEndDate?.Substring(0, 3) ?? "");
                        document.ReplaceText($"{{PE.M_{index}}}", detail?.PlanEndDate?.Substring(3, 2) ?? "");
                        document.ReplaceText($"{{PE.D_{index}}}", detail?.PlanEndDate?.Substring(5, 2) ?? "");


                        index++;
                    }

                    document.SaveAs(outputPath);
                }

                return outputPath;
            }
            else
            {
                string templatePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Templates", "05.國立高雄大學勞僱型兼任助理及臨時工勞動契約書.docx");
                var pt_orders = _db.PartTime_order.Find(order_id);

                if (pt_orders == null)
                {
                    return null;
                }

                string outputPath = Path.Combine(tempDir, $"國立高雄大學勞僱型兼任助理及臨時工勞動契約書.docx");

                using (DocX document = DocX.Load(templatePath))
                {
                    document.ReplaceText("{EmployedName}", pt_orders.EmployedName);

                    document.ReplaceText("{ES.Y}", pt_orders.EmployedStartDate.Substring(0, 3));
                    document.ReplaceText("{ES.M}", pt_orders.EmployedStartDate.Substring(3, 2));
                    document.ReplaceText("{ES.D}", pt_orders.EmployedStartDate.Substring(5, 2));
                    document.ReplaceText("{EE.Y}", pt_orders.EmployedEndDate.Substring(0, 3));
                    document.ReplaceText("{EE.M}", pt_orders.EmployedEndDate.Substring(3, 2));
                    document.ReplaceText("{EE.D}", pt_orders.EmployedEndDate.Substring(5, 2));

                    document.ReplaceText("{ApplicationOffice}", pt_orders.ApplicationOffice);
                    document.ReplaceText("{LeaderName}", pt_orders.LeaderName);
                    document.ReplaceText("{PlanName}", pt_orders.PlanName);
                    document.ReplaceText("{PlanNo}", pt_orders.PlanNo);
                    document.ReplaceText("{CommissionName}", pt_orders.CommissionName);

                    document.ReplaceText($"{{PS.Y}}", pt_orders?.PlanStartDate?.Substring(0, 3) ?? "__");
                    document.ReplaceText($"{{PS.M}}", pt_orders?.PlanStartDate?.Substring(3, 2) ?? "__");
                    document.ReplaceText($"{{PS.D}}", pt_orders?.PlanStartDate?.Substring(5, 2) ?? "__");

                    document.ReplaceText($"{{PE.Y}}", pt_orders?.PlanEndDate?.Substring(0, 3) ?? "__");
                    document.ReplaceText($"{{PE.M}}", pt_orders?.PlanEndDate?.Substring(3, 2) ?? "__");
                    document.ReplaceText($"{{PE.D}}", pt_orders?.PlanEndDate?.Substring(5, 2) ?? "__");



                    document.ReplaceText("{ID}", pt_orders.ID);
                    document.ReplaceText("{Phone}", pt_orders.phone);

                    document.ReplaceText("{B.Y}", pt_orders.Birthday.Substring(0, 3));
                    document.ReplaceText("{B.M}", pt_orders.Birthday.Substring(3, 2));
                    document.ReplaceText("{B.D}", pt_orders.Birthday.Substring(5, 2));

                    if (pt_orders.SalaryCategory == "月薪")
                    {
                        document.ReplaceText("{Salary_M}", pt_orders.Salary);
                        document.ReplaceText("{Salary_D}", "     ");
                        document.ReplaceText("{Salary_H}", "     ");

                    }
                    else if (pt_orders.SalaryCategory == "日薪")
                    {
                        document.ReplaceText("{Salary_M}", "     ");
                        document.ReplaceText("{Salary_D}", pt_orders.Salary);
                        document.ReplaceText("{Salary_H}", "     ");
                    }
                    else
                    {
                        document.ReplaceText("{Salary_M}", "     ");
                        document.ReplaceText("{Salary_D}", "     ");
                        document.ReplaceText("{Salary_H}", pt_orders.Salary);
                    }

                    document.SaveAs(outputPath);
                }

                return outputPath;
            }
        }

        private string? GenerateDocument3(string order_id, string category, string tempDir)
        {

            string templatePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Templates", "國立高雄大學獎助生及學生兼任助理關係型態確認單.docx");
            var pt_orders = _db.PartTime_order.Find(order_id);

            if (pt_orders == null)
            {
                return null;
            }

            string outputPath = Path.Combine(tempDir, $"國立高雄大學獎助生及學生兼任助理關係型態確認單.docx");

            using (DocX document = DocX.Load(templatePath))
            {
                document.ReplaceText("{EmployedName}", pt_orders.EmployedName);

                document.ReplaceText("{ES.Y}", pt_orders.EmployedStartDate.Substring(0, 3));
                document.ReplaceText("{ES.M}", pt_orders.EmployedStartDate.Substring(3, 2));
                document.ReplaceText("{ES.D}", pt_orders.EmployedStartDate.Substring(5, 2));
                document.ReplaceText("{EE.Y}", pt_orders.EmployedEndDate.Substring(0, 3));
                document.ReplaceText("{EE.M}", pt_orders.EmployedEndDate.Substring(3, 2));
                document.ReplaceText("{EE.D}", pt_orders.EmployedEndDate.Substring(5, 2));

                document.ReplaceText("{ApplicationOffice}", pt_orders.ApplicationOffice);
                document.ReplaceText("{LeaderName}", pt_orders.LeaderName);
                document.ReplaceText("{PlanName}", pt_orders.PlanName);

                Console.WriteLine("***************************************");
                Console.WriteLine(pt_orders.Category.Substring(4, 1));

                if (pt_orders.Category.Substring(0, 3) == "學習型")
                {
                    document.ReplaceText("{□C1}", "■");
                    document.ReplaceText("{□C2}", "□");

                    if (pt_orders.Category.Substring(4, 1) == "研")
                    {
                        document.ReplaceText("{□T1}", "■");
                        document.ReplaceText("{□T2}", "□");
                        document.ReplaceText("{□T3}", "□");
                        document.ReplaceText("{□T4}", "□");
                    }
                    else if (pt_orders.Category.Substring(4, 1) == "附")
                    {
                        document.ReplaceText("{□T1}", "□");
                        document.ReplaceText("{□T2}", "■");
                        document.ReplaceText("{□T3}", "□");
                        document.ReplaceText("{□T4}", "□");
                    }
                    else
                    {
                        document.ReplaceText("{□T1}", "□");
                        document.ReplaceText("{□T2}", "□");
                        document.ReplaceText("{□T3}", "□");
                        document.ReplaceText("{□T4}", "□");
                    }
                }
                else if (pt_orders.Category.Substring(0, 3) == "勞僱型")
                {
                    document.ReplaceText("{□C1}", "□");
                    document.ReplaceText("{□C2}", "■");

                    if (pt_orders.Category.Substring(4, 1) == "臨")
                    {
                        document.ReplaceText("{□T1}", "□");
                        document.ReplaceText("{□T2}", "□");
                        document.ReplaceText("{□T3}", "□");
                        document.ReplaceText("{□T4}", "■");
                    }
                    else if (pt_orders.Category.Substring(4, 1) == "兼")
                    {
                        document.ReplaceText("{□T1}", "□");
                        document.ReplaceText("{□T2}", "□");
                        document.ReplaceText("{□T3}", "■");
                        document.ReplaceText("{□T4}", "□");
                    }
                }

                document.SaveAs(outputPath);
            }

            return outputPath;

        }


    }
}
