import { Bell, Shield, Palette, Globe, Info, Zap, Moon, Sun, Smartphone, Laptop, CheckCircle, ChevronRight, Settings, Layout, FileText, RefreshCw, Trash2, Sliders } from 'lucide-react';
import { useState } from 'react';
import { useTheme } from '../../contexts/ThemeContext';

export function SoftwareSettings() {
  const [autoClean, setAutoClean] = useState(false);
  const [notifications, setNotifications] = useState(true);
  const [autoStart, setAutoStart] = useState(false);
  const [userExperience, setUserExperience] = useState(true);
  const [betaUpdate, setBetaUpdate] = useState(false);
  const { theme, toggleTheme } = useTheme();

  return (
    <div className="h-full overflow-auto bg-gradient-to-br from-gray-50 via-blue-50/30 to-indigo-50/30 dark:from-gray-900 dark:via-gray-900 dark:to-gray-900">
      <div className="p-8">
        <div className="max-w-7xl mx-auto">
          {/* 页面标题 */}
          <div className="mb-8">
            <h2 className="text-gray-900 dark:text-white mb-2">软件设置</h2>
            <p className="text-gray-600 dark:text-gray-400">管理应用程序的偏好设置与功能选项</p>
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            
            {/* 常规设置卡片 */}
            <div className="bg-white dark:bg-gray-800 rounded-2xl border border-gray-200 dark:border-gray-700 shadow-sm hover:shadow-md transition-shadow duration-300 overflow-hidden">
              <div className="p-6 border-b border-gray-100 dark:border-gray-700 bg-gradient-to-r from-blue-50/50 to-transparent dark:from-blue-900/10">
                <div className="flex items-center gap-3">
                  <div className="w-10 h-10 bg-gradient-to-br from-blue-500 to-blue-600 rounded-xl flex items-center justify-center shadow-lg shadow-blue-500/20 text-white">
                    <Settings className="w-5 h-5" />
                  </div>
                  <div>
                    <h3 className="text-lg font-bold text-gray-900 dark:text-white">常规设置</h3>
                    <p className="text-sm text-gray-500 dark:text-gray-400">系统启动与运行行为</p>
                  </div>
                </div>
              </div>
              
              <div className="p-6 space-y-6">
                <SettingToggle 
                  icon={<Zap className="w-5 h-5 text-orange-500" />}
                  title="开机自启动"
                  description="系统启动时自动运行 CleanTools"
                  checked={autoStart}
                  onChange={setAutoStart}
                  color="orange"
                />
                
                <SettingToggle 
                  icon={<Bell className="w-5 h-5 text-purple-500" />}
                  title="通知提醒"
                  description="在任务栏显示清理完成通知"
                  checked={notifications}
                  onChange={setNotifications}
                  color="purple"
                />

                <SettingToggle 
                  icon={<Shield className="w-5 h-5 text-green-500" />}
                  title="自动清理"
                  description="每隔 7 天自动执行一次快速扫描"
                  checked={autoClean}
                  onChange={setAutoClean}
                  color="green"
                />
              </div>
            </div>

            {/* 个性化设置卡片 */}
            <div className="bg-white dark:bg-gray-800 rounded-2xl border border-gray-200 dark:border-gray-700 shadow-sm hover:shadow-md transition-shadow duration-300 overflow-hidden">
              <div className="p-6 border-b border-gray-100 dark:border-gray-700 bg-gradient-to-r from-purple-50/50 to-transparent dark:from-purple-900/10">
                <div className="flex items-center gap-3">
                  <div className="w-10 h-10 bg-gradient-to-br from-purple-500 to-purple-600 rounded-xl flex items-center justify-center shadow-lg shadow-purple-500/20 text-white">
                    <Palette className="w-5 h-5" />
                  </div>
                  <div>
                    <h3 className="text-lg font-bold text-gray-900 dark:text-white">个性化</h3>
                    <p className="text-sm text-gray-500 dark:text-gray-400">界面外观与语言</p>
                  </div>
                </div>
              </div>
              
              <div className="p-6 space-y-6">
                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-4">
                    <div className="w-10 h-10 rounded-full bg-indigo-50 dark:bg-indigo-900/30 flex items-center justify-center">
                      {theme === 'dark' ? <Moon className="w-5 h-5 text-indigo-500" /> : <Sun className="w-5 h-5 text-indigo-500" />}
                    </div>
                    <div>
                      <h4 className="text-gray-900 dark:text-white font-medium">界面主题</h4>
                      <p className="text-sm text-gray-500 dark:text-gray-400">切换深色/浅色模式</p>
                    </div>
                  </div>
                  <button
                    onClick={toggleTheme}
                    className="flex items-center p-1 bg-gray-100 dark:bg-gray-700 rounded-lg border border-gray-200 dark:border-gray-600"
                  >
                    <div className={`px-3 py-1.5 rounded-md text-sm font-medium transition-all ${theme !== 'dark' ? 'bg-white shadow-sm text-gray-900' : 'text-gray-500'}`}>
                      浅色
                    </div>
                    <div className={`px-3 py-1.5 rounded-md text-sm font-medium transition-all ${theme === 'dark' ? 'bg-gray-600 shadow-sm text-white' : 'text-gray-500'}`}>
                      深色
                    </div>
                  </button>
                </div>

                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-4">
                    <div className="w-10 h-10 rounded-full bg-blue-50 dark:bg-blue-900/30 flex items-center justify-center">
                      <Globe className="w-5 h-5 text-blue-500" />
                    </div>
                    <div>
                      <h4 className="text-gray-900 dark:text-white font-medium">显示语言</h4>
                      <p className="text-sm text-gray-500 dark:text-gray-400">当前语言：简体中文</p>
                    </div>
                  </div>
                  <select className="bg-gray-50 dark:bg-gray-700 border border-gray-200 dark:border-gray-600 text-gray-900 dark:text-white text-sm rounded-lg focus:ring-blue-500 focus:border-blue-500 block p-2.5 outline-none">
                    <option value="zh">简体中文</option>
                    <option value="en">English</option>
                    <option value="jp">日本語</option>
                  </select>
                </div>

                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-4">
                    <div className="w-10 h-10 rounded-full bg-pink-50 dark:bg-pink-900/30 flex items-center justify-center">
                      <Layout className="w-5 h-5 text-pink-500" />
                    </div>
                    <div>
                      <h4 className="text-gray-900 dark:text-white font-medium">启动页面</h4>
                      <p className="text-sm text-gray-500 dark:text-gray-400">自定义启动时显示的页面</p>
                    </div>
                  </div>
                  <select className="bg-gray-50 dark:bg-gray-700 border border-gray-200 dark:border-gray-600 text-gray-900 dark:text-white text-sm rounded-lg focus:ring-blue-500 focus:border-blue-500 block p-2.5 outline-none">
                    <option value="dashboard">仪表盘</option>
                    <option value="scan">快速扫描</option>
                    <option value="plugins">插件管理</option>
                  </select>
                </div>
              </div>
            </div>

            {/* 其他选项 */}
            <div className="bg-white dark:bg-gray-800 rounded-2xl border border-gray-200 dark:border-gray-700 shadow-sm hover:shadow-md transition-shadow duration-300 overflow-hidden lg:col-span-2">
              <div className="p-6 border-b border-gray-100 dark:border-gray-700 bg-gradient-to-r from-gray-50 to-transparent dark:from-gray-700/30">
                <div className="flex items-center gap-3">
                  <div className="w-10 h-10 bg-gradient-to-br from-gray-500 to-gray-600 rounded-xl flex items-center justify-center shadow-lg shadow-gray-500/20 text-white">
                    <Sliders className="w-5 h-5" />
                  </div>
                  <div>
                    <h3 className="text-lg font-bold text-gray-900 dark:text-white">其他选项</h3>
                    <p className="text-sm text-gray-500 dark:text-gray-400">高级功能与维护</p>
                  </div>
                </div>
              </div>
              
              <div className="p-6 grid grid-cols-1 md:grid-cols-2 gap-8">
                {/* 左侧：高级开关 */}
                <div className="space-y-6">
                  <SettingToggle 
                    icon={<FileText className="w-5 h-5 text-indigo-500" />}
                    title="用户体验计划"
                    description="匿名发送使用统计以帮助改进软件"
                    checked={userExperience}
                    onChange={setUserExperience}
                    color="indigo"
                  />
                  <SettingToggle 
                    icon={<RefreshCw className="w-5 h-5 text-orange-500" />}
                    title="接收 Beta 更新"
                    description="提前体验新功能（可能不稳定）"
                    checked={betaUpdate}
                    onChange={setBetaUpdate}
                    color="orange"
                  />
                </div>

                {/* 右侧：操作按钮 */}
                <div className="space-y-4 flex flex-col justify-center">
                  <div className="p-4 bg-gray-50 dark:bg-gray-900/30 rounded-xl border border-gray-100 dark:border-gray-700/50">
                    <h4 className="font-medium text-gray-900 dark:text-white mb-2">维护工具</h4>
                    <div className="space-y-3">
                      <button className="w-full flex items-center justify-between p-3 bg-white dark:bg-gray-800 border border-gray-200 dark:border-gray-700 rounded-lg hover:border-blue-500 dark:hover:border-blue-500 transition-colors group">
                        <span className="text-sm text-gray-700 dark:text-gray-300 group-hover:text-blue-600 dark:group-hover:text-blue-400 transition-colors">导出调试日志</span>
                        <ChevronRight className="w-4 h-4 text-gray-400 group-hover:text-blue-500 transition-colors" />
                      </button>
                      <button className="w-full flex items-center justify-between p-3 bg-white dark:bg-gray-800 border border-gray-200 dark:border-gray-700 rounded-lg hover:border-red-500 dark:hover:border-red-500 transition-colors group">
                        <span className="text-sm text-gray-700 dark:text-gray-300 group-hover:text-red-600 dark:group-hover:text-red-400 transition-colors">重置所有设置</span>
                        <Trash2 className="w-4 h-4 text-gray-400 group-hover:text-red-500 transition-colors" />
                      </button>
                    </div>
                  </div>
                </div>
              </div>
            </div>

          </div>
        </div>
      </div>
    </div>
  );
}

