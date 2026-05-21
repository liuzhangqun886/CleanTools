import { Scan, Plug, Puzzle, Database, Settings, Brush, Sparkles, HelpCircle, Info } from 'lucide-react';
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from "./ui/tooltip";

interface SidebarProps {
  activeTab: string;
  setActiveTab: (tab: string) => void;
  isCollapsed?: boolean;
  toggleSidebar?: () => void;
}

export function Sidebar({ activeTab, setActiveTab, isCollapsed = false, toggleSidebar }: SidebarProps) {
  const menuItems = [
    { name: '扫描清理', icon: Scan },
    { name: '官方插件', icon: Plug },
    { name: '三方插件', icon: Puzzle },
    { name: '数据管理', icon: Database },
    { name: '软件设置', icon: Settings },
  ];

  const bottomItems = [
    { name: '软件帮助', icon: HelpCircle },
    { name: '关于我们', icon: Info },
  ];

  return (
    <div className="w-full h-full bg-white dark:bg-gray-800 flex flex-col transition-colors">
      <div 
        className={`flex items-center ${isCollapsed ? 'justify-center p-4' : 'p-6'} cursor-pointer select-none`}
        onDoubleClick={toggleSidebar}
        title="双击切换折叠状态"
      >
        {isCollapsed ? (
           <div className="w-8 h-8 bg-gradient-to-br from-blue-500 to-blue-600 rounded-lg flex items-center justify-center relative shadow-sm">
             <Brush className="w-5 h-5 text-white transform rotate-180" />
             <Sparkles className="w-3 h-3 text-yellow-200 absolute -top-1 -right-1" />
           </div>
        ) : (
          <h1 className="text-xl font-bold bg-clip-text text-transparent bg-gradient-to-r from-blue-600 to-indigo-600 dark:from-blue-400 dark:to-indigo-400 truncate">
            CleanTools
          </h1>
        )}
      </div>
      
      <TooltipProvider delayDuration={0}>
        <nav className={`flex-1 flex flex-col ${isCollapsed ? 'px-2' : 'px-3'}`}>
          <div className="space-y-1">
            {menuItems.map((item) => {
              const Icon = item.icon;
              const isActive = activeTab === item.name;
              
              const buttonContent = (
                <button
                  key={item.name}
                  onClick={() => setActiveTab(item.name)}
                  onDoubleClick={toggleSidebar}
                  className={`w-full flex items-center ${isCollapsed ? 'justify-center px-0 py-3' : 'gap-3 px-4 py-3'} rounded-lg transition-all duration-200 group ${
                    isActive
                      ? 'bg-blue-50 dark:bg-blue-900/30 text-blue-600 dark:text-blue-400'
                      : 'text-gray-700 dark:text-gray-300 hover:bg-gray-50 dark:hover:bg-gray-700/50'
                  }`}
                >
                  <Icon className={`w-5 h-5 flex-shrink-0 ${isCollapsed && !isActive ? 'text-gray-500 dark:text-gray-400 group-hover:text-gray-900 dark:group-hover:text-gray-200' : ''}`} />
                  {!isCollapsed && (
                    <span className="truncate">{item.name}</span>
                  )}
                </button>
              );

              if (isCollapsed) {
                return (
                  <Tooltip key={item.name}>
                    <TooltipTrigger asChild>
                      {buttonContent}
                    </TooltipTrigger>
                    <TooltipContent side="right" className="bg-gray-900 text-white border-gray-800 ml-2">
                      {item.name}
                    </TooltipContent>
                  </Tooltip>
                );
              }

              return buttonContent;
            })}
          </div>
          
          <div className="mt-auto pt-4 space-y-1">
            <div className={`h-px bg-gray-200 dark:bg-gray-700 mb-4 ${isCollapsed ? 'mx-2' : 'mx-4'}`} />
            {bottomItems.map((item) => {
              const Icon = item.icon;
              const isActive = activeTab === item.name;
              
              const buttonContent = (
                <button
                  key={item.name}
                  onClick={() => setActiveTab(item.name)}
                  onDoubleClick={toggleSidebar}
                  className={`w-full flex items-center ${isCollapsed ? 'justify-center px-0 py-3' : 'gap-3 px-4 py-3'} rounded-lg transition-all duration-200 group ${
                    isActive
                      ? 'bg-blue-50 dark:bg-blue-900/30 text-blue-600 dark:text-blue-400'
                      : 'text-gray-600 dark:text-gray-400 hover:bg-gray-50 dark:hover:bg-gray-700/50 hover:text-gray-900 dark:hover:text-gray-200'
                  }`}
                >
                  <Icon className={`w-5 h-5 flex-shrink-0 ${isActive ? '' : 'text-gray-500 dark:text-gray-400 group-hover:text-gray-900 dark:group-hover:text-gray-200'}`} />
                  {!isCollapsed && (
                    <span className="truncate">{item.name}</span>
                  )}
                </button>
              );

              if (isCollapsed) {
                return (
                  <Tooltip key={item.name}>
                    <TooltipTrigger asChild>
                      {buttonContent}
                    </TooltipTrigger>
                    <TooltipContent side="right" className="bg-gray-900 text-white border-gray-800 ml-2">
                      {item.name}
                    </TooltipContent>
                  </Tooltip>
                );
              }

              return buttonContent;
            })}
          </div>
        </nav>
      </TooltipProvider>
      
      <div 
        className={`border-t border-gray-200 dark:border-gray-700 ${isCollapsed ? 'p-2 flex justify-center mt-2' : 'p-4 mt-2'} cursor-pointer`}
        onDoubleClick={toggleSidebar}
      >
        <div className="text-gray-500 dark:text-gray-400 text-sm overflow-hidden whitespace-nowrap">
          {isCollapsed ? (
            <span className="text-xs font-mono">v1</span>
          ) : (
            <p>版本 1.0.0</p>
          )}
        </div>
      </div>
    </div>
  );
}