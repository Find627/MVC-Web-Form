# NBASystem 数据流转路径梳理

> 本文只回答一件事：**每个具体数据从哪来、存在哪、靠什么传递、最终到哪去**。
> 用"接力表"追踪：一列数据像接力棒一样，一棒一棒往下传，每棒写清 来源 / 存储位置 / 传递方式 / 接收方。
> 每张表后面紧跟**代码实证**——把这一棒真实的代码贴出来，用 `【棒N】` 标出对应行，让数据怎么跑看得见。
> 基于当前真实代码写成，不改任何代码。

---

## 怎么读接力表

| 列名 | 含义 |
|------|------|
| **从哪拿** | 这一棒的数据从哪个对象/地方取出 |
| **存哪里** | 交棒后它待在什么容器、以什么形态存在 |
| **靠什么传** | 用什么语法/机制把它送到下一棒 |
| **到哪去** | 下一个接收者是谁 |

表里是"鸟瞰"，表后的代码块是"近看"——两者棒号一一对应。

---

## 一、球队 Id —— 一个整数走完整条链路

**数据**：`Id`（数据库 Teams 表的主键值，类型 `int`）。
它是最典型的"身份证号"：在数据库里出生，被查出来装进对象，再拼进网址，用户点链接时由网址带回服务器，最后拿它去查库。

### 场景 A：列表页——Id 从数据库流向浏览器

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | Teams 表的 `Id` 列 | 数据库行 | `SELECT Id, ...` | `SqlDataReader` |
| 2 | reader 第 0 列 | `Team.Id`（int） | `r.GetInt32(0)` + `new Team{}` | Team 对象 |
| 3 | 每个 Team 对象 | `List<Team>` | `list.Add(map(reader))` | 列表对象 |
| 4 | List<Team> | `ViewResult.Model` | `View(list)` | 列表视图 `Model` |
| 5 | `Model` 里的 team | 匿名对象 `{id=team.Id}` | `int` 值拷贝进去 | 路由参数对象 |
| 6 | 匿名对象 | 网址 `/Team/Details/1` | `Url.Action(...)` | `<a href>` |
| 7 | href 属性 | HTML 文本 | 响应流 | 浏览器页面 |

**代码实证**：

```csharp
// 【棒1】SELECT 把 Id 从数据库列取出来 —— TeamService.cs:18/31
const string sql = "SELECT Id, Logo, TeamName, City, Description FROM dbo.Teams ORDER BY Id";

// 【棒2】reader 第 0 列 → Team.Id；每读一行 new 一个对象 —— TeamService.cs:32-33
return await DbHelper.QueryAsync<Team>(sql, r => new Team
{
    Id = r.GetInt32(0),        // ← 数据库整数装进对象属性
    Logo = r.IsDBNull(1) ? "" : r.GetString(1),
    ...
});

// 【棒3】把对象引用放进列表 —— DbHelper.cs:54-55
while (await reader.ReadAsync())
    list.Add(map(reader));     // ← map 返回的对象引用存进 List

// 【棒4】把整个列表交给视图 —— TeamController.cs:18
public async Task<ActionResult> List() => View(await TeamService.GetAllAsync());
//                                          ↑ View(list) → ViewResult.Model

// 【棒5+6】从 Model 取出 team.Id，new 匿名对象，拼成网址 —— Team/List.cshtml:25
<a href="@Url.Action("Details", "Team", new { id = team.Id })">@team.TeamName</a>
//                                        ↑ {id=...} 匿名对象 → 生成 "/Team/Details/1"
```

