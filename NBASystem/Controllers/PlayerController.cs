using NBA_System.App_Code;
using NBASystem.Business;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace NBASystem.Controllers
{
    public class PlayerController : BaseController
    {
        // 球员列表页
        public ActionResult List()
        {
            var gate = CheckRole(r => r == "User" || r == "Admin");
            if (gate != null) return gate;
            return View(PlayerService.GetAll());
        }

        // 球员详情页，显示包括头像在内的全部信息
        public ActionResult Details(int id)
        {
            var gate = CheckRole(r => r == "User" || r == "Admin");
            if (gate != null) return gate;
            Player player = PlayerService.GetById(id);
            if (player == null) return HttpNotFound();
            return View(player);
        }
    }
}