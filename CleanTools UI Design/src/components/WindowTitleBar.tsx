import { Minus, Square, X, Sparkles } from 'lucide-react';
import { useState } from 'react';

export function WindowTitleBar() {
  const [isMaximized, setIsMaximized] = useState(false);

  const handleMinimize = () => {
    console.log('最小化窗口');
  };

  const handleMaximize = () => {
    setIsMaximized(!isMaximized);
    console.log(isMaximized ? '还原窗口' : '最大化窗口');
  };

  const handleClose = () => {
    console.log('关闭窗口');
  };

  return (
    <div className="h-8 bg-white dark:bg-gray-800 border-b border-gray-200 dark:border-gray-700 flex items-center justify-between select-none transition-colors">
      {/* 左侧：应用图标和标题 */}
      <div className="flex items-center gap-2 px-3">
        <div className="w-4 h-4 bg-gradient-to-br from-blue-500 to-blue-600 rounded flex items-center justify-center">
          <Sparkles className="w-2.5 h-2.5 text-white" />
        </div>
        <span className="text-gray-700 dark:text-gray-300 text-sm">CleanTools</span>
      </div>

      {/* 右侧：窗口控制按钮 */}
      <div className="flex">
        <button
          onClick={handleMinimize}
          className="w-12 h-8 flex items-center justify-center hover:bg-gray-100 dark:hover:bg-gray-700 transition-colors"
          title="最小化"
        >
          <Minus className="w-4 h-4 text-gray-600 dark:text-gray-400" />
        </button>
        <button
          onClick={handleMaximize}
          className="w-12 h-8 flex items-center justify-center hover:bg-gray-100 dark:hover:bg-gray-700 transition-colors"
          title={isMaximized ? '还原' : '最大化'}
        >
          <Square className="w-3.5 h-3.5 text-gray-600 dark:text-gray-400" />
        </button>
        <button
          onClick={handleClose}
          className="w-12 h-8 flex items-center justify-center hover:bg-red-600 hover:text-white transition-colors"
          title="关闭"
        >
          <X className="w-4 h-4 text-gray-600 dark:text-gray-400 group-hover:text-white" />
        </button>
      </div>
    </div>
  );
}