### 场景 B：详情页——Id 从浏览器回到数据库

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | 用户点击的链接 | HTTP 请求地址 | 浏览器发 GET | 服务器 |
| 2 | 网址第 3 段 `1` | Action 参数 `int id` | **模型绑定** | `Details(int id)` |
| 3 | `id` 参数 | `SqlParameter("@Id", id)` | `new SqlParameter` | 查询参数 |
| 4 | 参数对象 | SQL `WHERE Id=@Id` | `QueryAsync` 执行 | 数据库 |
| 5 | 匹配的行 | 新 `Team` 对象 | `map` 委托 | `team` 变量 |
| 6 | `team` 变量 | `ViewResult.Model` | `View(team)` | 详情页 `@model` |
| 7 | `Model.Id` | 渲染队名/阵容 | Razor `@Model.TeamName` | 详情页 HTML |

**代码实证**：

```csharp
// 【棒2】网址里的 "1" 自动变成 Action 参数 —— TeamController.cs:21
public async Task<ActionResult> Details(int id)
//                                    ↑ 模型绑定：路由 {id} → int 参数，无需手写取值

// 【棒3】把 id 装进 SQL 参数 —— TeamService.cs:68
var list = await DbHelper.QueryAsync<Team>(sql, r => new Team { ... },
    new SqlParameter("@Id", id));    // ← id 值 → SqlParameter.Value

// 【棒4】参数拼进 SQL 执行 —— TeamService.cs:60
const string sql = "SELECT Id, Logo, TeamName, City, Description FROM dbo.Teams WHERE Id=@Id";
//  @Id 占位符在 DbHelper.QueryAsync 里被 cmd.Parameters 替换（DbHelper.cs:49）

// 【棒5】查回的行再 new 成 Team —— TeamService.cs:62-69
{
    Id = r.GetInt32(0),
    Logo = r.IsDBNull(1) ? "" : r.GetString(1),
    ...
}
return list.Count > 0 ? list[0] : null;   // 取首行

// 【棒6】对象交给详情视图 —— TeamController.cs:35-38
Team team = await teamTask;
if (team == null) return HttpNotFound();
ViewBag.Players = await playersTask;
return View(team);              // ← View(team) → 详情页 @model Team

// 【棒7】视图里读出来渲染 —— Team/Details.cshtml:1,19
@model NBA_System.App_Code.Team
<dd>@Model.TeamName</dd>        // ← 用 Model 的内容渲染，Id 本身不再显示
```

### Id 的身份变化链

```
数据库整数 1 → Team.Id → 匿名对象{id} → 网址字符串"1"
             → Action 参数 int 1 → SqlParameter @Id → 数据库整数 1
```

**关键观察**：Id 绕一圈回到数据库，靠的是**网址**这个搬运工——`Url.Action` 写进去，模型绑定取回来。

---

## 二、球队名 TeamName —— 同一字符串的两条路

### 路径 1：作为列表项文字

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | Teams 表 `TeamName` 列 | reader 第 2 列 | `r.GetString(2)` | `Team.TeamName` |
| 2 | Team 对象 | `List<Team>` | `View(list)` | 列表视图 |
| 3 | `team.TeamName` | HTML 文本 | Razor `@team.TeamName` | 卡片文字 |

**代码实证**：

```csharp
// 【棒1】reader 第 2 列 → 属性 —— TeamService.cs:35
TeamName = r.IsDBNull(2) ? "" : r.GetString(2),

// 【棒2】View(list) 同场景 A，不重复

// 【棒3】Razor 直接输出 —— Team/List.cshtml:25
<a href="...">@team.TeamName</a>   // ← @ 表达式把字符串写进 HTML
```

### 路径 2：作为详情页标题

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | 详情页 `Model.TeamName` | `ViewBag.Title` | `ViewBag.Title = ...` | 布局页 |
| 2 | `ViewBag.Title` | `<title>` 标签 | `@ViewBag.Title` | 浏览器标签页 |

**代码实证**：

```csharp
// 【棒1】把模型里的队名塞进 ViewBag —— Team/Details.cshtml:4
ViewBag.Title = Model.TeamName;

// 【棒2】布局页读出来当标题 —— _FrontLayout.cshtml:7
<title>@ViewBag.Title - NBASystem 用户中心</title>
```

