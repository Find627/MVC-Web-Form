using NBA_System.App_Code;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace NBASystem.Models
{
    public class AdminVm
    {
        // 前台首页视图模型：承载当前登录用户的资料
        public string AdminName { get; set; }
        public int UserCount { get; set; }
    }
}
