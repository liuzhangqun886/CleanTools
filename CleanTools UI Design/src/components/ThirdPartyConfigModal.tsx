import { X, CheckSquare, Square, Info, HardDrive, FileText, FolderPlus, Trash2, Folder, User, Globe, ShieldCheck } from 'lucide-react';
import { useState } from 'react';
import { motion, useDragControls } from 'motion/react';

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

interface Option {
  id: string;
  label: string;
  checked: boolean;
  description?: string;
  size?: string;
  risk?: 'safe' | 'warning' | 'danger';
  customPaths?: string[];
}

interface Category {
  name: string;
  icon: any;
  options: Option[];
}

interface ThirdPartyConfigModalProps {
  plugin: ThirdPartyPlugin;
  onClose: () => void;
}

export function ThirdPartyConfigModal({ plugin, onClose }: ThirdPartyConfigModalProps) {
  const controls = useDragControls();
  const [isDragging, setIsDragging] = useState(false);
  
  // Mock configuration data since it's not in the main plugin list
  const [categories, setCategories] = useState<Category[]>([
    {
      name: '基础设置',
      icon: <SettingsIcon />,
      options: [
        { id: 'startup', label: '随系统启动', checked: true, description: '软件启动时自动加载此插件', risk: 'safe' },
        { id: 'notifications', label: '启用通知', checked: true, description: '当插件完成任务时发送通知', risk: 'safe' },
        { id: 'auto-update', label: '自动更新', checked: false, description: '自动下载并安装新版本', risk: 'warning' },
      ]
    },
    {
      name: '清理选项',
      icon: <BroomIcon />,
      options: [
        { id: 'cache', label: '清理缓存文件', checked: true, size: '256 MB', risk: 'safe' },
        { id: 'logs', label: '清理日志文件', checked: true, size: '45 MB', risk: 'safe' },
        { id: 'temp', label: '清理临时文件', checked: false, description: '可能包含未保存的数据', size: '120 MB', risk: 'warning' },
        { id: 'deep-clean', label: '深度清理模式', checked: false, description: '扫描时间较长，但清理更彻底', risk: 'warning' },
      ]
    },
    {
      name: '高级配置',
      icon: <SlidersIcon />,
      options: [
        { id: 'path-custom', label: '自定义扫描路径', checked: false, description: '添加额外的扫描目录', risk: 'safe', customPaths: [] },
        { id: 'debug', label: '调试模式', checked: false, description: '输出详细日志用于故障排查', risk: 'safe' },
        { id: 'force-del', label: '强制删除被占用文件', checked: false, description: '可能导致相关程序崩溃', risk: 'danger' },
      ]
    }
  ]);

  const [selectedCategory, setSelectedCategory] = useState(categories[0].name);
  const [newPath, setNewPath] = useState('');

  const handleToggleOption = (categoryName: string, optionId: string) => {
    setCategories(prev => prev.map(cat => 
      cat.name === categoryName 
        ? { ...cat, options: cat.options.map(opt => opt.id === optionId ? { ...opt, checked: !opt.checked } : opt) }
        : cat
    ));
  };

  const handleSelectAll = (categoryName: string) => {
    setCategories(prev => prev.map(cat => 
      cat.name === categoryName 
        ? { ...cat, options: cat.options.map(opt => ({ ...opt, checked: true })) }
        : cat
    ));
  };

  const handleDeselectAll = (categoryName: string) => {
    setCategories(prev => prev.map(cat => 
      cat.name === categoryName 
        ? { ...cat, options: cat.options.map(opt => ({ ...opt, checked: false })) }
        : cat
    ));
  };

  const handleAddPath = (categoryName: string, optionId: string) => {
    if (!newPath.trim()) return;
    setCategories(prev => prev.map(cat => 
      cat.name === categoryName 
        ? { 
            ...cat, 
            options: cat.options.map(opt => 
              opt.id === optionId ? { ...opt, customPaths: [...(opt.customPaths || []), newPath.trim()] } : opt
            ) 
          }
        : cat
    ));
    setNewPath('');
  };

  const handleRemovePath = (categoryName: string, optionId: string, idx: number) => {
    setCategories(prev => prev.map(cat => 
      cat.name === categoryName 
        ? { 
            ...cat, 
            options: cat.options.map(opt => 
              opt.id === optionId ? { ...opt, customPaths: (opt.customPaths || []).filter((_, i) => i !== idx) } : opt
            ) 
          }
        : cat
    ));
  };

  const currentCategory = categories.find(c => c.name === selectedCategory);
  
  // Stats
  const totalOptions = categories.reduce((acc, cat) => acc + cat.options.length, 0);
  const selectedOptions = categories.reduce((acc, cat) => acc + cat.options.filter(o => o.checked).length, 0);

  const getRiskColor = (risk?: string) => {
    switch (risk) {
      case 'safe': return 'text-green-600 bg-green-50 dark:bg-green-900/30 dark:text-green-400';
      case 'warning': return 'text-yellow-600 bg-yellow-50 dark:bg-yellow-900/30 dark:text-yellow-400';
      case 'danger': return 'text-red-600 bg-red-50 dark:bg-red-900/30 dark:text-red-400';
      default: return 'text-gray-600 bg-gray-50 dark:bg-gray-800 dark:text-gray-400';
    }
  };

  const getRiskLabel = (risk?: string) => {
    switch (risk) {
      case 'safe': return '安全';
      case 'warning': return '注意';
      case 'danger': return '危险';
      default: return '';
    }
  };

  return (
    <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50 p-4 backdrop-blur-sm animate-in fade-in duration-200">
      <motion.div 
        drag
        dragControls={controls}
        dragListener={false}
        dragMomentum={false}
        className="bg-white dark:bg-gray-900 rounded-2xl shadow-2xl w-full max-w-5xl h-[700px] flex flex-col transition-colors duration-200 overflow-hidden"
      >
        {/* Header */}
        <div 
          onPointerDown={(e) => controls.start(e)}
          className="flex items-center justify-between px-6 py-5 border-b border-gray-200 dark:border-gray-800 bg-gradient-to-r from-purple-600 to-indigo-600 text-white cursor-move"
        >
          <div className="flex items-center gap-4">
            <div className="w-12 h-12 bg-white/20 backdrop-blur-sm rounded-xl flex items-center justify-center shadow-inner">
              <Globe className="w-6 h-6 text-white" />
            </div>
            <div>
              <div className="flex items-center gap-2">
                <h2 className="text-xl font-bold">{plugin.name}</h2>
                {plugin.verified && (
                  <span className="px-2 py-0.5 bg-blue-500/30 text-blue-100 text-xs rounded-full border border-blue-400/30 flex items-center gap-1">
                    <ShieldCheck className="w-3 h-3" />
                    官方认证
                  </span>
                )}
              </div>
              <div className="flex items-center gap-3 text-purple-100 text-sm mt-1 opacity-90">
                <span className="flex items-center gap-1"><User className="w-3.5 h-3.5" /> {plugin.author}</span>
                <span>•</span>
                <span>{plugin.version}</span>
              </div>
            </div>
          </div>
          <button
            onClick={onClose}
            className="p-2 hover:bg-white/20 rounded-lg transition-colors text-white"
          >
            <X className="w-6 h-6" />
          </button>
        </div>

        {/* Stats Bar */}
        <div className="px-6 py-4 bg-gray-50 dark:bg-gray-800/50 border-b border-gray-200 dark:border-gray-800 flex items-center justify-between">
           <div className="flex items-center gap-6">
              <div className="flex items-center gap-2">
                <CheckSquare className="w-4 h-4 text-purple-600 dark:text-purple-400" />
                <span className="text-gray-600 dark:text-gray-400 text-sm">
                  已启用 <span className="text-purple-600 dark:text-purple-400 font-medium">{selectedOptions}</span> / {totalOptions} 个配置项
                </span>
              </div>
           </div>
        </div>

        {/* Main Content */}
        <div className="flex flex-1 overflow-hidden">
          {/* Sidebar */}
          <div className="w-60 bg-gradient-to-b from-gray-50 to-white dark:from-gray-900 dark:to-gray-900 border-r border-gray-200 dark:border-gray-800 p-4 overflow-y-auto">
             <nav className="space-y-1">
               {categories.map((cat) => (
                 <button
                   key={cat.name}
                   onClick={() => setSelectedCategory(cat.name)}
                   className={`w-full text-left px-4 py-3 rounded-lg transition-all ${
                     selectedCategory === cat.name
                       ? 'bg-purple-100 dark:bg-purple-900/40 text-purple-700 dark:text-purple-300'
                       : 'text-gray-700 dark:text-gray-300 hover:bg-gray-100 dark:hover:bg-gray-800'
                   }`}
                 >
                   <div className="flex items-center gap-3">
                     <span className={selectedCategory === cat.name ? 'text-purple-600 dark:text-purple-400' : 'text-gray-500'}>
                       {cat.icon}
                     </span>
                     <span className="font-medium">{cat.name}</span>
                   </div>
                 </button>
               ))}
             </nav>
          </div>

          {/* Options Area */}
          <div className="flex-1 flex flex-col overflow-hidden bg-white dark:bg-gray-900">
            {currentCategory && (
              <>
                 <div className="px-6 py-4 border-b border-gray-200 dark:border-gray-800 flex items-center justify-between">
                   <div className="flex items-center gap-2">
                     <span className="text-gray-400">{currentCategory.icon}</span>
                     <h3 className="text-lg font-bold text-gray-900 dark:text-white">{currentCategory.name}</h3>
                   </div>
                   <div className="flex gap-2">
                      <button onClick={() => handleSelectAll(currentCategory.name)} className="text-xs px-3 py-1.5 bg-purple-50 dark:bg-purple-900/20 text-purple-600 dark:text-purple-400 rounded-md hover:bg-purple-100 dark:hover:bg-purple-900/40 transition-colors">
                        全选
                      </button>
                      <button onClick={() => handleDeselectAll(currentCategory.name)} className="text-xs px-3 py-1.5 bg-gray-100 dark:bg-gray-800 text-gray-600 dark:text-gray-400 rounded-md hover:bg-gray-200 dark:hover:bg-gray-700 transition-colors">
                        清空
                      </button>
                   </div>
                 </div>

                 <div className="flex-1 overflow-y-auto p-6 space-y-4">
                    {currentCategory.options.map((opt) => (
                      <div key={opt.id} className={`p-4 rounded-xl border-2 transition-all ${opt.checked ? 'border-purple-200 dark:border-purple-800 bg-purple-50/50 dark:bg-purple-900/10' : 'border-gray-200 dark:border-gray-700 hover:border-gray-300'}`}>
                         <label className="flex items-start gap-3 cursor-pointer">
                            <div className="mt-1">
                              {opt.checked ? <CheckSquare className="w-5 h-5 text-purple-600 dark:text-purple-400" /> : <Square className="w-5 h-5 text-gray-400" />}
                            </div>
                            <input type="checkbox" checked={opt.checked} onChange={() => handleToggleOption(currentCategory.name, opt.id)} className="hidden" />
                            <div className="flex-1">
                               <div className="flex items-center gap-2 mb-1">
                                  <span className={`font-medium ${opt.checked ? 'text-purple-900 dark:text-purple-100' : 'text-gray-700 dark:text-gray-300'}`}>{opt.label}</span>
                                  {opt.risk && (
                                    <span className={`px-2 py-0.5 rounded text-xs ${getRiskColor(opt.risk)}`}>
                                      {getRiskLabel(opt.risk)}
                                    </span>
                                  )}
                                  {opt.size && (
                                    <span className="px-2 py-0.5 bg-gray-100 dark:bg-gray-700 text-gray-600 dark:text-gray-300 rounded text-xs">
                                      {opt.size}
                                    </span>
                                  )}
                               </div>
                               {opt.description && <p className="text-sm text-gray-500 dark:text-gray-400">{opt.description}</p>}
                            </div>
                         </label>

                         {/* Custom Path UI */}
                         {opt.id === 'path-custom' && opt.checked && (
                           <div className="mt-4 ml-8 p-4 bg-white dark:bg-gray-800 rounded-lg border border-gray-200 dark:border-gray-700">
                             <div className="flex gap-2 mb-3">
                               <input 
                                 type="text" 
                                 value={newPath}
                                 onChange={(e) => setNewPath(e.target.value)}
                                 placeholder="输入文件夹路径..."
                                 className="flex-1 px-3 py-2 border border-gray-300 dark:border-gray-600 rounded-lg text-sm bg-transparent dark:text-white"
                               />
                               <button 
                                 onClick={() => handleAddPath(currentCategory.name, opt.id)}
                                 disabled={!newPath.trim()}
                                 className="px-4 py-2 bg-purple-600 text-white rounded-lg text-sm hover:bg-purple-700 disabled:opacity-50"
                               >
                                 添加
                               </button>
                             </div>
                             {opt.customPaths && opt.customPaths.length > 0 && (
                               <div className="space-y-2">
                                 {opt.customPaths.map((path, idx) => (
                                   <div key={idx} className="flex items-center justify-between p-2 bg-gray-50 dark:bg-gray-700/50 rounded border border-gray-100 dark:border-gray-700">
                                     <div className="flex items-center gap-2 text-sm text-gray-600 dark:text-gray-300">
                                       <Folder className="w-4 h-4 text-purple-500" />
                                       {path}
                                     </div>
                                     <button onClick={() => handleRemovePath(currentCategory.name, opt.id, idx)} className="text-gray-400 hover:text-red-500">
                                       <Trash2 className="w-4 h-4" />
                                     </button>
                                   </div>
                                 ))}
                               </div>
                             )}
                           </div>
                         )}
                      </div>
                    ))}
                 </div>
              </>
            )}
          </div>
        </div>

        {/* Footer */}
        <div className="px-6 py-4 border-t border-gray-200 dark:border-gray-800 bg-gray-50 dark:bg-gray-800/50 flex justify-end gap-3">
          <button onClick={onClose} className="px-6 py-2 bg-white dark:bg-gray-800 border border-gray-300 dark:border-gray-600 text-gray-700 dark:text-gray-300 rounded-xl hover:bg-gray-50 dark:hover:bg-gray-700 transition-colors">取消</button>
          <button onClick={onClose} className="px-6 py-2 bg-gradient-to-r from-purple-600 to-indigo-600 text-white rounded-xl shadow-lg shadow-purple-500/30 hover:shadow-purple-500/40 transition-all">保存配置</button>
        </div>

      </motion.div>
    </div>
  );
}

