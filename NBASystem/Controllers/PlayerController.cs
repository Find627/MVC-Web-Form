using NBA_System.App_Code;
using NBASystem.Business;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace NBASystem.Controllers
{
    [RoleAuthorize("User","Admin")]
    public class PlayerController : BaseController
    {
        // 球员列表页
        public async Task<ActionResult> List() => View(await PlayerService.GetAllAsync());
  
        // 球员详情页，显示包括头像在内的全部信息
        public async Task<ActionResult> Details(int id)
        {
            var playerTask = PlayerService.GetByIdAsync(id);
            await Task.WhenAll(playerTask);

            Player player = await playerTask;
            if (player == null) return HttpNotFound();
            return View(player);
        }
    }
}