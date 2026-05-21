import { X, CheckSquare, Square, Info, HardDrive, FileText, FolderPlus, Trash2, Folder } from 'lucide-react';
import { useState } from 'react';
import { motion, useDragControls } from 'motion/react';
import { usePlugins } from '../contexts/PluginContext';

interface Option {
  id: string;
  label: string;
  checked: boolean;
  description?: string;
  size?: string;
  risk?: 'safe' | 'warning' | 'danger';
  customPaths?: string[]; // 自定义路径列表
}

interface Category {
  name: string;
  icon?: string;
  options: Option[];
}

interface Plugin {
  id: string;
  name: string;
  description: string;
  enabled: boolean;
  categories: Category[];
}

interface PluginConfigModalProps {
  plugin: Plugin;
  onClose: () => void;
}

export function PluginConfigModal({ plugin, onClose }: PluginConfigModalProps) {
  const { updatePluginConfig } = usePlugins();
  const [selectedCategory, setSelectedCategory] = useState(plugin.categories[0]?.name || '');
  const [options, setOptions] = useState(plugin.categories);
  const [newPath, setNewPath] = useState('');
  const [isDragging, setIsDragging] = useState(false);
  const controls = useDragControls();

  const handleToggleOption = (categoryName: string, optionId: string) => {
    setOptions(
      options.map((category) =>
        category.name === categoryName
          ? {
              ...category,
              options: category.options.map((opt: any) =>
                opt.id === optionId ? { ...opt, checked: !opt.checked } : opt
              ),
            }
          : category
      )
    );
  };

  const handleSelectAll = (categoryName: string) => {
    setOptions(
      options.map((category) =>
        category.name === categoryName
          ? {
              ...category,
              options: category.options.map((opt: any) => ({ ...opt, checked: true })),
            }
          : category
      )
    );
  };

  const handleDeselectAll = (categoryName: string) => {
    setOptions(
      options.map((category) =>
        category.name === categoryName
          ? {
              ...category,
              options: category.options.map((opt: any) => ({ ...opt, checked: false })),
            }
          : category
      )
    );
  };

  const handleAddPath = (categoryName: string, optionId: string) => {
    if (!newPath.trim()) return;
    
    setOptions(
      options.map((category) =>
        category.name === categoryName
          ? {
              ...category,
              options: category.options.map((opt: any) =>
                opt.id === optionId
                  ? { 
                      ...opt, 
                      customPaths: [...(opt.customPaths || []), newPath.trim()]
                    }
                  : opt
              ),
            }
          : category
      )
    );
    setNewPath('');
  };

  const handleRemovePath = (categoryName: string, optionId: string, pathIndex: number) => {
    setOptions(
      options.map((category) =>
        category.name === categoryName
          ? {
              ...category,
              options: category.options.map((opt: any) =>
                opt.id === optionId
                  ? {
                      ...opt,
                      customPaths: (opt.customPaths || []).filter((_: string, i: number) => i !== pathIndex)
                    }
                  : opt
              ),
            }
          : category
      )
    );
  };

  const handleDragOver = (e: React.DragEvent) => {
    e.preventDefault();
    e.stopPropagation();
    setIsDragging(true);
  };

  const handleDragLeave = (e: React.DragEvent) => {
    e.preventDefault();
    e.stopPropagation();
    setIsDragging(false);
  };

  const handleDrop = (e: React.DragEvent, categoryName: string, optionId: string) => {
    e.preventDefault();
    e.stopPropagation();
    setIsDragging(false);

    // 注意：在实际桌面应用中，可以获取拖放的文件路径
    // 在Web环境中，我们只能获取文件对象，这里作为演示
    const items = e.dataTransfer.items;
    if (items) {
      for (let i = 0; i < items.length; i++) {
        const item = items[i];
        if (item.kind === 'file') {
          const file = item.getAsFile();
          if (file) {
            // 在桌面应用中，这里应该获取真实的文件系统路径
            // 目前作为演示，我们使用文件名
            const demoPath = `C:\\拖放的文件夹\\${file.name}`;
            setOptions(
              options.map((category) =>
                category.name === categoryName
                  ? {
                      ...category,
                      options: category.options.map((opt: any) =>
                        opt.id === optionId
                          ? { 
                              ...opt, 
                              customPaths: [...(opt.customPaths || []), demoPath]
                            }
                          : opt
                      ),
                    }
                  : category
              )
            );
          }
        }
      }
    }
  };

  const handleSave = () => {
    updatePluginConfig(plugin.id, options);
    onClose();
  };

  const currentCategory = options.find((cat) => cat.name === selectedCategory);

  // 计算统计信息
  const getTotalStats = () => {
    let totalSelected = 0;
    let totalOptions = 0;
    let estimatedSize = 0;

    options.forEach((category) => {
      category.options.forEach((opt: Option) => {
        totalOptions++;
        if (opt.checked) {
          totalSelected++;
          if (opt.size) {
            const sizeStr = opt.size.replace(/[~+\s]/g, '');
            const value = parseFloat(sizeStr);
            if (sizeStr.includes('GB')) {
              estimatedSize += value * 1024;
            } else if (sizeStr.includes('MB')) {
              estimatedSize += value;
            }
          }
        }
      });
    });

    return { totalSelected, totalOptions, estimatedSize };
  };

  const stats = getTotalStats();
  const categoryStats = currentCategory ? {
    selected: currentCategory.options.filter((opt: Option) => opt.checked).length,
    total: currentCategory.options.length,
  } : { selected: 0, total: 0 };

  const getRiskColor = (risk?: string) => {
    switch (risk) {
      case 'safe':
        return 'text-green-600 bg-green-50 dark:bg-green-900/30 dark:text-green-400';
      case 'warning':
        return 'text-yellow-600 bg-yellow-50 dark:bg-yellow-900/30 dark:text-yellow-400';
      case 'danger':
        return 'text-red-600 bg-red-50 dark:bg-red-900/30 dark:text-red-400';
      default:
        return 'text-gray-600 bg-gray-50 dark:bg-gray-800 dark:text-gray-400';
    }
  };

  const getRiskLabel = (risk?: string) => {
    switch (risk) {
      case 'safe':
        return '安全';
      case 'warning':
        return '注意';
      case 'danger':
        return '危险';
      default:
        return '';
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
        {/* 标题栏 */}
        <div 
          onPointerDown={(e) => controls.start(e)}
          className="flex items-center justify-between px-6 py-5 border-b border-gray-200 dark:border-gray-800 bg-gradient-to-r from-blue-50 to-white dark:from-gray-900 dark:to-gray-900 cursor-move"
        >
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-blue-600 rounded-lg flex items-center justify-center">
              <FileText className="w-5 h-5 text-white" />
            </div>
            <div>
              <h2 className="text-gray-900 dark:text-white">{plugin.name}</h2>
              <p className="text-gray-500 dark:text-gray-400 text-sm">{plugin.description}</p>
            </div>
          </div>
          <button
            onClick={onClose}
            className="p-2 hover:bg-gray-100 dark:hover:bg-gray-800 rounded-lg transition-colors"
          >
            <X className="w-5 h-5 text-gray-500 dark:text-gray-400" />
          </button>
        </div>

        {/* 统计信息栏 */}
        <div className="px-6 py-4 bg-gray-50 dark:bg-gray-800/50 border-b border-gray-200 dark:border-gray-800">
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-6">
              <div className="flex items-center gap-2">
                <CheckSquare className="w-4 h-4 text-blue-600 dark:text-blue-400" />
                <span className="text-gray-600 dark:text-gray-400 text-sm">
                  已选择 <span className="text-blue-600 dark:text-blue-400">{stats.totalSelected}</span> / {stats.totalOptions} 项
                </span>
              </div>
              {stats.estimatedSize > 0 && (
                <div className="flex items-center gap-2">
                  <HardDrive className="w-4 h-4 text-green-600 dark:text-green-400" />
                  <span className="text-gray-600 dark:text-gray-400 text-sm">
                    预计清理 <span className="text-green-600 dark:text-green-400">
                      {stats.estimatedSize >= 1024 
                        ? `~${(stats.estimatedSize / 1024).toFixed(1)} GB` 
                        : `~${stats.estimatedSize.toFixed(0)} MB`}
                    </span>
                  </span>
                </div>
              )}
            </div>
          </div>
        </div>

        {/* 主内容区域 */}
        <div className="flex flex-1 overflow-hidden">
          {/* 左侧导航栏 */}
          <div className="w-60 bg-gradient-to-b from-gray-50 to-white dark:from-gray-900 dark:to-gray-900 border-r border-gray-200 dark:border-gray-800 p-4 overflow-y-auto">
            <nav className="space-y-1">
              {options.map((category) => {
                const selectedCount = category.options.filter((opt: Option) => opt.checked).length;
                const totalCount = category.options.length;
                
                return (
                  <button
                    key={category.name}
                    onClick={() => setSelectedCategory(category.name)}
                    className={`w-full text-left px-4 py-3 rounded-lg transition-all ${
                      selectedCategory === category.name
                        ? 'bg-blue-600 text-white shadow-lg shadow-blue-200 dark:shadow-blue-900/50'
                        : 'text-gray-700 dark:text-gray-300 hover:bg-gray-100 dark:hover:bg-gray-800'
                    }`}
                  >
                    <div className="flex items-center justify-between mb-1">
                      <div className="flex items-center gap-2">
                        <span className="text-lg">{category.icon}</span>
                        <span>{category.name}</span>
                      </div>
                    </div>
                    <div className={`text-xs ${selectedCategory === category.name ? 'text-blue-100' : 'text-gray-500 dark:text-gray-500'}`}>
                      {selectedCount} / {totalCount} 项
                    </div>
                  </button>
                );
              })}
            </nav>
          </div>

          {/* 右侧内容区域 */}
          <div className="flex-1 flex flex-col overflow-hidden bg-white dark:bg-gray-900">
            {currentCategory && (
              <>
                {/* 分类标题和操作 */}
                <div className="px-6 py-4 border-b border-gray-200 dark:border-gray-800 bg-white dark:bg-gray-900">
                  <div className="flex items-center justify-between">
                    <div className="flex items-center gap-3">
                      <span className="text-2xl">{currentCategory.icon}</span>
                      <div>
                        <h3 className="text-gray-900 dark:text-white">{currentCategory.name}</h3>
                        <p className="text-gray-500 dark:text-gray-400 text-sm">
                          {categoryStats.selected} / {categoryStats.total} 项已选择
                        </p>
                      </div>
                    </div>
                    <div className="flex gap-2">
                      <button
                        onClick={() => handleSelectAll(currentCategory.name)}
                        className="px-3 py-1.5 text-sm text-blue-600 dark:text-blue-400 hover:bg-blue-50 dark:hover:bg-blue-900/30 rounded-lg transition-colors"
                      >
                        全选
                      </button>
                      <button
                        onClick={() => handleDeselectAll(currentCategory.name)}
                        className="px-3 py-1.5 text-sm text-gray-600 dark:text-gray-400 hover:bg-gray-100 dark:hover:bg-gray-800 rounded-lg transition-colors"
                      >
                        取消全选
                      </button>
                    </div>
                  </div>
                </div>

                {/* 选项列表 */}
                <div className="flex-1 overflow-y-auto p-6">
                  <div className="space-y-3">
                    {currentCategory.options.map((option: Option) => (
                      <div key={option.id}>
                        <label
                          className={`flex items-start gap-4 p-4 rounded-xl cursor-pointer transition-all border-2 ${
                            option.checked
                              ? 'bg-blue-50 dark:bg-blue-900/10 border-blue-200 dark:border-blue-700 hover:bg-blue-100 dark:hover:bg-blue-900/20'
                              : 'bg-white dark:bg-gray-800 border-gray-200 dark:border-gray-700 hover:border-gray-300 dark:hover:border-gray-600 hover:shadow-sm'
                          }`}
                        >
                          <div className="pt-0.5">
                            {option.checked ? (
                              <CheckSquare className="w-5 h-5 text-blue-600 dark:text-blue-400" />
                            ) : (
                              <Square className="w-5 h-5 text-gray-400 dark:text-gray-500" />
                            )}
                          </div>
                          
                          <input
                            type="checkbox"
                            checked={option.checked}
                            onChange={() => handleToggleOption(currentCategory.name, option.id)}
                            className="sr-only"
                          />
                          
                          <div className="flex-1 min-w-0">
                            <div className="flex items-center gap-2 mb-1">
                              <span className={`${option.checked ? 'text-gray-900 dark:text-white' : 'text-gray-700 dark:text-gray-300'}`}>
                                {option.label}
                              </span>
                              {option.risk && (
                                <span className={`px-2 py-0.5 rounded text-xs ${getRiskColor(option.risk)}`}>
                                  {getRiskLabel(option.risk)}
                                </span>
                              )}
                              {option.size && (
                                <span className="px-2 py-0.5 bg-gray-100 dark:bg-gray-700 text-gray-600 dark:text-gray-300 rounded text-xs">
                                  {option.size}
                                </span>
                              )}
                            </div>
                            {option.description && (
                              <p className="text-gray-500 dark:text-gray-400 text-sm">{option.description}</p>
                            )}
                          </div>
                        </label>

                        {/* 自定义路径输入UI */}
                        {option.id === 'path-custom' && option.checked && (
                          <div className="mt-3 ml-9 p-4 bg-gradient-to-br from-blue-50 to-white dark:from-blue-900/10 dark:to-gray-800 rounded-lg border-2 border-blue-200 dark:border-blue-800">
                            <div className="flex items-center gap-2 mb-3">
                              <FolderPlus className="w-4 h-4 text-blue-600 dark:text-blue-400" />
                              <h4 className="text-gray-900 dark:text-white">自定义扫描路径</h4>
                            </div>

                            {/* 添加路径输入框 */}
                            <div className="flex gap-2 mb-3">
                              <input
                                type="text"
                                value={newPath}
                                onChange={(e) => setNewPath(e.target.value)}
                                placeholder="输入路径，例如：C:\Users\用户名\Documents"
                                className="flex-1 px-3 py-2 border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-700 text-gray-900 dark:text-white rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-blue-500 placeholder-gray-400 dark:placeholder-gray-500"
                                onKeyPress={(e) => {
                                  if (e.key === 'Enter') {
                                    handleAddPath(currentCategory.name, option.id);
                                  }
                                }}
                              />
                              <button
                                onClick={() => handleAddPath(currentCategory.name, option.id)}
                                disabled={!newPath.trim()}
                                className="px-4 py-2 bg-blue-600 hover:bg-blue-700 dark:bg-blue-600 dark:hover:bg-blue-700 text-white rounded-lg disabled:bg-gray-300 dark:disabled:bg-gray-700 disabled:cursor-not-allowed transition-colors flex items-center gap-2"
                              >
                                <FolderPlus className="w-4 h-4" />
                                添加
                              </button>
                            </div>

                            {/* 路径列表 */}
                            {option.customPaths && option.customPaths.length > 0 ? (
                              <div className="space-y-2">
                                <p className="text-sm text-gray-600 dark:text-gray-400 mb-2">
                                  已添加 {option.customPaths.length} 个路径：
                                </p>
                                {option.customPaths.map((path: string, idx: number) => (
                                  <div
                                    key={idx}
                                    className="flex items-center gap-2 p-2 bg-white dark:bg-gray-800 rounded-lg border border-gray-200 dark:border-gray-700 hover:border-blue-300 dark:hover:border-blue-600 transition-colors"
                                  >
                                    <Folder className="w-4 h-4 text-blue-600 dark:text-blue-400 flex-shrink-0" />
                                    <span className="flex-1 text-sm text-gray-700 dark:text-gray-300 font-mono truncate" title={path}>
                                      {path}
                                    </span>
                                    <button
                                      onClick={() => handleRemovePath(currentCategory.name, option.id, idx)}
                                      className="p-1 hover:bg-red-50 dark:hover:bg-red-900/30 rounded transition-colors"
                                      title="删除此路径"
                                    >
                                      <Trash2 className="w-4 h-4 text-red-500 dark:text-red-400" />
                                    </button>
                                  </div>
                                ))}
                              </div>
                            ) : (
                              <div 
                                className={`text-center py-6 text-gray-500 dark:text-gray-400 text-sm bg-white dark:bg-gray-800 rounded-lg border-2 border-dashed transition-all ${
                                  isDragging 
                                    ? 'border-blue-400 dark:border-blue-500 bg-blue-50 dark:bg-blue-900/20' 
                                    : 'border-gray-300 dark:border-gray-600'
                                }`}
                                onDragOver={handleDragOver}
                                onDragLeave={handleDragLeave}
                                onDrop={(e) => handleDrop(e, currentCategory.name, option.id)}
                              >
                                <Folder className={`w-8 h-8 mx-auto mb-2 transition-colors ${
                                  isDragging ? 'text-blue-400' : 'text-gray-300 dark:text-gray-600'
                                }`} />
                                <p className="mb-1">暂无自定义路径，请在上方输入框中添加</p>
                                <p className="text-xs text-gray-400 dark:text-gray-500">或者拖动文件夹进来</p>
                              </div>
                            )}

                            {/* 快捷路径按钮 */}
                            <div className="mt-3 pt-3 border-t border-blue-200 dark:border-blue-800">
                              <p className="text-xs text-gray-600 dark:text-gray-400 mb-2">常用路径：</p>
                              <div className="flex flex-wrap gap-2">
                                {[
                                  'C:\\Users\\用户名\\Desktop',
                                  'C:\\Users\\用户名\\Documents',
                                  'C:\\Users\\用户名\\Downloads',
                                  'D:\\',
                                  'C:\\Program Files',
                                ].map((path) => (
                                  <button
                                    key={path}
                                    onClick={() => setNewPath(path)}
                                    className="px-2.5 py-1 bg-white dark:bg-gray-700 border border-gray-300 dark:border-gray-600 text-gray-700 dark:text-gray-300 rounded text-xs hover:bg-blue-50 dark:hover:bg-blue-900/30 hover:border-blue-300 dark:hover:border-blue-500 transition-colors"
                                  >
                                    {path}
                                  </button>
                                ))}
                              </div>
                            </div>
                          </div>
                        )}
                      </div>
                    ))}
                  </div>
                </div>
              </>
            )}
          </div>
        </div>

        {/* 底部按钮 */}
        <div className="flex items-center justify-between px-6 py-4 border-t border-gray-200 dark:border-gray-800 bg-gray-50 dark:bg-gray-800/50 rounded-b-2xl">
          <div className="flex items-center gap-2 text-sm text-gray-500 dark:text-gray-400">
            <Info className="w-4 h-4" />
            <span>配置将在下次扫描时生效</span>
          </div>
          <div className="flex items-center gap-3">
            <button
              onClick={onClose}
              className="px-6 py-2.5 text-gray-700 dark:text-gray-200 bg-white dark:bg-gray-800 border border-gray-300 dark:border-gray-600 rounded-lg hover:bg-gray-50 dark:hover:bg-gray-700 transition-colors"
            >
              取消
            </button>
            <button
              onClick={handleSave}
              className="px-6 py-2.5 bg-blue-600 text-white rounded-lg hover:bg-blue-700 dark:hover:bg-blue-500 transition-colors shadow-lg shadow-blue-200 dark:shadow-blue-900/30"
            >
              保存配置
            </button>
          </div>
        </div>
      </motion.div>
    </div>
  );
}