using NBASystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;


namespace NBASystem.Controllers
{
    [RoleAuthorize("User")] //标记之后，这个类里所有 Action 统一要求"普通用户"角色
    public class HomeController : BaseController
    {
        public async Task<ActionResult> Index()
        {
            // 读取登录用户名并查库拿完整资料，交给视图模型
            string name = Session["userName"] as string;
            var vm = new HomeVm { User = await AuthService.GetUserByUserNameAsync(name) };
            return View(vm);
        }
        // 退出登录
        public ActionResult Logout() { return DoLogout(); }
    }
}