// 辅助组件：设置开关项
function SettingToggle({ icon, title, description, checked, onChange, color = 'blue' }: any) {
  const bgColors: any = {
    blue: 'bg-blue-50 dark:bg-blue-900/30',
    green: 'bg-green-50 dark:bg-green-900/30',
    purple: 'bg-purple-50 dark:bg-purple-900/30',
    orange: 'bg-orange-50 dark:bg-orange-900/30',
  };

  return (
    <div className="flex items-center justify-between group">
      <div className="flex items-center gap-4">
        <div className={`w-10 h-10 rounded-full ${bgColors[color] || bgColors.blue} flex items-center justify-center transition-transform group-hover:scale-110`}>
          {icon}
        </div>
        <div>
          <h4 className="text-gray-900 dark:text-white font-medium">{title}</h4>
          <p className="text-sm text-gray-500 dark:text-gray-400">{description}</p>
        </div>
      </div>
      
      <button
        onClick={() => onChange(!checked)}
        className={`relative w-12 h-6 rounded-full transition-all duration-300 ${
          checked ? 'bg-blue-600' : 'bg-gray-200 dark:bg-gray-600'
        }`}
      >
        <span
          className={`absolute top-1 left-1 w-4 h-4 bg-white rounded-full transition-all duration-300 shadow-sm ${
            checked ? 'translate-x-6' : 'translate-x-0'
          }`}
        />
      </button>
    </div>
  );
}