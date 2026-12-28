using NBA_System.App_Code;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Threading.Tasks;

namespace NBASystem.Business
{
        // 球员业务：列表、按球队筛选、详情、增、改、删
        public static class PlayerService
        {
            // 球员列表：一次 JOIN 带出球队名，避免"查球员再逐个查球队"的 N+1 问题
            //public static async Task<List<Player>> GetAll()
            //{
            //    const string sql = @"SELECT p.Id,p.Name,p.JerseyNumber,p.Height,p.Weight,
            //                            p.Age,p.Avatar,p.TeamId,ISNULL(t.TeamName,N'') 
            //                     FROM dbo.Players p LEFT JOIN dbo.Teams t ON p.TeamId=t.Id
            //                     ORDER BY p.JerseyNumber, p.Id";
            //    return  QueryPlayers(sql);
            //}

        public static async Task<List<Player>> GetAllAsync()
        {
            const string sql = @"SELECT p.Id,p.Name,p.JerseyNumber,p.Height,p.Weight,
                                        p.Age,p.Avatar,p.TeamId,ISNULL(t.TeamName,N'') 
                                 FROM dbo.Players p LEFT JOIN dbo.Teams t ON p.TeamId=t.Id
                                 ORDER BY p.JerseyNumber, p.Id";
            return await QueryPlayersAsync(sql);
        }

        // 按球队筛选球员，供球队详情页显示阵容
        //public static List<Player> GetByTeam(int teamId)
        //    {
        //        const string sql = @"SELECT p.Id,p.Name,p.JerseyNumber,p.Height,p.Weight,
        //                                p.Age,p.Avatar,p.TeamId,ISNULL(t.TeamName,N'') 
        //                         FROM dbo.Players p LEFT JOIN dbo.Teams t ON p.TeamId=t.Id
        //                         WHERE p.TeamId=@TeamId ORDER BY p.JerseyNumber";
        //        return QueryPlayers(sql, new SqlParameter("@TeamId", teamId));
        //    }

        public static async Task<List<Player>> GetByTeamAsync(int teamId)
        {
            const string sql = @"SELECT p.Id,p.Name,p.JerseyNumber,p.Height,p.Weight,
                                        p.Age,p.Avatar,p.TeamId,ISNULL(t.TeamName,N'') 
                                 FROM dbo.Players p LEFT JOIN dbo.Teams t ON p.TeamId=t.Id
                                 WHERE p.TeamId=@TeamId ORDER BY p.JerseyNumber";
            return await QueryPlayersAsync(sql, new SqlParameter("@TeamId", teamId));
        }

        // 私有映射方法：把球员结果集转成实体列表，被上面两个方法复用（消除重复代码）
        private static List<Player> QueryPlayers(string sql, params SqlParameter[] ps)
            {
                // 字符串列统一做 IsDBNull 防护：列为 NULL 时回退空串，避免 GetString 抛 SqlNullValueException
                return DbHelper.Query<Player>(sql, r => new Player
                {
                    Id = r.GetInt32(0),
                    Name = r.IsDBNull(1) ? "" : r.GetString(1),
                    JerseyNumber = r.GetInt32(2),
                    Height = r.GetDecimal(3),
                    Weight = r.GetDecimal(4),
                    Age = r.GetInt32(5),
                    Avatar = r.IsDBNull(6) ? "" : r.GetString(6),
                    TeamId = r.IsDBNull(7) ? 0 : r.GetInt32(7),
                    TeamName = r.IsDBNull(8) ? "" : r.GetString(8)
                }, ps);
            }

        private static Task<List<Player>> QueryPlayersAsync(string sql, params SqlParameter[] ps)
        {
            // 字符串列统一做 IsDBNull 防护：列为 NULL 时回退空串，避免 GetString 抛 SqlNullValueException
            return DbHelper.QueryAsync<Player>(sql, r => new Player
            {
                Id = r.GetInt32(0),
                Name = r.IsDBNull(1) ? "" : r.GetString(1),
                JerseyNumber = r.GetInt32(2),
                Height = r.GetDecimal(3),
                Weight = r.GetDecimal(4),
                Age = r.GetInt32(5),
                Avatar = r.IsDBNull(6) ? "" : r.GetString(6),
                TeamId = r.IsDBNull(7) ? 0 : r.GetInt32(7),
                TeamName = r.IsDBNull(8) ? "" : r.GetString(8)
            }, ps);
        }

