import { Search, Trash2, FileText, HardDrive, AlertCircle, Check, Loader, ArrowUpDown, Filter, X, ChevronDown, ChevronRight, CheckSquare, Square, Folder, File } from 'lucide-react';
import { useState, useMemo } from 'react';
import { usePlugins } from '../../contexts/PluginContext';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../ui/select';

interface FileItem {
  path: string;
  size: string;
}

interface ScanResult {
  pluginName: string;
  categoryName: string;
  label: string;
  description: string;
  size: string;
  risk?: 'safe' | 'warning' | 'danger';
  fileType?: string;
  extension?: string;
  selected?: boolean;
  files?: FileItem[]; // 具体文件列表
}

type SortType = 'default' | 'fileType' | 'extension' | 'risk' | 'size';
type SortOrder = 'asc' | 'desc';

export function ScanClean() {
  const { getEnabledPluginOptions } = usePlugins();
  const [isScanning, setIsScanning] = useState(false);
  const [scanResults, setScanResults] = useState<ScanResult[]>([]);
  const [scanComplete, setScanComplete] = useState(false);
  const [selectedItems, setSelectedItems] = useState<Set<number>>(new Set());
  const [expandedPlugins, setExpandedPlugins] = useState<Set<string>>(new Set());
  const [expandedItems, setExpandedItems] = useState<Set<number>>(new Set()); // 展开的清理项
  
  // 排序状态
  const [sortType, setSortType] = useState<SortType>('default');
  const [sortOrder, setSortOrder] = useState<SortOrder>('desc');
  const [showFilters, setShowFilters] = useState(false);
  
  // 筛选状态
  const [selectedFileTypes, setSelectedFileTypes] = useState<string[]>([]);
  const [selectedExtensions, setSelectedExtensions] = useState<string[]>([]);
  const [selectedRisks, setSelectedRisks] = useState<string[]>([]);
  
  // 大小筛选
  const [minSize, setMinSize] = useState('');
  const [minUnit, setMinUnit] = useState<'MB' | 'GB' | 'TB'>('MB');
  const [maxSize, setMaxSize] = useState('');
  const [maxUnit, setMaxUnit] = useState<'MB' | 'GB' | 'TB'>('GB');

  const getFileExtension = (label: string): string => {
    const extensionMap: Record<string, string> = {
      '临时文件': '.tmp',
      '缓存': '.cache',
      '日志': '.log',
      '备份': '.bak',
      '历史': '.dat',
      'Cookies': '.cookie',
      '转储': '.dmp',
      '报告': '.wer',
      '更新': '.upd',
      '预读取': '.pf',
      '缩略图': '.db',
      'Office': '.tmp',
      '微信': '.dat',
      'QQ': '.dat',
      '钉钉': '.dat',
      '播放器': '.cache',
      'npm': '.tgz',
      'Yarn': '.tgz',
      'pnpm': '.tgz',
      'pip': '.whl',
      'Maven': '.jar',
      'Gradle': '.jar',
      'VS Code': '.vsix',
      'IntelliJ': '.jar',
      'Photoshop': '.psd',
      'Premiere': '.prproj',
      'Blender': '.blend',
    };
    
    for (const [key, ext] of Object.entries(extensionMap)) {
      if (label.includes(key)) return ext;
    }
    return '.dat';
  };

  const getFileType = (label: string, categoryName: string): string => {
    if (label.includes('缓存') || categoryName.includes('缓存')) return '缓存文件';
    if (label.includes('临时') || label.includes('temp')) return '临时文件';
    if (label.includes('日志') || label.includes('log')) return '日志文件';
    if (label.includes('备份') || label.includes('backup')) return '备份文件';
    if (label.includes('历史') || label.includes('history')) return '历史记录';
    if (label.includes('更新') || label.includes('update')) return '更新文件';
    if (label.includes('Cookies')) return 'Cookie文件';
    if (label.includes('转储') || label.includes('dump')) return '转储文件';
    if (label.includes('插件') || label.includes('扩展')) return '插件文件';
    if (label.includes('启动项')) return '启动项';
    return '其他文件';
  };

  // 生成模拟文件列表
  const generateMockFiles = (label: string, totalSize: string, extension: string): FileItem[] => {
    const files: FileItem[] = [];
    const fileCount = Math.floor(Math.random() * 15) + 5; // 5-20个文件
    const sizeInMB = sizeToMB(totalSize);
    const avgSize = sizeInMB / fileCount;

    const basePaths: Record<string, string> = {
      '临时文件': 'C:\\Windows\\Temp\\',
      '缓存': 'C:\\Users\\用户\\AppData\\Local\\Cache\\',
      '日志': 'C:\\ProgramData\\Logs\\',
      '回收站': 'C:\\$Recycle.Bin\\',
      '更新': 'C:\\Windows\\SoftwareDistribution\\',
      'Cookies': 'C:\\Users\\用户\\AppData\\Local\\Cookies\\',
      '历史': 'C:\\Users\\用户\\AppData\\Local\\History\\',
      '微信': 'C:\\Users\\用户\\Documents\\WeChat Files\\Cache\\',
      'QQ': 'C:\\Users\\用户\\Documents\\Tencent Files\\QQ\\Cache\\',
      'Chrome': 'C:\\Users\\用户\\AppData\\Local\\Google\\Chrome\\Cache\\',
      'Edge': 'C:\\Users\\用户\\AppData\\Local\\Microsoft\\Edge\\Cache\\',
      'Firefox': 'C:\\Users\\用户\\AppData\\Local\\Mozilla\\Firefox\\Cache\\',
      'Office': 'C:\\Users\\用户\\AppData\\Local\\Microsoft\\Office\\',
      'npm': 'C:\\Users\\用户\\AppData\\Roaming\\npm-cache\\',
      'Photoshop': 'C:\\Users\\用户\\AppData\\Roaming\\Adobe\\Photoshop\\',
    };

    let basePath = 'C:\\Temp\\';
    for (const [key, path] of Object.entries(basePaths)) {
      if (label.includes(key)) {
        basePath = path;
        break;
      }
    }

    for (let i = 0; i < fileCount; i++) {
      const variance = (Math.random() - 0.5) * avgSize;
      const fileSize = Math.max(0.1, avgSize + variance);
      const fileName = `file_${Math.random().toString(36).substring(2, 10)}${extension}`;
      
      files.push({
        path: `${basePath}${fileName}`,
        size: fileSize >= 1024 ? `${(fileSize / 1024).toFixed(2)} GB` : `${fileSize.toFixed(2)} MB`,
      });
    }

    return files;
  };

  const handleScan = () => {
    setIsScanning(true);
    setScanComplete(false);
    setSelectedItems(new Set());
    
    setTimeout(() => {
      const enabledOptions = getEnabledPluginOptions();
      
      const results: ScanResult[] = enabledOptions
        .filter(item => item.option.size)
        .map(item => {
          const label = item.option.label;
          const categoryName = item.categoryName;
          return {
            pluginName: item.pluginName,
            categoryName,
            label,
            description: item.option.description || '',
            size: item.option.size || '0 MB',
            risk: item.option.risk,
            fileType: getFileType(label, categoryName),
            extension: getFileExtension(label),
            selected: false,
            files: generateMockFiles(label, item.option.size || '0 MB', getFileExtension(label)), // 添加具体文件列表
          };
        });
      
      setScanResults(results);
      setIsScanning(false);
      setScanComplete(true);
      // 默认展开所有插件
      setExpandedPlugins(new Set(results.map(r => r.pluginName)));
    }, 2000);
  };

  const sizeToMB = (sizeStr: string): number => {
    const cleanSize = sizeStr.replace(/[~+\s]/g, '');
    const value = parseFloat(cleanSize);
    if (cleanSize.includes('TB')) return value * 1024 * 1024;
    if (cleanSize.includes('GB')) return value * 1024;
    if (cleanSize.includes('MB')) return value;
    if (cleanSize.includes('KB')) return value / 1024;
    return 0;
  };

  const availableFileTypes = useMemo(() => {
    return Array.from(new Set(scanResults.map(r => r.fileType).filter(Boolean))).sort();
  }, [scanResults]);

  const availableExtensions = useMemo(() => {
    return Array.from(new Set(scanResults.map(r => r.extension).filter(Boolean))).sort();
  }, [scanResults]);

  const filteredAndSortedResults = useMemo(() => {
    let results = [...scanResults];

    if (selectedFileTypes.length > 0) {
      results = results.filter(result => 
        result.fileType && selectedFileTypes.includes(result.fileType)
      );
    }

    if (selectedExtensions.length > 0) {
      results = results.filter(result => 
        result.extension && selectedExtensions.includes(result.extension)
      );
    }

    if (selectedRisks.length > 0) {
      results = results.filter(result => 
        result.risk && selectedRisks.includes(result.risk)
      );
    }

    if (minSize || maxSize) {
      const minMB = minSize ? parseFloat(minSize) * (minUnit === 'TB' ? 1024 * 1024 : minUnit === 'GB' ? 1024 : 1) : 0;
      const maxMB = maxSize ? parseFloat(maxSize) * (maxUnit === 'TB' ? 1024 * 1024 : maxUnit === 'GB' ? 1024 : 1) : Infinity;
      
      results = results.filter(result => {
        const sizeMB = sizeToMB(result.size);
        return sizeMB >= minMB && sizeMB <= maxMB;
      });
    }

    results.sort((a, b) => {
      let comparison = 0;

      switch (sortType) {
        case 'fileType':
          comparison = (a.fileType || '').localeCompare(b.fileType || '');
          break;
        case 'extension':
          comparison = (a.extension || '').localeCompare(b.extension || '');
          break;
        case 'risk':
          const riskOrder = { danger: 3, warning: 2, safe: 1 };
          comparison = (riskOrder[a.risk || 'safe'] || 0) - (riskOrder[b.risk || 'safe'] || 0);
          break;
        case 'size':
          comparison = sizeToMB(a.size) - sizeToMB(b.size);
          break;
        default:
          return 0;
      }

      return sortOrder === 'asc' ? comparison : -comparison;
    });

    return results;
  }, [scanResults, sortType, sortOrder, selectedFileTypes, selectedExtensions, selectedRisks, minSize, minUnit, maxSize, maxUnit]);

  const getTotalSize = (results: ScanResult[] = filteredAndSortedResults) => {
    let totalMB = 0;
    results.forEach(result => {
      totalMB += sizeToMB(result.size);
    });
    
    if (totalMB >= 1024 * 1024) {
      return `${(totalMB / 1024 / 1024).toFixed(1)} TB`;
    }
    if (totalMB >= 1024) {
      return `${(totalMB / 1024).toFixed(1)} GB`;
    }
    return `${totalMB.toFixed(0)} MB`;
  };

  const getSelectedSize = () => {
    let totalMB = 0;
    filteredAndSortedResults.forEach((result, index) => {
      if (selectedItems.has(index)) {
        totalMB += sizeToMB(result.size);
      }
    });
    
    if (totalMB >= 1024 * 1024) {
      return `${(totalMB / 1024 / 1024).toFixed(1)} TB`;
    }
    if (totalMB >= 1024) {
      return `${(totalMB / 1024).toFixed(1)} GB`;
    }
    return `${totalMB.toFixed(0)} MB`;
  };

  const groupedResults = filteredAndSortedResults.reduce((acc, result) => {
    const key = result.pluginName;
    if (!acc[key]) {
      acc[key] = [];
    }
    acc[key].push(result);
    return acc;
  }, {} as Record<string, ScanResult[]>);

  const handleSortChange = (newSortType: SortType) => {
    if (sortType === newSortType) {
      setSortOrder(sortOrder === 'asc' ? 'desc' : 'asc');
    } else {
      setSortType(newSortType);
      setSortOrder('desc');
    }
  };

  const clearAllFilters = () => {
    setSelectedFileTypes([]);
    setSelectedExtensions([]);
    setSelectedRisks([]);
    setMinSize('');
    setMaxSize('');
  };

  const getActiveFilterCount = () => {
    let count = 0;
    if (selectedFileTypes.length > 0) count++;
    if (selectedExtensions.length > 0) count++;
    if (selectedRisks.length > 0) count++;
    if (minSize || maxSize) count++;
    return count;
  };

  const togglePlugin = (pluginName: string) => {
    setExpandedPlugins(prev => {
      const newSet = new Set(prev);
      if (newSet.has(pluginName)) {
        newSet.delete(pluginName);
      } else {
        newSet.add(pluginName);
      }
      return newSet;
    });
  };

  const toggleItem = (index: number) => {
    setSelectedItems(prev => {
      const newSet = new Set(prev);
      if (newSet.has(index)) {
        newSet.delete(index);
      } else {
        newSet.add(index);
      }
      return newSet;
    });
  };

  const toggleItemExpand = (index: number, e: React.MouseEvent) => {
    e.stopPropagation(); // 阻止选中事件
    setExpandedItems(prev => {
      const newSet = new Set(prev);
      if (newSet.has(index)) {
        newSet.delete(index);
      } else {
        newSet.add(index);
      }
      return newSet;
    });
  };

  const toggleAllInPlugin = (pluginName: string) => {
    const pluginResults = groupedResults[pluginName];
    const allIndices = filteredAndSortedResults
      .map((result, index) => ({ result, index }))
      .filter(({ result }) => result.pluginName === pluginName)
      .map(({ index }) => index);
    
    const allSelected = allIndices.every(index => selectedItems.has(index));
    
    setSelectedItems(prev => {
      const newSet = new Set(prev);
      if (allSelected) {
        allIndices.forEach(index => newSet.delete(index));
      } else {
        allIndices.forEach(index => newSet.add(index));
      }
      return newSet;
    });
  };

  const selectAll = () => {
    setSelectedItems(new Set(filteredAndSortedResults.map((_, index) => index)));
  };

  const deselectAll = () => {
    setSelectedItems(new Set());
  };

  const getRiskIcon = (risk?: string) => {
    switch (risk) {
      case 'safe':
        return <Check className="w-7 h-7 text-green-600 dark:text-green-400" />;
      case 'warning':
        return <AlertCircle className="w-7 h-7 text-yellow-600 dark:text-yellow-400" />;
      case 'danger':
        return <AlertCircle className="w-7 h-7 text-red-600 dark:text-red-400" />;
      default:
        return <FileText className="w-7 h-7 text-gray-400 dark:text-gray-500" />;
    }
  };

  const getRiskBg = (risk?: string) => {
    switch (risk) {
      case 'safe':
        return 'bg-green-100 dark:bg-green-900/30';
      case 'warning':
        return 'bg-yellow-100 dark:bg-yellow-900/30';
      case 'danger':
        return 'bg-red-100 dark:bg-red-900/30';
      default:
        return 'bg-gray-100 dark:bg-gray-700/50';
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
        return '未知';
    }
  };

  return (
    <div className="p-8 h-full overflow-auto">
      <div className="max-w-6xl mx-auto">
        <div className="bg-gradient-to-br from-blue-50 via-white to-green-50 dark:from-blue-950/20 dark:via-gray-900 dark:to-emerald-950/20 rounded-2xl shadow-sm border border-gray-200 dark:border-gray-700 p-8 mb-6 transition-colors">
          <div className="text-center mb-8">
            <div className="inline-flex items-center justify-center w-20 h-20 bg-gradient-to-br from-blue-500 to-blue-600 rounded-2xl mb-4 shadow-lg">
              <Search className="w-10 h-10 text-white" />
            </div>
            <h2 className="text-gray-900 dark:text-white mb-2">系统扫描</h2>
            <p className="text-gray-600 dark:text-gray-400">根据已启用插件的配置扫描并清理系统垃圾文件</p>
          </div>

          <div className="flex justify-center">
            <button
              onClick={handleScan}
              disabled={isScanning}
              className="px-10 py-4 bg-gradient-to-r from-blue-600 to-blue-700 text-white rounded-xl hover:from-blue-700 hover:to-blue-800 disabled:from-gray-400 disabled:to-gray-500 transition-all shadow-lg shadow-blue-200 dark:shadow-blue-900/20 flex items-center gap-3"
            >
              {isScanning && <Loader className="w-6 h-6 animate-spin" />}
              <span className="text-lg">{isScanning ? '扫描中...' : '开始扫描'}</span>
            </button>
          </div>
        </div>

        {scanResults.length > 0 && (
          <div className="space-y-4">
            {/* 排序和筛选工具栏 */}
            <div className="bg-white dark:bg-gray-800 rounded-xl shadow-sm border border-gray-200 dark:border-gray-700 p-4 transition-colors">
              <div className="flex items-center justify-between flex-wrap gap-4">
                <div className="flex items-center gap-2 flex-wrap">
                  <ArrowUpDown className="w-5 h-5 text-gray-600 dark:text-gray-400" />
                  <span className="text-gray-700 dark:text-gray-300">排序：</span>
                  <div className="flex gap-2">
                    {[
                      { type: 'fileType', label: '文件类型' },
                      { type: 'extension', label: '后缀名' },
                      { type: 'risk', label: '风险等级' },
                      { type: 'size', label: '大小' },
                    ].map(({ type, label }) => (
                      <button
                        key={type}
                        onClick={() => handleSortChange(type as SortType)}
                        className={`px-3 py-1.5 rounded-lg text-sm transition-all ${
                          sortType === type
                            ? 'bg-blue-600 text-white shadow-md'
                            : 'bg-gray-100 dark:bg-gray-700 text-gray-700 dark:text-gray-300 hover:bg-gray-200 dark:hover:bg-gray-600'
                        }`}
                      >
                        {label} {sortType === type && (sortOrder === 'asc' ? '↑' : '↓')}
                      </button>
                    ))}
                  </div>
                </div>
                <button
                  onClick={() => setShowFilters(!showFilters)}
                  className={`flex items-center gap-2 px-4 py-2 rounded-lg text-sm transition-all ${
                    showFilters || getActiveFilterCount() > 0
                      ? 'bg-blue-600 text-white shadow-md'
                      : 'bg-gray-100 dark:bg-gray-700 text-gray-700 dark:text-gray-300 hover:bg-gray-200 dark:hover:bg-gray-600'
                  }`}
                >
                  <Filter className="w-4 h-4" />
                  筛选
                  {getActiveFilterCount() > 0 && (
                    <span className="bg-white text-blue-600 px-1.5 rounded-full text-xs font-medium">
                      {getActiveFilterCount()}
                    </span>
                  )}
                </button>
              </div>

              {showFilters && (
                <div className="pt-4 mt-4 border-t border-gray-200 dark:border-gray-700 space-y-4">
                  <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
                    {/* 文件类型筛选 */}
                    <div className="space-y-2">
                      <label className="text-sm font-medium text-gray-700 dark:text-gray-300">文件类型</label>
                      <Select
                        value={selectedFileTypes.length > 0 ? selectedFileTypes[0] : "all"}
                        onValueChange={(value) => setSelectedFileTypes(value === "all" ? [] : [value])}
                      >
                        <SelectTrigger className="w-full bg-white dark:bg-gray-700 border-gray-200 dark:border-gray-600">
                          <SelectValue placeholder="所有类型" />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="all">所有类型</SelectItem>
                          {availableFileTypes.map(fileType => (
                            <SelectItem key={fileType} value={fileType}>
                              {fileType}
                            </SelectItem>
                          ))}
                        </SelectContent>
                      </Select>
                    </div>

                    {/* 后缀名筛选 */}
                    <div className="space-y-2">
                      <label className="text-sm font-medium text-gray-700 dark:text-gray-300">文件后缀</label>
                      <Select
                        value={selectedExtensions.length > 0 ? selectedExtensions[0] : "all"}
                        onValueChange={(value) => setSelectedExtensions(value === "all" ? [] : [value])}
                      >
                        <SelectTrigger className="w-full bg-white dark:bg-gray-700 border-gray-200 dark:border-gray-600 font-mono">
                          <SelectValue placeholder="所有后缀" />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="all">所有后缀</SelectItem>
                          {availableExtensions.map(extension => (
                            <SelectItem key={extension} value={extension} className="font-mono">
                              {extension}
                            </SelectItem>
                          ))}
                        </SelectContent>
                      </Select>
                    </div>

                    {/* 风险等级筛选 */}
                    <div className="space-y-2">
                      <label className="text-sm font-medium text-gray-700 dark:text-gray-300">风险等级</label>
                      <Select
                        value={selectedRisks.length > 0 ? selectedRisks[0] : "all"}
                        onValueChange={(value) => setSelectedRisks(value === "all" ? [] : [value])}
                      >
                        <SelectTrigger className="w-full bg-white dark:bg-gray-700 border-gray-200 dark:border-gray-600">
                          <SelectValue placeholder="所有等级" />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="all">所有等级</SelectItem>
                          <SelectItem value="safe">
                            <div className="flex items-center gap-2 text-green-600 dark:text-green-400">
                              <Check className="w-4 h-4" />
                              <span>安全</span>
                            </div>
                          </SelectItem>
                          <SelectItem value="warning">
                            <div className="flex items-center gap-2 text-yellow-600 dark:text-yellow-400">
                              <AlertCircle className="w-4 h-4" />
                              <span>注意</span>
                            </div>
                          </SelectItem>
                          <SelectItem value="danger">
                            <div className="flex items-center gap-2 text-red-600 dark:text-red-400">
                              <AlertCircle className="w-4 h-4" />
                              <span>危险</span>
                            </div>
                          </SelectItem>
                        </SelectContent>
                      </Select>
                    </div>
                  </div>

                  {/* 大小筛选 */}
                  <div>
                    <label className="text-gray-700 dark:text-gray-300 mb-2 block">文件大小范围</label>
                    <div className="flex items-center gap-3 flex-wrap">
                      <input
                        type="number"
                        value={minSize}
                        onChange={(e) => setMinSize(e.target.value)}
                        placeholder="最小"
                        className="w-24 px-3 py-2 border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-700 dark:text-white rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
                      />
                      <select
                        value={minUnit}
                        onChange={(e) => setMinUnit(e.target.value as 'MB' | 'GB' | 'TB')}
                        className="px-3 py-2 border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-700 dark:text-white rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
                      >
                        <option value="MB">MB</option>
                        <option value="GB">GB</option>
                        <option value="TB">TB</option>
                      </select>
                      <span className="text-gray-400">-</span>
                      <input
                        type="number"
                        value={maxSize}
                        onChange={(e) => setMaxSize(e.target.value)}
                        placeholder="最大"
                        className="w-24 px-3 py-2 border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-700 dark:text-white rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
                      />
                      <select
                        value={maxUnit}
                        onChange={(e) => setMaxUnit(e.target.value as 'MB' | 'GB' | 'TB')}
                        className="px-3 py-2 border border-gray-300 dark:border-gray-600 bg-white dark:bg-gray-700 dark:text-white rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
                      >
                        <option value="MB">MB</option>
                        <option value="GB">GB</option>
                        <option value="TB">TB</option>
                      </select>
                    </div>
                    <div className="mt-3 flex gap-2 text-sm flex-wrap">
                      <span className="text-gray-500 dark:text-gray-400">快捷：</span>
                      {[
                        { label: '100MB-1GB', min: '100', minU: 'MB', max: '1', maxU: 'GB' },
                        { label: '1GB-10GB', min: '1', minU: 'GB', max: '10', maxU: 'GB' },
                        { label: '10GB-1TB', min: '10', minU: 'GB', max: '1', maxU: 'TB' },
                        { label: '>1GB', min: '1', minU: 'GB', max: '', maxU: 'GB' },
                      ].map(({ label, min, minU, max, maxU }) => (
                        <button
                          key={label}
                          onClick={() => {
                            setMinSize(min);
                            setMinUnit(minU as 'MB' | 'GB' | 'TB');
                            setMaxSize(max);
                            setMaxUnit(maxU as 'MB' | 'GB' | 'TB');
                          }}
                          className="px-3 py-1.5 bg-gray-100 dark:bg-gray-700 rounded-lg hover:bg-gray-200 dark:hover:bg-gray-600 transition-colors text-gray-700 dark:text-gray-300"
                        >
                          {label}
                        </button>
                      ))}
                    </div>
                  </div>

                  {getActiveFilterCount() > 0 && (
                    <div className="pt-3 border-t border-gray-200 dark:border-gray-700">
                      <button
                        onClick={clearAllFilters}
                        className="w-full px-4 py-2.5 bg-gray-100 dark:bg-gray-700 text-gray-700 dark:text-gray-300 rounded-lg hover:bg-gray-200 dark:hover:bg-gray-600 transition-colors flex items-center justify-center gap-2"
                      >
                        <X className="w-4 h-4" />
                        清除所有筛选 ({getActiveFilterCount()})
                      </button>
                    </div>
                  )}
                </div>
              )}
            </div>

            {/* 统计信息和操作栏 */}
            <div className="bg-gradient-to-r from-blue-50 via-white to-green-50 dark:from-blue-950/30 dark:via-gray-900 dark:to-emerald-950/30 rounded-xl border border-blue-200 dark:border-blue-900/50 p-5 shadow-sm transition-colors">
              <div className="flex items-center justify-between flex-wrap gap-4">
                <div className="flex items-center gap-4">
                  <div className="w-14 h-14 bg-gradient-to-br from-blue-500 to-blue-600 rounded-xl flex items-center justify-center shadow-lg">
                    <HardDrive className="w-7 h-7 text-white" />
                  </div>
                  <div>
                    <p className="text-gray-900 dark:text-white text-lg mb-1">
                      {selectedItems.size > 0 ? `已选择 ${selectedItems.size} 项` : '可释放空间'}
                    </p>
                    <p className="text-blue-600 dark:text-blue-400 text-sm">
                      {getActiveFilterCount() > 0 
                        ? `筛选后 ${filteredAndSortedResults.length} 个清理项` 
                        : `扫描到 ${scanResults.length} 个清理项`}
                    </p>
                  </div>
                </div>

                <div className="flex items-center gap-3">
                  {selectedItems.size > 0 && (
                    <div className="text-right mr-2">
                      <p className="text-2xl text-green-600 dark:text-green-400">{getSelectedSize()}</p>
                    </div>
                  )}
                  {selectedItems.size === 0 && (
                    <div className="text-right mr-2">
                      <p className="text-3xl text-green-600 dark:text-green-400">{getTotalSize()}</p>
                    </div>
                  )}

                  {selectedItems.size > 0 ? (
                    <>
                      <button
                        onClick={deselectAll}
                        className="px-4 py-2.5 bg-white dark:bg-gray-800 border border-gray-300 dark:border-gray-600 text-gray-700 dark:text-gray-300 rounded-lg hover:bg-gray-50 dark:hover:bg-gray-700 transition-colors"
                      >
                        取消选择
                      </button>
                      <button className="flex items-center gap-2 px-6 py-2.5 bg-gradient-to-r from-red-600 to-red-700 text-white rounded-lg hover:from-red-700 hover:to-red-800 transition-all shadow-lg shadow-red-200 dark:shadow-red-900/20">
                        <Trash2 className="w-5 h-5" />
                        清理选中项
                      </button>
                    </>
                  ) : (
                    <>
                      <button
                        onClick={selectAll}
                        className="px-4 py-2.5 bg-white dark:bg-gray-800 border border-gray-300 dark:border-gray-600 text-gray-700 dark:text-gray-300 rounded-lg hover:bg-gray-50 dark:hover:bg-gray-700 transition-colors"
                      >
                        全选
                      </button>
                      <button className="flex items-center gap-2 px-6 py-2.5 bg-gradient-to-r from-red-600 to-red-700 text-white rounded-lg hover:from-red-700 hover:to-red-800 transition-all shadow-lg shadow-red-200 dark:shadow-red-900/20">
                        <Trash2 className="w-5 h-5" />
                        清理全部
                      </button>
                    </>
                  )}
                </div>
              </div>
            </div>

            {/* 扫描结果列表 */}
            {Object.keys(groupedResults).length > 0 ? (
              <div className="space-y-3">
                {Object.entries(groupedResults).map(([pluginName, results]) => {
                  const isExpanded = expandedPlugins.has(pluginName);
                  const pluginIndices = filteredAndSortedResults
                    .map((r, i) => ({ r, i }))
                    .filter(({ r }) => r.pluginName === pluginName)
                    .map(({ i }) => i);
                  const selectedCount = pluginIndices.filter(i => selectedItems.has(i)).length;
                  const allSelected = pluginIndices.length > 0 && selectedCount === pluginIndices.length;
                  const someSelected = selectedCount > 0 && !allSelected;

                  return (
                    <div key={pluginName} className="bg-white dark:bg-gray-800 rounded-xl shadow-sm border border-gray-200 dark:border-gray-700 overflow-hidden transition-colors">
                      {/* 插件头部 */}
                      <div className="px-5 py-4 bg-gradient-to-r from-gray-50 to-white dark:from-gray-750 dark:to-gray-800 border-b border-gray-200 dark:border-gray-700">
                        <div className="flex items-center justify-between">
                          <div className="flex items-center gap-3">
                            <button
                              onClick={() => toggleAllInPlugin(pluginName)}
                              className="p-1 hover:bg-gray-200 dark:hover:bg-gray-600 rounded transition-colors"
                            >
                              {allSelected ? (
                                <CheckSquare className="w-5 h-5 text-blue-600 dark:text-blue-500" />
                              ) : someSelected ? (
                                <Square className="w-5 h-5 text-blue-400 fill-blue-100 dark:fill-blue-900/30" />
                              ) : (
                                <Square className="w-5 h-5 text-gray-400 dark:text-gray-500" />
                              )}
                            </button>
                            <button
                              onClick={() => togglePlugin(pluginName)}
                              className="flex items-center gap-2 hover:text-blue-600 dark:hover:text-blue-400 transition-colors"
                            >
                              {isExpanded ? (
                                <ChevronDown className="w-5 h-5 text-gray-500 dark:text-gray-400" />
                              ) : (
                                <ChevronRight className="w-5 h-5 text-gray-500 dark:text-gray-400" />
                              )}
                              <h3 className="text-gray-900 dark:text-white text-lg">{pluginName}</h3>
                            </button>
                          </div>
                          <div className="flex items-center gap-3">
                            {selectedCount > 0 && (
                              <span className="text-sm text-blue-600 dark:text-blue-400 bg-blue-50 dark:bg-blue-900/30 px-3 py-1 rounded-full">
                                已选 {selectedCount} 项
                              </span>
                            )}
                            <span className="text-sm text-gray-500 dark:text-gray-400 bg-gray-100 dark:bg-gray-700 px-3 py-1 rounded-full">
                              {results.length} 项
                            </span>
                          </div>
                        </div>
                      </div>

                      {/* 插件内容 */}
                      {isExpanded && (
                        <div className="divide-y divide-gray-100 dark:divide-gray-700">
                          {results.map((result, idx) => {
                            const globalIndex = filteredAndSortedResults.findIndex(
                              r => r === result
                            );
                            const isSelected = selectedItems.has(globalIndex);
                            const isItemExpanded = expandedItems.has(globalIndex);

                            return (
                              <div
                                key={`${result.pluginName}-${result.label}-${idx}`}
                                className={`transition-all ${
                                  isSelected ? 'bg-blue-50 dark:bg-blue-900/10' : ''
                                }`}
                              >
                                {/* 主清理项 */}
                                <div
                                  className="flex items-center gap-4 p-4 hover:bg-gray-50 dark:hover:bg-gray-750/50"
                                >
                                  <div className="flex-shrink-0">
                                    <button
                                      onClick={() => toggleItem(globalIndex)}
                                      className="p-1"
                                    >
                                      {isSelected ? (
                                        <CheckSquare className="w-6 h-6 text-blue-600 dark:text-blue-500" />
                                      ) : (
                                        <Square className="w-6 h-6 text-gray-400 dark:text-gray-500" />
                                      )}
                                    </button>
                                  </div>

                                  <div className={`flex-shrink-0 w-14 h-14 ${getRiskBg(result.risk)} rounded-xl flex items-center justify-center shadow-sm`}>
                                    {getRiskIcon(result.risk)}
                                  </div>

                                  <div className="flex-1 min-w-0">
                                    <div className="flex items-center gap-2 mb-2">
                                      <p className="text-gray-900 dark:text-white">{result.label}</p>
                                      {result.files && result.files.length > 0 && (
                                        <span className="text-xs text-gray-500 dark:text-gray-400 bg-gray-100 dark:bg-gray-700 px-2 py-0.5 rounded">
                                          {result.files.length} 个文件
                                        </span>
                                      )}
                                    </div>
                                    <div className="flex items-center gap-2 flex-wrap">
                                      <span className="text-xs text-gray-500 dark:text-gray-400 bg-gray-100 dark:bg-gray-700 px-2.5 py-1 rounded-md">
                                        {result.categoryName}
                                      </span>
                                      <span className="text-xs text-blue-600 dark:text-blue-400 bg-blue-50 dark:bg-blue-900/30 px-2.5 py-1 rounded-md">
                                        {result.fileType}
                                      </span>
                                      <span className="text-xs text-purple-600 dark:text-purple-400 bg-purple-50 dark:bg-purple-900/30 px-2.5 py-1 rounded-md font-mono">
                                        {result.extension}
                                      </span>
                                      <span className={`text-xs px-2.5 py-1 rounded-md ${
                                        result.risk === 'safe' ? 'text-green-700 dark:text-green-400 bg-green-50 dark:bg-green-900/30' :
                                        result.risk === 'warning' ? 'text-yellow-700 dark:text-yellow-400 bg-yellow-50 dark:bg-yellow-900/30' :
                                        result.risk === 'danger' ? 'text-red-700 dark:text-red-400 bg-red-50 dark:bg-red-900/30' :
                                        'text-gray-600 dark:text-gray-400 bg-gray-50 dark:bg-gray-700'
                                      }`}>
                                        {getRiskLabel(result.risk)}
                                      </span>
                                    </div>
                                    {result.description && (
                                      <p className="text-gray-500 dark:text-gray-400 text-sm mt-2">{result.description}</p>
                                    )}
                                  </div>

                                  <div className="flex items-center gap-3 flex-shrink-0">
                                    <span className="text-lg text-gray-900 dark:text-white min-w-[90px] text-right">
                                      {result.size}
                                    </span>
                                    {result.files && result.files.length > 0 && (
                                      <button
                                        onClick={(e) => toggleItemExpand(globalIndex, e)}
                                        className="p-2 hover:bg-gray-200 dark:hover:bg-gray-600 rounded-lg transition-colors"
                                        title="查看文件列表"
                                      >
                                        {isItemExpanded ? (
                                          <ChevronDown className="w-5 h-5 text-gray-600 dark:text-gray-400" />
                                        ) : (
                                          <ChevronRight className="w-5 h-5 text-gray-600 dark:text-gray-400" />
                                        )}
                                      </button>
                                    )}
                                  </div>
                                </div>

                                {/* 文件列表 */}
                                {isItemExpanded && result.files && result.files.length > 0 && (
                                  <div className="px-4 pb-4 pt-0 bg-gray-50 dark:bg-gray-800/50">
                                    <div className="ml-20 border-l-2 border-gray-200 dark:border-gray-700 pl-4">
                                      <div className="mb-2 flex items-center gap-2">
                                        <Folder className="w-4 h-4 text-blue-600 dark:text-blue-500" />
                                        <span className="text-sm text-gray-700 dark:text-gray-300">
                                          包含 {result.files.length} 个文件：
                                        </span>
                                      </div>
                                      <div className="space-y-1 max-h-60 overflow-y-auto">
                                        {result.files.map((file, fileIdx) => (
                                          <div
                                            key={fileIdx}
                                            className="flex items-center gap-2 p-2 bg-white dark:bg-gray-800 rounded-lg hover:bg-gray-100 dark:hover:bg-gray-700 transition-colors text-sm"
                                          >
                                            <File className="w-4 h-4 text-gray-400 dark:text-gray-500 flex-shrink-0" />
                                            <span className="text-gray-600 dark:text-gray-300 font-mono text-xs flex-1 truncate" title={file.path}>
                                              {file.path}
                                            </span>
                                            <span className="text-gray-500 dark:text-gray-400 text-xs flex-shrink-0">
                                              {file.size}
                                            </span>
                                          </div>
                                        ))}
                                      </div>
                                    </div>
                                  </div>
                                )}
                              </div>
                            );
                          })}
                        </div>
                      )}
                    </div>
                  );
                })}
              </div>
            ) : (
              <div className="bg-white dark:bg-gray-800 rounded-xl shadow-sm border border-gray-200 dark:border-gray-700 p-16 text-center">
                <div className="inline-flex items-center justify-center w-20 h-20 bg-yellow-100 dark:bg-yellow-900/20 rounded-2xl mb-4">
                  <Filter className="w-10 h-10 text-yellow-600 dark:text-yellow-500" />
                </div>
                <h3 className="text-gray-900 dark:text-white text-xl mb-2">没有符合条件的结果</h3>
                <p className="text-gray-600 dark:text-gray-400 mb-6">请调整筛选条件或清除所有筛选</p>
                <button
                  onClick={clearAllFilters}
                  className="px-6 py-3 bg-blue-600 text-white rounded-lg hover:bg-blue-700 transition-colors shadow-lg"
                >
                  清除所有筛选
                </button>
              </div>
            )}
          </div>
        )}

        {scanComplete && scanResults.length === 0 && (
          <div className="bg-gradient-to-br from-green-50 via-white to-blue-50 dark:from-green-900/20 dark:via-gray-800 dark:to-blue-900/20 rounded-2xl shadow-sm border border-gray-200 dark:border-gray-700 p-16 text-center">
            <div className="inline-flex items-center justify-center w-20 h-20 bg-gradient-to-br from-green-500 to-green-600 rounded-2xl mb-4 shadow-lg">
              <Check className="w-10 h-10 text-white" />
            </div>
            <h3 className="text-gray-900 dark:text-white text-xl mb-2">系统很干净！</h3>
            <p className="text-gray-600 dark:text-gray-400 mb-2">没有找到需要清理的文件</p>
            <p className="text-gray-500 dark:text-gray-500 text-sm">提示：请在官方插件中启用并配置清理项</p>
          </div>
        )}
      </div>
    </div>
  );
}