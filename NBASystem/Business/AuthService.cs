
using NBA_System.App_Code;
using System;               // 引入 Convert、String 等基础类型
using System.Data;          // 引入 SqlDbType 枚举，用于声明参数类型
using System.Data.SqlClient;
using System.Threading.Tasks;// 引入 SqlParameter、SqlException

public static class AuthService
{
    // 登录校验：根据身份到对应的表验证用户名和密码是否正确
    // 参数 role：登录身份（普通用户 / 管理员）
    // 参数 userName：用户输入的用户名
    // 参数 password：用户输入的密码
    // 返回值：AuthResult：成功则 Success=true，否则携带错误提示
    public static AuthResult Login(LoginRole role, string userName, string password)
    {
        // 第 1 步：空值校验——用户名或密码为空直接返回错误，避免无意义的数据库查询
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
            return Fail("用户名或密码不能为空");

        // 第 2 步：根据身份决定查哪张表（值来自枚举而非用户输入，安全）
        string table = role == LoginRole.User ? "Users" : "Admins";
        // 第 3 步：拼接 COUNT 查询，用户名和密码用 @参数 占位防止 SQL 注入
        string sql = "SELECT COUNT(*) FROM " + table +
                     " WHERE UserName = @UserName AND Password = @Password";

        // 第 4 步：构造参数数组，类型与表中字段保持一致（NVarChar）
        var ps = new[]
        {
            new SqlParameter("@UserName", SqlDbType.NVarChar, 50)  { Value = userName },
            new SqlParameter("@Password", SqlDbType.NVarChar, 100) { Value = password }
        };

        // 第 5 步：执行查询，count 大于 0 表示账号密码匹配成功
        int count = Convert.ToInt32(DbHelper.ExecuteScalar(sql, ps));
        return count > 0
            ? new AuthResult { Success = true, Message = "登录成功" }  // 匹配成功
            : Fail("用户名或密码错误");   // 匹配失败：统一提示，不泄露是账号错还是密码错
    }

    // 用户名查重：判断 Users 表中是否已存在指定用户名
    // 参数 userName：待检查的用户名
    // 返回值：true 表示已存在（不可注册）；false 表示不存在（可注册）
    public static bool IsUserNameExists(string userName)
    {
        // 用 COUNT(*) 统计匹配行数，用户名用 @参数 占位防注入
        const string sql = "SELECT COUNT(*) FROM Users WHERE UserName = @UserName";
        var p = new SqlParameter("@UserName", SqlDbType.NVarChar, 50) { Value = userName };
        // 数量大于 0 说明该用户名已被占用
        return Convert.ToInt32(DbHelper.ExecuteScalar(sql, p)) > 0;
    }

    // 注册普通用户
    // 校验顺序：空值 → 密码二次确认 → 用户名重复 → 写入数据库
    // 昵称默认取用户名，头像留空（当前表单不收集这两项）
    // 参数 userName：用户名
    // 参数 email：邮箱
    // 参数 password：密码
    // 参数 confirmPassword：确认密码，必须与 password 完全一致
    // 返回值：AuthResult：成功或失败的提示信息
    public static AuthResult Register(
        string userName, string email, string password, string confirmPassword)
    {
        // 校验 1：必填项不能为空
        if (string.IsNullOrWhiteSpace(userName)) return Fail("用户名不能为空");
        if (string.IsNullOrWhiteSpace(email)) return Fail("邮箱不能为空");
        if (string.IsNullOrWhiteSpace(password)) return Fail("密码不能为空");
        // 校验 2：两次输入的密码必须一致（满足"密码需二次输入正确"的需求）
        if (password != confirmPassword) return Fail("两次输入的密码不一致");
        // 校验 3：用户名不能与数据库中已有用户名重复
        if (IsUserNameExists(userName)) return Fail("该用户名已被注册，请更改");

        // 校验全部通过：准备插入语句
        // 昵称默认取用户名、头像存空串，因此表单无需收集这两项
        const string sql = @"INSERT INTO Users (UserName, NickName, Password, Email, Avatar)
                             VALUES (@UserName, @NickName, @Password, @Email, @Avatar)";
        var ps = new[]
        {
            new SqlParameter("@UserName", SqlDbType.NVarChar, 50)  { Value = userName },      // 用户名
            new SqlParameter("@NickName", SqlDbType.NVarChar, 50)  { Value = userName },      // 昵称默认 = 用户名
            new SqlParameter("@Password", SqlDbType.NVarChar, 100) { Value = password },      // 密码
            new SqlParameter("@Email",    SqlDbType.NVarChar, 100) { Value = email },         // 邮箱
            new SqlParameter("@Avatar",   SqlDbType.NVarChar, 500) { Value = string.Empty }   // 头像留空
        };

        try
        {
            // 执行插入：受影响行数大于 0 表示写入成功
            return DbHelper.ExecuteNonQuery(sql, ps) > 0
                ? new AuthResult { Success = true, Message = "注册成功，请登录" }
                : Fail("注册失败，请稍后重试");
        }
        catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
        {
            // 兜底：并发情况下两人同时注册同名，前面的查重可能都通过，
            // 但数据库的 UNIQUE 约束会抛出 2601/2627 错误，这里捕获并转成友好提示
            return Fail("该用户名已被注册，请更改");
        }
    }