**同数据两用途**：路径 1 当内容显示，路径 2 经 `ViewBag.Title` 转给布局页。`ViewBag` 是 `ViewData` 的 dynamic 马甲，这里存的是**同一个字符串的引用**，没有拷贝。

---

## 三、队标路径 Logo —— 一个"地址字符串"的三段旅程

数据库里存的**不是图片本身，而是图片的地址**。

### 上传时：文件路径从浏览器写进数据库

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | 用户选的本地图片 | 浏览器 File 对象 | `<input type="file">` | 表单数据 |
| 2 | File 对象 | HTTP 请求体 | `FormData` + `fetch` POST | 服务器 |
| 3 | 请求体里的文件 | `HttpPostedFileBase LogoFile` | MVC 模型绑定 | `TeamSave` 参数 |
| 4 | 文件字节 | 磁盘新文件 | `file.SaveAs(...)` | **磁盘文件（本体）** |
| 5 | GUID 文件名 | 虚拟路径字符串 | `SaveImage` 的 `return` | `newLogo` 变量 |
| 6 | `newLogo` | `Team.Logo` 属性 | `model.Logo = newLogo` | Team 对象 |
| 7 | Team 对象 | SqlParameter `@Logo` | `TeamService.Update(model)` | 数据库 |
| 8 | 数据库 | `nvarchar(500)` 字段 | INSERT/UPDATE | 持久化 |

**代码实证**：

```html
<!-- 【棒1】用户选文件 —— TeamManage.cshtml:81 -->
<input type="file" name="LogoFile" accept="image/png,image/jpeg,..." data-file-input />
```

```javascript
// 【棒2】把文件塞进请求体 —— admin.js:237-240
fetch(form.action, {
    method: 'POST',
    body: new FormData(form),    // ← file input 的内容被打包进 multipart
    headers: { 'X-Requested-With': 'XMLHttpRequest' }
})
```

```csharp
// 【棒3】请求体里的文件绑定成参数 —— AdminController.cs:39
public ActionResult TeamSave(Team model, HttpPostedFileBase LogoFile)
//                                       ↑ name="LogoFile" 与参数名匹配

// 【棒4+5】保存到磁盘，返回路径字符串 —— UploadHelper.cs:46-52
string fileName = Guid.NewGuid().ToString("N") + ext;
string virtualDir = "~/Uploads/" + folder + "/";
string physicalDir = HttpContext.Current.Server.MapPath(virtualDir);
file.SaveAs(Path.Combine(physicalDir, fileName));   // ← 字节落盘，产生新文件
return virtualDir + fileName;                        // ← 返回 "~/Uploads/Logos/xxx.png"

// 【棒6】路径字符串写回模型 —— AdminController.cs:59
model.Logo = newLogo;

// 【棒7+8】模型交给 Service 写库 —— AdminController.cs:69
TeamService.Update(model);
// → TeamService.cs:107 UPDATE ... Logo=@Logo → SqlParameter 存进 nvarchar(500)
```

### 显示时：地址字符串翻译成浏览器能访问的网址

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | 数据库 Logo 列 | reader → `Team.Logo` | 查询 + `map` | Team 对象 |
| 2 | Team 对象 | `ViewResult.Model` | `View(list)` | 视图 |
| 3 | `team.Logo`（`~/` 开头） | 根相对网址 | `Url.Content(...)` | `<img src>` |
| 4 | `<img src>` | HTML 文本 | 响应流 | 浏览器 |
| 5 | 浏览器解析 src | 图片请求 | GET `/Uploads/...` | 静态文件 → 显示 |

**代码实证**：

```csharp
// 【棒1】读回 Logo 列 —— TeamService.cs:34
Logo = r.IsDBNull(1) ? "" : r.GetString(1),

// 【棒3】虚拟路径翻译 —— Team/List.cshtml:22
<img class="avatar" src="@Url.Content(team.Logo)" alt="@team.TeamName" />
//                        ↑ "~/Uploads/Logos/xxx.png" → "/Uploads/Logos/xxx.png"
```

