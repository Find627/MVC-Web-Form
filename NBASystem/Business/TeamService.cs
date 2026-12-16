using NBA_System.App_Code;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Data;
using System.Web;

namespace NBASystem.Business
{
    // 球队业务：列表、详情、增、改、删
    public static class TeamService
    {
        // 取所有球队（只查需要的列，按 Id 排序）
        public static List<Team> GetAll()
        {
            const string sql = "SELECT Id, Logo, TeamName, City, Description FROM dbo.Teams ORDER BY Id";
            // 映射委托：字符串列统一做 IsDBNull 防护，列为 NULL 时回退空串，避免 GetString 抛 SqlNullValueException
            return DbHelper.Query<Team>(sql, r => new Team
            {
                Id = r.GetInt32(0),
                Logo = r.IsDBNull(1) ? "" : r.GetString(1),
                TeamName = r.IsDBNull(2) ? "" : r.GetString(2),
                City = r.IsDBNull(3) ? "" : r.GetString(3),
                Description = r.IsDBNull(4) ? "" : r.GetString(4)
            });
        }

        // 按 Id 取单个球队：一次查询，用 ExecuteTable 取首行（避免查两次库）
        public static Team GetById(int id)
        {
            const string sql = "SELECT Id, Logo, TeamName, City, Description FROM dbo.Teams WHERE Id=@Id";
            var dt = (DataTable)DbHelper.ExecuteTable(sql, new[] { new SqlParameter("@Id", id) });
            if (dt.Rows.Count == 0) return null;
            var row = dt.Rows[0];
            return new Team
            {
                Id = (int)row["Id"],
                Logo = row["Logo"].ToString(),
                TeamName = row["TeamName"].ToString(),
                City = row["City"].ToString(),
                Description = row["Description"].ToString()
            };
        }

        // 新增球队，返回新记录 Id（SCOPE_IDENTITY 一次拿回，避免多一次查询）
        public static int Insert(Team t)
        {
            const string sql = @"INSERT INTO dbo.Teams (Logo,TeamName,City,Description)
                                 VALUES (@Logo,@TeamName,@City,@Description);
                                 SELECT SCOPE_IDENTITY();";
            var ps = new[]
            {
                new SqlParameter("@Logo", t.Logo ?? ""),
                new SqlParameter("@TeamName", t.TeamName),
                new SqlParameter("@City", t.City ?? ""),
                new SqlParameter("@Description", t.Description ?? "")
            };
            return System.Convert.ToInt32(DbHelper.ExecuteScalar(sql, ps));
        }

        // 修改球队
        public static bool Update(Team t)
        {
            const string sql = @"UPDATE dbo.Teams SET Logo=@Logo,TeamName=@TeamName,
                                 City=@City,Description=@Description WHERE Id=@Id";
            // 准备参数数组
            var ps = new[]
            {
                new SqlParameter("@Logo", t.Logo ?? ""),
                new SqlParameter("@TeamName", t.TeamName),
                new SqlParameter("@City", t.City ?? ""),
                new SqlParameter("@Description", t.Description ?? ""),
                new SqlParameter("@Id", t.Id)
            };
            return DbHelper.ExecuteNonQuery(sql, ps) > 0;
        }

        // 删除球队（外键 ON DELETE SET NULL，球员不会被删）
        public static bool Delete(int id)
        {
            const string sql = "DELETE FROM dbo.Teams WHERE Id=@Id";
            return DbHelper.ExecuteNonQuery(sql, new[] { new SqlParameter("@Id", id) }) > 0;
        }
    }
}