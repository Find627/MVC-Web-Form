using NBA_System.App_Code;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Threading.Tasks;

namespace NBASystem.Business
{
        // 用户管理业务：供后台独立的"用户管理页"（Admin/UserManage）使用
        public static class UserService
        {
            // 用户查询共用的列清单，保证 GetAll/GetById 列顺序一致
            private const string UserColumns = "Id,UserName,NickName,Password,Email,Avatar";

            // 所有普通用户
            public static List<User> GetAll()
            {
                return DbHelper.Query<User>(
                    "SELECT " + UserColumns + " FROM dbo.Users ORDER BY Id", MapUser);
            }

        public static async Task<List<User>> GetAllAsync()
        {
            return await DbHelper.QueryAsync<User>(
                "SELECT " + UserColumns + " FROM dbo.Users ORDER BY Id", MapUser);
        }

        // 按 Id 取单个用户（供用户管理页"修改"带出数据）；不存在返回 null
        public static User GetById(int id)
            {
                var list = DbHelper.Query<User>(
                    "SELECT " + UserColumns + " FROM dbo.Users WHERE Id=@Id",
                    MapUser, new SqlParameter("@Id", id));
                return list.Count > 0 ? list[0] : null;
            }

        public static async Task<User> GetByIdAsync(int id)
        {
            var list = await DbHelper.QueryAsync<User>(
                "SELECT " + UserColumns + " FROM dbo.Users WHERE Id=@Id",
                MapUser, new SqlParameter("@Id", id));
            return list.Count > 0 ? list[0] : null;
        }

        // 私有映射：结果集行 → User 实体；字符串列统一 IsDBNull 防护，NULL 回退空串
        private static User MapUser(SqlDataReader r)
            {
                return new User
                {
                    Id = r.GetInt32(0),
                    UserName = r.IsDBNull(1) ? "" : r.GetString(1),
                    NickName = r.IsDBNull(2) ? "" : r.GetString(2),
                    Password = r.IsDBNull(3) ? "" : r.GetString(3),
                    Email = r.IsDBNull(4) ? "" : r.GetString(4),
                    Avatar = r.IsDBNull(5) ? "" : r.GetString(5)
                };
            }

            // 用户名是否已存在；excludeId 用于修改时排除自己（>0 才排除）
            public static bool Exists(string userName, int excludeId = 0)
            {
                const string sql = "SELECT COUNT(*) FROM dbo.Users WHERE UserName=@Name AND Id<>@Exclude";
                var ps = new[]
                {
                new SqlParameter("@Name", userName),
                new SqlParameter("@Exclude", excludeId)
            };
                return System.Convert.ToInt32(DbHelper.ExecuteScalar(sql, ps)) > 0;
            }

        public static async Task<bool> ExistsAsync(string userName, int excludeId = 0)
        {
            const string sql = "SELECT COUNT(*) FROM dbo.Users WHERE UserName=@Name AND Id<>@Exclude";
            var ps = new[]
            {
                new SqlParameter("@Name", userName),
                new SqlParameter("@Exclude", excludeId)
            };
            return System.Convert.ToInt32(await DbHelper.ExecuteScalarAsync(sql, ps)) > 0;
        }

        // 新增用户
        public static bool Insert(User u)
            {
                const string sql = @"INSERT INTO dbo.Users (UserName,NickName,Password,Email,Avatar)
                                 VALUES (@Name,@Nick,@Pwd,@Email,@Avatar)";
                return DbHelper.ExecuteNonQuery(sql, BuildParams(u)) > 0;
            }

        public static async Task<bool> InsertAsync(User u)
        {
            const string sql = @"INSERT INTO dbo.Users (UserName,NickName,Password,Email,Avatar)
                                 VALUES (@Name,@Nick,@Pwd,@Email,@Avatar)";
            return await DbHelper.ExecuteNonQueryAsync(sql, BuildParams(u)) > 0;
        }

        // 修改用户
        public static bool Update(User u)
            {
                const string sql = @"UPDATE dbo.Users SET UserName=@Name,NickName=@Nick,Password=@Pwd,
                                 Email=@Email,Avatar=@Avatar WHERE Id=@Id";
                var ps = new List<SqlParameter>(BuildParams(u)) { new SqlParameter("@Id", u.Id) };
                return DbHelper.ExecuteNonQuery(sql, ps.ToArray()) > 0;
            }

        public static async Task<bool> UpdateAsync(User u)
        {
            const string sql = @"UPDATE dbo.Users SET UserName=@Name,NickName=@Nick,Password=@Pwd,
                                 Email=@Email,Avatar=@Avatar WHERE Id=@Id";
            var ps = new List<SqlParameter>(BuildParams(u)) { new SqlParameter("@Id", u.Id) };
            return await DbHelper.ExecuteNonQueryAsync(sql, ps.ToArray()) > 0;
        }

        // 删除用户
        public static bool Delete(int id)
            {
                return DbHelper.ExecuteNonQuery("DELETE FROM dbo.Users WHERE Id=@Id",
                    new[] { new SqlParameter("@Id", id) }) > 0;
            }

        public static async Task<bool> DeleteAsync(int id)
        {
            return await DbHelper.ExecuteNonQueryAsync("DELETE FROM dbo.Users WHERE Id=@Id",
                new[] { new SqlParameter("@Id", id) }) > 0;
        }

        // 私有：共用参数构造
        private static SqlParameter[] BuildParams(User u)
        {
                return new[]
                {
                new SqlParameter("@Name", u.UserName),
                new SqlParameter("@Nick", u.NickName ?? u.UserName),
                new SqlParameter("@Pwd", u.Password),
                new SqlParameter("@Email", u.Email ?? ""),
                new SqlParameter("@Avatar", u.Avatar ?? "")
            };
         }
        private static async Task<bool> RunWriteAsync(string sql, params SqlParameter[] ps)
        {
            return await DbHelper.ExecuteNonQueryAsync(sql, ps) > 0;
        }
    }
    }