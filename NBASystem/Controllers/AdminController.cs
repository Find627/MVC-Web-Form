using NBA_System.App_Code;
using NBASystem.Business;
using NBASystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace NBASystem.Controllers
{
    [RoleAuthorize("Admin")]//标记之后，这个类所有action都要求管理员角色
    public class AdminController : BaseController
    {
        // 后台首页：只放行管理员
        public async Task<ActionResult> Index()
        {

            // 组装后台仪表盘数据：管理员名 + 注册用户数
            var vm = new AdminVm
            {
                AdminName = Session["userName"] as string,
                UserCount = await AuthService.CountUsersAsync()
            };
            return View(vm);
        }

        // ---------------- 球队管理 ----------------
        // 列表页：编辑改为在页面上弹出窗口，不再通过 ?id= 把数据带回顶部表单
        public async Task<ActionResult> TeamManage()
        {
            ViewBag.List = await TeamService.GetAllAsync();
            return View();
        }

        // 新增/修改球队；LogoFile 为页面上传的队标文件（不再手填路径）
        [HttpPost]
        public async Task<ActionResult> TeamSave(Team model, HttpPostedFileBase LogoFile)
        {
            if (string.IsNullOrWhiteSpace(model.TeamName))
            {
                return SaveError("队名不能为空", "TeamManage");
            }

            string uploadError;
            string newLogo = UploadHelper.SaveImage(LogoFile, "Logos", out uploadError);
            if (uploadError != null) return SaveError(uploadError, "TeamManage");

            if (!string.IsNullOrEmpty(newLogo))
            {
                // 修改时替换了队标：先记下旧路径，保存成功后删除旧的已上传图片
                string oldLogo = null;
                if (model.Id > 0)
                {
                    var oldTeam = await TeamService.GetByIdAsync(model.Id);
                    oldLogo = oldTeam == null ? null : oldTeam.Logo;
                }
                model.Logo = newLogo;
                bool saved = model.Id > 0 ? await TeamService.UpdateAsync(model) : await TeamService.InsertAsync(model) > 0;
                if (saved)
                {
                    UploadHelper.DeleteUploadedFile(oldLogo);
                }
            }
            else
            {
                // 没有选择新图片：沿用表单隐藏字段里原有的 Logo 路径
                if (model.Id > 0) await TeamService.UpdateAsync(model);
                else await TeamService.InsertAsync(model);
            }

            return SaveSuccess("球队信息已保存", "TeamManage");
        }

        // 删除球队（POST，页面上先弹确认框再提交）
        [HttpPost]
        public async Task<ActionResult> TeamDelete(int id)
        {
            bool ok = await TeamService.DeleteAsync(id);
            return DeleteResult(ok, "球队管理", "TeamManage");
        }

        // ---------------- 球员管理 ----------------
        public async Task<ActionResult> PlayerManage()
        {
            var playerTask =  PlayerService.GetAllAsync();
            var teamTask =  TeamService.GetAllAsync();
            await Task.WhenAll(playerTask, teamTask);

            ViewBag.List = await playerTask;
            ViewBag.Teams = await teamTask;// 供"所在球队"下拉框
            return View();
        }

        // 球员新增AvatarFile 为页面上传的头像文件
        [HttpPost]
        public async Task<ActionResult> PlayerSave(Player model, HttpPostedFileBase AvatarFile)
        {
            // 服务端兜底校验：姓名必填，数字字段不能为负（前端 required/min 被绕过时仍拦截）
            if (string.IsNullOrWhiteSpace(model.Name) || model.JerseyNumber < 0
                || model.Height < 0 || model.Weight < 0 || model.Age < 0)
            {
                return SaveError("请填写球员姓名，球衣号、身高、体重、年龄需为非负数字", "PlayerManage");
            }

            string uploadError;
            string newAvatar = UploadHelper.SaveImage(AvatarFile, "PlayerAvatars", out uploadError);
            if (uploadError != null) return SaveError(uploadError, "PlayerManage");

            if (!string.IsNullOrEmpty(newAvatar))
            {
                string oldAvatar = null;
                if (model.Id > 0)
                {
                    var oldPlayer = await PlayerService.GetByIdAsync(model.Id);
                    oldAvatar = oldPlayer == null ? null : oldPlayer.Avatar;
                }
                model.Avatar = newAvatar;
                bool saved = model.Id > 0 ? await PlayerService.UpdateAsync(model) : await PlayerService.InsertAsync(model) > 0;
                if (saved)
                {
                    UploadHelper.DeleteUploadedFile(oldAvatar);
                }
            }
            else
            {
                if (model.Id > 0) await PlayerService.UpdateAsync(model);
                else await PlayerService.InsertAsync(model);
            }

            return SaveSuccess("球员信息已保存", "PlayerManage");
        }

        // 球员删除（POST）
        [HttpPost]
        public async Task<ActionResult> PlayerDelete(int id)
        {
            bool ok = await PlayerService.DeleteAsync(id);
            return DeleteResult(ok, "球员管理", "PlayerManage");
        }

        // ---------------- 用户管理 ----------------
        public async Task<ActionResult> UserManage()
        {
            ViewBag.List = await UserService.GetAllAsync();
            return View();
        }

        // 用户新增/修改；AvatarFile 为页面上传的头像文件
        [HttpPost]
        public async Task<ActionResult> UserSave(User model, HttpPostedFileBase AvatarFile)
        {
            // 用户名必填 + 查重（修改时排除自己）
            if (string.IsNullOrWhiteSpace(model.UserName))
            {
                return SaveError("用户名不能为空", "UserManage");
            }
            if (await UserService.ExistsAsync(model.UserName, model.Id))
            {
                return SaveError("该用户名已被注册，请更改", "UserManage");
            }

            string uploadError;
            string newAvatar = UploadHelper.SaveImage(AvatarFile, "Avatars", out uploadError);
            if (uploadError != null) return SaveError(uploadError, "UserManage");

            if (!string.IsNullOrEmpty(newAvatar))
            {
                string oldAvatar = null;
                if (model.Id > 0)
                {
                    var oldUser = await UserService.GetByIdAsync(model.Id);
                    oldAvatar = oldUser == null ? null : oldUser.Avatar;
                }
                model.Avatar = newAvatar;
                bool saved = model.Id > 0 ? await UserService.UpdateAsync(model) : await UserService.InsertAsync(model);
                if (saved)
                {
                    UploadHelper.DeleteUploadedFile(oldAvatar);
                }
            }
            else
            {
                if (model.Id > 0) await UserService.UpdateAsync(model);
                else await UserService.InsertAsync(model);
            }

            return SaveSuccess("用户信息已保存", "UserManage");
        }

        // 删除用户（POST）
        [HttpPost]
        public async Task<ActionResult> UserDelete(int id)
        {
            bool ok = await UserService.DeleteAsync(id);
            return DeleteResult(ok, "用户管理", "UserManage");
        }

        // 退出登录
        public ActionResult Logout() { return DoLogout(); }

        // ---------------- 内部辅助：统一 AJAX / 普通提交的返回结果 ----------------
        // 页面用 fetch 提交时返回 JSON，不刷新页面；禁用脚本时退回普通 POST 跳转
        private ActionResult SaveError(string message, string action)
        {
            if (Request.IsAjaxRequest())
            {
                return Json(new { success = false, message = message });
            }
            TempData["Error"] = message;
            return RedirectToAction(action);
        }

        private ActionResult SaveSuccess(string message, string action)
        {
            if (Request.IsAjaxRequest())
            {
                return Json(new { success = true, message = message });
            }
            TempData["Message"] = message;
            return RedirectToAction(action);
        }

        private ActionResult DeleteResult(bool ok, string title, string action)
        {
            if (Request.IsAjaxRequest())
            {
                return Json(new
                {
                    success = ok,
                    message = ok ? title + "删除成功" : "记录不存在或已被删除"
                });
            }
            return RedirectToAction(action);
        }
    }
}
