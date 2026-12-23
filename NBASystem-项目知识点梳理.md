# NBASystem 项目知识点梳理

> 本文基于 `D:\visual studio project\NBASystem\NBASystem\` 下的**当前实际代码**写成，每个知识点都回答四件事：
> 出现在哪个文件 → 解决什么问题 → 请求执行时发生了什么 → 哪里容易踩坑。
> 抽象概念一律用大白话讲，不堆理论，不脱离代码。全文不涉及控制台测试内容。

---

## 0. 先看项目地图：这是一个"混血"项目

### 0.1 两套技术各管一摊

| 部分 | 技术 | 项目里的文件 | 干什么 |
|------|------|--------------|--------|
| 登录 / 注册 / 欢迎页 | **Web Forms**（.aspx） | `Login.aspx`、`Register.aspx`、`Welcome.aspx`、`Site.Master` | 账号入口，服务器控件 + 回发事件 |
| 用户中心 / 管理后台 | **ASP.NET MVC 5**（.cshtml） | `Controllers/`、`Views/`、`Models/` | 球队、球员、用户的展示与管理 |
| 数据访问 | ADO.NET 手写 SQL | `Business/DbHelper.cs` 等 | 连接 SQL Server，执行查询 |
| 配置 | Web.config | 根 `Web.config`、`Views/web.config` | 连接字符串、Razor 配置、编码 |

**两套页面凭什么能共存？** 靠 `App_Start/RouteConfig.cs` 第 15 行：

```csharp
routes.IgnoreRoute("{resource}.aspx/{*pathInfo}");
```

意思是：网址里带 `.aspx` 的请求，MVC 路由**直接放过**，交回 Web Forms 处理；其余网址走 MVC 的 `{controller}/{action}/{id}`。所以 `/Login.aspx` 是 Web Forms 登录页，`/Team/List` 是 MVC 视图，互不打架。

### 0.2 一次请求的完整流转（登录后看球队列表）

```
浏览器请求 /Team/List
   ↓
Global.asax → Application_Start（站点首次启动时执行一次）注册路由表
   ↓
UrlRoutingModule（Web.config 里注册）匹配 "{controller}/{action}/{id}"
   ↓
路由把请求交给 TeamController.List()
   ↓
授权过滤器 [RoleAuthorize("User","Admin")] 在 Action 之前执行：
       读 Session["userName"] / Session["role"] → 没登录或角色不对？跳 Login.aspx
   ↓
List()（async）→ await TeamService.GetAllAsync() → DbHelper.QueryAsync<Team>() → SQL Server
   ↓
return View(球队列表) → Razor 渲染 Views/Team/List.cshtml → 套 _FrontLayout.cshtml → 返回 HTML
```

这张图是全文主线，下面把它一节节拆开。

---

## 1. Web Forms：.aspx 的语法与页面生命周期

### 1.1 `Login.aspx` 逐段拆解

**① 页指令（第 1~2 行）——告诉编译器"这个页面是谁"**

```aspx
<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Login.aspx.cs"
         Inherits="NBASystem.Login" MasterPageFile="~/Site.Master" %>
