using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace NBASystem.TestConsole
{
    /// <summary>
    /// NBASystem 压力测试脚本（.NET Framework 4.8 控制台）
    /// 与"性能测试"的区别：性能测试测单次响应快慢；压力测试持续施压、递增负载，
    /// 观察系统在高负载下的吞吐量、延迟分布、成功率和资源消耗，找临界点。
    /// </summary>
    internal class Program
    {
        // ★ 站点地址：IIS 发布后是 http://localhost:8000；IIS Express 换成实际端口
        static readonly string BaseUrl = "http://localhost:8000";

        // ★ 测试账号：普通用户压前台；要压后台页面需改成管理员账号并把 asAdmin 传 true
        static readonly string TestUser = "西亦";
        static readonly string TestPwd = "123";

        // 压测目标页：全是登录后才能访问的真实业务页，避免压到登录页造成假象
        static readonly string[] TargetPages =
        {
            "/Team/List", "/Player/List", "/Home/Index"
        };

        // 全局连接数上限：.NET Framework 默认每域名仅 2 条连接，会把自己掐死
        const int ConnectionLimit = 200;

        static readonly CookieContainer Cookies = new CookieContainer();
        static readonly HttpClientHandler Handler;
        static readonly HttpClient Client;

        static Program()
        {
            ServicePointManager.DefaultConnectionLimit = ConnectionLimit;
            // 本地自签名证书放行（http 无害，https 必需）
            ServicePointManager.ServerCertificateValidationCallback += (s, c, ch, e) => true;

            Handler = new HttpClientHandler
            {
                CookieContainer = Cookies,
                UseCookies = true,
                AllowAutoRedirect = true,
                MaxConnectionsPerServer = ConnectionLimit
            };
            Client = new HttpClient(Handler)
            {
                BaseAddress = new Uri(BaseUrl),
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        static void Main(string[] args)
        {
            Console.WriteLine("==============================================");
            Console.WriteLine("  NBASystem 压力测试");
            Console.WriteLine("  目标：" + BaseUrl);
            Console.WriteLine("==============================================");

            // 登录：失败则终止（否则压的全是登录页跳转，数据无意义）
            if (!DoLogin(TestUser, TestPwd, false))
            {
                Console.WriteLine("\n登录失败，压测终止。请检查 BaseUrl / 账号密码 / 站点是否已启动。");
                Pause();
                return;
            }
            VerifyLoginState();

            // 预热：首次访问要编译视图、建连接池，不计入统计
            Console.WriteLine("\n[预热] 访问各目标页一次，消除首次编译开销...");
            WarmUp();

            // ① 固定并发持续压测：核心指标
            RunSustained(concurrency: 20, seconds: 10);

            // ② 阶梯加压：找系统临界点
            RunStepUp(new[] { 10, 30, 60, 100, 150 }, secondsPerStep: 6);

            // ③ 混合页面随机压测：模拟真实用户访问分布
            RunMixed(concurrency: 30, seconds: 10);

            // ④ 服务端资源采样
            SampleServerProcess(seconds: 5);

            Console.WriteLine("\n压测完成。");
            Pause();
        }

        // ==================== 登录（沿用 WebForms 回发机制） ====================

        static bool DoLogin(string userName, string password, bool asAdmin = false)
        {
            const string url = "/Login.aspx";
            try
            {
                string html = Client.GetStringAsync(url).Result;

                // WebForms 回发必须原样带回 __VIEWSTATE 等隐藏字段
                var form = new Dictionary<string, string>();
                foreach (Match m in Regex.Matches(html, @"<input[^>]*type=""hidden""[^>]*>", RegexOptions.IgnoreCase))
                {
                    string name = Regex.Match(m.Value, @"name=""([^""]*)""").Groups[1].Value;
                    string val = Regex.Match(m.Value, @"value=""([^""]*)""").Groups[1].Value;
                    if (!string.IsNullOrEmpty(name)) form[name] = val;
                }

                string userField = FindFieldName(html, "txtUserName");
                string pwdField = FindFieldName(html, "txtPassword");
                string roleName = FindFieldName(html, asAdmin ? "rdoAdmin" : "rdoUser");
                string submitName = FindSubmitName(html);

                form[userField] = userName;
                form[pwdField] = password;
                if (!string.IsNullOrEmpty(roleName)) form[roleName] = "on";
                form[submitName] = "登 录";

                var resp = Client.PostAsync(url, new FormUrlEncodedContent(form)).Result;
                bool ok = !resp.RequestMessage.RequestUri.ToString().Contains("Login.aspx");
                Console.WriteLine(ok
                    ? "[登录成功] 已进入 " + resp.RequestMessage.RequestUri
                    : "[登录失败] 仍停留在登录页");
                return ok;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[登录异常] " + ex.GetType().Name + "：" + ex.Message);
                return false;
            }
        }

        static string FindFieldName(string html, string idKeyword)
        {
            foreach (Match m in Regex.Matches(html, @"<input[^>]*>", RegexOptions.IgnoreCase))
            {
                string id = Regex.Match(m.Value, @"id=""([^""]*)""").Groups[1].Value;
                if (id.IndexOf(idKeyword, StringComparison.OrdinalIgnoreCase) >= 0)
                    return Regex.Match(m.Value, @"name=""([^""]*)""").Groups[1].Value;
            }
            Console.WriteLine("[警告] 未找到控件 " + idKeyword + " 的 name");
            return "";
        }

        static string FindSubmitName(string html)
        {
            foreach (Match m in Regex.Matches(html, @"<input[^>]*type=""submit""[^>]*>", RegexOptions.IgnoreCase))
            {
                string name = Regex.Match(m.Value, @"name=""([^""]*)""").Groups[1].Value;
                if (!string.IsNullOrEmpty(name)) return name;
            }
            return "ctl00$MainContent$btnLogin";
        }

        static void VerifyLoginState()
        {
            var resp = Client.GetAsync("/Team/List").Result;
            bool ok = resp.StatusCode == HttpStatusCode.OK;
            Console.WriteLine(ok
                ? "[验证通过] /Team/List 返回 200，压的是真实业务页"
                : "[验证失败] 状态码 " + (int)resp.StatusCode + "，可能未登录");
            if (!ok) Pause();
        }

        static void WarmUp()
        {
            foreach (string page in TargetPages)
            {
                try { Client.GetAsync(page).Wait(); } catch { }
            }
            Console.WriteLine("[预热完成]");
        }

        // ==================== 压测核心 ====================

        /// <summary>
        /// 固定并发持续压测：N 个 worker 循环发请求，持续 seconds 秒。
        /// 输出：总请求数、吞吐量、成功率、平均/最小/最大/P50/P95/P99 延迟。
        /// </summary>
        static void RunSustained(int concurrency, int seconds)
        {
            Console.WriteLine("\n===== ① 固定并发持续压测：并发 " + concurrency + "，持续 " + seconds + " 秒 =====");

            var stats = new StressStats();
            var endAt = DateTime.UtcNow.AddSeconds(seconds);
            var workers = new List<Task>();

            for (int i = 0; i < concurrency; i++)
            {
                workers.Add(Task.Run(async () =>
                {
                    var sw = Stopwatch.StartNew();
                    while (DateTime.UtcNow < endAt)
                    {
                        string page = TargetPages[stats.NextIndex() % TargetPages.Length];
                        await HitOnce(page, stats);
                        sw.Restart();
                    }
                }));
            }

            var overall = Stopwatch.StartNew();
            Task.WhenAll(workers).Wait();
            overall.Stop();

            PrintReport(stats, overall.ElapsedMilliseconds);
        }

        /// <summary>
        /// 阶梯加压：并发数逐级递增，观察每级的吞吐与 P95，找性能拐点。
        /// </summary>
        static void RunStepUp(int[] levels, int secondsPerStep)
        {
            Console.WriteLine("\n===== ② 阶梯加压（找临界点）：每级 " + secondsPerStep + " 秒 =====");
            Console.WriteLine("  并发    请求数   成功   吞吐/秒   P95(ms)  失败");

            foreach (int level in levels)
            {
                var stats = new StressStats();
                var endAt = DateTime.UtcNow.AddSeconds(secondsPerStep);
                var workers = new List<Task>();

                for (int i = 0; i < level; i++)
                {
                    workers.Add(Task.Run(async () =>
                    {
                        while (DateTime.UtcNow < endAt)
                            await HitOnce("/Team/List", stats);
                    }));
                }

                var sw = Stopwatch.StartNew();
                Task.WhenAll(workers).Wait();
                sw.Stop();

                double rps = stats.Total / (sw.Elapsed.TotalSeconds > 0 ? sw.Elapsed.TotalSeconds : 1);
                Console.WriteLine("  {0,4}  {1,8}  {2,5}  {3,8:F0}  {4,8}  {5,5}",
                    level, stats.Total, stats.Success,
                    rps, stats.P95(), stats.Failed);
            }
        }

        /// <summary>
        /// 混合页面随机压测：按目标页随机分布，更接近真实访问模式。
        /// </summary>
        static void RunMixed(int concurrency, int seconds)
        {
            Console.WriteLine("\n===== ③ 混合页面随机压测：并发 " + concurrency + "，持续 " + seconds + " 秒 =====");

            var stats = new StressStats();
            var endAt = DateTime.UtcNow.AddSeconds(seconds);
            var perPage = new Dictionary<string, int>();
            var workers = new List<Task>();

            for (int i = 0; i < concurrency; i++)
            {
                workers.Add(Task.Run(async () =>
                {
                    var rnd = new Random(Thread.CurrentThread.ManagedThreadId + Environment.TickCount);
                    while (DateTime.UtcNow < endAt)
                    {
                        string page = TargetPages[rnd.Next(TargetPages.Length)];
                        await HitOnce(page, stats);
                        lock (perPage) perPage[page] = perPage.ContainsKey(page) ? perPage[page] + 1 : 1;
                    }
                }));
            }

            var sw = Stopwatch.StartNew();
            Task.WhenAll(workers).Wait();
            sw.Stop();

            PrintReport(stats, sw.ElapsedMilliseconds);
            Console.WriteLine("  页面分布：" + string.Join("  ", perPage.Select(kv => kv.Key + "=" + kv.Value)));
        }

        /// <summary>
        /// 单次请求：计时、记录状态码或异常，全部线程安全。
        /// </summary>
        static async Task HitOnce(string page, StressStats stats)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                var resp = await Client.GetAsync(page);
                // 必须释放响应内容，否则连接池被占满，压测失真
                resp.Content.Dispose();
                sw.Stop();
                int code = (int)resp.StatusCode;

                // 302 说明登录态失效，压到登录页了——单独计数，避免误判为成功
                if (code == 302) stats.RecordRedirect(sw.ElapsedMilliseconds);
                else if (code >= 200 && code < 300) stats.RecordSuccess(sw.ElapsedMilliseconds);
                else stats.RecordFailure(sw.ElapsedMilliseconds);
            }
            catch (Exception)
            {
                sw.Stop();
                stats.RecordFailure(sw.ElapsedMilliseconds);
            }
        }

        static void PrintReport(StressStats stats, long elapsedMs)
        {
            double sec = elapsedMs / 1000.0;
            Console.WriteLine("  ─────────────────────────────────────");
            Console.WriteLine("  总请求数   ：" + stats.Total);
            Console.WriteLine("  成功 / 失败：" + stats.Success + " / " + stats.Failed);
            Console.WriteLine("  重定向(302)：" + stats.Redirects + "  ← 若非 0，说明登录态失效，压的是登录页");
            Console.WriteLine("  吞吐量     ：" + (sec > 0 ? stats.Total / sec : 0).ToString("F0") + " 请求/秒");
            Console.WriteLine("  延迟(ms)   ：最小 " + stats.Min() + " / 平均 " + stats.Average().ToString("F0")
                + " / 最大 " + stats.Max());
            Console.WriteLine("  分位延迟   ：P50 " + stats.P50() + " / P95 " + stats.P95() + " / P99 " + stats.P99());
        }

        // ==================== 服务端资源 ====================

        static void SampleServerProcess(int seconds)
        {
            Console.WriteLine("\n===== ④ 服务端资源采样（压测期间）=====");
            Process[] procs = Process.GetProcessesByName("w3wp");
            if (procs.Length == 0) procs = Process.GetProcessesByName("iisexpress");
            if (procs.Length == 0)
            {
                Console.WriteLine("  [提示] 未找到 w3wp / iisexpress 进程，跳过");
                return;
            }

            Process p = procs[0];
            try
            {
                double memBefore = p.WorkingSet64 / 1024.0 / 1024.0;
                TimeSpan cpu1 = p.TotalProcessorTime;

                // 采样期间持续施压，让 CPU 数据有意义
                var stats = new StressStats();
                var endAt = DateTime.UtcNow.AddSeconds(seconds);
                var tasks = new List<Task>();
                for (int i = 0; i < 20; i++)
                {
                    tasks.Add(Task.Run(async () =>
                    {
                        while (DateTime.UtcNow < endAt)
                            await HitOnce("/Team/List", stats);
                    }));
                }
                var sw = Stopwatch.StartNew();
                Task.WhenAll(tasks).Wait();
                sw.Stop();

                double memAfter = p.WorkingSet64 / 1024.0 / 1024.0;
                TimeSpan cpu2 = p.TotalProcessorTime;
                double cpu = (cpu2 - cpu1).TotalMilliseconds / (sw.ElapsedMilliseconds > 0 ? sw.ElapsedMilliseconds : 1) * 100;

                Console.WriteLine("  进程      ：PID " + p.Id + "（" + p.ProcessName + "）");
                Console.WriteLine("  内存      ：" + memBefore.ToString("F1") + " MB → " + memAfter.ToString("F1")
                    + " MB（增量 " + (memAfter - memBefore).ToString("F1") + " MB）");
                Console.WriteLine("  CPU       ：约 " + cpu.ToString("F1") + "%（多核累计，>100% 正常）");
                Console.WriteLine("  采样请求数：" + stats.Total + "，失败 " + stats.Failed);
            }
            catch (Exception ex)
            {
                Console.WriteLine("  [提示] 读取进程信息失败：" + ex.Message);
            }
        }

        static void Pause()
        {
            Console.WriteLine("\n按任意键退出...");
            try { Console.ReadKey(); } catch { }
        }

        // ==================== 线程安全统计器 ====================

        class StressStats
        {
            readonly object _lock = new object();
            readonly List<long> _latencies = new List<long>();
            int _success, _failed, _redirects, _counter;

            public int Total { get { lock (_lock) return _success + _failed + _redirects; } }
            public int Success { get { lock (_lock) return _success; } }
            public int Failed { get { lock (_lock) return _failed; } }
            public int Redirects { get { lock (_lock) return _redirects; } }

            public int NextIndex() { lock (_lock) return _counter++; }

            public void RecordSuccess(long ms) { lock (_lock) { _latencies.Add(ms); _success++; } }
            public void RecordFailure(long ms) { lock (_lock) { _latencies.Add(ms); _failed++; } }
            public void RecordRedirect(long ms) { lock (_lock) { _latencies.Add(ms); _redirects++; } }

            long[] Snapshot()
            {
                lock (_lock) return _latencies.ToArray();
            }

            public long Min() { var a = Snapshot(); return a.Length > 0 ? a.Min() : 0; }
            public long Max() { var a = Snapshot(); return a.Length > 0 ? a.Max() : 0; }
            public double Average() { var a = Snapshot(); return a.Length > 0 ? a.Average() : 0; }
            public long P50() { return Percentile(0.50); }
            public long P95() { return Percentile(0.95); }
            public long P99() { return Percentile(0.99); }

            long Percentile(double p)
            {
                var a = Snapshot();
                if (a.Length == 0) return 0;
                Array.Sort(a);
                int idx = (int)Math.Ceiling(a.Length * p) - 1;
                if (idx < 0) idx = 0;
                if (idx >= a.Length) idx = a.Length - 1;
                return a[idx];
            }
        }
    }
}
