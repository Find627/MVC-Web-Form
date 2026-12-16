using NBA_System.App_Code;
using System;   // 引入 EventArgs 等基础类型

namespace NBASystem
{
    public partial class Register : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e) { }

        // 注册按钮点击事件：把表单数据交给业务层，并显示返回结果
        // 参数 sender：触发事件的按钮对象
        // 参数 e：事件参数
        protected void btnRegister_Click(object sender, EventArgs e)
        {
            //调用业务层注册（查重、密码二次确认等逻辑都在其中完成）
            AuthResult result = AuthService.Register(
                txtUserName.Text.Trim(),   // 用户名，去首尾空格
                txtEmail.Text.Trim(),      // 邮箱，去首尾空格
                txtPassword.Text,          // 密码（不 Trim）
                txtConfirm.Text);          // 确认密码（不 Trim）

            //显示结果——成功用绿色 ok 样式，失败用红色 error 样式
            lblMessage.Text = result.Message;
            lblMessage.CssClass = result.Success ? "ok" : "error";
            lblMessage.Visible = true;

            //注册成功后清空用户名和邮箱输入框
            if (result.Success)
            {
                txtUserName.Text = string.Empty;
                txtEmail.Text = string.Empty;
                // 添加这一行：跳转到登陆页面
                Response.Redirect("Login.aspx");
            }
        }
    }
}