```

| 属性 | 大白话 |
|------|--------|
| `Language="C#"` | 页面里的 C# 表达式用什么语言解析 |
| `CodeBehind` | 配套的后台代码文件；按钮点击逻辑写在那里 |
| `Inherits="NBASystem.Login"` | 页面运行时对应的类，就是 `Login.aspx.cs` 里的 `partial class Login` |
| `AutoEventWireup="true"` | 自动把 `Page_Load` 挂到生命周期事件上，不用手写注册 |
| `MasterPageFile` | 指定母版页（页面套壳） |

**② `<asp:Content>` ——往母版页挖的洞里填内容**

```aspx
<asp:Content ID="headContent" ContentPlaceHolderID="head" runat="server"> ... </asp:Content>
<asp:Content ID="mainContent" ContentPlaceHolderID="MainContent" runat="server"> ... </asp:Content>
```

母版页 `Site.Master` 挖了两个洞：`<asp:ContentPlaceHolder ID="head">` 和 `ID="MainContent"`。内容页用 `ContentPlaceHolderID` 声明"我这段填进哪个洞"：head 洞放页面级 CSS，MainContent 洞放页面主体。

**③ 服务器控件 ——带 `runat="server"` 的标签**

```aspx
<asp:RadioButton ID="rdoUser" runat="server" GroupName="Role" Text="普通用户" Checked="true" />
<asp:TextBox ID="txtUserName" runat="server" placeholder="请输入用户名" autocomplete="username"></asp:TextBox>
<asp:Label ID="lblMessage" runat="server" CssClass="error login-error" Visible="false"></asp:Label>
<asp:Button ID="btnLogin" runat="server" Text="登 录" OnClick="btnLogin_Click" CssClass="btn-login" />
```

- `asp:` 前缀 + `runat="server"` = **服务器控件**：后台能用 `txtUserName.Text` 读到用户输入，控件状态跨回发保存（ViewState）。
- `OnClick="btnLogin_Click"`：点击按钮触发后台方法——这就是"事件驱动"。
- `GroupName="Role"`：两个 RadioButton 归为一组互斥；后台用 `rdoAdmin.Checked` 判断选了哪个。
- `Visible="false"`：错误提示默认不显示，登录失败时后台改为 `true`。

对比：`Login.aspx` 第 46 行 `<input type="checkbox" id="showPassword">` 没有 `runat="server"`，是**纯 HTML 元素**，只被页面底部的 JS 操作（切换密码明文），服务端看不见。**纯前端交互用普通标签就够，不必都做成服务器控件**。

**④ `<%= %>` 嵌入表达式 ——解决服务器 ID 被改写的问题**

```aspx
<label for="<%= txtUserName.ClientID %>">用户名</label>
```

服务器控件放在母版页里时，最终渲染出的 HTML `id` 会被框架改名（如 `ctl00_MainContent_txtUserName`）。`ClientID` 拿到运行时真正的 ID，填进 `<label for>`，点文字才能聚焦输入框。JS 里同理：

```javascript
var pwd = document.getElementById('<%= txtPassword.ClientID %>');
```

**⑤ `.designer.cs` ——自动生成的控件声明**

`Login.aspx.designer.cs` 里是工具生成的一堆字段，如 `protected RadioButton rdoUser;`。它和 `Login.aspx.cs` 用 `partial class Login` 拼成同一个类，所以后台能直接写 `rdoUser.Checked`。**不要手改 designer.cs**（重新设计页面时会被覆盖）。

### 1.2 母版页 `Site.Master`：一次改，全站统一

关键语法：`<%@ Master ... %>`、`<head runat="server">`、`<form id="form1" runat="server">`、两个 `<asp:ContentPlaceHolder>`。

Web Forms 规定**服务器控件必须放在 `<form runat="server">` 里**，所以母版页把整页包进服务端表单——回发（PostBack）机制依赖它。

**踩过的坑（改进史，当前代码注释里留着）**——第 12 行现在是：

```aspx
<link href="<%: ResolveUrl("~/Css/style.css") %>?v=20161215b" rel="stylesheet" />
```

它经历三个阶段：

1. 最初写 `href="~/Css/style.css"` —— 普通 `<link>` 不是服务器控件，`~` **不会**被解析，浏览器请求字面地址 `~/Css/style.css` → 404 → 登录页样式全部失效；
2. 改成 `<%: ResolveUrl("~/Css/style.css") %>` —— 服务端把 `~` 转成网站根路径，样式才生效；
3. 再加 `?v=20161215b` —— 浏览器缓存 CSS，改了样式看不到效果；换版本号等于告诉浏览器"这是新文件，重新下载"。以后每次改 `style.css` 都要把这个数字改大。

**子页面怎么"改造"母版外观？** `Login.aspx`（第 4~18 行）和 `Register.aspx` 的 head 洞里都写了页面级样式：

```css
body .header { display: none; }                    /* 隐藏母版页头 */
.container { max-width: none; margin: 0; padding: 0; background: transparent; ... }
```

这是"子页面覆盖母版样式"的土办法：母版给结构，子页面用 CSS 关掉不想要的部分，换成全屏风景背景卡片。

### 1.3 页面生命周期：点一次"登录"到底发生了什么

用 `Login.aspx` 点登录走一遍（面试常考，也是排错思路）：

```
1. 首次 GET /Login.aspx
   页面类实例化 → Init（控件初始化）→ LoadViewState（恢复状态，首次为空）
   → Page_Load（本项目这里空实现）→ PreRender → Render（生成 HTML）→ Unload

2. 用户填表点"登录" → 浏览器把整个表单 POST 回同一页面（回发 PostBack）
   → Init → LoadViewState
   → LoadPostData：框架从 POST 数据取值填回 txtUserName.Text / rdoAdmin.Checked
   → Page_Load（再次执行！每次回发都会跑）
   → 事件处理 btnLogin_Click：
        读 rdoAdmin.Checked 得身份
        → AuthService.Login(role, 用户名, 密码) 查库
        → 成功：写 Session["userName"]/["role"]，Response.Redirect 分流
        → 失败：lblMessage.Visible = true 显示红字
   → Render：把带提示的新 HTML 发回浏览器
