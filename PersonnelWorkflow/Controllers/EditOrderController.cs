using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using PersonnelWorkflow.Models;
using PersonnelWorkflow.Services;
using PersonnelWorkflow.ViewModels;

namespace PersonnelWorkflow.Controllers
{
    public class EditOrderController : BaseController
    {
        private readonly dbContext _db;//先在全域宣告資料庫物件
        private readonly IFundingService _fundingService; // 全域宣告 FundingService 物件

        public EditOrderController(dbContext context, IFundingService fundingService, EmailService emailService)
        {
            _db = context ?? throw new ArgumentNullException(nameof(context));
            _fundingService = fundingService ?? throw new ArgumentNullException(nameof(fundingService));
        }

        public IActionResult PartTime_Edit_NewHire(int? isLogin, int? isManager, string? order_id, string? category)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            var refererUrl = Request.Headers["Referer"].ToString();
            TempData["PreviousPage"] = refererUrl;

            PartTime_order pt_orders = _db.PartTime_order.Find(order_id);

            if (pt_orders == null)
            {
                return NotFound();
            }

            return View("PartTime_Edit_NewHire", pt_orders);


        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PartTime_Edit_NewHire(PartTime_order partTime_order, int? isLogin, int? isManager, string submitAction,string refererUrl)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            ModelState.Remove(nameof(partTime_order.ApplicationOffice));
            ModelState.Remove(nameof(partTime_order.Status));
            ModelState.Remove(nameof(partTime_order.PlanNo));
            ModelState.Remove(nameof(partTime_order.LeaderName));
            ModelState.Remove(nameof(partTime_order.ResignDate));
            ModelState.Remove(nameof(partTime_order.ApplicantName));
            ModelState.Remove(nameof(partTime_order.StudyStatusMemo));
            ModelState.Remove(nameof(partTime_order.SalaryChangeDate));
            ModelState.Remove(nameof(partTime_order.projtype));
            ModelState.Remove(nameof(partTime_order.PlanStartDate));
            ModelState.Remove(nameof(partTime_order.PlanEndDate));
            ModelState.Remove(nameof(partTime_order.CommissionName));

            var existingOrder = _db.PartTime_order.Find(partTime_order.PartTime_orderNo);
            if (existingOrder == null)
            {
                return NotFound();
            }

            // 設定只有被修改的屬性
            existingOrder.StudyStatus = partTime_order.StudyStatus;
            existingOrder.StudyStatusMemo = partTime_order.StudyStatusMemo;
            existingOrder.EmployedName = partTime_order.EmployedName;
            existingOrder.phone = partTime_order.phone;
            existingOrder.ID = partTime_order.ID;
            existingOrder.Birthday = partTime_order.Birthday;
            existingOrder.EmployedStartDate = partTime_order.EmployedStartDate;
            existingOrder.EmployedEndDate = partTime_order.EmployedEndDate;
            existingOrder.EducationLevel = partTime_order.EducationLevel;
            existingOrder.SalaryCategory = partTime_order.SalaryCategory;
            existingOrder.Salary = partTime_order.Salary;
            existingOrder.IsTechPerson = partTime_order.IsTechPerson;
            existingOrder.ApplicationTime = DateTime.Now;
            existingOrder.isApplyRenewal = partTime_order.isApplyRenewal;
            existingOrder.isApplyResignation = partTime_order.isApplyResignation;
            existingOrder.isApplySalaryChange = partTime_order.isApplySalaryChange;


            if (submitAction == "save")
            {
                existingOrder.Status = "未送出";
            }
            else if (submitAction == "submit")
            {
                existingOrder.Status = "待審核";
            }
            else
            {
                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }

            }

