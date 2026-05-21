import { Check, AlertCircle, RefreshCw } from 'lucide-react';
import { useState } from 'react';

export function Header() {
  const [everythingStatus, setEverythingStatus] = useState(true);
  const [databaseStatus, setDatabaseStatus] = useState(true);
  const [isReloading, setIsReloading] = useState(false);

  const handleDatabaseClick = () => {
    setIsReloading(true);
    // 模拟重新加载过程
    setTimeout(() => {
      setDatabaseStatus(true);
      setIsReloading(false);
    }, 1500);
  };

  return (
    <div className="bg-white dark:bg-gray-800 border-b border-gray-200 dark:border-gray-700 px-8 py-6 transition-colors">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-gray-900 dark:text-white">CleanTools - 系统清理工具</h1>
        </div>
        
        <div className="flex items-center gap-4">
          <button
            onClick={() => setEverythingStatus(!everythingStatus)}
            className={`flex items-center gap-2 px-4 py-2 rounded-lg border transition-all ${
              everythingStatus
                ? 'bg-green-50 dark:bg-green-900/20 border-green-200 dark:border-green-800 text-green-700 dark:text-green-400 hover:bg-green-100 dark:hover:bg-green-900/30 hover:border-green-300 dark:hover:border-green-700'
                : 'bg-red-50 dark:bg-red-900/20 border-red-200 dark:border-red-800 text-red-700 dark:text-red-400 hover:bg-red-100 dark:hover:bg-red-900/30 hover:border-red-300 dark:hover:border-red-700'
            }`}
          >
            {everythingStatus ? (
              <Check className="w-4 h-4" />
            ) : (
              <AlertCircle className="w-4 h-4" />
            )}
            <div className="flex flex-col items-start">
              <span className="text-sm">Everything</span>
              <span className="text-xs opacity-75">
                {everythingStatus ? '初始化成功' : '未连接'}
              </span>
            </div>
          </button>
          
          <button
            onClick={handleDatabaseClick}
            disabled={isReloading}
            className={`flex items-center gap-2 px-4 py-2 rounded-lg border transition-all ${
              databaseStatus && !isReloading
                ? 'bg-green-50 dark:bg-green-900/20 border-green-200 dark:border-green-800 text-green-700 dark:text-green-400 hover:bg-green-100 dark:hover:bg-green-900/30 hover:border-green-300 dark:hover:border-green-700'
                : isReloading
                ? 'bg-blue-50 dark:bg-blue-900/20 border-blue-200 dark:border-blue-800 text-blue-700 dark:text-blue-400'
                : 'bg-red-50 dark:bg-red-900/20 border-red-200 dark:border-red-800 text-red-700 dark:text-red-400 hover:bg-red-100 dark:hover:bg-red-900/30 hover:border-red-300 dark:hover:border-red-700'
            }`}
          >
            {isReloading ? (
              <RefreshCw className="w-4 h-4 animate-spin" />
            ) : databaseStatus ? (
              <Check className="w-4 h-4" />
            ) : (
              <AlertCircle className="w-4 h-4" />
            )}
            <div className="flex flex-col items-start">
              <span className="text-sm">数据库</span>
              <span className="text-xs opacity-75">
                {isReloading ? '加载中...' : databaseStatus ? '初始化成功' : '未连接'}
              </span>
            </div>
          </button>
        </div>
      </div>
    </div>
  );
}