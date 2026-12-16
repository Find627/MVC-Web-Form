<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Welcome.aspx.cs" Inherits="NBASystem.Welcome" MasterPageFile="~/Site.Master" %>

<asp:Content ID ="headContent" ContentPlaceHolderID="head" runat="server"></asp:Content>

<asp:Content ID="mainContent" ContentPlaceHolderID="mainContent" runat="server">
<div class="card">
    <h2>登录成功</h2>
    <p style="text-align: center;">欢迎您,<asp:Label ID="lblUser" runat="server"></asp:Label>!</p>
    <p style="text-align: center;">当前身份，<asp:Label ID="lblRole" runat="server"></asp:Label></p>
    <p style="text-align: center;"><a href="Login.aspx">退出登录</a></p>
</div>

</asp:Content>