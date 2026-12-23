using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace NBASystem.Controllers
{
    [AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Method,//既能标记到类上，也能标在方法上
    AllowMultiple = false,
    Inherited = true)]
    public class RoleAuthorizeAttribute:AuthorizeAttribute
    {
        private readonly string[] _allowed;

        public RoleAuthorizeAttribute(params string[] allowed)
        {
            _allowed = allowed ?? new string[0];//万一传 null，给个空数组避免后面空引用
        }

        //在 Action 执行前调用这个方法决定是否放行,返回 true = 允许进入 Action；若false = 拦截，走 HandleUnauthorizedRequest去登录页
        protected override bool AuthorizeCore(HttpContextBase ctx)
        {
            if (ctx.Session["userName"] == null)
            {
                return false;
            }
            string role = ctx.Session["role"] as string;

            return _allowed.Contains(role);
        }

        // 校验不通过时执行：把结果改成一个跳转，让浏览器去登录页
        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            filterContext.Result = new RedirectResult("~/Login.aspx");
        }
    }
}