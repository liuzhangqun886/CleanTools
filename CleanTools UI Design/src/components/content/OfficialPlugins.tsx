import { Settings, Power, Search, CheckCircle, XCircle, TrendingUp, Zap, Package, Shield } from 'lucide-react';
import { useState } from 'react';
import { PluginConfigModal } from '../PluginConfigModal';
import { usePlugins } from '../../contexts/PluginContext';

export function OfficialPlugins() {
  const { plugins, updatePluginEnabled } = usePlugins();
  const [selectedPluginId, setSelectedPluginId] = useState<string | null>(null);
  const [searchTerm, setSearchTerm] = useState('');
  const [filterType, setFilterType] = useState<'all' | 'enabled' | 'disabled'>('all');

  const togglePlugin = (id: string) => {
    const plugin = plugins.find(p => p.id === id);
    if (plugin) {
      updatePluginEnabled(id, !plugin.enabled);
    }
  };

  const enableAll = () => {
    plugins.forEach(plugin => {
      if (!plugin.enabled) {
        updatePluginEnabled(plugin.id, true);
      }
    });
  };

  const disableAll = () => {
    plugins.forEach(plugin => {
      if (plugin.enabled) {
        updatePluginEnabled(plugin.id, false);
      }
    });
  };

  const openConfig = (pluginId: string) => {
    setSelectedPluginId(pluginId);
  };

  const closeConfig = () => {
    setSelectedPluginId(null);
  };

  const selectedPlugin = plugins.find(p => p.id === selectedPluginId);

  // 筛选插件
  const filteredPlugins = plugins.filter(plugin => {
    const matchesSearch = searchTerm === '' || 
      plugin.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
      plugin.description.toLowerCase().includes(searchTerm.toLowerCase());
    
    const matchesFilter = 
      filterType === 'all' ||
      (filterType === 'enabled' && plugin.enabled) ||
      (filterType === 'disabled' && !plugin.enabled);
    
    return matchesSearch && matchesFilter;
  });

  const enabledCount = plugins.filter(p => p.enabled).length;

  const getColorClasses = (index: number) => {
    const colors = [
      { gradient: 'from-blue-500 to-blue-600', bg: 'bg-blue-50', text: 'text-blue-600' },
      { gradient: 'from-purple-500 to-purple-600', bg: 'bg-purple-50', text: 'text-purple-600' },
      { gradient: 'from-green-500 to-green-600', bg: 'bg-green-50', text: 'text-green-600' },
      { gradient: 'from-orange-500 to-orange-600', bg: 'bg-orange-50', text: 'text-orange-600' },
      { gradient: 'from-red-500 to-red-600', bg: 'bg-red-50', text: 'text-red-600' },
      { gradient: 'from-indigo-500 to-indigo-600', bg: 'bg-indigo-50', text: 'text-indigo-600' },
      { gradient: 'from-pink-500 to-pink-600', bg: 'bg-pink-50', text: 'text-pink-600' },
    ];
    return colors[index % colors.length];
  };

  return (
    <div className="h-full overflow-auto bg-gradient-to-br from-gray-50 via-blue-50/30 to-indigo-50/30 dark:from-gray-900 dark:via-gray-900 dark:to-gray-900">
      <div className="p-8">
        <div className="max-w-7xl mx-auto">
          {/* 页面标题 */}
          <div className="mb-8">
            <h2 className="text-gray-900 dark:text-white mb-2">官方插件</h2>
            <p className="text-gray-600 dark:text-gray-400">由 CleanTools 官方提供的清理插件，安全可靠</p>
          </div>

          {/* 统计仪表板 */}
          <div className="grid grid-cols-1 md:grid-cols-3 gap-4 mb-6">
            {/* 总插件数 */}
            <div className="bg-gradient-to-br from-blue-500 to-blue-600 rounded-xl p-4 text-white shadow-lg shadow-blue-500/20 hover:shadow-xl hover:shadow-blue-500/30 transition-all hover:-translate-y-0.5">
              <div className="flex items-center justify-between mb-3">
                <div className="w-10 h-10 bg-white/20 backdrop-blur-sm rounded-lg flex items-center justify-center">
                  <Package className="w-5 h-5" />
                </div>
                <Shield className="w-4 h-4 opacity-80" />
              </div>
              <p className="text-blue-100 text-xs mb-0.5">官方插件</p>
              <p className="text-2xl mb-0.5">{plugins.length}</p>
              <p className="text-blue-100 text-xs opacity-90">专业清理工具</p>
            </div>

            {/* 已启用 */}
            <div className="bg-gradient-to-br from-green-500 to-green-600 rounded-xl p-4 text-white shadow-lg shadow-green-500/20 hover:shadow-xl hover:shadow-green-500/30 transition-all hover:-translate-y-0.5">
              <div className="flex items-center justify-between mb-3">
                <div className="w-10 h-10 bg-white/20 backdrop-blur-sm rounded-lg flex items-center justify-center">
                  <Zap className="w-5 h-5" />
                </div>
                <Power className="w-4 h-4 opacity-80" />
              </div>
              <p className="text-green-100 text-xs mb-0.5">已启用</p>
              <p className="text-2xl mb-0.5">{enabledCount}</p>
              <p className="text-green-100 text-xs opacity-90">正在运行</p>
            </div>

            {/* 配置项总数 */}
            <div className="bg-gradient-to-br from-purple-500 to-purple-600 rounded-xl p-4 text-white shadow-lg shadow-purple-500/20 hover:shadow-xl hover:shadow-purple-500/30 transition-all hover:-translate-y-0.5">
              <div className="flex items-center justify-between mb-3">
                <div className="w-10 h-10 bg-white/20 backdrop-blur-sm rounded-lg flex items-center justify-center">
                  <Settings className="w-5 h-5" />
                </div>
                <TrendingUp className="w-4 h-4 opacity-80" />
              </div>
              <p className="text-purple-100 text-xs mb-0.5">配置项</p>
              <p className="text-2xl mb-0.5">
                {plugins.reduce((sum, p) => sum + p.categories.reduce((catSum, cat) => catSum + cat.options.length, 0), 0)}
              </p>
              <p className="text-purple-100 text-xs opacity-90">可自定义选项</p>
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
                  placeholder="搜索插件名称或描述..."
                  value={searchTerm}
                  onChange={(e) => setSearchTerm(e.target.value)}
                  className="w-full pl-10 pr-4 py-2 border border-gray-200 dark:border-gray-600 dark:bg-gray-700 dark:text-white rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-transparent"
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
                    onClick={() => setFilterType('enabled')}
                    className={`px-3 py-1.5 rounded-lg text-xs transition-all ${
                      filterType === 'enabled' 
                        ? 'bg-white dark:bg-gray-600 text-gray-900 dark:text-white shadow-sm' 
                        : 'text-gray-600 dark:text-gray-400 hover:text-gray-900 dark:hover:text-white'
                    }`}
                  >
                    已启用
                  </button>
                  <button
                    onClick={() => setFilterType('disabled')}
                    className={`px-3 py-1.5 rounded-lg text-xs transition-all ${
                      filterType === 'disabled' 
                        ? 'bg-white dark:bg-gray-600 text-gray-900 dark:text-white shadow-sm' 
                        : 'text-gray-600 dark:text-gray-400 hover:text-gray-900 dark:hover:text-white'
                    }`}
                  >
                    已禁用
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
              </div>
            </div>
          </div>

          {/* 插件卡片网格 */}
          <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4">
            {filteredPlugins.map((plugin, index) => {
              const colors = getColorClasses(index);
              const categoryCount = plugin.categories.length;
              const optionCount = plugin.categories.reduce((sum, cat) => sum + cat.options.length, 0);
              
              return (
                <div
                  key={plugin.id}
                  className="bg-white dark:bg-gray-800 rounded-xl border border-gray-200 dark:border-gray-700 hover:border-gray-300 dark:hover:border-gray-600 transition-all hover:shadow-lg group relative overflow-hidden"
                >
                  {/* 背景装饰 */}
                  <div className={`absolute top-0 right-0 w-32 h-32 bg-gradient-to-br ${colors.gradient} opacity-5 dark:opacity-10 rounded-full -mr-16 -mt-16 group-hover:scale-150 transition-transform duration-500`}></div>
                  
                  <div className="p-4 relative">
                    {/* 头部：图标、信息和开关 */}
                    <div className="flex items-start gap-3 mb-3">
                      <div className={`w-11 h-11 bg-gradient-to-br ${colors.gradient} rounded-xl flex items-center justify-center shadow-md group-hover:scale-110 transition-transform flex-shrink-0`}>
                        <Package className="w-5 h-5 text-white" />
                      </div>
                      <div className="flex-1 min-w-0">
                        <div className="flex items-center gap-1.5 mb-1">
                          <h3 className="text-gray-900 dark:text-white text-sm truncate">{plugin.name}</h3>
                          <div className="w-4 h-4 bg-blue-500 rounded-full flex items-center justify-center flex-shrink-0" title="官方认证">
                            <Shield className="w-2.5 h-2.5 text-white" />
                          </div>
                        </div>
                        <p className="text-gray-600 dark:text-gray-400 text-xs line-clamp-2 leading-relaxed">{plugin.description}</p>
                      </div>
                      {/* 启用/禁用开关 */}
                      <button
                        onClick={() => togglePlugin(plugin.id)}
                        className={`relative w-9 h-5 rounded-full transition-colors flex-shrink-0 ${
                          plugin.enabled ? 'bg-green-500' : 'bg-gray-300 dark:bg-gray-600'
                        }`}
                        title={plugin.enabled ? '点击禁用' : '点击启用'}
                      >
                        <span
                          className={`absolute top-0.5 left-0.5 w-4 h-4 bg-white rounded-full transition-transform shadow-sm ${
                            plugin.enabled ? 'translate-x-4' : 'translate-x-0'
                          }`}
                        />
                      </button>
                    </div>

                    {/* 统计信息 */}
                    <div className="flex items-center gap-3 text-xs text-gray-500 dark:text-gray-400 mb-3">
                      <span className="flex items-center gap-1">
                        <Settings className="w-3 h-3" />
                        {categoryCount} 分类
                      </span>
                      <span className="flex items-center gap-1">
                        <CheckCircle className="w-3 h-3" />
                        {optionCount} 配置项
                      </span>
                      <span className={`ml-auto px-2 py-0.5 ${plugin.enabled ? 'bg-green-100 dark:bg-green-900/30 text-green-700 dark:text-green-400' : 'bg-gray-100 dark:bg-gray-700 text-gray-600 dark:text-gray-400'} rounded text-xs`}>
                        {plugin.enabled ? '运行中' : '已禁用'}
                      </span>
                    </div>

                    {/* 操作按钮 */}
                    <button
                      onClick={() => openConfig(plugin.id)}
                      className={`w-full px-3 py-2 bg-gradient-to-r ${colors.gradient} text-white rounded-lg hover:shadow-md transition-all text-xs flex items-center justify-center gap-1.5`}
                    >
                      <Settings className="w-3.5 h-3.5" />
                      配置插件
                    </button>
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

      {/* 配置模态框 */}
      {selectedPlugin && (
        <PluginConfigModal
          plugin={selectedPlugin}
          onClose={closeConfig}
        />
      )}
    </div>
  );
}