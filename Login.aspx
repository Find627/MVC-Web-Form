<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Login.aspx.cs"
         Inherits="NBASystem.Login" MasterPageFile="~/Site.Master" %>
<%-- 页面级样式：登录页隐藏母版页头、重置内容容器，改成整屏风景背景 --%>
<asp:Content ID="headContent" ContentPlaceHolderID="head" runat="server">
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <style>
        body .header { display: none; }
        body { background: #ffffff; }
        .container {
            max-width: none;
            margin: 0;
            padding: 0;
            background: transparent;
            border-radius: 0;
            box-shadow: none;
        }
    </style>
</asp:Content>

<asp:Content ID="mainContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="login-page">
        <div class="login-card">
            <h2 class="login-title">欢迎，请登录</h2>
            <p class="login-sub">NBASystem · 融合管理平台</p>

            <div class="role">
                <span class="role-item">
                    <asp:RadioButton ID="rdoUser" runat="server" GroupName="Role" Text="普通用户" Checked="true" />
                </span>
                <span class="role-item">
                    <asp:RadioButton ID="rdoAdmin" runat="server" GroupName="Role" Text="管理员" />
                </span>
            </div>

            <div class="field">
                <label for="<%= txtUserName.ClientID %>">用户名</label>
                <asp:TextBox ID="txtUserName" runat="server" placeholder="请输入用户名" autocomplete="username"></asp:TextBox>
            </div>

            <div class="field">
                <label for="<%= txtPassword.ClientID %>">密码</label>
                <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" placeholder="请输入密码" autocomplete="current-password"></asp:TextBox>
            </div>

            <label class="show-password" for="showPassword">
                <input type="checkbox" id="showPassword" />
                显示密码
            </label>

            <asp:Label ID="lblMessage" runat="server" CssClass="error login-error" Visible="false"></asp:Label>

            <asp:Button ID="btnLogin" runat="server" Text="登 录" OnClick="btnLogin_Click" CssClass="btn-login" />
            <button type="reset" class="btn-clear">清 空</button>

            <div class="login-footer">
                <span>还没有账号？</span>
                <a href="Register.aspx">立即注册</a>
            </div>
        </div>
    </div>

    <script>
        (function () {
            // 显示/隐藏密码
            var pwd = document.getElementById('<%= txtPassword.ClientID %>');
            var show = document.getElementById('showPassword');
            if (pwd && show) {
                show.addEventListener('change', function () {
                    pwd.type = show.checked ? 'text' : 'password';
                });
            }

            // 点击"清空"后：密码恢复隐藏、错误提示消失
            var form = document.getElementById('form1');
            if (form) {
                form.addEventListener('reset', function () {
                    setTimeout(function () {
                        if (pwd) pwd.type = 'password';
                        if (show) show.checked = false;
                        var msg = document.querySelector('.login-error');
                        if (msg) msg.style.display = 'none';
                    }, 0);
                });
            }
        })();
    </script>
</asp:Content>