```

**要记住三句话**：

1. **`Page_Load` 每次请求、每次回发都会执行** —— 只放"每次都要做的事"。`Welcome.aspx.cs` 的 `Page_Load` 每次检查 `Session["userName"]`，没有就 `Response.Redirect("Login.aspx"); return;`，这是标准的页面级守卫。
2. **控件值不用自己取**：回发后 `txtUserName.Text` 自动带上用户输入（LoadPostData 阶段填好了），所以 `btnLogin_Click` 直接 `txtUserName.Text.Trim()`。
3. **`Response.Redirect` 会终止当前请求**——`Welcome.aspx.cs` 第 18 行 redirect 后紧跟 `return`，防后续代码继续执行。

**XSS 防护实例**（`Welcome.aspx.cs` 第 22 行）：

```csharp
lblUser.Text = Server.HtmlEncode(Session["userName"].ToString());
```

用户名来自用户输入，直接显示可能注入 `<script>`。`HtmlEncode` 把尖括号转成实体，页面只显示文字不执行脚本。

### 1.4 Web Forms 与 MVC 的"身份桥梁"：Session

登录成功后（`Login.aspx.cs` 第 27~30 行）：

```csharp
Session["userName"] = txtUserName.Text.Trim();
Session["role"] = role.ToString();   // "User" 或 "Admin"
Response.Redirect(role == LoginRole.Admin ? "~/Admin/Index" : "~/Home/Index");
```

**这里从 Web Forms 页面跳进了 MVC 的 Action**，两边靠 `Session` 传身份：

| 写入方 | 读取方 |
|--------|--------|
| `Login.aspx.cs`（Web Forms） | `RoleAuthorizeAttribute`（MVC 授权过滤器）、`DoLogout`、`Welcome.aspx.cs` |

`Session` 是服务端给每个用户一份的"小抽屉"，浏览器只拿一个 SessionId Cookie。MVC 控制器不重新查库就知道谁登录了——但代价是**未登录直接访问 `/Team/List` 会被打回登录页**。

> **重要代价（改进史）**：ASP.NET 默认 Session 模式对同一 SessionId 加**排他锁**。早期 20 个并发请求带同一登录 Cookie，被迫排队，耗时约 4000ms。后来给只读控制器加 `[SessionState(SessionStateBehavior.ReadOnly)]`（详见 3.2 ④），改共享读锁，并发降到 40ms。这个坑说明：**"读 Session"也可能成为并发瓶颈**，不只是"写 Session"。

---

## 2. Global.asax：站点级事件总管

### 2.1 两个文件是一对

`Global.asax` 只有一行：

```aspx
<%@ Application Codebehind="Global.asax.cs" Inherits="NBASystem.Global" Language="C#" %>
```

意思是：站点级事件逻辑在 `Global.asax.cs`，对应类 `NBASystem.Global`，继承 `HttpApplication`。

### 2.2 本项目只用一个事件：`Application_Start`

```csharp
void Application_Start(object sender, EventArgs e)
{
    AreaRegistration.RegisterAllAreas();
    RouteConfig.RegisterRoutes(RouteTable.Routes);
}
```

| 问题 | 解答 |
|------|------|
| 什么时候执行？ | **整个站点生命周期只执行一次**——第一个请求到达时（IIS 启动应用池后首次访问） |
| 为什么在这注册路由？ | 路由表必须在使用前建好，且只需建一次 |
| 两行分别做什么？ | `RegisterAllAreas()` 支持 MVC 区域（暂未用到）；`RegisterRoutes()` 把 `{controller}/{action}/{id}` 规则填进全局路由表 |
| 为什么不在每个请求里注册？ | 会重复添加路由，越加越多 |

**执行流程**：站点启动 → Application_Start → 路由表就绪 → 后续请求按路由分发。删掉这两行，`/Team/List` 就 404。

**易混淆**：`Application_Start` 不是"每次请求都跑"。项目里 `using System.Web.Security; using System.Web.SessionState;` 目前没用到，是模板遗留。

### 2.3 可用但本项目未用的事件（排错时有用）

- `Session_Start` / `Session_End`：用户会话创建/销毁，可用来计数在线人数
- `Application_Error`：**未处理异常的统一捕获点**——目前项目没配，数据库异常时用户看到黄屏；补上可跳友好错误页

---

## 3. MVC：路由、控制器、视图、模型

### 3.1 路由（`App_Start/RouteConfig.cs`）

```csharp
routes.IgnoreRoute("{resource}.axd/{*pathInfo}");    // 放过系统处理程序
routes.IgnoreRoute("{resource}.aspx/{*pathInfo}");   // 放过 Web Forms（共存关键）

