using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace NBASystem
{
    public partial class Welcome : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // 步骤 1：Session 中没有 userName 说明未登录，强制跳回登录页并终止后续代码
            if (Session["userName"] == null)
            {
                Response.Redirect("Login.aspx");
                return;
            }

            // 步骤 2：显示用户名；用 HtmlEncode 转义特殊字符，防止 XSS 脚本注入
            lblUser.Text = Server.HtmlEncode(Session["userName"].ToString());
            // 步骤 3：显示身份——Session 中 role 为 "Admin" 显示"管理员"，否则显示"用户"
            lblRole.Text = Session["role"].ToString() == "Admin" ? "管理员" : "用户";
        }
    }
}