// Icons
function SettingsIcon() { return <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M12.22 2h-.44a2 2 0 0 0-2 2v.18a2 2 0 0 1-1 1.73l-.43.25a2 2 0 0 1-2 0l-.15-.08a2 2 0 0 0-2.73.73l-.22.38a2 2 0 0 0 .73 2.73l.15.1a2 2 0 0 1 1 1.72v.51a2 2 0 0 1-1 1.74l-.15.09a2 2 0 0 0-.73 2.73l.22.38a2 2 0 0 0 2.73.73l.15-.08a2 2 0 0 1 2 0l.43.25a2 2 0 0 1 1 1.73V20a2 2 0 0 0 2 2h.44a2 2 0 0 0 2-2v-.18a2 2 0 0 1 1-1.73l.43-.25a2 2 0 0 1 2 0l.15.08a2 2 0 0 0 2.73-.73l.22-.39a2 2 0 0 0-.73-2.73l-.15-.1a2 2 0 0 1-1-1.72v-.51a2 2 0 0 1 1-1.74l.15-.09a2 2 0 0 0 .73-2.73l-.22-.38a2 2 0 0 0-2.73-.73l-.15.08a2 2 0 0 1-2 0l-.43-.25a2 2 0 0 1-1-1.73V4a2 2 0 0 0-2-2z"/><circle cx="12" cy="12" r="3"/></svg>; }
function BroomIcon() { return <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="m9.06 11.9 8.07-8.06a2.85 2.85 0 1 1 4.03 4.03l-8.06 8.08"/><path d="M7.07 14.94c-1.66 0-3 1.35-3 3.02 0 1.33-1.11 1.54-1.39 1.54"/><path d="M22 20.03c-2.7 2.7-5 2-7.36-.96-3.19-4.03-5.2-3.91-6.91-3.91H2"/></svg>; }
function SlidersIcon() { return <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><line x1="4" x2="20" y1="21" y2="21"/><line x1="20" x2="4" y1="3" y2="3"/><line x1="10" x2="10" y1="14" y2="21"/><line x1="4" x2="20" y1="14" y2="14"/><line x1="14" x2="14" y1="3" y2="14"/></svg>; }