**为什么需要第 3 步**：`~/` 是 ASP.NET 的虚拟路径写法，浏览器不认识。`Url.Content` 转成 `/` 开头，浏览器才能按地址取图。数据库存的是**地址**，图片本体在磁盘。

---

## 四、登录身份 —— 从单选按钮到全站通行证

唯一一条**跨请求长期存活**的数据：登录时写入，之后每个请求都读它。

### 登录时：身份被写进 Session

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | 用户勾选的单选按钮 | `rdoAdmin.Checked`（bool） | 回发 | `btnLogin_Click` |
| 2 | bool 值 | `LoginRole` 枚举 `role` | 三元表达式 | 局部变量 |
| 3 | 用户名输入框 | `string`（Trim 后） | `.Trim()` | `Login` 参数 |
| 4 | 枚举+字符串 | `SqlParameter` | `AuthService.Login` | 数据库查表 |
| 5 | 校验结果 | `AuthResult` 对象 | 方法返回 | `result` 变量 |
| 6 | `role` 枚举 | 字符串 `"Admin"`/`"User"` | `role.ToString()` | `Session["role"]` |
| 7 | 用户名字符串 | `Session["userName"]` | 索引器赋值 | Session 字典 |
| 8 | Session 字典 | Cookie 里的 SessionId | `Response.Redirect` | 后续请求 |

**代码实证**：

```csharp
// 【棒1+2】单选按钮 → bool → 枚举 —— Login.aspx.cs:16
LoginRole role = rdoAdmin.Checked ? LoginRole.Admin : LoginRole.User;

// 【棒3+4】输入框 → 参数 → 查库 —— Login.aspx.cs:19-22
AuthResult result = AuthService.Login(
    role,
    txtUserName.Text.Trim(),    // 去空格
    txtPassword.Text);          // 密码原样
// → AuthService.cs:21 拼 SQL: "SELECT COUNT(*) FROM Users WHERE UserName=@UserName ..."

// 【棒5】结果对象 —— AuthService.cs:33-34
return count > 0
    ? new AuthResult { Success = true, Message = "登录成功" }
    : Fail("用户名或密码错误");

// 【棒6+7+8】成功 → 写 Session → 跳转 —— Login.aspx.cs:25-30
if (result.Success)
{
    Session["userName"] = txtUserName.Text.Trim();
    Session["role"] = role.ToString();      // 枚举 → "Admin"/"User" 字符串
    Response.Redirect(role == LoginRole.Admin ? "~/Admin/Index" : "~/Home/Index");
}
```

### 后续请求：身份从 Session 被反复读取

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | Cookie 的 SessionId | HTTP 请求头 | 浏览器自动携带 | 服务器 |
| 2 | SessionId | Session 字典 | ASP.NET 按 Id 找回 | `HttpContext.Session` |
| 3 | `Session["userName"]` | `string` 引用 | `as string` | 授权过滤器 |
| 4 | `Session["role"]` | `string` 引用 | `_allowed.Contains(role)` | 放行/拦截 |
| 5 | Session 里的用户名 | `HomeVm.User` | 查库 | 个人中心页面 |

**代码实证**：

```csharp
// 【棒2+3+4】过滤器读 Session 判断身份 —— RoleAuthorizeAttribute.cs:23-32
protected override bool AuthorizeCore(HttpContextBase ctx)
{
    if (ctx.Session["userName"] == null) return false;       // ← 读 userName
    string role = ctx.Session["role"] as string;             // ← 读 role 字符串
    return _allowed.Contains(role);                          // ← 和特性声明的白名单比对
}
// 白名单来自类声明，如 TeamController.cs:14 [RoleAuthorize("User","Admin")]

// 【棒5】Session 用户名 → 查库 → 视图模型 —— HomeController.cs:18-20
string name = Session["userName"] as string;
var vm = new HomeVm { User = await AuthService.GetUserByUserNameAsync(name) };
return View(vm);
```

