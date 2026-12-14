using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PersonnelWorkflow.Controllers
{
    public class BaseController : Controller
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);

            // 從 Session 取得登入狀態
            var userCard = HttpContext.Session.GetString("userCard");
            var isManager = HttpContext.Session.GetInt32("isManager");

            var isLogin = userCard != null ? 1 : 0;

            // 將值設定到 ViewData
            ViewData["isLogin"] = isLogin;
            ViewData["isManager"] = isManager ?? 0;
        }

    }
}