        // 按 Id 取单个球员
        public static Player GetById(int id)
            {
                const string sql = @"SELECT p.Id,p.Name,p.JerseyNumber,p.Height,p.Weight,
                                        p.Age,p.Avatar,p.TeamId,ISNULL(t.TeamName,N'') 
                                 FROM dbo.Players p LEFT JOIN dbo.Teams t ON p.TeamId=t.Id
                                 WHERE p.Id=@Id";
                var list = QueryPlayers(sql, new SqlParameter("@Id", id));
                return list.Count > 0 ? list[0] : null;
            }

        public static async Task<Player> GetByIdAsync(int id)
        {
            const string sql = @"SELECT p.Id,p.Name,p.JerseyNumber,p.Height,p.Weight,
                                        p.Age,p.Avatar,p.TeamId,ISNULL(t.TeamName,N'') 
                                 FROM dbo.Players p LEFT JOIN dbo.Teams t ON p.TeamId=t.Id
                                 WHERE p.Id=@Id";
            var list = await QueryPlayersAsync(sql, new SqlParameter("@Id", id));
            return list.Count > 0 ? list[0] : null;
        }

        // 新增球员
        //public static int Insert(Player p)
        //    {
        //        const string sql = @"INSERT INTO dbo.Players
        //                         (Name,JerseyNumber,Height,Weight,Age,Avatar,TeamId)
        //                         VALUES (@Name,@JerseyNumber,@Height,@Weight,@Age,@Avatar,@TeamId);
        //                         SELECT SCOPE_IDENTITY();";
        //        var ps = BuildParams(p);
        //        return System.Convert.ToInt32(DbHelper.ExecuteScalar(sql, ps));
        //    }

        public static async Task<int> InsertAsync(Player p)
        {
            const string sql = @"INSERT INTO dbo.Players
                                 (Name,JerseyNumber,Height,Weight,Age,Avatar,TeamId)
                                 VALUES (@Name,@JerseyNumber,@Height,@Weight,@Age,@Avatar,@TeamId);
                                 SELECT SCOPE_IDENTITY();";
            var ps =  BuildParams(p);
            return System.Convert.ToInt32(await DbHelper.ExecuteScalarAsync(sql, ps));
        }


        // 修改球员
        //public static bool Update(Player p)
        //    {
        //        const string sql = @"UPDATE dbo.Players SET Name=@Name,JerseyNumber=@JerseyNumber,
        //                         Height=@Height,Weight=@Weight,Age=@Age,Avatar=@Avatar,TeamId=@TeamId
        //                         WHERE Id=@Id";
        //        var ps = new List<SqlParameter>(BuildParams(p)) { new SqlParameter("@Id", p.Id) };
        //        return DbHelper.ExecuteNonQuery(sql, ps.ToArray()) > 0;
        //    }

        public static async Task<bool> UpdateAsync(Player p)
        {
            const string sql = @"UPDATE dbo.Players SET Name=@Name,JerseyNumber=@JerseyNumber,
                                 Height=@Height,Weight=@Weight,Age=@Age,Avatar=@Avatar,TeamId=@TeamId
                                 WHERE Id=@Id";
            var ps = new List<SqlParameter>(BuildParams(p)) { new SqlParameter("@Id", p.Id) };
            return await DbHelper.ExecuteNonQueryAsync(sql, ps.ToArray()) > 0;
        }

        // 删除球员
        //public static bool Delete(int id)
        //{
        //        return DbHelper.ExecuteNonQuery("DELETE FROM dbo.Players WHERE Id=@Id",
        //            new[] { new SqlParameter("@Id", id) }) > 0;
        //    }

        public static async Task<bool> DeleteAsync(int id)
        {
            return await DbHelper.ExecuteNonQueryAsync("DELETE FROM dbo.Players WHERE Id=@Id",
                new[] { new SqlParameter("@Id", id) }) > 0;
        }

        // 私有：构造增删改共用的参数数组，避免重复
        private static SqlParameter[] BuildParams(Player p)
            {
                return new[]
                {
                new SqlParameter("@Name", p.Name),
                new SqlParameter("@JerseyNumber", p.JerseyNumber),
                new SqlParameter("@Height", p.Height),
                new SqlParameter("@Weight", p.Weight),
                new SqlParameter("@Age", p.Age),
                new SqlParameter("@Avatar", p.Avatar ?? ""),
                // TeamId 为 0 时存 NULL（表示暂无球队）
                new SqlParameter("@TeamId", p.TeamId > 0 ? (object)p.TeamId : System.DBNull.Value)
            };
            }
        }
    }