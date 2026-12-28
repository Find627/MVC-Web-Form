using NBA_System.App_Code;
using NBASystem.Business;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.SessionState;

namespace NBASystem.Controllers
{
    [SessionState(SessionStateBehavior.ReadOnly)]
    [RoleAuthorize("User","Admin")]
        public class TeamController : BaseController
        {
        // 球队列表页
        public async Task<ActionResult> List() => View(await TeamService.GetAllAsync());

            // 球队详情页：/Team/Details/1
            public async Task<ActionResult> Details(int id)
            {

                //Team team = TeamService.GetById(id);
                //if (team == null) return HttpNotFound();
                //// 该队的球员阵容一并查出，随详情页展示
                //ViewBag.Players = PlayerService.GetByTeam(id);
                //return View(team);

            // 两个查询互不依赖，可以并行发出，比逐个 await 更快
            var teamTask = TeamService.GetByIdAsync(id);
            var playersTask = PlayerService.GetByTeamAsync(id);
            await Task.WhenAll(teamTask, playersTask);                // 同时等两个数据库操作完成

            Team team = await teamTask;                               // 任务已完成，这里不再等待
            if (team == null) return HttpNotFound();
            ViewBag.Players = await playersTask;
            return View(team);
        }
        }
    }