routes.MapRoute(
    name: "Default",
    url: "{controller}/{action}/{id}",
    defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
);
```

**通俗理解**：路由是一张"网址翻译表"，三段式 `{控制器}/{动作}/{参数}`：

| 网址 | 翻译成 | 执行 |
|------|--------|------|
| `/Home/Index` | 控制器 Home，动作 Index | `HomeController.Index()` |
| `/Team/List` | 控制器 Team，动作 List | `TeamController.List()` |
| `/Team/Details/1` | 控制器 Team，动作 Details，id=1 | `TeamController.Details(int id)` |
| `/` | 默认值 Home/Index | `HomeController.Index()` |

`UrlParameter.Optional` 表示第三段可省略。约定大于配置：Controller 和 Action 按名字建好就能访问，不用逐页写路由。

**易错点**：

- 类名必须 `XXXController`，路由里写 `XXX`（不带 Controller 后缀）；
- 新增 `.aspx` 却 404？检查 `IgnoreRoute("{resource}.aspx/...")` 是否还在——没了的话 MVC 会把 `.aspx` 当 Action 找。

### 3.2 控制器（`Controllers/`）

控制器是"调度员"：接请求 → 校验身份 → 调业务层 → 挑视图返回。

**① BaseController：现在的极简形态**

```csharp
public abstract class BaseController : Controller
{
    protected ActionResult DoLogout()
    {
        Session.Clear();
        return Redirect("~/Login.aspx");
    }
}
```

**改进史（重要）**：早期这里有一套委托式校验 `RoleCheck` + `CheckRole(...)`，每个 Action 开头都写 `var gate = CheckRole(r => r == "User" || r == "Admin"); if (gate != null) return gate;`。这套已**整体删除**，权限改由声明式特性统一处理（见 ②）。`BaseController` 现在只剩 `DoLogout` 一个方法。

**② `[RoleAuthorize]` ——声明式权限过滤器（当前方案）**

```csharp
[RoleAuthorize("User")]              // HomeController：只放行普通用户
[RoleAuthorize("Admin")]             // AdminController：只放行管理员
[RoleAuthorize("User", "Admin")]     // Team/PlayerController：登录用户都能看
```

`RoleAuthorizeAttribute.cs` 继承 MVC 的 `AuthorizeAttribute`，重写两个方法：

```csharp
protected override bool AuthorizeCore(HttpContextBase ctx)
{
    if (ctx.Session["userName"] == null) return false;        // 没登录 → 拦
    string role = ctx.Session["role"] as string;
    return _allowed.Contains(role);                            // 角色在白名单 → 放行
}
protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
{
    filterContext.Result = new RedirectResult("~/Login.aspx"); // 拦截 → 跳登录
}
```

**执行时机**：请求 → 路由匹配 → **Action 执行前**跑 `AuthorizeCore` → 不通过直接设置跳转结果，Action 一行都不执行。构造函数 `params string[] allowed` 让一个特性表达多种规则（`"Admin"` 或 `"User","Admin"`）。

**为什么不用 MVC 自带的 `[Authorize(Roles="Admin")]`？** 它依赖 Forms 认证票据和 RoleProvider，而本项目是自己往 Session 写 role 字符串，所以必须自定义 `AuthorizeCore` 从 Session 读。

**遗留对照**：`AdminOnlyAttribute.cs` 还在项目里（逻辑和 `[RoleAuthorize("Admin")]` 一样），但现在**没有任何控制器使用它**，属于改进后被取代的旧文件。

**③ `[SessionState(ReadOnly)]` ——并发性能优化（当前方案）**

```csharp
[SessionState(SessionStateBehavior.ReadOnly)]   // TeamController.cs:13、PlayerController.cs:13
[RoleAuthorize("User", "Admin")]
public class TeamController : BaseController { ... }
```

- 默认的 Session 是**可写（排他锁）**：同一 SessionId 的请求必须排队。
- `ReadOnly` 改成**共享读锁**：多个请求可同时读 Session。Team/Player 控制器只有查询，不写 Session，正适合。
- **不能给 HomeController / AdminController 加**：它们的 `Logout` 会 `Session.Clear()`（写操作），ReadOnly 下写 Session 会出问题。
- 实测效果：20 并发从约 4000ms 降到 40ms。

**④ `[HttpPost]` ——提交方式约束**

`TeamSave / TeamDelete / PlayerSave / PlayerDelete / UserSave / UserDelete` 都标了 `[HttpPost]`，只允许 POST，防止 GET 误触发写库。

**⑤ ActionResult：返回值的"多态"**

| 返回 | 出现位置 | 作用 |
|------|----------|------|
| `View(model)` / `View()` | `TeamController.List()`、`AdminController.TeamManage()` | 渲染视图，顺带传数据 |
| `Redirect("~/Login.aspx")` | `BaseController.DoLogout()`、`RoleAuthorize` | 跳 Web Forms 登录页 |
| `HttpNotFound()` | `Team/PlayerController.Details()` | 查不到数据返回 404 |
| `Json(new { success, message })` | `AdminController.SaveSuccess` 等 | AJAX 保存/删除后回 JSON |

**⑥ 异步 Action（`async Task<ActionResult>`）**

前台读页面已全面异步：`HomeController.Index`、`TeamController.List/Details`、`PlayerController.List/Details`、`AdminController.Index/TeamManage/PlayerManage`。

```csharp
public async Task<ActionResult> List() => View(await TeamService.GetAllAsync());

