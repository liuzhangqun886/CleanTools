using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace CleanTools.UI.Services
{
    /// <summary>
    /// UI 状态管理器 - 负责保存和恢复窗口状态、侧边栏状态等 UI 配置
    /// </summary>
    public class UIStateManager : IUIStateManager
    {
        private static readonly Lazy<UIStateManager> _instance = new(() => new UIStateManager());
        private readonly string _configDirectory;
        private readonly string _windowStateFile;
        private readonly string _sidebarStateFile;

        /// <summary>
        /// 获取 UIStateManager 单例实例
        /// </summary>
        public static UIStateManager Instance => _instance.Value;

        private UIStateManager()
        {
            // 配置文件保存在用户的 AppData/Local/CleanTools 目录
            _configDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CleanTools");
            
            _windowStateFile = Path.Combine(_configDirectory, "window-state.json");
            _sidebarStateFile = Path.Combine(_configDirectory, "sidebar-state.json");

            // 确保配置目录存在
            EnsureConfigDirectoryExists();
        }

        /// <summary>
        /// 加载窗口状态
        /// </summary>
        public WindowState LoadWindowState()
        {
            try
            {
                if (File.Exists(_windowStateFile))
                {
                    var json = File.ReadAllText(_windowStateFile);
                    var state = JsonSerializer.Deserialize<WindowState>(json);
                    
                    if (state != null && IsValidWindowState(state))
                    {
                        Debug.WriteLine($"[UIStateManager] 成功加载窗口状态: {state.Width}x{state.Height}");
                        return state;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[UIStateManager] 加载窗口状态失败: {ex.Message}");
            }

            // 返回默认窗口状态
            return GetDefaultWindowState();
        }

        /// <summary>
        /// 保存窗口状态
        /// </summary>
        public void SaveWindowState(WindowState state)
        {
            try
            {
                if (state == null || !IsValidWindowState(state))
                {
                    Debug.WriteLine("[UIStateManager] 窗口状态无效，跳过保存");
                    return;
                }

                var json = JsonSerializer.Serialize(state, new JsonSerializerOptions 
                { 
                    WriteIndented = true 
                });
                
                File.WriteAllText(_windowStateFile, json);
                Debug.WriteLine($"[UIStateManager] 成功保存窗口状态: {state.Width}x{state.Height}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[UIStateManager] 保存窗口状态失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 加载侧边栏状态
        /// </summary>
        public SidebarState LoadSidebarState()
        {
            try
            {
                if (File.Exists(_sidebarStateFile))
                {
                    var json = File.ReadAllText(_sidebarStateFile);
                    var state = JsonSerializer.Deserialize<SidebarState>(json);
                    
                    if (state != null && IsValidSidebarState(state))
                    {
                        Debug.WriteLine($"[UIStateManager] 成功加载侧边栏状态: Width={state.Width}, Collapsed={state.IsCollapsed}");
                        return state;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[UIStateManager] 加载侧边栏状态失败: {ex.Message}");
            }

            // 返回默认侧边栏状态
            return GetDefaultSidebarState();
        }

        /// <summary>
        /// 保存侧边栏状态
        /// </summary>
        public void SaveSidebarState(SidebarState state)
        {
            try
            {
                if (state == null || !IsValidSidebarState(state))
                {
                    Debug.WriteLine("[UIStateManager] 侧边栏状态无效，跳过保存");
                    return;
                }

                var json = JsonSerializer.Serialize(state, new JsonSerializerOptions 
                { 
                    WriteIndented = true 
                });
                
                File.WriteAllText(_sidebarStateFile, json);
                Debug.WriteLine($"[UIStateManager] 成功保存侧边栏状态: Width={state.Width}, Collapsed={state.IsCollapsed}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[UIStateManager] 保存侧边栏状态失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 确保配置目录存在
        /// </summary>
        private void EnsureConfigDirectoryExists()
        {
            try
            {
                if (!Directory.Exists(_configDirectory))
                {
                    Directory.CreateDirectory(_configDirectory);
                    Debug.WriteLine($"[UIStateManager] 创建配置目录: {_configDirectory}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[UIStateManager] 创建配置目录失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 验证窗口状态是否有效
        /// </summary>
        private bool IsValidWindowState(WindowState state)
        {
            // 检查窗口尺寸是否在合理范围内
            const int MinWidth = 800;
            const int MinHeight = 600;
            const int MaxWidth = 4096;
            const int MaxHeight = 2160;

            return state.Width >= MinWidth && state.Width <= MaxWidth &&
                   state.Height >= MinHeight && state.Height <= MaxHeight &&
                   state.Left >= -MaxWidth && state.Left <= MaxWidth &&
                   state.Top >= -MaxHeight && state.Top <= MaxHeight;
        }

        /// <summary>
        /// 验证侧边栏状态是否有效
        /// </summary>
        private bool IsValidSidebarState(SidebarState state)
        {
            // 检查侧边栏宽度是否在合理范围内
            const double MinWidth = 60;
            const double MaxWidth = 400;

            return state.Width >= MinWidth && state.Width <= MaxWidth;
        }

        /// <summary>
        /// 获取默认窗口状态
        /// </summary>
        private WindowState GetDefaultWindowState()
        {
            return new WindowState
            {
                Width = 1280,
                Height = 800,
                Left = 100,
                Top = 100,
                IsMaximized = false
            };
        }

        /// <summary>
        /// 获取默认侧边栏状态
        /// </summary>
        private SidebarState GetDefaultSidebarState()
        {
            return new SidebarState
            {
                IsCollapsed = false,
                Width = 200
            };
        }
    }

    /// <summary>
    /// UI 状态管理器接口
    /// </summary>
    public interface IUIStateManager
    {
        WindowState LoadWindowState();
        void SaveWindowState(WindowState state);
        SidebarState LoadSidebarState();
        void SaveSidebarState(SidebarState state);
    }

    /// <summary>
    /// 窗口状态数据类
    /// </summary>
    public class WindowState
    {
        public double Left { get; set; }
        public double Top { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public bool IsMaximized { get; set; }
    }

    /// <summary>
    /// 侧边栏状态数据类
    /// </summary>
    public class SidebarState
    {
        public bool IsCollapsed { get; set; }
        public double Width { get; set; }
    }
}
