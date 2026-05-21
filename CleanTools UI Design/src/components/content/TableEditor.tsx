import { X, Save, Upload, Download, RefreshCw, Search, ChevronLeft, ChevronRight, ChevronsLeft, ChevronsRight, FileVideo, AlertTriangle, ShieldCheck, MoreHorizontal, Filter, Plus, Trash2 } from 'lucide-react';
import { useState, useRef } from 'react';
import { motion, useDragControls } from 'motion/react';

interface TableRecord {
  id: number;
  extension: string;
  category: string;
  subCategory: string;
  displayName: string;
  description: string;
  iconType: 'emoji' | 'lucide';
  riskLevel: 'Low' | 'Medium' | 'High';
  delPriority: number;
  selected?: boolean;
}

interface TableEditorProps {
  tableName: string;
  title: string;
  recordCount: number;
  onClose: () => void;
}

export function TableEditor({ tableName, title, recordCount, onClose }: TableEditorProps) {
  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(50);
  const [searchTerm, setSearchTerm] = useState('');
  const controls = useDragControls();
  
  // Mock Data matching the image
  const [records, setRecords] = useState<TableRecord[]>([
    { id: 1, extension: '.mp4', category: '视频', subCategory: '常见视频', displayName: 'MP4 视频', description: 'MPEG-4 视频文件，最常见的视频格式', iconType: 'emoji', riskLevel: 'Low', delPriority: 20 },
    { id: 2, extension: '.avi', category: '视频', subCategory: '常见视频', displayName: 'AVI 视频', description: 'Audio Video Interleave 视频文件', iconType: 'emoji', riskLevel: 'Low', delPriority: 20 },
    { id: 3, extension: '.mkv', category: '视频', subCategory: '高清视频', displayName: 'MKV 视频', description: 'Matroska 视频文件，支持多音轨和字幕', iconType: 'emoji', riskLevel: 'Low', delPriority: 20 },
    { id: 4, extension: '.mov', category: '视频', subCategory: '苹果视频', displayName: 'MOV 视频', description: 'QuickTime 视频文件', iconType: 'emoji', riskLevel: 'Low', delPriority: 20 },
    { id: 5, extension: '.wmv', category: '视频', subCategory: 'Windows视频', displayName: 'WMV 视频', description: 'Windows Media Video 文件', iconType: 'emoji', riskLevel: 'Low', delPriority: 20 },
    { id: 6, extension: '.flv', category: '视频', subCategory: 'Flash视频', displayName: 'FLV 视频', description: 'Flash 视频文件', iconType: 'emoji', riskLevel: 'Low', delPriority: 30 },
    { id: 7, extension: '.webm', category: '视频', subCategory: 'Web视频', displayName: 'WebM 视频', description: 'WebM 视频文件，用于网页', iconType: 'emoji', riskLevel: 'Low', delPriority: 20 },
    { id: 8, extension: '.m4v', category: '视频', subCategory: '苹果视频', displayName: 'M4V 视频', description: 'iTunes 视频文件', iconType: 'emoji', riskLevel: 'Low', delPriority: 20 },
    { id: 9, extension: '.mpg', category: '视频', subCategory: 'MPEG视频', displayName: 'MPG 视频', description: 'MPEG 视频文件', iconType: 'emoji', riskLevel: 'Low', delPriority: 20 },
    { id: 10, extension: '.mpeg', category: '视频', subCategory: 'MPEG视频', displayName: 'MPEG 视频', description: 'MPEG 视频文件', iconType: 'emoji', riskLevel: 'Low', delPriority: 20 },
    // Add some dummy data to show scrolling/pagination logic if needed
    { id: 11, extension: '.3gp', category: '视频', subCategory: '手机视频', displayName: '3GP 视频', description: '早期手机常用的视频格式', iconType: 'emoji', riskLevel: 'Medium', delPriority: 50 },
    { id: 12, extension: '.ts', category: '视频', subCategory: '流媒体', displayName: 'TS 视频', description: 'Transport Stream 视频流', iconType: 'emoji', riskLevel: 'Low', delPriority: 20 },
  ]);

  const toggleSelectAll = (e: React.ChangeEvent<HTMLInputElement>) => {
    setRecords(records.map(r => ({ ...r, selected: e.target.checked })));
  };

  const toggleSelect = (id: number) => {
    setRecords(records.map(r => r.id === id ? { ...r, selected: !r.selected } : r));
  };

  const getRiskBadge = (level: string) => {
    switch (level) {
      case 'Low':
        return <span className="px-2 py-0.5 rounded text-xs bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-400 border border-green-200 dark:border-green-800">Low</span>;
      case 'Medium':
        return <span className="px-2 py-0.5 rounded text-xs bg-yellow-100 text-yellow-700 dark:bg-yellow-900/30 dark:text-yellow-400 border border-yellow-200 dark:border-yellow-800">Medium</span>;
      case 'High':
        return <span className="px-2 py-0.5 rounded text-xs bg-red-100 text-red-700 dark:bg-red-900/30 dark:text-red-400 border border-red-200 dark:border-red-800">High</span>;
      default:
        return <span>{level}</span>;
    }
  };

  return (
    <div className="fixed inset-0 bg-black/50 z-50 flex items-center justify-center p-4 backdrop-blur-sm animate-in fade-in duration-200">
      <motion.div 
        drag
        dragControls={controls}
        dragListener={false}
        dragMomentum={false}
        className="bg-white dark:bg-gray-900 w-full max-w-7xl h-[85vh] rounded-2xl shadow-2xl flex flex-col overflow-hidden border border-gray-200 dark:border-gray-800"
      >
        
        {/* Header - Purple gradient to match the image's purple bar but modernized */}
        <div 
          onPointerDown={(e) => controls.start(e)}
          className="flex items-center justify-between px-6 py-4 bg-gradient-to-r from-purple-600 to-indigo-600 dark:from-purple-900 dark:to-indigo-900 text-white shrink-0 cursor-move"
        >
          <div>
            <h2 className="text-xl font-bold flex items-center gap-2">
              {title}
            </h2>
            <div className="flex items-center gap-3 text-sm text-purple-100 mt-1 opacity-90">
              <span className="font-mono bg-white/20 px-1.5 py-0.5 rounded text-xs">表名: {tableName}</span>
              <span>|</span>
              <span>记录数: {recordCount}</span>
            </div>
          </div>
          <button 
            onClick={onClose}
            className="p-2 hover:bg-white/20 rounded-lg transition-colors"
          >
            <X className="w-6 h-6" />
          </button>
        </div>

        {/* Toolbar */}
        <div className="px-6 py-4 border-b border-gray-200 dark:border-gray-800 bg-gray-50 dark:bg-gray-800/50 flex flex-wrap gap-4 items-center justify-between shrink-0">
          <div className="flex items-center gap-2">
            <button className="flex items-center gap-2 px-4 py-2 bg-green-600 hover:bg-green-700 text-white rounded-lg shadow-sm transition-all text-sm font-medium">
              <Save className="w-4 h-4" />
              保存
            </button>
            <div className="h-6 w-px bg-gray-300 dark:bg-gray-700 mx-1"></div>
            <button className="flex items-center gap-2 px-4 py-2 bg-blue-600 hover:bg-blue-700 text-white rounded-lg shadow-sm transition-all text-sm font-medium">
              <Upload className="w-4 h-4" />
              导入
            </button>
            <button className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-gray-800 border border-gray-200 dark:border-gray-700 text-gray-700 dark:text-gray-300 hover:bg-gray-50 dark:hover:bg-gray-700 rounded-lg shadow-sm transition-all text-sm font-medium">
              <Download className="w-4 h-4" />
              导出
            </button>
            <button className="flex items-center gap-2 px-4 py-2 bg-orange-500 hover:bg-orange-600 text-white rounded-lg shadow-sm transition-all text-sm font-medium">
              <RefreshCw className="w-4 h-4" />
              刷新
            </button>
            <div className="h-6 w-px bg-gray-300 dark:bg-gray-700 mx-1"></div>
            <button className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-gray-800 border border-gray-200 dark:border-gray-700 text-red-600 dark:text-red-400 hover:bg-red-50 dark:hover:bg-red-900/20 rounded-lg shadow-sm transition-all text-sm font-medium">
              <Trash2 className="w-4 h-4" />
              删除
            </button>
            <button className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-gray-800 border border-gray-200 dark:border-gray-700 text-blue-600 dark:text-blue-400 hover:bg-blue-50 dark:hover:bg-blue-900/20 rounded-lg shadow-sm transition-all text-sm font-medium">
              <Plus className="w-4 h-4" />
              新增
            </button>
          </div>

          <div className="relative w-full md:w-64">
            <input 
              type="text" 
              placeholder="搜索..." 
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              className="w-full pl-10 pr-4 py-2 bg-white dark:bg-gray-900 border border-gray-200 dark:border-gray-700 rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-purple-500 dark:text-white"
            />
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" />
          </div>
        </div>

        {/* Table Area */}
        <div className="flex-1 overflow-auto bg-white dark:bg-gray-900 relative">
          <table className="w-full text-left text-sm border-collapse">
            <thead className="sticky top-0 z-10 bg-gray-50 dark:bg-gray-800 text-gray-600 dark:text-gray-400 font-medium shadow-sm">
              <tr>
                <th className="px-4 py-3 w-12 text-center border-b border-r border-gray-200 dark:border-gray-700 last:border-r-0">
                  <input type="checkbox" className="rounded border-gray-300 dark:border-gray-600 text-purple-600 focus:ring-purple-500" onChange={toggleSelectAll} />
                </th>
                <th className="px-4 py-3 w-16 border-b border-r border-gray-200 dark:border-gray-700 text-center last:border-r-0">ID</th>
                <th className="px-4 py-3 border-b border-r border-gray-200 dark:border-gray-700 last:border-r-0">扩展名</th>
                <th className="px-4 py-3 border-b border-r border-gray-200 dark:border-gray-700 last:border-r-0">分类</th>
                <th className="px-4 py-3 border-b border-r border-gray-200 dark:border-gray-700 last:border-r-0">子分类</th>
                <th className="px-4 py-3 border-b border-r border-gray-200 dark:border-gray-700 last:border-r-0">显示名称</th>
                <th className="px-4 py-3 border-b border-r border-gray-200 dark:border-gray-700 w-1/4 last:border-r-0">描述</th>
                <th className="px-4 py-3 border-b border-r border-gray-200 dark:border-gray-700 text-center last:border-r-0">图标</th>
                <th className="px-4 py-3 border-b border-r border-gray-200 dark:border-gray-700 text-center last:border-r-0">类型</th>
                <th className="px-4 py-3 border-b border-r border-gray-200 dark:border-gray-700 text-center last:border-r-0">风险等级</th>
                <th className="px-4 py-3 border-b border-r border-gray-200 dark:border-gray-700 text-center last:border-r-0">删除优级</th>
                <th className="px-4 py-3 border-b border-gray-200 dark:border-gray-700 text-center">操作</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 dark:divide-gray-800">
              {records.map((record, index) => (
                <tr 
                  key={record.id} 
                  className={`hover:bg-blue-50/50 dark:hover:bg-blue-900/10 transition-colors group ${record.selected ? 'bg-blue-50 dark:bg-blue-900/20' : ''}`}
                  onClick={() => toggleSelect(record.id)}
                >
                  <td className="px-4 py-3 text-center border-r border-gray-100 dark:border-gray-800 last:border-r-0 group-hover:border-gray-200 dark:group-hover:border-gray-700">
                    <input 
                      type="checkbox" 
                      checked={record.selected || false} 
                      onChange={() => toggleSelect(record.id)}
                      onClick={(e) => e.stopPropagation()}
                      className="rounded border-gray-300 dark:border-gray-600 text-purple-600 focus:ring-purple-500"
                    />
                  </td>
                  <td className="px-4 py-3 text-center text-gray-500 dark:text-gray-500 border-r border-gray-100 dark:border-gray-800 last:border-r-0 group-hover:border-gray-200 dark:group-hover:border-gray-700">{record.id}</td>
                  <td className="px-4 py-3 font-medium text-gray-900 dark:text-gray-200 bg-gray-50 dark:bg-gray-800/50 border-r border-gray-100 dark:border-gray-800 last:border-r-0 group-hover:border-gray-200 dark:group-hover:border-gray-700">
                    {record.extension}
                  </td>
                  <td className="px-4 py-3 text-gray-600 dark:text-gray-300 border-r border-gray-100 dark:border-gray-800 last:border-r-0 group-hover:border-gray-200 dark:group-hover:border-gray-700">{record.category}</td>
                  <td className="px-4 py-3 text-gray-600 dark:text-gray-300 border-r border-gray-100 dark:border-gray-800 last:border-r-0 group-hover:border-gray-200 dark:group-hover:border-gray-700">{record.subCategory}</td>
                  <td className="px-4 py-3 text-gray-900 dark:text-white font-medium border-r border-gray-100 dark:border-gray-800 last:border-r-0 group-hover:border-gray-200 dark:group-hover:border-gray-700">{record.displayName}</td>
                  <td className="px-4 py-3 text-gray-500 dark:text-gray-400 text-xs border-r border-gray-100 dark:border-gray-800 last:border-r-0 group-hover:border-gray-200 dark:group-hover:border-gray-700">{record.description}</td>
                  <td className="px-4 py-3 text-center border-r border-gray-100 dark:border-gray-800 last:border-r-0 group-hover:border-gray-200 dark:group-hover:border-gray-700">
                    <div className="w-8 h-8 mx-auto bg-gray-100 dark:bg-gray-800 rounded flex items-center justify-center">
                       <FileVideo className="w-4 h-4 text-blue-500" />
                    </div>
                  </td>
                  <td className="px-4 py-3 text-center text-xs text-gray-500 border-r border-gray-100 dark:border-gray-800 last:border-r-0 group-hover:border-gray-200 dark:group-hover:border-gray-700">{record.iconType}</td>
                  <td className="px-4 py-3 text-center border-r border-gray-100 dark:border-gray-800 last:border-r-0 group-hover:border-gray-200 dark:group-hover:border-gray-700">
                    {getRiskBadge(record.riskLevel)}
                  </td>
                  <td className="px-4 py-3 text-center text-gray-600 dark:text-gray-300 border-r border-gray-100 dark:border-gray-800 last:border-r-0 group-hover:border-gray-200 dark:group-hover:border-gray-700">{record.delPriority}</td>
                  <td className="px-4 py-3 text-center">
                    <button className="text-gray-400 hover:text-blue-600 dark:hover:text-blue-400 transition-colors">
                      <MoreHorizontal className="w-4 h-4" />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {/* Footer / Pagination */}
        <div className="px-6 py-3 border-t border-gray-200 dark:border-gray-800 bg-gray-50 dark:bg-gray-800/50 flex items-center justify-between shrink-0">
          <div className="text-sm text-gray-500 dark:text-gray-400">
            第 <span className="font-medium text-gray-900 dark:text-white">1</span> / 2 页 
            <span className="mx-2">|</span> 
            每页 50 条
          </div>
          
          <div className="flex items-center gap-2">
            <button className="p-1.5 rounded-lg border border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-800 text-gray-400 cursor-not-allowed">
              <ChevronsLeft className="w-4 h-4" />
            </button>
            <button className="p-1.5 rounded-lg border border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-800 text-gray-400 cursor-not-allowed">
              <ChevronLeft className="w-4 h-4" />
            </button>
            <button className="px-3 py-1.5 rounded-lg border border-purple-200 dark:border-purple-800 bg-purple-50 dark:bg-purple-900/20 text-purple-600 dark:text-purple-400 text-sm font-medium">
              1
            </button>
            <button className="px-3 py-1.5 rounded-lg border border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-800 text-gray-600 dark:text-gray-300 text-sm hover:bg-gray-50 dark:hover:bg-gray-700 transition-colors">
              2
            </button>
            <button className="p-1.5 rounded-lg border border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-800 text-gray-600 dark:text-gray-300 hover:bg-gray-50 dark:hover:bg-gray-700 transition-colors">
              <ChevronRight className="w-4 h-4" />
            </button>
            <button className="p-1.5 rounded-lg border border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-800 text-gray-600 dark:text-gray-300 hover:bg-gray-50 dark:hover:bg-gray-700 transition-colors">
              <ChevronsRight className="w-4 h-4" />
            </button>
          </div>
        </div>

      </motion.div>
    </div>
  );
}