// 两个查询互不依赖，并行发出，比逐个 await 更快
var playerTask = PlayerService.GetAllAsync();
var teamTask = TeamService.GetAllAsync();
await Task.WhenAll(playerTask, teamTask);
ViewBag.List = await playerTask;
ViewBag.Teams = await teamTask;
```

**红线（防死锁）**：全链路 `async/await`，绝不写 `.Wait()` / `.Result` / `.GetAwaiter().GetResult()`——ASP.NET 有 `SynchronizationContext`，同步等异步任务会死锁。WebForms 页（`Login.aspx.cs` 等）保持同步。

**当前进度**：后台**写操作** `TeamSave/PlayerSave/UserSave/Delete` 仍是同步调 `TeamService.Update(model)` 等；`DbHelper` 里同步版 `ExecuteNonQuery/ExecuteScalar/Query<T>` 与异步版并存。判断同步代码能不能删的标准不是"有没有异步版"，而是**"还有没有调用点"**。

**⑦ 模型绑定：参数自动从表单取值**

```csharp
public ActionResult PlayerSave(Player model, HttpPostedFileBase AvatarFile)
```

表单里 `<input name="Name">`、`<input name="JerseyNumber">`……MVC 按 **name 匹配属性名**，自动 new 一个 `Player` 填好；`<input type="file" name="AvatarFile">` 绑定成 `HttpPostedFileBase`。**name 写错或和属性名不一致，值就是 null/default——这是"保存了但没数据"最常见的原因**。

**⑧ AJAX 与普通提交双通道**

`AdminController` 底部三个私有辅助方法（`SaveError` / `SaveSuccess` / `DeleteResult`）：

```csharp
private ActionResult SaveSuccess(string message, string action)
{
    if (Request.IsAjaxRequest())
        return Json(new { success = true, message = message });  // 弹窗 fetch：回 JSON
    TempData["Message"] = message;
    return RedirectToAction(action);                              // 普通提交：跳转 + 传提示
}
```

`Request.IsAjaxRequest()` 靠请求头 `X-Requested-With: XMLHttpRequest` 判断。前端 `admin.js` 的 `fetch` 手动带了这个头。这样同一套 Action 既服务无刷新弹窗，也能在禁用 JS 时降级为普通表单。`TempData` 是"只活一次请求"的临时存储，专门跨重定向带一条提示。

### 3.3 视图（Razor / `.cshtml`）

**① 配置在 `Views/web.config`**

- `pageBaseType="System.Web.Mvc.WebViewPage"`：所有 Razor 视图的基类
- `<namespaces>`：全局导入 `System.Web.Mvc`、`NBASystem`、`NBASystem.Models` 等，所以视图里能直接写 `Html`、`Url`
- `BlockViewHandler`：把直接访问 `.cshtml` 的请求挡成 404——视图只能经控制器渲染，不能被浏览器下载源码

**② `_ViewStart.cshtml`：默认布局**

```cshtml
@{ Layout = "~/Views/Shared/_Layout.cshtml"; }
```

它是所有视图的"统一开场白"。但本项目几乎所有视图都在顶部**显式**写了自己的 Layout（前台 `_FrontLayout`、后台 `_AdminLayout`），所以这个默认值实际没被用上——历史遗留，改它不影响现有页面。

**③ 三种布局页**

| 布局文件 | 使用者 | 长什么样 |
|----------|--------|----------|
| `_Layout.cshtml` | 默认（实际没用到） | MVC 模板自带导航壳 |
| `_FrontLayout.cshtml` | 球队/球员列表和详情、个人中心 | 顶栏 + `<main class="wrap">@RenderBody()</main>`，`<body class="front">` |
| `_AdminLayout.cshtml` | 后台四个页面 | 左侧栏 + 内容区 + 全局删除确认弹窗 + toast，`<body class="admin">` |

`RenderBody()` 就是"子页面内容插在这里"，相当于 Web Forms 母版页的 ContentPlaceHolder。

**④ Razor 关键语法与项目实例**

| 语法 | 项目例子 | 说明 |
|------|----------|------|
| `@model` | `@model IEnumerable<NBA_System.App_Code.Team>`（`Team/List.cshtml:2`） | 声明强类型模型，`Model` 有智能提示和类型检查 |
| `@ViewBag` | `ViewBag.List = await TeamService.GetAllAsync()` → `@foreach (var t in (List<...Team>)ViewBag.List)` | dynamic 动态传值，灵活但**强转错类型要到运行时才报错** |
| `@Url.Action()` | `@Url.Action("Details", "Team", new { id = team.Id })` | 按路由规则生成网址；改路由时链接自动跟着变 |
| `@Url.Content()` | `src="@Url.Content(team.Logo)"` | 把 `~/Uploads/Logos/xxx.png` 转成浏览器能访问的真实路径 |
| `@Html.ActionLink` | `_FrontLayout.cshtml` 的 `@Html.ActionLink("首页", "Index", "Home")` | 用代码生成 `<a>` |
| `@Json.Encode` | `data-json="@Json.Encode(new { Id = t.Id, ... })"` | 把对象序列化成 JSON 塞进 data 属性，供弹窗回填 |
| `@* 注释 *@` | 各视图大量使用 | Razor 注释，不输出到浏览器 |
| `@if / @foreach` | `Team/List.cshtml` 卡片循环 | C# 代码块直接嵌 HTML |

**⑤ 改进史中的三个真实事故（都在当前代码留了痕迹）**

1. `Team/List.cshtml` 最初 `@model IEnumerable<...Player>` 却用 `team.Logo / team.City`——Player 类没这些属性，**Razor 运行时编译失败**。现改为 `Team`。
2. `Views/Player/List.cshtml` 曾**整个文件不存在**，`PlayerController.List()` 调 `View()` 报"找不到视图"。现文件已补上并注册进 csproj。
3. 后台 `TeamManage/PlayerManage.cshtml` 曾把实体写成 `NBASystem.Team`，但实体实际在 `NBA_System.App_Code`——同样编译失败。现全部用全限定名。

另外 `Player/List.cshtml` 顶部注释提醒：**文件必须存成 UTF-8 带 BOM**，否则 Razor 按系统 ANSI 读取，中文全变乱码。

**⑥ 后台交互：`data-*` 属性 + admin.js**

`_AdminLayout.cshtml` 第 44 行引入 `Scripts/admin.js`，管理页按钮用 `data-*` 发号施令：

```html
<button data-edit data-modal-open="#teamModal" data-json="@Json.Encode(...)">修改</button>
<button data-delete data-url="@Url.Action("TeamDelete", "Admin", new { id = t.Id })"
        data-kind="球队" data-name="@t.TeamName" data-refresh="#listArea">删除</button>
