<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Register.aspx.cs" Inherits="NBASystem.Register" MasterPageFile="~/Site.Master" %>

<%-- 页面级样式：与登录页一致——隐藏母版页头、重置内容容器，改成整屏风景背景 --%>
<asp:Content ID="headContent" ContentPlaceHolderID="head" runat="server">
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <style>
        body .header { display: none; }
        body { background: #0b2b3c; }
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
    <%-- 结构与登录页同款：login-page 全屏风景背景 + login-card 白色直角卡片，
         样式类全部复用 style.css 的登录区块（.login-page / .login-card / .field / .btn-login / .btn-clear） --%>
    <div class="login-page">
        <div class="login-card">
            <h2 class="login-title">Create Account</h2>
            <p class="login-sub">NBASystem · 融合管理平台</p>

            <div class="field">
                <label for="<%= txtUserName.ClientID %>">用户名</label>
                <asp:TextBox ID="txtUserName" runat="server" placeholder="请输入用户名" autocomplete="username"></asp:TextBox>
            </div>

            <div class="field">
                <label for="<%= txtEmail.ClientID %>">邮箱</label>
                <asp:TextBox ID="txtEmail" runat="server" TextMode="Email" placeholder="name@example.com" autocomplete="email"></asp:TextBox>
            </div>

            <div class="field">
                <label for="<%= txtPassword.ClientID %>">密码</label>
                <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" placeholder="请输入密码" autocomplete="new-password"></asp:TextBox>
            </div>

            <div class="field">
                <label for="<%= txtConfirm.ClientID %>">确认密码</label>
                <asp:TextBox ID="txtConfirm" runat="server" TextMode="Password" placeholder="请再次输入密码" autocomplete="new-password"></asp:TextBox>
            </div>

            <%-- 结果提示：codebehind 会切换 ok/error 样式类 --%>
            <asp:Label ID="lblMessage" runat="server" CssClass="error login-error" Visible="false"></asp:Label>

            <%-- 主按钮：注册（紫色实心，样式同登录页 LOGIN） --%>
            <asp:Button ID="btnRegister" runat="server" Text="注 册" OnClick="btnRegister_Click" CssClass="btn-login" />

            <%-- 返回登录：描边按钮（样式同 CLEAR），纯链接不经回发，未注册/未填写也能直接点回登录页 --%>
            <a href="Login.aspx" class="btn-clear">返 回 登 录</a>

            <div class="login-footer">
                <span>已有账号？</span>
                <a href="Login.aspx">直接登录</a>
            </div>
        </div>
    </div>
</asp:Content>
