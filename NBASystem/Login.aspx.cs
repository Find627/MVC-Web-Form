using NBA_System.App_Code;
using System; 
using System.Web.UI;
namespace NBASystem
{

    public partial class Login : System.Web.UI.Page   
    {

        protected void Page_Load(object sender, EventArgs e) { }


        protected void btnLogin_Click(object sender, EventArgs e)
        {
            //根据单选按钮判断身份——选中管理员则为 Admin，否则为 User
            LoginRole role = rdoAdmin.Checked ? LoginRole.Admin : LoginRole.User;

            //调用业务层校验账号密码（密码不做 Trim，避免误改用户真实密码）
            AuthResult result = AuthService.Login(
                role,
                txtUserName.Text.Trim(),   // 用户名去掉首尾空格
                txtPassword.Text);         // 密码原样传入

            //根据校验结果分支处理
            if (result.Success)
            {
                Session["userName"] = txtUserName.Text.Trim();
                Session["role"] = role.ToString();   // "User" 或 "Admin"，供 MVC 委托校验
                                                     // 按身份分流：管理员进后台，普通用户进前台
                Response.Redirect(role == LoginRole.Admin ? "~/Admin/Index" : "~/Home/Index");
            }
            else
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = result.Message;
                lblMessage.Visible = true;
            }
        }
    }
}