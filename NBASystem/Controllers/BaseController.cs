using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace NBASystem.Controllers
{
    public abstract class BaseController:Controller
    {
        //啊大苏打das
        //大苏打撒旦
         // 退出登录：清空会话后回登录页            
        protected ActionResult DoLogout()
        {
            Session.Clear();
            return Redirect("~/Login.aspx");
        }
    }
    
}