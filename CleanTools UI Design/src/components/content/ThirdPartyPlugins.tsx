import { Package, Star, Download, Settings, Power, Trash2, Globe, FolderOpen, Plus, Search, TrendingUp, CheckCircle, XCircle, Shield, Zap, Users, RefreshCw } from 'lucide-react';
import { useState } from 'react';
import { ThirdPartyConfigModal } from '../ThirdPartyConfigModal';

interface ThirdPartyPlugin {
  id: string;
  name: string;
  author: string;
  rating: number;
  downloads: string;
  description: string;
  version: string;
  color: string;
  installed: boolean;
  enabled: boolean;
  verified: boolean;
  size: string;
}

export function ThirdPartyPlugins() {
  const [showInstallModal, setShowInstallModal] = useState(false);
  const [selectedPluginId, setSelectedPluginId] = useState<string | null>(null);
  const [installType, setInstallType] = useState<'online' | 'local'>('online');
  const [onlineUrl, setOnlineUrl] = useState('');
  const [searchTerm, setSearchTerm] = useState('');
  const [filterType, setFilterType] = useState<'all' | 'installed' | 'available'>('all');

  const [plugins, setPlugins] = useState<ThirdPartyPlugin[]>([
    { 
      id: 'qq-clean-plus', 
      name: 'QQ清理增强版', 
      author: 'CleanTech Studio', 
      rating: 4.8, 
      downloads: '15.2K', 
      description: '深度清理QQ缓存、聊天记录图片、临时文件，支持多账号批量清理',
      version: 'v3.2.1',
      color: 'blue',
      installed: true,
      enabled: true,
      verified: true,
      size: '1.8 MB'
    },
    { 
      id: 'wps-clean-plus', 
      name: 'WPS增强版', 
      author: 'OfficeClean Team', 
      rating: 4.6, 
      downloads: '12.8K', 
      description: '清理WPS Office备份文件、临时文档、崩溃日志，优化WPS运行速度',
      version: 'v2.5.0',
      color: 'red',
      installed: true,
      enabled: false,
      verified: true,
      size: '1.5 MB'
    },
    { 
      id: 'super-file-organizer', 
      name: '超级文件整理工具', 
      author: 'FileTools Pro', 
      rating: 4.9, 
      downloads: '28.6K', 
      description: '智能文件分类整理，支持自定义规则，批量重命名，重复文件查找',
      version: 'v4.1.2',
      color: 'purple',
      installed: false,
      enabled: false,
      verified: true,
      size: '2.3 MB'
    },
    { 
      id: 'tianyi-cloud-clean', 
      name: '天翼云盘专清', 
      author: 'CloudClean Dev', 
      rating: 4.4, 
      downloads: '8.9K', 
      description: '专门清理天翼云盘本地缓存、同步临时文件、上传失败残留',
      version: 'v1.8.3',
      color: 'orange',
      installed: false,
      enabled: false,
      verified: false,
      size: '1.2 MB'
    },
    { 
      id: 'baidu-cloud-clean', 
      name: '百度网盘专清', 
      author: 'CloudClean Dev', 
      rating: 4.7, 
      downloads: '22.3K', 
      description: '清理百度网盘下载缓存、上传临时文件、缩略图缓存，释放大量空间',
      version: 'v2.3.5',
      color: 'blue',
      installed: true,
      enabled: true,
      verified: true,
      size: '1.6 MB'
    },
    { 
      id: 'todesk-clean', 
      name: 'ToDesk专清', 
      author: 'RemoteTools', 
      rating: 4.3, 
      downloads: '6.5K', 
      description: '清理ToDesk远程桌面日志、连接记录、缓存文件',
      version: 'v1.2.0',
      color: 'green',
      installed: false,
      enabled: false,
      verified: false,
      size: '0.9 MB'
    },
    { 
      id: 'cursor-clean', 
      name: 'Cursor专清', 
      author: 'DevTools Community', 
      rating: 4.5, 
      downloads: '11.2K', 
      description: '清理Cursor AI编辑器缓存、索引文件、日志记录，优化IDE性能',
      version: 'v1.5.1',
      color: 'indigo',
      installed: true,
      enabled: false,
      verified: true,
      size: '1.4 MB'
    },
    { 
      id: 'figma-clean', 
      name: 'Figma专清', 
      author: 'DesignTools', 
      rating: 4.6, 
      downloads: '9.8K', 
      description: '清理Figma本地缓存、字体缓存、项目临时文件，提升设计工具速度',
      version: 'v1.3.2',
      color: 'purple',
      installed: false,
      enabled: false,
      verified: true,
      size: '1.1 MB'
    },
  ]);

  const togglePlugin = (id: string) => {
    setPlugins(plugins.map(p => 
      p.id === id ? { ...p, enabled: !p.enabled } : p
    ));
  };

  const installPlugin = (id: string) => {
    setPlugins(plugins.map(p => 
      p.id === id ? { ...p, installed: true } : p
    ));
  };

  const uninstallPlugin = (id: string) => {
    setPlugins(plugins.map(p => 
      p.id === id ? { ...p, installed: false, enabled: false } : p
    ));
  };

  const enableAll = () => {
    setPlugins(plugins.map(p => 
      p.installed ? { ...p, enabled: true } : p
    ));
  };

  const disableAll = () => {
    setPlugins(plugins.map(p => ({ ...p, enabled: false })));
  };

  const handleOnlineInstall = () => {
    if (onlineUrl.trim()) {
      console.log('Installing from URL:', onlineUrl);
      setShowInstallModal(false);
      setOnlineUrl('');
    }
  };

  const handleLocalInstall = () => {
    console.log('Opening file browser for local install');
    setShowInstallModal(false);
  };

  const selectedPlugin = plugins.find(p => p.id === selectedPluginId);

  const getColorClasses = (color: string) => {
    const colors: Record<string, { bg: string; text: string; border: string; gradient: string }> = {
      blue: { bg: 'bg-blue-50', text: 'text-blue-600', border: 'border-blue-200', gradient: 'from-blue-500 to-blue-600' },
      purple: { bg: 'bg-purple-50', text: 'text-purple-600', border: 'border-purple-200', gradient: 'from-purple-500 to-purple-600' },
      green: { bg: 'bg-green-50', text: 'text-green-600', border: 'border-green-200', gradient: 'from-green-500 to-green-600' },
      orange: { bg: 'bg-orange-50', text: 'text-orange-600', border: 'border-orange-200', gradient: 'from-orange-500 to-orange-600' },
      red: { bg: 'bg-red-50', text: 'text-red-600', border: 'border-red-200', gradient: 'from-red-500 to-red-600' },
      indigo: { bg: 'bg-indigo-50', text: 'text-indigo-600', border: 'border-indigo-200', gradient: 'from-indigo-500 to-indigo-600' },
    };
    return colors[color] || colors.blue;
  };

  // 筛选插件
  const filteredPlugins = plugins.filter(plugin => {
    const matchesSearch = searchTerm === '' || 
      plugin.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
      plugin.description.toLowerCase().includes(searchTerm.toLowerCase()) ||
      plugin.author.toLowerCase().includes(searchTerm.toLowerCase());
    
    const matchesFilter = 
      filterType === 'all' ||
      (filterType === 'installed' && plugin.installed) ||
      (filterType === 'available' && !plugin.installed);
    
    return matchesSearch && matchesFilter;
  });

  const installedCount = plugins.filter(p => p.installed).length;
  const enabledCount = plugins.filter(p => p.enabled).length;
  const verifiedCount = plugins.filter(p => p.verified).length;

  return (
    <div className="h-full overflow-auto bg-gradient-to-br from-gray-50 via-purple-50/30 to-pink-50/30 dark:from-gray-900 dark:via-gray-900 dark:to-gray-900">
      <div className="p-8">
        <div className="max-w-7xl mx-auto">
          {/* 页面标题 */}
          <div className="mb-8">
            <h2 className="text-gray-900 dark:text-white mb-2">三方插件</h2>
            <p className="text-gray-600 dark:text-gray-400">社区开发者提供的扩展插件，丰富系统清理功能</p>
          </div>

          {/* 统计仪表板 */}
          <div className="grid grid-cols-1 md:grid-cols-4 gap-4 mb-6">
            {/* 已安装 */}
            <div className="bg-gradient-to-br from-blue-500 to-blue-600 rounded-xl p-4 text-white shadow-lg shadow-blue-500/20 hover:shadow-xl hover:shadow-blue-500/30 transition-all hover:-translate-y-0.5">
              <div className="flex items-center justify-between mb-3">
                <div className="w-10 h-10 bg-white/20 backdrop-blur-sm rounded-lg flex items-center justify-center">
                  <Package className="w-5 h-5" />
                </div>
                <Download className="w-4 h-4 opacity-80" />
              </div>
              <p className="text-blue-100 text-xs mb-0.5">已安装</p>
              <p className="text-2xl mb-0.5">{installedCount}</p>
              <p className="text-blue-100 text-xs opacity-90">个插件</p>
            </div>

            {/* 运行中 */}
            <div className="bg-gradient-to-br from-green-500 to-green-600 rounded-xl p-4 text-white shadow-lg shadow-green-500/20 hover:shadow-xl hover:shadow-green-500/30 transition-all hover:-translate-y-0.5">
              <div className="flex items-center justify-between mb-3">
                <div className="w-10 h-10 bg-white/20 backdrop-blur-sm rounded-lg flex items-center justify-center">
                  <Zap className="w-5 h-5" />
                </div>
                <Power className="w-4 h-4 opacity-80" />
              </div>
              <p className="text-green-100 text-xs mb-0.5">运行中</p>
              <p className="text-2xl mb-0.5">{enabledCount}</p>
              <p className="text-green-100 text-xs opacity-90">个插件</p>
            </div>

            {/* 可用插件 */}
            <div className="bg-gradient-to-br from-purple-500 to-purple-600 rounded-xl p-4 text-white shadow-lg shadow-purple-500/20 hover:shadow-xl hover:shadow-purple-500/30 transition-all hover:-translate-y-0.5">
              <div className="flex items-center justify-between mb-3">
                <div className="w-10 h-10 bg-white/20 backdrop-blur-sm rounded-lg flex items-center justify-center">
                  <Globe className="w-5 h-5" />
                </div>
                <TrendingUp className="w-4 h-4 opacity-80" />
              </div>
              <p className="text-purple-100 text-xs mb-0.5">可用插件</p>
              <p className="text-2xl mb-0.5">{plugins.length}</p>
              <p className="text-purple-100 text-xs opacity-90">插件市场</p>
            </div>

            {/* 认证插件 */}
            <div className="bg-gradient-to-br from-orange-500 to-orange-600 rounded-xl p-4 text-white shadow-lg shadow-orange-500/20 hover:shadow-xl hover:shadow-orange-500/30 transition-all hover:-translate-y-0.5">
              <div className="flex items-center justify-between mb-3">
                <div className="w-10 h-10 bg-white/20 backdrop-blur-sm rounded-lg flex items-center justify-center">
                  <Shield className="w-5 h-5" />
                </div>
                <CheckCircle className="w-4 h-4 opacity-80" />
              </div>
              <p className="text-orange-100 text-xs mb-0.5">认证插件</p>
              <p className="text-2xl mb-0.5">{verifiedCount}</p>
              <p className="text-orange-100 text-xs opacity-90">官方认证</p>
            </div>
          </div>

          {/* 工具栏 */}
          <div className="bg-white dark:bg-gray-800 rounded-2xl border border-gray-200 dark:border-gray-700 shadow-sm p-4 mb-6">
            <div className="flex flex-col md:flex-row gap-4 items-center justify-between">
              {/* 搜索框 */}
              <div className="relative flex-1 w-full md:w-auto">
                <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400 dark:text-gray-500" />
                <input
                  type="text"
                  placeholder="搜索插件名称、作者或描述..."
                  value={searchTerm}
                  onChange={(e) => setSearchTerm(e.target.value)}
                  className="w-full pl-10 pr-4 py-2 border border-gray-200 dark:border-gray-600 dark:bg-gray-700 dark:text-white rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-purple-500 focus:border-transparent"
                />
              </div>

              {/* 筛选和操作按钮 */}
              <div className="flex gap-3 w-full md:w-auto">
                {/* 筛选 */}
                <div className="flex gap-1 bg-gray-100 dark:bg-gray-700 rounded-xl p-1">
                  <button
                    onClick={() => setFilterType('all')}
                    className={`px-3 py-1.5 rounded-lg text-xs transition-all ${
                      filterType === 'all' 
                        ? 'bg-white dark:bg-gray-600 text-gray-900 dark:text-white shadow-sm' 
                        : 'text-gray-600 dark:text-gray-400 hover:text-gray-900 dark:hover:text-white'
                    }`}
                  >
                    全部
                  </button>
                  <button
                    onClick={() => setFilterType('installed')}
                    className={`px-3 py-1.5 rounded-lg text-xs transition-all ${
                      filterType === 'installed' 
                        ? 'bg-white dark:bg-gray-600 text-gray-900 dark:text-white shadow-sm' 
                        : 'text-gray-600 dark:text-gray-400 hover:text-gray-900 dark:hover:text-white'
                    }`}
                  >
                    已安装
                  </button>
                  <button
                    onClick={() => setFilterType('available')}
                    className={`px-3 py-1.5 rounded-lg text-xs transition-all ${
                      filterType === 'available' 
                        ? 'bg-white dark:bg-gray-600 text-gray-900 dark:text-white shadow-sm' 
                        : 'text-gray-600 dark:text-gray-400 hover:text-gray-900 dark:hover:text-white'
                    }`}
                  >
                    可安装
                  </button>
                </div>

                {/* 批量操作 */}
                <button
                  onClick={enableAll}
                  className="px-4 py-2 bg-green-50 dark:bg-green-900/20 text-green-600 dark:text-green-400 rounded-xl hover:bg-green-100 dark:hover:bg-green-900/30 transition-all text-sm flex items-center gap-2"
                >
                  <CheckCircle className="w-4 h-4" />
                  启用全部
                </button>
                <button
                  onClick={disableAll}
                  className="px-4 py-2 bg-gray-100 dark:bg-gray-700 text-gray-600 dark:text-gray-400 rounded-xl hover:bg-gray-200 dark:hover:bg-gray-600 transition-all text-sm flex items-center gap-2"
                >
                  <XCircle className="w-4 h-4" />
                  禁用全部
                </button>
                <button
                  onClick={() => setShowInstallModal(true)}
                  className="px-4 py-2 bg-gradient-to-r from-purple-500 to-purple-600 text-white rounded-xl hover:shadow-lg transition-all text-sm flex items-center gap-2"
                >
                  <Plus className="w-4 h-4" />
                  安装插件
                </button>
              </div>
            </div>
          </div>

          {/* 插件列表 */}
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
            {filteredPlugins.map((plugin) => {
              const colors = getColorClasses(plugin.color);
              
              return (
                <div
                  key={plugin.id}
                  className="bg-white dark:bg-gray-800 rounded-2xl border border-gray-200 dark:border-gray-700 hover:border-gray-300 dark:hover:border-gray-600 transition-all hover:shadow-xl group relative overflow-hidden"
                >
                  {/* 背景装饰 */}
                  <div className={`absolute top-0 right-0 w-40 h-40 bg-gradient-to-br ${colors.gradient} opacity-5 dark:opacity-10 rounded-full -mr-20 -mt-20 group-hover:scale-150 transition-transform duration-500`}></div>
                  
                  <div className="p-6 relative">
                    {/* 头部：图标和状态 */}
                    <div className="flex items-start justify-between mb-4">
                      <div className="flex items-start gap-4">
                        <div className={`w-14 h-14 bg-gradient-to-br ${colors.gradient} rounded-2xl flex items-center justify-center shadow-lg group-hover:scale-110 transition-transform`}>
                          <Package className="w-7 h-7 text-white" />
                        </div>
                        <div className="flex-1">
                          <div className="flex items-center gap-2 mb-1">
                            <h3 className="text-gray-900 dark:text-white">{plugin.name}</h3>
                            {plugin.verified && (
                              <div className="w-5 h-5 bg-blue-500 rounded-full flex items-center justify-center" title="官方认证">
                                <Shield className="w-3 h-3 text-white" />
                              </div>
                            )}
                          </div>
                          <p className="text-gray-500 dark:text-gray-400 text-xs mb-2">作者：{plugin.author} · {plugin.version}</p>
                          <div className="flex items-center gap-3 text-xs text-gray-500 dark:text-gray-400">
                            <span className="flex items-center gap-1">
                              <Star className="w-3 h-3 text-yellow-500 fill-yellow-500" />
                              {plugin.rating}
                            </span>
                            <span className="flex items-center gap-1">
                              <Download className="w-3 h-3" />
                              {plugin.downloads}
                            </span>
                            <span className="flex items-center gap-1">
                              <Package className="w-3 h-3" />
                              {plugin.size}
                            </span>
                          </div>
                        </div>
                      </div>

                      {/* 启用/禁用开关 */}
                      {plugin.installed && (
                        <button
                          onClick={() => togglePlugin(plugin.id)}
                          className={`relative w-11 h-6 rounded-full transition-colors ${
                            plugin.enabled ? 'bg-green-500' : 'bg-gray-300 dark:bg-gray-600'
                          }`}
                          title={plugin.enabled ? '点击禁用' : '点击启用'}
                        >
                          <span
                            className={`absolute top-1 left-1 w-4 h-4 bg-white rounded-full transition-transform shadow-md ${
                              plugin.enabled ? 'translate-x-5' : 'translate-x-0'
                            }`}
                          />
                        </button>
                      )}
                    </div>

                    {/* 描述 */}
                    <p className="text-gray-600 dark:text-gray-400 text-sm mb-4 line-clamp-2 leading-relaxed">{plugin.description}</p>

                    {/* 状态标签 */}
                    <div className="flex items-center gap-2 mb-4">
                      {plugin.installed ? (
                        <>
                          <span className="px-2.5 py-1 bg-green-100 dark:bg-green-900/30 text-green-700 dark:text-green-400 rounded-lg text-xs flex items-center gap-1 border border-green-200 dark:border-green-800">
                            <CheckCircle className="w-3 h-3" />
                            已安装
                          </span>
                          {plugin.enabled && (
                            <span className="px-2.5 py-1 bg-blue-100 dark:bg-blue-900/30 text-blue-700 dark:text-blue-400 rounded-lg text-xs flex items-center gap-1 border border-blue-200 dark:border-blue-800">
                              <Power className="w-3 h-3" />
                              运行中
                            </span>
                          )}
                        </>
                      ) : (
                        <span className="px-2.5 py-1 bg-gray-100 dark:bg-gray-700 text-gray-600 dark:text-gray-400 rounded-lg text-xs border border-gray-200 dark:border-gray-600">
                          未安装
                        </span>
                      )}
                    </div>

                    {/* 操作按钮 */}
                    <div className="flex gap-2 pt-4 border-t border-gray-100 dark:border-gray-700">
                      {plugin.installed ? (
                        <>
                          <button
                            onClick={() => setSelectedPluginId(plugin.id)}
                            className={`flex-1 px-4 py-2 bg-gradient-to-r ${colors.gradient} text-white rounded-xl hover:shadow-lg transition-all text-sm flex items-center justify-center gap-2`}
                          >
                            <Settings className="w-4 h-4" />
                            配置
                          </button>
                          <button
                            onClick={() => uninstallPlugin(plugin.id)}
                            className="px-4 py-2 bg-red-50 dark:bg-red-900/20 text-red-600 dark:text-red-400 rounded-xl hover:bg-red-100 dark:hover:bg-red-900/30 transition-all text-sm flex items-center gap-2"
                          >
                            <Trash2 className="w-4 h-4" />
                            卸载
                          </button>
                        </>
                      ) : (
                        <button
                          onClick={() => installPlugin(plugin.id)}
                          className={`flex-1 px-4 py-2 bg-gradient-to-r ${colors.gradient} text-white rounded-xl hover:shadow-lg transition-all text-sm flex items-center justify-center gap-2`}
                        >
                          <Download className="w-4 h-4" />
                          安装插件
                        </button>
                      )}
                    </div>
                  </div>
                </div>
              );
            })}
          </div>

          {/* 空状态 */}
          {filteredPlugins.length === 0 && (
            <div className="bg-white dark:bg-gray-800 rounded-2xl border border-dashed border-gray-300 dark:border-gray-600 p-12 text-center">
              <div className="w-16 h-16 bg-gray-100 dark:bg-gray-700 rounded-2xl flex items-center justify-center mx-auto mb-4">
                <Search className="w-8 h-8 text-gray-400 dark:text-gray-500" />
              </div>
              <h4 className="text-gray-900 dark:text-white mb-2">未找到匹配的插件</h4>
              <p className="text-gray-500 dark:text-gray-400 text-sm">尝试调整搜索关键词或筛选条件</p>
            </div>
          )}
        </div>
      </div>

      {/* 安装插件模态框 */}
      {showInstallModal && (
        <div className="fixed inset-0 bg-black/50 backdrop-blur-sm flex items-center justify-center z-50 p-4">
          <div className="bg-white rounded-2xl shadow-2xl max-w-2xl w-full max-h-[80vh] overflow-auto">
            <div className="sticky top-0 bg-white border-b border-gray-200 p-6 rounded-t-2xl">
              <h3 className="text-gray-900 mb-2">安装插件</h3>
              <p className="text-gray-600 text-sm">选择安装方式并安装新插件</p>
            </div>

            <div className="p-6">
              {/* 安装方式选择 */}
              <div className="grid grid-cols-2 gap-4 mb-6">
                <button
                  onClick={() => setInstallType('online')}
                  className={`p-6 rounded-xl border-2 transition-all ${
                    installType === 'online'
                      ? 'border-purple-500 bg-purple-50'
                      : 'border-gray-200 hover:border-gray-300'
                  }`}
                >
                  <div className={`w-12 h-12 mx-auto mb-3 rounded-xl flex items-center justify-center ${
                    installType === 'online' ? 'bg-purple-500' : 'bg-gray-100'
                  }`}>
                    <Globe className={`w-6 h-6 ${installType === 'online' ? 'text-white' : 'text-gray-600'}`} />
                  </div>
                  <h4 className={`mb-1 ${installType === 'online' ? 'text-purple-900' : 'text-gray-900'}`}>
                    在线安装
                  </h4>
                  <p className="text-gray-500 text-sm">从URL链接安装插件</p>
                </button>

                <button
                  onClick={() => setInstallType('local')}
                  className={`p-6 rounded-xl border-2 transition-all ${
                    installType === 'local'
                      ? 'border-purple-500 bg-purple-50'
                      : 'border-gray-200 hover:border-gray-300'
                  }`}
                >
                  <div className={`w-12 h-12 mx-auto mb-3 rounded-xl flex items-center justify-center ${
                    installType === 'local' ? 'bg-purple-500' : 'bg-gray-100'
                  }`}>
                    <FolderOpen className={`w-6 h-6 ${installType === 'local' ? 'text-white' : 'text-gray-600'}`} />
                  </div>
                  <h4 className={`mb-1 ${installType === 'local' ? 'text-purple-900' : 'text-gray-900'}`}>
                    本地安装
                  </h4>
                  <p className="text-gray-500 text-sm">从本地文件安装插件</p>
                </button>
              </div>

              {/* 在线安装表单 */}
              {installType === 'online' && (
                <div className="bg-gradient-to-br from-purple-50 to-white rounded-xl border-2 border-purple-200 p-6 mb-6">
                  <label className="block mb-3">
                    <span className="text-gray-900 mb-2 block">插件下载链接</span>
                    <input
                      type="text"
                      value={onlineUrl}
                      onChange={(e) => setOnlineUrl(e.target.value)}
                      placeholder="https://example.com/plugin.zip"
                      className="w-full px-4 py-3 border border-gray-300 rounded-xl focus:outline-none focus:ring-2 focus:ring-purple-500 focus:border-transparent"
                    />
                  </label>
                  <p className="text-gray-500 text-sm">
                    请输入有效的插件下载链接，支持 .zip 格式
                  </p>
                </div>
              )}

              {/* 本地安装说明 */}
              {installType === 'local' && (
                <div className="bg-gradient-to-br from-purple-50 to-white rounded-xl border-2 border-purple-200 p-6 mb-6">
                  <div className="flex items-start gap-3 mb-4">
                    <div className="w-10 h-10 bg-purple-500 rounded-lg flex items-center justify-center flex-shrink-0">
                      <FolderOpen className="w-5 h-5 text-white" />
                    </div>
                    <div>
                      <h4 className="text-gray-900 mb-2">选择本地插件文件</h4>
                      <p className="text-gray-600 text-sm">
                        点击下方按钮选择本地的插件文件（.zip 格式），系统将自动解压并安装。
                      </p>
                    </div>
                  </div>
                  <div className="bg-yellow-50 border border-yellow-200 rounded-lg p-3">
                    <p className="text-yellow-800 text-sm">
                      ⚠️ 请确保插件来源可信，避免安装恶意插件
                    </p>
                  </div>
                </div>
              )}

              {/* 底部按钮 */}
              <div className="flex gap-3">
                <button
                  onClick={() => setShowInstallModal(false)}
                  className="flex-1 px-6 py-3 border border-gray-300 text-gray-700 rounded-xl hover:bg-gray-50 transition-all"
                >
                  取消
                </button>
                {installType === 'online' ? (
                  <button
                    onClick={handleOnlineInstall}
                    disabled={!onlineUrl.trim()}
                    className="flex-1 px-6 py-3 bg-gradient-to-r from-purple-500 to-purple-600 text-white rounded-xl hover:shadow-lg transition-all disabled:opacity-50 disabled:cursor-not-allowed flex items-center justify-center gap-2"
                  >
                    <Download className="w-5 h-5" />
                    开始安装
                  </button>
                ) : (
                  <button
                    onClick={handleLocalInstall}
                    className="flex-1 px-6 py-3 bg-gradient-to-r from-purple-500 to-purple-600 text-white rounded-xl hover:shadow-lg transition-all flex items-center justify-center gap-2"
                  >
                    <FolderOpen className="w-5 h-5" />
                    浏览文件
                  </button>
                )}
              </div>
            </div>
          </div>
        </div>
      )}

      {/* 配置模态框 */}
      {selectedPlugin && (
        <ThirdPartyConfigModal
          plugin={selectedPlugin}
          onClose={() => setSelectedPluginId(null)}
        />
      )}
    </div>
  );
}