import { Database, FileType, Tag, FileText, FolderTree, Shield, Settings, ChevronDown, ChevronRight, Calendar, Clock, User, CheckCircle, Package, TrendingUp, TrendingDown, Search, Filter, Download, RefreshCw, BarChart3, Activity, HardDrive, Zap, ArrowUp } from 'lucide-react';
import { useState } from 'react';
import { TableEditor } from './TableEditor';

interface DatabaseCard {
  id: string;
  title: string;
  description: string;
  icon: any;
  color: string;
  count: number;
  lastUpdate: string;
  usage: number; // 使用率百分比
  trend: 'up' | 'down' | 'stable'; // 趋势
}

interface HistoryRecord {
  id: string;
  title: string;
  icon: any;
  color: string;
  records: Array<{
    time: string;
    action: string;
    details: string;
    status: 'success' | 'warning' | 'error';
  }>;
}

export function DataManagement() {
  const [expandedHistory, setExpandedHistory] = useState<string[]>([]);
  const [searchTerm, setSearchTerm] = useState('');
  const [filterStatus, setFilterStatus] = useState<'all' | 'success' | 'warning' | 'error'>('all');
  const [selectedDatabase, setSelectedDatabase] = useState<DatabaseCard | null>(null);

  // 数据库管理卡片
  const databaseCards: DatabaseCard[] = [
    {
      id: 'file-types',
      title: '文件类型',
      description: '管理支持的文件类型和扩展名定义',
      icon: FileType,
      color: 'blue',
      count: 156,
      lastUpdate: '2小时前',
      usage: 78,
      trend: 'up',
    },
    {
      id: 'category-def',
      title: '分类定义',
      description: '管理清理项目的分类和层级结构',
      icon: Tag,
      color: 'purple',
      count: 28,
      lastUpdate: '1天前',
      usage: 45,
      trend: 'stable',
    },
    {
      id: 'file-desc',
      title: '文件类型描述',
      description: '管理各类文件的详细描述信息',
      icon: FileText,
      color: 'green',
      count: 142,
      lastUpdate: '3小时前',
      usage: 92,
      trend: 'up',
    },
    {
      id: 'folder-desc',
      title: '文件夹描述',
      description: '管理常见文件夹的用途和说明',
      icon: FolderTree,
      color: 'yellow',
      count: 89,
      lastUpdate: '5小时前',
      usage: 65,
      trend: 'down',
    },
    {
      id: 'type-rules',
      title: '类型规则',
      description: '管理文件匹配规则和清理策略',
      icon: Settings,
      color: 'red',
      count: 234,
      lastUpdate: '12小时前',
      usage: 88,
      trend: 'up',
    },
    {
      id: 'whitelist',
      title: '白名单规则',
      description: '管理受保护的文件和文件夹列表',
      icon: Shield,
      color: 'indigo',
      count: 67,
      lastUpdate: '1天前',
      usage: 34,
      trend: 'stable',
    },
  ];

  // 历史记录数据
  const historyRecords: HistoryRecord[] = [
    {
      id: 'scan-history',
      title: '扫描历史记录',
      icon: Database,
      color: 'blue',
      records: [
        {
          time: '2024-12-06 14:32:15',
          action: '全盘扫描',
          details: '扫描了 C: 盘，发现 1,234 个可清理项，预计释放 8.5 GB 空间',
          status: 'success',
        },
        {
          time: '2024-12-06 10:15:42',
          action: '快速扫描',
          details: '扫描了用户目录，发现 456 个可清理项，预计释放 2.3 GB 空间',
          status: 'success',
        },
        {
          time: '2024-12-05 16:20:33',
          action: '自定义扫描',
          details: '扫描了 D:\\Downloads，发现 89 个可清理项，预计释放 1.2 GB 空间',
          status: 'success',
        },
        {
          time: '2024-12-05 09:45:18',
          action: '开发环境扫描',
          details: '扫描失败：部分 node_modules 文件夹访问被拒绝',
          status: 'error',
        },
      ],
    },
    {
      id: 'clean-history',
      title: '清理历史记录',
      icon: CheckCircle,
      color: 'green',
      records: [
        {
          time: '2024-12-06 14:45:28',
          action: '执行清理',
          details: '成功清理 1,234 个文件，释放了 8.5 GB 磁盘空间',
          status: 'success',
        },
        {
          time: '2024-12-05 11:30:15',
          action: '浏览器清理',
          details: '清理了 Chrome、Edge 浏览器缓存，释放 1.8 GB 空间',
          status: 'success',
        },
        {
          time: '2024-12-04 16:22:40',
          action: '系统临时文件清理',
          details: '清理了 Windows 临时文件，释放 3.2 GB 空间',
          status: 'success',
        },
        {
          time: '2024-12-04 10:15:55',
          action: '部分清理',
          details: '清理了 567 个文件，但有 12 个文件因占用无法删除',
          status: 'warning',
        },
      ],
    },
    {
      id: 'config-history',
      title: '配置记录',
      icon: Settings,
      color: 'purple',
      records: [
        {
          time: '2024-12-06 09:30:00',
          action: '修改插件配置',
          details: '启用了"开发环境清理"插件，配置了 npm 和 yarn 缓存清理',
          status: 'success',
        },
        {
          time: '2024-12-05 14:20:30',
          action: '更新白名单',
          details: '添加了 3 个文件夹到白名单：项目工作区保护',
          status: 'success',
        },
        {
          time: '2024-12-04 11:15:45',
          action: '自定义扫描配置',
          details: '添加了自定义路径：D:\\Projects、E:\\Documents',
          status: 'success',
        },
        {
          time: '2024-12-03 16:40:22',
          action: '恢复默认配置',
          details: '所有插件配置已恢复为出厂设置',
          status: 'warning',
        },
      ],
    },
    {
      id: 'plugin-history',
      title: '插件记录',
      icon: Package,
      color: 'orange',
      records: [
        {
          time: '2024-12-06 08:45:30',
          action: '启用插件',
          details: '启用了"开发环境清理"插件',
          status: 'success',
        },
        {
          time: '2024-12-05 15:30:20',
          action: '禁用插件',
          details: '禁用了"设计环境清理"插件',
          status: 'success',
        },
        {
          time: '2024-12-04 10:20:15',
          action: '插件配置更新',
          details: '更新了"浏览器清理"插件的清理选项',
          status: 'success',
        },
        {
          time: '2024-12-03 14:10:00',
          action: '批量启用',
          details: '启用了所有官方插件',
          status: 'success',
        },
      ],
    },
  ];

  const toggleHistory = (id: string) => {
    setExpandedHistory(prev =>
      prev.includes(id) ? prev.filter(item => item !== id) : [...prev, id]
    );
  };

  const getColorClasses = (color: string) => {
    const colors: Record<string, { bg: string; text: string; border: string; hover: string; gradient: string }> = {
      blue: { 
        bg: 'bg-blue-50 dark:bg-blue-900/20', 
        text: 'text-blue-600 dark:text-blue-400', 
        border: 'border-blue-200 dark:border-blue-800/30', 
        hover: 'hover:border-blue-300 dark:hover:border-blue-700', 
        gradient: 'from-blue-500 to-blue-600' 
      },
      purple: { 
        bg: 'bg-purple-50 dark:bg-purple-900/20', 
        text: 'text-purple-600 dark:text-purple-400', 
        border: 'border-purple-200 dark:border-purple-800/30', 
        hover: 'hover:border-purple-300 dark:hover:border-purple-700', 
        gradient: 'from-purple-500 to-purple-600' 
      },
      green: { 
        bg: 'bg-green-50 dark:bg-green-900/20', 
        text: 'text-green-600 dark:text-green-400', 
        border: 'border-green-200 dark:border-green-800/30', 
        hover: 'hover:border-green-300 dark:hover:border-green-700', 
        gradient: 'from-green-500 to-green-600' 
      },
      yellow: { 
        bg: 'bg-yellow-50 dark:bg-yellow-900/20', 
        text: 'text-yellow-600 dark:text-yellow-400', 
        border: 'border-yellow-200 dark:border-yellow-800/30', 
        hover: 'hover:border-yellow-300 dark:hover:border-yellow-700', 
        gradient: 'from-yellow-500 to-yellow-600' 
      },
      red: { 
        bg: 'bg-red-50 dark:bg-red-900/20', 
        text: 'text-red-600 dark:text-red-400', 
        border: 'border-red-200 dark:border-red-800/30', 
        hover: 'hover:border-red-300 dark:hover:border-red-700', 
        gradient: 'from-red-500 to-red-600' 
      },
      indigo: { 
        bg: 'bg-indigo-50 dark:bg-indigo-900/20', 
        text: 'text-indigo-600 dark:text-indigo-400', 
        border: 'border-indigo-200 dark:border-indigo-800/30', 
        hover: 'hover:border-indigo-300 dark:hover:border-indigo-700', 
        gradient: 'from-indigo-500 to-indigo-600' 
      },
      orange: { 
        bg: 'bg-orange-50 dark:bg-orange-900/20', 
        text: 'text-orange-600 dark:text-orange-400', 
        border: 'border-orange-200 dark:border-orange-800/30', 
        hover: 'hover:border-orange-300 dark:hover:border-orange-700', 
        gradient: 'from-orange-500 to-orange-600' 
      },
    };
    return colors[color] || colors.blue;
  };

  const getStatusColor = (status: 'success' | 'warning' | 'error') => {
    const colors = {
      success: 'bg-green-100 dark:bg-green-900/30 text-green-700 dark:text-green-400 border-green-200 dark:border-green-800/50',
      warning: 'bg-yellow-100 dark:bg-yellow-900/30 text-yellow-700 dark:text-yellow-400 border-yellow-200 dark:border-yellow-800/50',
      error: 'bg-red-100 dark:bg-red-900/30 text-red-700 dark:text-red-400 border-red-200 dark:border-red-800/50',
    };
    return colors[status];
  };

  const getStatusText = (status: 'success' | 'warning' | 'error') => {
    const text = {
      success: '成功',
      warning: '警告',
      error: '失败',
    };
    return text[status];
  };

  // 计算统计数据
  const totalRecords = databaseCards.reduce((sum, card) => sum + card.count, 0);
  const avgUsage = Math.round(databaseCards.reduce((sum, card) => sum + card.usage, 0) / databaseCards.length);
  const totalHistoryRecords = historyRecords.reduce((sum, record) => sum + record.records.length, 0);

  // 筛选历史记录
  const filteredHistoryRecords = historyRecords.map(record => ({
    ...record,
    records: record.records.filter(item => {
      const matchesSearch = searchTerm === '' || 
        item.action.toLowerCase().includes(searchTerm.toLowerCase()) ||
        item.details.toLowerCase().includes(searchTerm.toLowerCase());
      const matchesFilter = filterStatus === 'all' || item.status === filterStatus;
      return matchesSearch && matchesFilter;
    })
  })).filter(record => record.records.length > 0);

  // 统计数据
  const stats = {
    totalScans: 5,
    spaceFreed: '15 GB',
    itemsCleaned: 2345,
    lastScanDate: '2024-12-06',
  };

  return (
    <div className="h-full overflow-auto bg-gradient-to-br from-gray-50 via-purple-50/30 to-blue-50/30 dark:from-gray-900 dark:via-slate-900 dark:to-gray-900 transition-colors duration-300">
      <div className="p-8">
        <div className="max-w-7xl mx-auto">
          {/* 页面标题 */}
          <div className="mb-8">
            <h2 className="text-gray-900 dark:text-white mb-2">数据管理</h2>
            <p className="text-gray-600 dark:text-gray-400">管理数据库配置和查看历史操作记录</p>
          </div>

          {/* 统计仪表板 */}
          <div className="grid grid-cols-1 md:grid-cols-4 gap-4 mb-6">
            {/* 总清理次数 */}
            <div className="bg-gradient-to-br from-blue-500 to-blue-600 rounded-xl p-4 text-white shadow-lg shadow-blue-500/20 hover:shadow-xl hover:shadow-blue-500/30 transition-all hover:-translate-y-0.5">
              <div className="flex items-center justify-between mb-3">
                <div className="w-10 h-10 bg-white/20 backdrop-blur-sm rounded-lg flex items-center justify-center">
                  <Zap className="w-5 h-5" />
                </div>
                <TrendingUp className="w-4 h-4 opacity-80" />
              </div>
              <p className="text-blue-100 text-xs mb-0.5">总清理次数</p>
              <p className="text-2xl mb-0.5">{stats.totalScans}</p>
              <p className="text-blue-100 text-xs opacity-90">次扫描</p>
            </div>

            {/* 节省空间 */}
            <div className="bg-gradient-to-br from-green-500 to-green-600 rounded-xl p-4 text-white shadow-lg shadow-green-500/20 hover:shadow-xl hover:shadow-green-500/30 transition-all hover:-translate-y-0.5">
              <div className="flex items-center justify-between mb-3">
                <div className="w-10 h-10 bg-white/20 backdrop-blur-sm rounded-lg flex items-center justify-center">
                  <HardDrive className="w-5 h-5" />
                </div>
                <ArrowUp className="w-4 h-4 opacity-80" />
              </div>
              <p className="text-green-100 text-xs mb-0.5">节省空间</p>
              <p className="text-2xl mb-0.5">{stats.spaceFreed}</p>
              <p className="text-green-100 text-xs opacity-90">已释放</p>
            </div>

            {/* 清理项目 */}
            <div className="bg-gradient-to-br from-purple-500 to-purple-600 rounded-xl p-4 text-white shadow-lg shadow-purple-500/20 hover:shadow-xl hover:shadow-purple-500/30 transition-all hover:-translate-y-0.5">
              <div className="flex items-center justify-between mb-3">
                <div className="w-10 h-10 bg-white/20 backdrop-blur-sm rounded-lg flex items-center justify-center">
                  <FileText className="w-5 h-5" />
                </div>
                <CheckCircle className="w-4 h-4 opacity-80" />
              </div>
              <p className="text-purple-100 text-xs mb-0.5">清理项目</p>
              <p className="text-2xl mb-0.5">{stats.itemsCleaned.toLocaleString()}</p>
              <p className="text-purple-100 text-xs opacity-90">个文件</p>
            </div>

            {/* 上次清理 */}
            <div className="bg-gradient-to-br from-orange-500 to-orange-600 rounded-xl p-4 text-white shadow-lg shadow-orange-500/20 hover:shadow-xl hover:shadow-orange-500/30 transition-all hover:-translate-y-0.5">
              <div className="flex items-center justify-between mb-3">
                <div className="w-10 h-10 bg-white/20 backdrop-blur-sm rounded-lg flex items-center justify-center">
                  <Clock className="w-5 h-5" />
                </div>
                <Calendar className="w-4 h-4 opacity-80" />
              </div>
              <p className="text-orange-100 text-xs mb-0.5">上次清理</p>
              <p className="text-2xl mb-0.5">{stats.lastScanDate}</p>
              <p className="text-orange-100 text-xs opacity-90">最近活动</p>
            </div>
          </div>

          {/* 数据库管理区域 */}
          <div className="mb-8">
            <div className="flex items-center justify-between mb-6">
              <div>
                <h3 className="text-gray-900 dark:text-white mb-1">数据库管理</h3>
                <p className="text-gray-500 dark:text-gray-400 text-sm">共 {databaseCards.length} 个配置项 · 点击"管理"进入详细配置</p>
              </div>
              <div className="flex gap-2">
                <button className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-gray-800 border border-gray-200 dark:border-gray-700 text-gray-700 dark:text-gray-200 rounded-xl hover:bg-gray-50 dark:hover:bg-gray-700 hover:border-gray-300 dark:hover:border-gray-600 transition-all shadow-sm hover:shadow">
                  <RefreshCw className="w-4 h-4" />
                  刷新
                </button>
                <button className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-gray-800 border border-gray-200 dark:border-gray-700 text-gray-700 dark:text-gray-200 rounded-xl hover:bg-gray-50 dark:hover:bg-gray-700 hover:border-gray-300 dark:hover:border-gray-600 transition-all shadow-sm hover:shadow">
                  <Download className="w-4 h-4" />
                  导出
                </button>
              </div>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
              {databaseCards.map((card) => {
                const colors = getColorClasses(card.color);
                const Icon = card.icon;
                const TrendIcon = card.trend === 'up' ? TrendingUp : card.trend === 'down' ? TrendingDown : Activity;
                
                return (
                  <div
                    key={card.id}
                    className="bg-white dark:bg-gray-800 rounded-2xl border border-gray-200 dark:border-gray-700 hover:border-gray-300 dark:hover:border-gray-600 transition-all hover:shadow-xl group relative overflow-hidden"
                  >
                    {/* 背景装饰 */}
                    <div className={`absolute top-0 right-0 w-32 h-32 bg-gradient-to-br ${colors.gradient} opacity-5 dark:opacity-10 rounded-full -mr-16 -mt-16 group-hover:scale-150 transition-transform duration-500`}></div>
                    
                    <div className="p-6 relative">
                      {/* 图标和趋势 */}
                      <div className="flex items-start justify-between mb-4">
                        <div className={`w-14 h-14 bg-gradient-to-br ${colors.gradient} rounded-2xl flex items-center justify-center shadow-lg group-hover:scale-110 transition-transform`}>
                          <Icon className="w-7 h-7 text-white" />
                        </div>
                        <div className="flex flex-col items-end gap-1">
                          <span className={`px-2.5 py-1 ${colors.bg} ${colors.text} rounded-lg text-xs flex items-center gap-1`}>
                            <TrendIcon className="w-3 h-3" />
                            {card.count} 条
                          </span>
                        </div>
                      </div>

                      {/* 标题和描述 */}
                      <h4 className="text-gray-900 dark:text-white mb-2 group-hover:text-gray-700 dark:group-hover:text-gray-200 transition-colors">{card.title}</h4>
                      <p className="text-gray-500 dark:text-gray-400 text-sm mb-4 line-clamp-2 leading-relaxed">{card.description}</p>

                      {/* 使用率进度条 */}
                      <div className="mb-4">
                        <div className="flex items-center justify-between mb-2">
                          <span className="text-xs text-gray-500 dark:text-gray-400">使用率</span>
                          <span className={`text-xs ${colors.text}`}>{card.usage}%</span>
                        </div>
                        <div className="h-2 bg-gray-100 dark:bg-gray-700 rounded-full overflow-hidden">
                          <div 
                            className={`h-full bg-gradient-to-r ${colors.gradient} rounded-full transition-all duration-1000`}
                            style={{ width: `${card.usage}%` }}
                          ></div>
                        </div>
                      </div>

                      {/* 底部信息和按钮 */}
                      <div className="flex items-center justify-between pt-4 border-t border-gray-100 dark:border-gray-700">
                        <div className="flex items-center gap-1.5 text-xs text-gray-400 dark:text-gray-500">
                          <Clock className="w-3.5 h-3.5" />
                          <span>{card.lastUpdate}</span>
                        </div>
                        <button 
                          onClick={() => setSelectedDatabase(card)}
                          className={`px-4 py-2 bg-gradient-to-r ${colors.gradient} text-white rounded-xl text-sm shadow-md hover:shadow-lg transform hover:scale-105 transition-all`}
                        >
                          管理
                        </button>
                      </div>
                    </div>
                  </div>
                );
              })}
            </div>
          </div>

          {/* 历史记录区域 */}
          <div>
            <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 mb-6">
              <div>
                <h3 className="text-gray-900 dark:text-white mb-1">历史记录</h3>
                <p className="text-gray-500 dark:text-gray-400 text-sm">最近 30 天 · {totalHistoryRecords} 条记录</p>
              </div>

              {/* 搜索和筛选 */}
              <div className="flex gap-3">
                <div className="relative">
                  <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400 dark:text-gray-500" />
                  <input
                    type="text"
                    placeholder="搜索历史记录..."
                    value={searchTerm}
                    onChange={(e) => setSearchTerm(e.target.value)}
                    className="pl-10 pr-4 py-2 border border-gray-200 dark:border-gray-700 rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-blue-500 focus:border-transparent bg-white dark:bg-gray-800 dark:text-white shadow-sm w-64"
                  />
                </div>
                <div className="flex gap-2 bg-white dark:bg-gray-800 border border-gray-200 dark:border-gray-700 rounded-xl p-1 shadow-sm">
                  <button
                    onClick={() => setFilterStatus('all')}
                    className={`px-3 py-1.5 rounded-lg text-xs transition-all ${
                      filterStatus === 'all' 
                        ? 'bg-gray-900 dark:bg-gray-700 text-white' 
                        : 'text-gray-600 dark:text-gray-400 hover:bg-gray-100 dark:hover:bg-gray-700'
                    }`}
                  >
                    全部
                  </button>
                  <button
                    onClick={() => setFilterStatus('success')}
                    className={`px-3 py-1.5 rounded-lg text-xs transition-all ${
                      filterStatus === 'success' 
                        ? 'bg-green-500 text-white' 
                        : 'text-gray-600 dark:text-gray-400 hover:bg-gray-100 dark:hover:bg-gray-700'
                    }`}
                  >
                    成功
                  </button>
                  <button
                    onClick={() => setFilterStatus('warning')}
                    className={`px-3 py-1.5 rounded-lg text-xs transition-all ${
                      filterStatus === 'warning' 
                        ? 'bg-yellow-500 text-white' 
                        : 'text-gray-600 dark:text-gray-400 hover:bg-gray-100 dark:hover:bg-gray-700'
                    }`}
                  >
                    警告
                  </button>
                  <button
                    onClick={() => setFilterStatus('error')}
                    className={`px-3 py-1.5 rounded-lg text-xs transition-all ${
                      filterStatus === 'error' 
                        ? 'bg-red-500 text-white' 
                        : 'text-gray-600 dark:text-gray-400 hover:bg-gray-100 dark:hover:bg-gray-700'
                    }`}
                  >
                    失败
                  </button>
                </div>
              </div>
            </div>

            <div className="space-y-4">
              {filteredHistoryRecords.map((record) => {
                const isExpanded = expandedHistory.includes(record.id);
                const colors = getColorClasses(record.color);
                const Icon = record.icon;

                return (
                  <div
                    key={record.id}
                    className="bg-white dark:bg-gray-800 rounded-2xl border border-gray-200 dark:border-gray-700 overflow-hidden transition-all hover:shadow-lg"
                  >
                    {/* 折叠标题 */}
                    <button
                      onClick={() => toggleHistory(record.id)}
                      className="w-full px-6 py-5 flex items-center justify-between hover:bg-gradient-to-r hover:from-gray-50 hover:to-transparent dark:hover:from-gray-700/30 transition-all"
                    >
                      <div className="flex items-center gap-4">
                        <div className={`w-12 h-12 bg-gradient-to-br ${colors.gradient} rounded-xl flex items-center justify-center shadow-lg`}>
                          <Icon className="w-6 h-6 text-white" />
                        </div>
                        <div className="text-left">
                          <h4 className="text-gray-900 dark:text-white mb-1">{record.title}</h4>
                          <p className="text-gray-500 dark:text-gray-400 text-sm flex items-center gap-2">
                            <span className={`inline-flex items-center gap-1 px-2 py-0.5 ${colors.bg} ${colors.text} rounded-md text-xs`}>
                              {record.records.length} 条记录
                            </span>
                            <span className="text-gray-400 dark:text-gray-500">·</span>
                            <span>最近：{record.records[0]?.time.split(' ')[0]}</span>
                          </p>
                        </div>
                      </div>
                      <div className="flex items-center gap-4">
                        {isExpanded ? (
                          <ChevronDown className="w-6 h-6 text-gray-400 dark:text-gray-500 transition-transform" />
                        ) : (
                          <ChevronRight className="w-6 h-6 text-gray-400 dark:text-gray-500 transition-transform" />
                        )}
                      </div>
                    </button>

                    {/* 展开内容 - 时间线样式 */}
                    {isExpanded && (
                      <div className="border-t border-gray-100 dark:border-gray-700 bg-gradient-to-br from-gray-50/50 to-white dark:from-gray-800/50 dark:to-gray-800">
                        <div className="p-6">
                          <div className="relative space-y-4">
                            {/* 时间线竖线 */}
                            <div className={`absolute left-6 top-4 bottom-4 w-0.5 bg-gradient-to-b ${colors.gradient} opacity-20`}></div>
                            
                            {record.records.map((item, idx) => (
                              <div
                                key={idx}
                                className="relative bg-white dark:bg-gray-750 dark:bg-gray-800 rounded-xl p-5 border border-gray-200 dark:border-gray-700 hover:border-gray-300 dark:hover:border-gray-600 transition-all hover:shadow-md ml-8 group"
                              >
                                {/* 时间线圆点 */}
                                <div className={`absolute -left-11 top-6 w-5 h-5 bg-gradient-to-br ${colors.gradient} rounded-full border-4 border-white dark:border-gray-800 shadow-md group-hover:scale-125 transition-transform`}></div>
                                
                                <div className="flex items-start justify-between mb-3">
                                  <div className="flex items-center gap-3">
                                    <Calendar className="w-4 h-4 text-gray-400 dark:text-gray-500" />
                                    <span className="text-sm text-gray-600 dark:text-gray-400">{item.time}</span>
                                  </div>
                                  <span className={`px-3 py-1 rounded-lg text-xs border ${getStatusColor(item.status)}`}>
                                    {getStatusText(item.status)}
                                  </span>
                                </div>
                                <h5 className="text-gray-900 dark:text-white mb-2 flex items-center gap-2">
                                  <span className={`w-1.5 h-1.5 rounded-full bg-gradient-to-br ${colors.gradient}`}></span>
                                  {item.action}
                                </h5>
                                <p className="text-gray-600 dark:text-gray-400 text-sm leading-relaxed pl-3.5">{item.details}</p>
                              </div>
                            ))}
                          </div>
                        </div>
                      </div>
                    )}
                  </div>
                );
              })}

              {/* 空状态 */}
              {filteredHistoryRecords.length === 0 && (
                <div className="bg-white dark:bg-gray-800 rounded-2xl border border-dashed border-gray-300 dark:border-gray-700 p-12 text-center">
                  <div className="w-16 h-16 bg-gray-100 dark:bg-gray-700 rounded-2xl flex items-center justify-center mx-auto mb-4">
                    <Search className="w-8 h-8 text-gray-400 dark:text-gray-500" />
                  </div>
                  <h4 className="text-gray-900 dark:text-white mb-2">未找到匹配的记录</h4>
                  <p className="text-gray-500 dark:text-gray-400 text-sm">尝试调整搜索关键词或筛选条件</p>
                </div>
              )}
            </div>
          </div>
        </div>
      </div>
      {selectedDatabase && (
        <TableEditor
          tableName={selectedDatabase.id}
          title={selectedDatabase.title}
          recordCount={selectedDatabase.count}
          onClose={() => setSelectedDatabase(null)}
        />
      )}
    </div>
  );
}