```

admin.js 用**事件委托**（在 document 上统一监听）→ 解析 `data-json` 填弹窗 / 弹确认框 → `fetch` 调 Controller（带 AJAX 头）→ 收 JSON → **只替换 `#listArea` 的 HTML，页面不刷新**。弹窗表单是 `enctype="multipart/form-data"` + `data-file-input`，支持图片上传预览。这是"渐进增强"：不刷新靠 JS，刷新了功能也照样能用。

### 3.4 模型（Model）

**① 实体类：`Business/Models.cs`（命名空间 `NBA_System.App_Code`）**

```csharp
public class Player
{
    public int Id { get; set; }
    public string Name { get; set; }
    ...
    public int TeamId { get; set; }
    public string TeamName { get; set; }   // JOIN 得到，非表字段
}
```

这些类是数据库表的"影子"：`Team` ↔ Teams 表，`Player` ↔ Players 表，`User` ↔ Users 表。注意 `Player.TeamName` 不在 Players 表里，是 LEFT JOIN Teams 带出来的——**实体不一定和表一一对应**。

同文件还有 `LoginRole` 枚举（`User`/`Admin`，登录分流用）和 `AuthResult`（`Success` + `Message`，业务结果统一载体，页面不用各自拼错误文字）。

**② 视图模型：`Models/HomeVm.cs`、`Models/AdminVm.cs`**

```csharp
public class HomeVm { public User User { get; set; } }
public class AdminVm { public string AdminName { get; set; } public int UserCount { get; set; } }
```

视图模型给某个页面**量身定做数据包**：前台首页需要"当前用户"，后台首页需要"管理员名 + 用户数"，各建一个类，不用大杂烩实体硬塞。

**③ 命名空间的历史包袱（最容易栽跟头）**

| 类型 | 命名空间 |
|------|----------|
| 实体 User/Team/Player/LoginRole/AuthResult | `NBA_System.App_Code`（下划线 + App_Code 后缀） |
| 控制器 | `NBASystem.Controllers` |
| 视图模型 | `NBASystem.Models` |
| Service/UploadHelper | `NBASystem.Business` |
| DbHelper、AuthService | **无命名空间**（全局静态类） |

`Views/web.config` 导入的是 `NBASystem`、`NBASystem.Controllers`、`NBASystem.Models`——**并没有导入 `NBA_System.App_Code`**，所以视图引用实体一律写全名。这就是 ⑤ 里第三个事故的根因。

