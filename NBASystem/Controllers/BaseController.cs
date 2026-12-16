using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace NBASystem.Controllers
{
    //身份校验委托：输入会话角色字符串，返回是否允许访问
    public delegate bool RoleCheck(string role);
    public abstract class BaseController:Controller
    {
        // 执行校验：通过返回 null；未通过返回跳转登录页的结果
        protected ActionResult CheckRole(RoleCheck check)
        {
            if (Session["userName"] == null) return Redirect("~/Login.aspx");
            string role = Session["role"] as string;
            if (check == null || !check(role))
            {
                return Redirect("~/Login.aspx");
                
            }

            return null;
        }

         // 退出登录：清空会话后回登录页            
        protected ActionResult DoLogout()
        {
            Session.Clear();
            return Redirect("~/Login.aspx");
        }
    }
    
}