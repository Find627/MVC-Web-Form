using NBA_System.App_Code;
using System;
using System.Configuration;
using System.Threading.Tasks;
using System.Data;          
using System.Data.SqlClient;
using System.Collections.Generic;
// 通用数据库访问帮助类（静态类：无需 new，直接用 类名.方法名 调用）
// 职责：集中管理数据库连接、SQL 执行与资源释放，供业务层复用，
//       避免在每个页面重复编写 ADO.NET 代码。
public static class DbHelper
{
    // 数据库连接字符串
    // static readonly：类首次加载时读取一次，全局共享且不可修改
    // 从 Web.config 的 connectionStrings 节点中按名称 "NBAConnectionString" 取值
    private static readonly string ConnStr =
        ConfigurationManager.ConnectionStrings["NBAConnectionString"].ConnectionString;

    public static async Task<int> ExecuteNonQueryAsync(string sql, params SqlParameter[] parameters)
    {
        using (var conn = new SqlConnection(ConnStr))
        using (var cmd = new SqlCommand(sql, conn))
        {
            AddParameters(cmd, parameters); 
            await conn.OpenAsync();  // // 异步开连接：等待数据库响应时，当前线程可以回去处理别的请求
            return await cmd.ExecuteNonQueryAsync(); //异步执行写操作，不再阻塞线程
        }
    }

    public static async Task<object> ExecuteScalarAsync(string sql,params SqlParameter[] parameters)
    {
        using(var conn = new SqlConnection(ConnStr))
        using (var cmd = new SqlCommand(sql,conn))
        {
            AddParameters(cmd, parameters);
            await conn.OpenAsync();
            return await cmd.ExecuteScalarAsync(); //// 异步取第一行第一列
        }
    }

    // 异步查询多行并映射为实体列表
    public static async Task<List<T>> QueryAsync<T>(string sql, Func<System.Data.SqlClient.SqlDataReader, T> map,
    params System.Data.SqlClient.SqlParameter[] parameters)
    {
        var list = new List<T>();
        using (var conn = new SqlConnection(ConnStr))
        using (var cmd = new SqlCommand(sql, conn))
        {
            AddParameters(cmd, parameters);
            await conn.OpenAsync();
            using (var reader = await cmd.ExecuteReaderAsync(CommandBehavior.CloseConnection))
            {
                while (await reader.ReadAsync()) //// 异步读取每一行
                {
                    list.Add(map(reader));
                }
            }
            return list;

        }
    }
    // 执行非查询 SQL（INSERT / UPDATE / DELETE），返回受影响的行数
    // 参数 sql：要执
    // 行的 SQL 语句，其中可变数据用 @参数名 占位（防 SQL 注入）
    // 参数 parameters：与 SQL 中 @参数名 对应的参数数组；params 表示可传多个或省略
    // 返回值：受影响行数，大于 0 表示操作成功
    public static int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
    {
        // using 代码块：离开代码块时会自动调用 Dispose 关闭并释放连接，
        // 即使中途发生异常也不会泄漏数据库连接
        using (var conn = new SqlConnection(ConnStr))   // 创建数据库连接对象（此时尚未真正打开）
        using (var cmd = new SqlCommand(sql, conn))     // 创建命令对象，绑定 SQL 语句与连接
        {
            AddParameters(cmd, parameters);             // 把参数填充进命令对象（统一处理，避免重复代码）
            conn.Open();                                // 打开数据库连接
            return cmd.ExecuteNonQuery();               // 执行 SQL，返回受影响行数
        }
    }

    // 执行查询 SQL，返回结果集中第一行第一列的值（标量查询）
    // 典型用途：SELECT COUNT(*) 统计满足条件的记录数量
    // 参数 sql：查询语句
    // 参数 parameters：SQL 参数数组
    // 返回值：首行首列的值（object 类型，需要时再用 Convert 转成具体类型）
    public static object ExecuteScalar(string sql, params SqlParameter[] parameters)
    {
        using (var conn = new SqlConnection(ConnStr))   // 创建连接对象
        using (var cmd = new SqlCommand(sql, conn))     // 创建命令对象
        {
            AddParameters(cmd, parameters);             // 填充参数
            conn.Open();                                // 打开连接
            return cmd.ExecuteScalar();                 // 执行查询，返回标量结果
        }
    }

    // 泛型查询：把查询结果逐行映射为实体列表
    // 参数 map 是一个委托：定义"如何把一行 reader 转成一个 T 对象"
    public static List<T> Query<T>(string sql, Func<System.Data.SqlClient.SqlDataReader, T> map,
        params System.Data.SqlClient.SqlParameter[] parameters)
    {
        var list = new List<T>();
        using (var conn = new SqlConnection(ConnStr))
        using (var cmd = new SqlCommand(sql, conn))
        {
            AddParameters(cmd, parameters);
            conn.Open();
            // CommandBehavior.CloseConnection 让 reader 关闭时自动关连接
            using (var reader = cmd.ExecuteReader(System.Data.CommandBehavior.CloseConnection))
                while (reader.Read())
                list.Add(map(reader));   // 每读一行，调用映射委托生成实体
        }
        return list;
    }

    // 统计注册用户总数，供后台仪表盘展示
    //public static int CountUsers()
    //{
    //    // 使用 Convert.ToInt32 将返回的 object 类型结果转换为 int。
    //    return Convert.ToInt32(DbHelper.ExecuteScalar("SELECT COUNT(*) FROM Users"));
    //}

    // 私有辅助方法：把参数数组添加到命令对象
    // 抽出来供上面两个方法共同调用，消除重复代码

    private static void AddParameters(SqlCommand cmd, SqlParameter[] parameters)
    {
        // 仅在参数非空且确有元素时才添加，避免空引用异常
        if (parameters != null && parameters.Length > 0)
            cmd.Parameters.AddRange(parameters);        // 批量添加所有参数
    }
}