---

## 4. 贯穿三层的技术点

### 4.1 数据访问：`Business/DbHelper.cs`

现在**同步版和异步版并存**：

| 同步版 | 异步版 | 用途 |
|--------|--------|------|
| `ExecuteNonQuery` | `ExecuteNonQueryAsync` | INSERT/UPDATE/DELETE，返回受影响行数 |
| `ExecuteScalar` | `ExecuteScalarAsync` | 取首行首列（COUNT、`SCOPE_IDENTITY()`） |
| `Query<T>` | `QueryAsync<T>` | 查多行，用 Lambda 把每行映射成实体 |

异步版的关键写法（注意全程 `await`，无 `.Wait()`）：

```csharp
public static async Task<List<T>> QueryAsync<T>(string sql, Func<SqlDataReader, T> map,
    params SqlParameter[] parameters)
{
    using (var conn = new SqlConnection(ConnStr))
    using (var cmd = new SqlCommand(sql, conn))
    {
        AddParameters(cmd, parameters);
        await conn.OpenAsync();
        using (var reader = await cmd.ExecuteReaderAsync(CommandBehavior.CloseConnection))
            while (await reader.ReadAsync())
                list.Add(map(reader));      // 映射是纯内存操作，保持同步
    }
    return list;
}
```

安全细节都在这一层：

- **参数化查询**：`new SqlParameter("@UserName", SqlDbType.NVarChar, 50) { Value = userName }`，用户输入不拼进 SQL，杜绝注入；
- **`IsDBNull` 防护**（在 Service 映射 Lambda 里）：NULL 列调 `GetString()` 会抛 `SqlNullValueException`，统一回退空串；
- **`using` 包裹连接/命令**：异常时也释放连接；
- `CommandBehavior.CloseConnection`：reader 关闭时自动关连接。

Service 层（Team/Player/User/Auth）都同时提供 `GetAll/GetById/Insert/...` 同步版和 `GetAllAsync/...` 异步版。PlayerService 用 `QueryPlayers` / `QueryPlayersAsync` 私有方法复用映射逻辑，SQL 用 `LEFT JOIN` 一次带出球队名，避免 N+1 查询。

### 4.2 文件上传：`Business/UploadHelper.cs` + AdminController

后台三张表单的 file 控件 → `TeamSave/PlayerSave/UserSave` 的 `HttpPostedFileBase` 参数 → `UploadHelper.SaveImage(file, "Logos"|"PlayerAvatars"|"Avatars", out error)`：

1. 扩展名白名单（jpg/jpeg/png/gif/webp）→ 防上传可执行脚本
2. 4MB 上限 → 防超大文件
3. GUID 重命名 → 防重名覆盖和注入
4. `Server.MapPath("~/Uploads/...")` → 虚拟路径转磁盘路径保存
5. 数据库只存虚拟路径 `~/Uploads/Logos/xxx.png`，前台用 `@Url.Content(...)` 显示

替换图片时 `DeleteUploadedFile` 只删"本系统生成的 GUID 文件名"且路径在 Uploads 内，防误删示例图或越权删除。

`AdminController` 保存逻辑的套路：有新图 → 记旧路径 → 存新路径 → 写库 → 成功后删旧图；没选新图 → 沿用表单隐藏字段 `Logo/Avatar` 里的原路径，不会误清空。

### 4.3 Web.config：全局开关

- `<connectionStrings>`：`NBAConnectionString` → `Data Source=.;Initial Catalog=NBA;Integrated Security=True`（本机 SQL Server + Windows 身份验证），`DbHelper` 静态字段读取一次；
- `<globalization>`：统一 UTF-8 请求/响应/文件编码，避免中文乱码；
- `<system.webServer><modules>` 里的 `UrlRoutingModule`：MVC 路由能在 IIS 集成模式下工作靠它；
- `<runtime><assemblyBinding>`：MVC 5.2.9 等程序集版本重定向；
- `<compilation debug="true">`：当前是 true（开发态），生产建议改 false。

> **部署经验（踩过的坑）**：网站发布在 IIS 上时，`Ctrl+Shift+B` 只更新项目 `bin`，**必须重新发布（IISProfile）+ 回收应用池**，IIS 才会加载新 DLL。曾出现"加了 `[SessionState(ReadOnly)]` 却毫无效果"，根因就是忘发布——IIS 跑的还是旧 DLL。排查"改了没生效"时，先用响应头版本标记或 DLL 时间戳确认运行的是不是新代码。

---

## 5. 从代码痕迹看项目是怎么演进的

