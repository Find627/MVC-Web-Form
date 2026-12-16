using NBA_System.App_Code;
using NBASystem.Business;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace NBASystem.Controllers
{
        public class TeamController : BaseController
        {
            // 球队列表页
            public ActionResult List()
            {
                var gate = CheckRole(r => r == "User" || r == "Admin"); // 仅登录用户可看
                if (gate != null) return gate;
                return View(TeamService.GetAll());
            }

            // 球队详情页：/Team/Details/1
            public ActionResult Details(int id)
            {
                var gate = CheckRole(r => r == "User" || r == "Admin");
                if (gate != null) return gate;
                Team team = TeamService.GetById(id);
                if (team == null) return HttpNotFound();
                // 该队的球员阵容一并查出，随详情页展示
                ViewBag.Players = PlayerService.GetByTeam(id);
                return View(team);
            }
        }
    }