**关键观察**：Session 是这条链路的"中转站"——登录时存进去，每次请求读出来。和球队 Id 用完即弃不同，身份**跨请求存活**，这也是要加 `[SessionState(ReadOnly)]` 的原因（读的人多，排他锁会排队）。

---

## 五、"修改"按钮的行数据 —— 一次跨越 HTTP 的往返

数据要**离开服务器跑到浏览器，再被送回服务器**。

### 下行：从服务器到浏览器弹窗

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | ViewBag.List 里的 Team | 匿名对象 | 属性逐个拷贝 | 临时对象 |
| 2 | 匿名对象 | JSON 字符串 | `Json.Encode(...)` | `data-json` 属性 |
| 3 | `data-json` 属性 | HTML 文本 | 响应流 | 浏览器 DOM |
| 4 | DOM 属性字符串 | JS 对象 | `JSON.parse(...)` | `data` 变量 |
| 5 | `data` 各字段 | `input.value` | `field.value = data[key]` | 弹窗输入框 |

**代码实证**：

```cshtml
<!-- 【棒1+2】Team 对象 → 匿名对象 → JSON 字符串 → HTML 属性 —— TeamManage.cshtml:42-43 -->
<button type="button" class="link-btn" data-edit data-modal-open="#teamModal"
        data-json="@Json.Encode(new { Id = t.Id, TeamName = t.TeamName,
                                      City = t.City, Description = t.Description, Logo = t.Logo })">修改</button>
```

```javascript
// 【棒4】DOM 属性字符串 → JS 对象 —— admin.js:159
var data = parseJsonSafe(editBtn.getAttribute('data-json') || '{}');
//   parseJsonSafe 内部就是 JSON.parse(text) —— admin.js:143-145

// 【棒5】JS 对象各字段 → 表单输入框 —— admin.js:106-111
Object.keys(data).forEach(function (key) {
    var field = findField(form, key);
    if (field && data[key] !== null && data[key] !== undefined) {
        field.value = data[key];       // ← 按 key 名找到 input，写进 value
    }
});
```

### 上行：从弹窗回到数据库

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | 改过的 `input.value` | FormData 对象 | `new FormData(form)` | 请求体 |
| 2 | 请求体 | HTTP 字节流 | `fetch` POST | 服务器 |
| 3 | 表单字段 | `Team model` 对象 | **模型绑定**（name 匹配） | `TeamSave` 参数 |
| 4 | model 属性 | SqlParameter 数组 | `TeamService.Update(model)` | 数据库 |

**代码实证**：

```javascript
// 【棒1+2】表单 → 请求体 → 服务器 —— admin.js:237-240
fetch(form.action, {
    method: 'POST',
    body: new FormData(form),          // ← 收集所有 input 的 name/value
    headers: { 'X-Requested-With': 'XMLHttpRequest' }
})
```

```csharp
// 【棒3】请求字段 → Team 对象 —— AdminController.cs:39
public ActionResult TeamSave(Team model, HttpPostedFileBase LogoFile)
//   name="TeamName" → model.TeamName，name="City" → model.City，全靠名字对上

// 【棒4】对象 → SqlParameter → UPDATE —— AdminController.cs:69 → TeamService.cs:107
TeamService.Update(model);
// → UPDATE dbo.Teams SET TeamName=@TeamName,... WHERE Id=@Id
```

**关键观察**：下行靠 `Json.Encode` 序列化、上行靠 `name` 属性匹配，引用断了两次。所以 `<input name="TeamName">` 的 name 必须和实体属性名一致——对不上数据就丢。附带风险：`data-json` 把 `Password` 也下发到 HTML（`UserManage.cshtml:47`），明文密码暴露在页面源码里。

---

## 六、保存结果消息 —— 一句话的两种归宿

