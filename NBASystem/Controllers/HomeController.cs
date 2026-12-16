using NBASystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;


namespace NBASystem.Controllers
{
    public class HomeController : BaseController
    {
        // 前台首页：只放行普通用户
        public ActionResult Index()
        {
            // Lambda 作为委托实参：role 必须为 "User"
            ActionResult gate = CheckRole(r => r == "User");
            if (gate != null) return gate;

            // 读取登录用户名并查库拿完整资料，交给视图模型
            string name = Session["userName"] as string;
            var vm = new HomeVm { User = AuthService.GetUserByUserName(name) };
            return View(vm);
        }
        // 退出登录
        public ActionResult Logout() { return DoLogout(); }
    }
}