            _db.Entry(existingOrder).Property(x => x.ApplicationTime).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.AccountNo).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.CommissionName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.StudyStatus).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.StudyStatusMemo).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.phone).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.ID).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Birthday).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EducationLevel).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.SalaryCategory).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Salary).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.IsTechPerson).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyRenewal).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyResignation).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplySalaryChange).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.projtype).IsModified = true;

            if (ModelState.IsValid)
            {
                _db.SaveChanges();

                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }
            }

            var errors = ModelState.Values.SelectMany(v => v.Errors);
            foreach (var error in errors)
            {
                Console.WriteLine(error.ErrorMessage);
            }

            return View(partTime_order);
        }


        public IActionResult PartTime_Edit_Renewal(int? isLogin, int? isManager, string? order_id, string? category)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            var refererUrl = Request.Headers["Referer"].ToString();
            TempData["PreviousPage"] = refererUrl;

            PartTime_order pt_orders = _db.PartTime_order.Find(order_id);

            if (pt_orders == null)
            {
                return NotFound();
            }

            return View("PartTime_Edit_Renewal", pt_orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PartTime_Edit_Renewal(PartTime_order partTime_order, int? isLogin, int? isManager, string submitAction, string refererUrl)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            ModelState.Clear();

            var existingOrder = _db.PartTime_order.Find(partTime_order.PartTime_orderNo);
            if (existingOrder == null)
            {
                return NotFound();
            }

            // 設定只有被修改的屬性
            existingOrder.EmployedEndDate = partTime_order.EmployedEndDate;
            existingOrder.ApplicationTime = DateTime.Now;


            _db.Entry(existingOrder).Property(x => x.ApplicationTime).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.AccountNo).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanNo).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.CommissionName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.StudyStatus).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.StudyStatusMemo).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.phone).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.ID).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Birthday).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EducationLevel).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.SalaryCategory).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Salary).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.IsTechPerson).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyRenewal).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyResignation).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplySalaryChange).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.projtype).IsModified = true;

            if (submitAction == "cancel")
            {
                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }
            }

            if (ModelState.IsValid)
            {
                _db.SaveChanges();

                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }
            }

            var errors = ModelState.Values.SelectMany(v => v.Errors);
            foreach (var error in errors)
            {
                Console.WriteLine(error.ErrorMessage);
            }

            return View(partTime_order);
        }


        public IActionResult PartTime_Edit_Resignation(int? isLogin, int? isManager, string? order_id, string? category)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            var refererUrl = Request.Headers["Referer"].ToString();
            TempData["PreviousPage"] = refererUrl;

            PartTime_order pt_orders = _db.PartTime_order.Find(order_id);

            if (pt_orders == null)
            {
                return NotFound();
            }

            return View("PartTime_Edit_Resignation", pt_orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PartTime_Edit_Resignation(PartTime_order partTime_order, int? isLogin, int? isManager, string submitAction, string refererUrl)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            ModelState.Clear();

            var existingOrder = _db.PartTime_order.Find(partTime_order.PartTime_orderNo);
            if (existingOrder == null)
            {
                return NotFound();
            }

            // 設定只有被修改的屬性
            existingOrder.ResignDate = partTime_order.ResignDate;
            existingOrder.ApplicationTime = DateTime.Now;


            _db.Entry(existingOrder).Property(x => x.ApplicationTime).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.AccountNo).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanNo).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.CommissionName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.StudyStatus).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.StudyStatusMemo).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.phone).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.ID).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Birthday).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EducationLevel).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.SalaryCategory).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Salary).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.IsTechPerson).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyRenewal).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyResignation).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplySalaryChange).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.projtype).IsModified = true;

            if (submitAction == "cancel")
            {
                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }
            }

            if (ModelState.IsValid)
            {
                _db.SaveChanges();

                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }
            }

            var errors = ModelState.Values.SelectMany(v => v.Errors);
            foreach (var error in errors)
            {
                Console.WriteLine(error.ErrorMessage);
            }

            return View(partTime_order);
        }


        public IActionResult PartTime_Edit_SalaryChange(int? isLogin, int? isManager, string? order_id, string? category)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            var refererUrl = Request.Headers["Referer"].ToString();
            TempData["PreviousPage"] = refererUrl;

            PartTime_order pt_orders = _db.PartTime_order.Find(order_id);

            if (pt_orders == null)
            {
                return NotFound();
            }

            return View("PartTime_Edit_SalaryChange", pt_orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PartTime_Edit_SalaryChange(PartTime_order partTime_order, int? isLogin, int? isManager, string submitAction, string refererUrl)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            ModelState.Clear();

            var existingOrder = _db.PartTime_order.Find(partTime_order.PartTime_orderNo);
            if (existingOrder == null)
            {
                return NotFound();
            }

            // 設定只有被修改的屬性
            existingOrder.SalaryChangeDate = partTime_order.SalaryChangeDate;
            existingOrder.Salary = partTime_order.Salary;
            existingOrder.SalaryCategory = partTime_order.SalaryCategory;
            existingOrder.ApplicationTime = DateTime.Now;


            _db.Entry(existingOrder).Property(x => x.ApplicationTime).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.AccountNo).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanNo).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.CommissionName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.PlanEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.StudyStatus).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.StudyStatusMemo).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.phone).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.ID).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Birthday).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EducationLevel).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.SalaryCategory).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Salary).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.IsTechPerson).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyRenewal).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyResignation).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplySalaryChange).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.projtype).IsModified = true;

            if (submitAction == "cancel")
            {
                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }
            }

            if (ModelState.IsValid)
            {
                _db.SaveChanges();

                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }
            }

            var errors = ModelState.Values.SelectMany(v => v.Errors);
            foreach (var error in errors)
            {
                Console.WriteLine(error.ErrorMessage);
            }

            return View(partTime_order);
        }


        public IActionResult FullTime_Edit_NewHire(int? isLogin, int? isManager, string? order_id)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            var refererUrl = Request.Headers["Referer"].ToString();
            TempData["PreviousPage"] = refererUrl;

            var fullTimeOrder = _db.FullTime_order.Find(order_id);

            if (fullTimeOrder == null)
            {
                return NotFound();
            }

            FullTimeOrderViewModel ft_orders = new FullTimeOrderViewModel
            {
                FullTimeOrder = _db.FullTime_order.Find(order_id),
                FullTimeOrderDetails = _db.FullTime_order_detail
                                             .Where(d => d.FullTime_orderNo == order_id)
                                             .ToList()
            };

            // 返回視圖並傳遞 ViewModel
            return View("FullTime_Edit_NewHire", ft_orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult FullTime_Edit_NewHire(FullTimeOrderViewModel fullTime_order, int? isLogin, int? isManager, string submitAction, string refererUrl)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            ModelState.Clear();

            var existingOrder = _db.FullTime_order.Find(fullTime_order.FullTimeOrder.FullTime_orderNo);
            if (existingOrder == null)
            {
                return NotFound();
            }

            // 設定只有被修改的屬性
            existingOrder.EmployedName = fullTime_order.FullTimeOrder.EmployedName;
            existingOrder.Phone = fullTime_order.FullTimeOrder.Phone;
            existingOrder.ID = fullTime_order.FullTimeOrder.ID;
            existingOrder.Birthday = fullTime_order.FullTimeOrder.Birthday;
            existingOrder.EmployedStartDate = fullTime_order.FullTimeOrder.EmployedStartDate;
            existingOrder.EmployedEndDate = fullTime_order.FullTimeOrder.EmployedEndDate;
            existingOrder.JobTitle = fullTime_order.FullTimeOrder.JobTitle;
            existingOrder.EducationLevel = fullTime_order.FullTimeOrder.EducationLevel;
            existingOrder.Salary = fullTime_order.FullTimeOrder.Salary;
            existingOrder.SalaryGrade = fullTime_order.FullTimeOrder.SalaryGrade;
            existingOrder.ApplicationTime = DateTime.Now;
            existingOrder.isApplyRenewal = fullTime_order.FullTimeOrder.isApplyRenewal;
            existingOrder.isApplyResignation = fullTime_order.FullTimeOrder.isApplyResignation;
            existingOrder.isApplySalaryChange = fullTime_order.FullTimeOrder.isApplySalaryChange;

            if (submitAction == "save")
            {
                existingOrder.Status = "未送出";
            }
            else if (submitAction == "submit")
            {
                existingOrder.Status = "待審核";
            }
            else
            {
                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }

            }

            _db.Entry(existingOrder).Property(x => x.ApplicationTime).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Phone).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.ID).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Birthday).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EducationLevel).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.SalaryGrade).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Salary).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.JobTitle).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyRenewal).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyResignation).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplySalaryChange).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Status).IsModified = true;



            if (ModelState.IsValid)
            {
                _db.SaveChanges();

                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }

            }

            var errors = ModelState.Values.SelectMany(v => v.Errors);
            foreach (var error in errors)
            {
                Console.WriteLine(error.ErrorMessage);
            }

            return View(fullTime_order);
        }


        public IActionResult FullTime_Edit_Renewal(int? isLogin, int? isManager, string? order_id)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            var refererUrl = Request.Headers["Referer"].ToString();
            TempData["PreviousPage"] = refererUrl;

            var fullTimeOrder = _db.FullTime_order.Find(order_id);

            if (fullTimeOrder == null)
            {
                return NotFound();
            }

            FullTimeOrderViewModel ft_orders = new FullTimeOrderViewModel
            {
                FullTimeOrder = _db.FullTime_order.Find(order_id),
                FullTimeOrderDetails = _db.FullTime_order_detail
                                             .Where(d => d.FullTime_orderNo == order_id)
                                             .ToList()
            };

            // 返回視圖並傳遞 ViewModel
            return View("FullTime_Edit_Renewal", ft_orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult FullTime_Edit_Renewal(FullTimeOrderViewModel fullTime_order, int? isLogin, int? isManager, string submitAction, string refererUrl)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            ModelState.Clear();

            var existingOrder = _db.FullTime_order.Find(fullTime_order.FullTimeOrder.FullTime_orderNo);
            if (existingOrder == null)
            {
                return NotFound();
            }

            // 設定只有被修改的屬性
            existingOrder.EmployedEndDate = fullTime_order.FullTimeOrder.EmployedEndDate;
            existingOrder.ApplicationTime = DateTime.Now;


            if (submitAction == "cancel")
            {
                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }
            }


            _db.Entry(existingOrder).Property(x => x.ApplicationTime).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Phone).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.ID).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Birthday).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EducationLevel).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.SalaryGrade).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Salary).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.JobTitle).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyRenewal).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyResignation).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplySalaryChange).IsModified = true;


            if (ModelState.IsValid)
            {
                _db.SaveChanges();

                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }

            }

            var errors = ModelState.Values.SelectMany(v => v.Errors);
            foreach (var error in errors)
            {
                Console.WriteLine(error.ErrorMessage);
            }

            return View(fullTime_order);
        }

        public IActionResult FullTime_Edit_Resignation(int? isLogin, int? isManager, string? order_id)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            var refererUrl = Request.Headers["Referer"].ToString();
            TempData["PreviousPage"] = refererUrl;

            var fullTimeOrder = _db.FullTime_order.Find(order_id);

            if (fullTimeOrder == null)
            {
                return NotFound();
            }

            FullTimeOrderViewModel ft_orders = new FullTimeOrderViewModel
            {
                FullTimeOrder = _db.FullTime_order.Find(order_id),
                FullTimeOrderDetails = _db.FullTime_order_detail
                                             .Where(d => d.FullTime_orderNo == order_id)
                                             .ToList()
            };

            // 返回視圖並傳遞 ViewModel
            return View("FullTime_Edit_Resignation", ft_orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult FullTime_Edit_Resignation(FullTimeOrderViewModel fullTime_order, int? isLogin, int? isManager, string submitAction, string refererUrl)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            ModelState.Clear();

            var existingOrder = _db.FullTime_order.Find(fullTime_order.FullTimeOrder.FullTime_orderNo);
            if (existingOrder == null)
            {
                return NotFound();
            }

            // 設定只有被修改的屬性
            existingOrder.ResignDate = fullTime_order.FullTimeOrder.ResignDate;
            existingOrder.ApplicationTime = DateTime.Now;


            if (submitAction == "cancel")
            {
                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }
            }


            _db.Entry(existingOrder).Property(x => x.ApplicationTime).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Phone).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.ID).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Birthday).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EducationLevel).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.SalaryGrade).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Salary).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.JobTitle).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyRenewal).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyResignation).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplySalaryChange).IsModified = true;

            if (ModelState.IsValid)
            {
                _db.SaveChanges();

                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }

            }

            var errors = ModelState.Values.SelectMany(v => v.Errors);
            foreach (var error in errors)
            {
                Console.WriteLine(error.ErrorMessage);
            }

            return View(fullTime_order);
        }

        public IActionResult FullTime_Edit_SalaryChange(int? isLogin, int? isManager, string? order_id)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            var refererUrl = Request.Headers["Referer"].ToString();
            TempData["PreviousPage"] = refererUrl;

            var fullTimeOrder = _db.FullTime_order.Find(order_id);

            if (fullTimeOrder == null)
            {
                return NotFound();
            }

            FullTimeOrderViewModel ft_orders = new FullTimeOrderViewModel
            {
                FullTimeOrder = _db.FullTime_order.Find(order_id),
                FullTimeOrderDetails = _db.FullTime_order_detail
                                             .Where(d => d.FullTime_orderNo == order_id)
                                             .ToList()
            };

            // 返回視圖並傳遞 ViewModel
            return View("FullTime_Edit_SalaryChange", ft_orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult FullTime_Edit_SalaryChange(FullTimeOrderViewModel fullTime_order, int? isLogin, int? isManager, string submitAction, string refererUrl)
        {
            if (!IsAuthorized(out IActionResult redirectResult))
            {
                return redirectResult;
            }

            ModelState.Clear();

            var existingOrder = _db.FullTime_order.Find(fullTime_order.FullTimeOrder.FullTime_orderNo);
            if (existingOrder == null)
            {
                return NotFound();
            }

            // 設定只有被修改的屬性
            existingOrder.SalaryChangeDate = fullTime_order.FullTimeOrder.SalaryChangeDate;
            existingOrder.Salary = fullTime_order.FullTimeOrder.Salary;
            existingOrder.SalaryGrade = fullTime_order.FullTimeOrder.SalaryGrade;
            existingOrder.SalaryChangeReason = fullTime_order.FullTimeOrder.SalaryChangeReason;
            existingOrder.ApplicationTime = DateTime.Now;


            if (submitAction == "cancel")
            {
                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }
            }


            _db.Entry(existingOrder).Property(x => x.ApplicationTime).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedName).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Phone).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.ID).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Birthday).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedStartDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EmployedEndDate).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.EducationLevel).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.SalaryGrade).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.Salary).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.JobTitle).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyRenewal).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplyResignation).IsModified = true;
            _db.Entry(existingOrder).Property(x => x.isApplySalaryChange).IsModified = true;

            if (ModelState.IsValid)
            {
                _db.SaveChanges();

                if (!string.IsNullOrEmpty(refererUrl) && refererUrl.Contains("/ManagerIndex"))
                {
                    return RedirectToAction("ManagerIndex", "Manager");
                }
                else
                {
                    return RedirectToAction("UserIndex", "User");
                }

            }

            var errors = ModelState.Values.SelectMany(v => v.Errors);
            foreach (var error in errors)
            {
                Console.WriteLine(error.ErrorMessage);
            }

            return View(fullTime_order);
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
    }
}