### AJAX 路径：走 JSON 到浏览器弹窗

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | 参数 `message` | 匿名对象 | `new{success,message}` | 临时对象 |
| 2 | 匿名对象 | JSON 字符串 | `Json(...)` | HTTP 响应体 |
| 3 | 响应体 | JS 对象 | `JSON.parse` | `result` 变量 |
| 4 | `result.message` | toast 的 textContent | `showToast(...)` | 用户提示 |

**代码实证**：

```csharp
// 【棒1+2】匿名对象 → JSON 响应 —— AdminController.cs:215-219
private ActionResult SaveSuccess(string message, string action)
{
    if (Request.IsAjaxRequest())
        return Json(new { success = true, message = message });   // ← 序列化成 JSON 返回
    ...
}
```

```javascript
// 【棒3】响应文本 → JS 对象 —— admin.js:241-244
.then(function (resp) { return resp.text(); })
.then(function (text) {
    var result = parseJsonSafe(text);           // ← JSON.parse
    ...
// 【棒4】取 message 显示 —— admin.js:252-254
    return refreshList(...).then(function () {
        showToast(result.message || '保存成功');  // ← toast.textContent = text
    });
});
```

### 普通提交路径：走 TempData 到重定向后的页面

| 棒 | 从哪拿 | 存哪里 | 靠什么传 | 到哪去 |
|----|--------|--------|----------|--------|
| 1 | 参数 `message` | `TempData["Message"]` | 索引器赋值 | TempData 字典 |
| 2 | TempData 字典 | 带到新请求 | `RedirectToAction` | 下一个请求 |
| 3 | `TempData["Message"]` | HTML `<p class="ok">` | Razor `@TempData[...]` | 页面提示 |

**代码实证**：

```csharp
// 【棒1+2】存 TempData 并跳转 —— AdminController.cs:220-222
TempData["Message"] = message;
return RedirectToAction(action);       // ← 重定向后 TempData 仍可读一次
```

```cshtml
<!-- 【棒3】视图里读出来 —— TeamManage.cshtml:15-18 -->
@if (TempData["Message"] != null)
{
    <p class="ok">@TempData["Message"]</p>
}
```

**关键观察**：AJAX 路径跨进程，序列化成文本再重建；普通路径跨请求不跨进程，靠 TempData 暂存，读一次后自动清空（刷新页面提示就没了）。

---

## 七、汇总：数据停留过的"中转站"

| 中转站 | 存什么 | 活多久 | 本项目例子 |
|--------|--------|--------|-----------|
| **SqlDataReader** | 数据库返回的行 | 一次查询期间 | 所有 `Query/QueryAsync` |
| **对象属性**（Team.Id 等） | 映射后的字段 | 对象活着期间 | `new Team{Id=...}` |
| **List\<T\>** | 一组对象 | 一次请求 | `ViewBag.List`、`Model` |
| **ViewBag / ViewData** | 传给视图的数据 | 一次请求 | `ViewBag.Title`、`ViewBag.Players` |
| **Session** | 用户身份 | 多次请求 | `Session["role"]` |
| **TempData** | 一次性提示 | 一次重定向 | `TempData["Message"]` |
| **网址 / URL** | 跨页面标识 | 随请求 | `?id=1`、`/Details/1` |
| **表单 / JSON** | 跨 HTTP 边界的数据 | 一次请求/响应 | `FormData`、`data-json` |

## 八、一句话总结

数据流转主干道三类：

1. **数据库 → 页面**：`SQL 行 → reader → new 对象 → List → View → Razor → HTML`（球队名、队标、列表）
2. **页面 → 数据库**：`网址/表单 → 模型绑定 → 参数 → SQL`（点详情、保存修改）
3. **跨请求常驻**：`登录写 Session → 每个请求读 Session`（身份）

中间那些"中转站"只是数据临时歇脚的地方，各有寿命。抓住"数据现在在哪、下一步靠什么机制交棒"，整条链路就清楚了。
