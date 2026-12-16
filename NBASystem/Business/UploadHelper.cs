using System;
using System.IO;
using System.Linq;
using System.Web;

namespace NBASystem.Business
{
    /// <summary>
    /// 图片上传帮助类：把后台上传的头像 / 队标统一保存到网站根目录的 Uploads 文件夹。
    /// Logos -> 球队队标，PlayerAvatars -> 球员头像，Avatars -> 用户头像。
    /// </summary>
    public static class UploadHelper
    {
        // 允许的图片扩展名（白名单，防止上传 .aspx/.cs 等可执行脚本）
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

        // 单张图片大小上限：4MB
        private const int MaxFileSize = 4 * 1024 * 1024;

        /// <summary>
        /// 保存上传的图片。没有选择文件时返回 null 且 error 为 null（表示沿用原图片）。
        /// 校验失败时返回 null 并写入 error 提示。
        /// </summary>
        /// <param name="file">上传的文件控件提交的文件</param>
        /// <param name="folder">Uploads 下的子文件夹名：Logos / PlayerAvatars / Avatars</param>
        /// <param name="error">失败时的提示文字</param>
        /// <returns>保存成功后的虚拟路径，如 ~/Uploads/Logos/xxxx.png</returns>
        public static string SaveImage(HttpPostedFileBase file, string folder, out string error)
        {
            error = null;
            if (file == null || file.ContentLength <= 0) return null;

            string ext = Path.GetExtension(file.FileName ?? "").ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
            {
                error = "仅支持上传 jpg、jpeg、png、gif、webp 格式的图片";
                return null;
            }
            if (file.ContentLength > MaxFileSize)
            {
                error = "图片大小不能超过 4MB";
                return null;
            }

            // 文件名用 GUID 重命名：避免重名覆盖，也避免原始文件名带来的路径/注入风险
            string fileName = Guid.NewGuid().ToString("N") + ext;
            string virtualDir = "~/Uploads/" + folder + "/";
            string physicalDir = HttpContext.Current.Server.MapPath(virtualDir);
            if (!Directory.Exists(physicalDir)) Directory.CreateDirectory(physicalDir);

            file.SaveAs(Path.Combine(physicalDir, fileName));
            return virtualDir + fileName;
        }

        /// <summary>
        /// 删除被替换掉的上传图片。只处理 Uploads 下由本系统生成的 GUID 文件名，
        /// 旧的示例图片（如 ~/Uploads/Logos/Lakers.png）和 ~/Images 下的旧路径不会被删除。
        /// </summary>
        public static void DeleteUploadedFile(string webPath)
        {
            if (string.IsNullOrWhiteSpace(webPath)) return;
            if (!webPath.StartsWith("~/Uploads/", StringComparison.OrdinalIgnoreCase)) return;

            // GUID 文件名：32 位十六进制字符 + 允许的扩展名
            string fileName = Path.GetFileName(webPath);
            string ext = Path.GetExtension(fileName);
            string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
            if (nameWithoutExt.Length != 32 || !nameWithoutExt.All(Uri.IsHexDigit)) return;
            if (!AllowedExtensions.Contains(ext.ToLowerInvariant())) return;

            try
            {
                string physical = HttpContext.Current.Server.MapPath(webPath);
                if (string.IsNullOrEmpty(physical)) return;
                // 二次校验：解析后的真实路径必须在 Uploads 目录内，防止越权删除
                string uploadsRoot = Path.GetFullPath(HttpContext.Current.Server.MapPath("~/Uploads/"));
                string fullPath = Path.GetFullPath(physical);
                if (fullPath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch
            {
                // 删除旧图片失败不影响主流程（数据库记录已更新）
            }
        }
    }
}