| 阶段 | 遇到的问题 | 改动 | 痕迹所在 |
|------|-----------|------|----------|
| 1 | 前后台球队/球员页打不开 | 修 `@model` 类型、补 `Player/List.cshtml`、修后台视图命名空间 | 三个视图顶部注释 |
| 2 | 改数据要把整张表单重填、路径手填、删除无提示 | 弹窗 + admin.js AJAX 局部刷新；UploadHelper 上传；全局删除确认 + toast；拆出独立 UserManage 页 | `admin.js`、`_AdminLayout.cshtml`、三个管理页 |
| 3 | 登录页样式"改了没生效" | 发现 `~/Css/style.css` 波浪号 404；改 `ResolveUrl` + `?v=` 缓存版本 | `Site.Master:9-12` 注释 |
| 4 | 注册页裸样式、无法中途退出 | 复用登录页 CSS 重写 `Register.aspx`；加纯链接"返回登录" | `Register.aspx` 注释 |
| 5 | 权限代码散落 6 个 Action | 删 `CheckRole` 委托，改 `[RoleAuthorize]` 特性；`BaseController` 只剩 `DoLogout` | 4 个 Controller 类声明 |
| 6 | 数据库查询阻塞线程 | DbHelper/Service/Controller 三层加 async 版，读页面全面异步（写操作仍同步） | 各 `*Async` 方法、`Task.WhenAll` |
| 7 | 20 并发耗时 4000ms | 给只读控制器加 `[SessionState(ReadOnly)]`，共享读锁；40ms | Team/PlayerController 类声明 |
| 8 | 前台"返回"是蓝色下划线文字 | `app.css` 加 `.front .btn`，链接改 `@Url.Action` + `class="btn"` | `app.css` 前台区块 |
| 9 | 加完 ReadOnly 没效果 | 查明是忘重新发布到 IIS；发布后生效 | 部署经验（4.3） |

这张表说明两个工程经验：

- **"样式没生效"先查文件有没有加载**（F12 → Network），**"页面报错"先查视图编译**（@model、命名空间、视图是否存在），别凭感觉改。
- **"代码改了没效果"先确认运行的是不是新代码**（发布 + 回收应用池 + 版本标记），尤其在 IIS 部署场景。

---

## 6. 易错点速查表

| 现象 | 最可能原因 | 到哪查 |
|------|-----------|--------|
| 进球队/球员列表跳登录页 | Session 没登录，或 role 不在白名单 | `RoleAuthorizeAttribute`、`Login.aspx.cs` |
| 后台页面跳登录页 | role 不是 "Admin"，被 `[RoleAuthorize("Admin")]` 拦了 | `AdminController` 类声明 |
| 视图编译报错（黄屏） | `@model` 类型错 / 命名空间错 | 对应 `.cshtml` 顶部 |
| "找不到视图 List" | `.cshtml` 缺失或未加入 csproj | `Views/Player/List.cshtml`、`NBASystem.csproj` |
| 中文乱码 | 视图不是 UTF-8 带 BOM / globalization 丢失 | 文件编码、`Web.config` |
| 图片显示不出来 | 存了 `~/Uploads/...` 却没用 `Url.Content()` 解析 | 列表/详情的 `<img src>` |
| 样式改了没变化 | CSS 404 或被缓存 | `Site.Master` 的 `ResolveUrl` + `?v=`、F12 Network |
| 保存了但字段为空 | 表单 name 与实体属性名不一致 | 弹窗表单 input name |
| Razor 链接跳错 | 手写了 `@//url.action/...`（不存在的语法） | 改用 `@Url.Action(...)` |
| 并发请求异常慢（几秒） | 同一 Session 排他锁串行化 | `[SessionState(ReadOnly)]`（仅只读控制器） |
| 异步改造后死锁 | 用了 `.Wait()` / `.Result` 同步等异步 | 改全链路 `async/await` |
| 代码改了 IIS 上没变化 | 只编译没发布，或应用池没回收 | 重新发布 + 回收应用池 |
| 站点首次请求慢 | 路由注册 + 视图首次编译 + JIT，只发生一次 | 正常，可部署后预热访问 |

---

## 7. 一句话总结

这个项目的骨架是：**Global.asax 启动时铺好 MVC 路由 → Web Forms 页面（.aspx + 母版页 + 回发事件）负责登录注册并把身份写进 Session → MVC 的 Controller 用 `[RoleAuthorize]` 特性校验身份、`[SessionState(ReadOnly)]` 解并发锁、调用 Business 层经 DbHelper（同步/异步双通道）访问 SQL Server → Razor 视图用 `@model`/`ViewBag` 渲染、用布局页统一外观 → 后台靠 admin.js 做无刷新弹窗 + 图片上传 + 删除确认**。

理解这条主线，再去任何文件里定位"它在哪一环、解决什么问题"，就不会迷路。