    public static User GetUserByUserName(string userName)
    {
        // 创建 SqlParameter 对象。
        // 明确指定 SqlDbType.NVarChar 和长度 50，这有助于数据库优化查询计划，并防止截断。
        const string sql ="SELECT Id,UserName,NickName,Password,Email,Avatar FROM Users WHERE UserName=@UserName";
        var p = new SqlParameter("@UserName", SqlDbType.NVarChar, 50) { Value = userName };
        // 调用之前封装的 DbHelper.ExecuteTable 方法执行查询，获取结果集
        var list = DbHelper.Query<User>(sql, r => new User
        {
            Id = r.GetInt32(0),
            UserName = r.IsDBNull(1) ? "" : r.GetString(1),
            NickName = r.IsDBNull(2) ? "" : r.GetString(2),
            Email = r.IsDBNull(3) ? "" : r.GetString(3),
            Avatar = r.IsDBNull(4) ? "" : r.GetString(4)
        }, p);
        return list.Count > 0 ? list[0] : null;
    }

    public static async Task<User> GetUserByUserNameAsync(string userName)
    {
        // 创建 SqlParameter 对象。
        // 明确指定 SqlDbType.NVarChar 和长度 50，这有助于数据库优化查询计划，并防止截断。
        const string sql = "SELECT Id,UserName,NickName,Password,Email,Avatar FROM Users WHERE UserName=@UserName";
        var p = new SqlParameter("@UserName", SqlDbType.NVarChar, 50) { Value = userName };
        // 调用之前封装的 DbHelper.ExecuteTable 方法执行查询，获取结果集
        var list = await DbHelper.QueryAsync<User>(sql, r => new User
        {
            Id = r.GetInt32(0),
            UserName = r.IsDBNull(1) ? "" : r.GetString(1),
            NickName = r.IsDBNull(2) ? "" : r.GetString(2),
            Email = r.IsDBNull(3) ? "" : r.GetString(3),
            Avatar = r.IsDBNull(4) ? "" : r.GetString(4)
        }, p);
        return list.Count > 0 ? list[0] : null;
    }

    // 私有辅助方法：快速构造一个"失败"结果对象，统一格式、减少重复代码
    // 参数 message：失败提示文字
    // 返回值：Success=false 的 AuthResult 对象
    private static AuthResult Fail(string message)
    {
        return new AuthResult { Success = false, Message = message };
    }

    public static int CountUsers()
    {
        // 使用 Convert.ToInt32 将返回的 object 类型结果转换为 int。
        return Convert.ToInt32(DbHelper.ExecuteScalar("SELECT COUNT(*) FROM Users"));
    }

    public static async Task<int> CountUsersAsync()
    {
        // 使用 Convert.ToInt32 将返回的 object 类型结果转换为 int。
        return Convert.ToInt32(await DbHelper.ExecuteScalarAsync("SELECT COUNT(*) FROM Users"));
    }
}