using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace NBA_System.App_Code
{
    public class User
    {
        // 主键 Id，对应 Users.Id，自增
        public int Id { get; set; }
        // 用户名，对应 Users.UserName，登录账号
        public string UserName { get; set; }
        // 昵称，对应 Users.NickName
        public string NickName { get; set; }
        // 密码，对应 Users.Password（示例为明文）
        public string Password { get; set; }
        // 邮箱，对应 Users.Email
        public string Email { get; set; }
        // 头像地址，对应 Users.Avatar，存放图片 URL
        public string Avatar { get; set; }
    }


    public class Admin
    {
        // 主键 Id
        public int Id { get; set; }
        // 管理员用户名
        public string UserName { get; set; }
        // 管理员密码
        public string Password { get; set; }
        // 管理员头像地址
        public string Avatar { get; set; }
    }

    public enum LoginRole
    {
        User,   // 普通用户身份
        Admin   // 管理员身份
    }
    // 球队实体：对应 Teams 表
    public class Team
    {
        public int Id { get; set; }
        public string Logo { get; set; }          // 队标路径
        public string TeamName { get; set; }      // 队名
        public string City { get; set; }          // 城市
        public string Description { get; set; }   // 详细介绍
    }

    // 球员实体：对应 Players 表；TeamName 由联表查询带出
    public class Player
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int JerseyNumber { get; set; }
        public decimal Height { get; set; }
        public decimal Weight { get; set; }
        public int Age { get; set; }
        public string Avatar { get; set; }        // 头像路径
        public int TeamId { get; set; }
        public string TeamName { get; set; }      // 所属球队名（JOIN 得到，非表字段）
    }

    // 统一业务返回结果：业务层用它把"是否成功 + 提示文字"一起返回给页面
    // 避免页面自己拼错误信息，保持表现层简洁
    public class AuthResult
    {
        // 操作是否成功：true 成功，false 失败
        public bool Success { get; set; }
        // 提示信息，如"登录成功"、"用户名或密码错误"
        public string Message { get; set; }
    }
}