import { createContext, useContext, useState, ReactNode } from 'react';

export interface Option {
  id: string;
  label: string;
  checked: boolean;
  description?: string;
  size?: string;
  risk?: 'safe' | 'warning' | 'danger';
  customPaths?: string[];
}

export interface Category {
  name: string;
  icon?: string;
  options: Option[];
}

export interface Plugin {
  id: string;
  name: string;
  description: string;
  enabled: boolean;
  categories: Category[];
}

interface PluginContextType {
  plugins: Plugin[];
  updatePluginEnabled: (id: string, enabled: boolean) => void;
  updatePluginConfig: (id: string, categories: Category[]) => void;
  getEnabledPluginOptions: () => Array<{ pluginName: string; categoryName: string; option: Option }>;
}

const PluginContext = createContext<PluginContextType | undefined>(undefined);

const initialPlugins: Plugin[] = [
  {
    id: 'windows',
    name: 'Windows清理',
    description: '清理Windows系统临时文件、缓存和垃圾数据',
    enabled: true,
    categories: [
      {
        name: '系统文件',
        icon: '🗂️',
        options: [
          { id: 'temp', label: '临时文件', checked: true, description: '清理系统临时文件夹中的文件', size: '~450 MB', risk: 'safe' },
          { id: 'recycle', label: '回收站', checked: true, description: '清空回收站中的所有文件', size: '~1.2 GB', risk: 'safe' },
          { id: 'thumbnail', label: '缩略图缓存', checked: true, description: '清理图片和视频的缩略图缓存', size: '~230 MB', risk: 'safe' },
          { id: 'prefetch', label: '预读取文件', checked: false, description: '清理程序预读取数据（可能影响启动速度）', size: '~85 MB', risk: 'warning' },
        ],
      },
      {
        name: 'Windows更新',
        icon: '🔄',
        options: [
          { id: 'update-cache', label: '更新缓存', checked: true, description: 'Windows Update下载的临时文件', size: '~680 MB', risk: 'safe' },
          { id: 'update-backup', label: '更新备份', checked: false, description: '系统更新的备份文件（删除后无法卸载更新）', size: '~3.5 GB', risk: 'danger' },
          { id: 'delivery', label: '传递优化文件', checked: true, description: '用于P2P更新的缓存文件', size: '~320 MB', risk: 'safe' },
        ],
      },
      {
        name: '系统日志',
        icon: '📋',
        options: [
          { id: 'event-logs', label: '事件日志', checked: false, description: '系统和应用程序事件日志', size: '~120 MB', risk: 'warning' },
          { id: 'error-reports', label: '错误报告', checked: true, description: 'Windows错误报告文件', size: '~95 MB', risk: 'safe' },
          { id: 'dump-files', label: '内存转储文件', checked: true, description: '崩溃时生成的内存转储', size: '~540 MB', risk: 'safe' },
        ],
      },
    ],
  },
  {
    id: 'browser',
    name: '浏览器清理',
    description: '清理浏览器缓存、历史记录和Cookie',
    enabled: true,
    categories: [
      {
        name: 'Chrome',
        icon: '🌐',
        options: [
          { id: 'chrome-cache', label: '缓存', checked: true, description: '网页缓存文件', size: '~850 MB', risk: 'safe' },
          { id: 'chrome-history', label: '浏览历史', checked: false, description: '浏览器访问历史记录', size: '~45 MB', risk: 'warning' },
          { id: 'chrome-cookies', label: 'Cookies', checked: false, description: '网站Cookies（删除后需要重新登录）', size: '~12 MB', risk: 'danger' },
          { id: 'chrome-download', label: '下载历史', checked: true, description: '下载记录（不删除实际文件）', size: '~8 MB', risk: 'safe' },
        ],
      },
      {
        name: 'Edge',
        icon: '🌊',
        options: [
          { id: 'edge-cache', label: '缓存', checked: true, description: '网页缓存文件', size: '~620 MB', risk: 'safe' },
          { id: 'edge-history', label: '浏览历史', checked: false, description: '浏览器访问历史记录', size: '~38 MB', risk: 'warning' },
          { id: 'edge-cookies', label: 'Cookies', checked: false, description: '网站Cookies（删除后需要重新登录）', size: '~9 MB', risk: 'danger' },
          { id: 'edge-download', label: '下载历史', checked: true, description: '下载记录（不删除实际文件）', size: '~6 MB', risk: 'safe' },
        ],
      },
      {
        name: 'Firefox',
        icon: '🦊',
        options: [
          { id: 'firefox-cache', label: '缓存', checked: true, description: '网页缓存文件', size: '~720 MB', risk: 'safe' },
          { id: 'firefox-history', label: '浏览历史', checked: false, description: '浏览器访问历史记录', size: '~42 MB', risk: 'warning' },
          { id: 'firefox-cookies', label: 'Cookies', checked: false, description: '网站Cookies（删除后需要重新登录）', size: '~10 MB', risk: 'danger' },
          { id: 'firefox-session', label: '会话存储', checked: true, description: '会话数据和临时存储', size: '~35 MB', risk: 'safe' },
        ],
      },
    ],
  },
  {
    id: 'software',
    name: '软件清理',
    description: '清理常用软件产生的临时文件和缓存',
    enabled: true,
    categories: [
      {
        name: '办公软件',
        icon: '📄',
        options: [
          { id: 'office-temp', label: 'Office临时文件', checked: true, description: 'Word、Excel、PowerPoint临时文件', size: '~180 MB', risk: 'safe' },
          { id: 'office-cache', label: 'Office缓存', checked: true, description: 'Office套件缓存数据', size: '~320 MB', risk: 'safe' },
          { id: 'wps-temp', label: 'WPS临时文件', checked: true, description: 'WPS办公软件临时文件', size: '~150 MB', risk: 'safe' },
        ],
      },
      {
        name: '聊天软件',
        icon: '💬',
        options: [
          { id: 'wechat-cache', label: '微信缓存', checked: true, description: '微信图片、视频缓存', size: '~2.3 GB', risk: 'safe' },
          { id: 'qq-cache', label: 'QQ缓存', checked: true, description: 'QQ图片、表情缓存', size: '~1.8 GB', risk: 'safe' },
          { id: 'dingtalk-cache', label: '钉钉缓存', checked: true, description: '钉钉文件缓存', size: '~650 MB', risk: 'safe' },
        ],
      },
      {
        name: '影音软件',
        icon: '🎬',
        options: [
          { id: 'media-cache', label: '播放器缓存', checked: true, description: '视频播放器缓存文件', size: '~890 MB', risk: 'safe' },
          { id: 'media-temp', label: '临时视频文件', checked: true, description: '在线播放的临时文件', size: '~1.5 GB', risk: 'safe' },
        ],
      },
    ],
  },
  {
    id: 'dev',
    name: '开发环境清理',
    description: '清理开发工具的缓存和临时文件',
    enabled: false,
    categories: [
      {
        name: 'Node.js',
        icon: '📦',
        options: [
          { id: 'npm-cache', label: 'npm缓存', checked: true, description: 'npm包管理器缓存', size: '~4.2 GB', risk: 'safe' },
          { id: 'yarn-cache', label: 'Yarn缓存', checked: true, description: 'Yarn包管理器缓存', size: '~3.8 GB', risk: 'safe' },
          { id: 'pnpm-cache', label: 'pnpm缓存', checked: true, description: 'pnpm包管理器缓存', size: '~2.9 GB', risk: 'safe' },
          { id: 'node-modules', label: 'node_modules (慎用)', checked: false, description: '项目依赖文件夹（可能导致项目无法运行）', size: '~15+ GB', risk: 'danger' },
        ],
      },
      {
        name: 'Python',
        icon: '🐍',
        options: [
          { id: 'pip-cache', label: 'pip缓存', checked: true, description: 'Python包管理器缓存', size: '~2.1 GB', risk: 'safe' },
          { id: 'pycache', label: '__pycache__', checked: true, description: 'Python字节码缓存', size: '~580 MB', risk: 'safe' },
        ],
      },
      {
        name: 'Java',
        icon: '☕',
        options: [
          { id: 'maven-cache', label: 'Maven缓存', checked: true, description: 'Maven本地仓库', size: '~5.2 GB', risk: 'safe' },
          { id: 'gradle-cache', label: 'Gradle缓存', checked: true, description: 'Gradle缓存目录', size: '~3.9 GB', risk: 'safe' },
        ],
      },
      {
        name: 'IDE缓存',
        icon: '💻',
        options: [
          { id: 'vscode-cache', label: 'VS Code缓存', checked: true, description: 'VSCode编辑器缓存', size: '~680 MB', risk: 'safe' },
          { id: 'idea-cache', label: 'IntelliJ IDEA缓存', checked: true, description: 'IDEA缓存和索引', size: '~1.2 GB', risk: 'safe' },
        ],
      },
    ],
  },
  {
    id: 'design',
    name: '设计环境清理',
    description: '清理设计软件的缓存和临时文件',
    enabled: false,
    categories: [
      {
        name: 'Adobe系列',
        icon: '🎨',
        options: [
          { id: 'ps-cache', label: 'Photoshop缓存', checked: true, description: 'PS图层和历史记录缓存', size: '~3.8 GB', risk: 'safe' },
          { id: 'ai-cache', label: 'Illustrator缓存', checked: true, description: 'AI矢量图形缓存', size: '~1.2 GB', risk: 'safe' },
          { id: 'pr-cache', label: 'Premiere缓存', checked: true, description: 'PR视频编辑缓存', size: '~8.5 GB', risk: 'safe' },
          { id: 'ae-cache', label: 'After Effects缓存', checked: true, description: 'AE动画缓存', size: '~6.3 GB', risk: 'safe' },
        ],
      },
      {
        name: '3D软件',
        icon: '🎲',
        options: [
          { id: 'blender-temp', label: 'Blender临时文件', checked: true, description: 'Blender自动保存和缓存', size: '~2.4 GB', risk: 'safe' },
          { id: '3dmax-backup', label: '3ds Max备份', checked: false, description: '3ds Max自动备份文件', size: '~4.1 GB', risk: 'warning' },
        ],
      },
    ],
  },
  {
    id: 'malware',
    name: '流氓软件清理',
    description: '检测并清理流氓软件和广告插件',
    enabled: true,
    categories: [
      {
        name: '扫描选项',
        icon: '🔍',
        options: [
          { id: 'startup-items', label: '启动项检测', checked: true, description: '扫描系统启动项中的可疑程序', risk: 'safe' },
          { id: 'browser-extensions', label: '浏览器插件', checked: true, description: '检测浏览器中的恶意插件', risk: 'safe' },
          { id: 'registry-clean', label: '注册表清理', checked: false, description: '清理无效的注册表项', risk: 'warning' },
        ],
      },
    ],
  },
  {
    id: 'custom',
    name: '自定义扫描',
    description: '自定义扫描路径和清理规则',
    enabled: false,
    categories: [
      {
        name: '扫描路径',
        icon: '📁',
        options: [
          { id: 'path-c', label: 'C盘', checked: true, description: '扫描系统盘', risk: 'safe' },
          { id: 'path-user', label: '用户目录', checked: true, description: '扫描当前用户文件夹', risk: 'safe' },
          { id: 'path-custom', label: '自定义路径', checked: false, description: '手动指定扫描路径', risk: 'safe', customPaths: [] },
        ],
      },
      {
        name: '文件类型',
        icon: '📋',
        options: [
          { id: 'type-temp', label: '临时文件', checked: true, description: '*.tmp, *.temp等', risk: 'safe' },
          { id: 'type-log', label: '日志文件', checked: true, description: '*.log等', risk: 'safe' },
          { id: 'type-cache', label: '缓存文件', checked: true, description: '*.cache等', risk: 'safe' },
        ],
      },
    ],
  },
];

export function PluginProvider({ children }: { children: ReactNode }) {
  const [plugins, setPlugins] = useState<Plugin[]>(initialPlugins);

  const updatePluginEnabled = (id: string, enabled: boolean) => {
    setPlugins(prev => prev.map(p => p.id === id ? { ...p, enabled } : p));
  };

  const updatePluginConfig = (id: string, categories: Category[]) => {
    setPlugins(prev => prev.map(p => p.id === id ? { ...p, categories } : p));
  };

  const getEnabledPluginOptions = () => {
    const results: Array<{ pluginName: string; categoryName: string; option: Option }> = [];
    
    plugins.forEach(plugin => {
      if (plugin.enabled) {
        plugin.categories.forEach(category => {
          category.options.forEach(option => {
            if (option.checked) {
              results.push({
                pluginName: plugin.name,
                categoryName: category.name,
                option,
              });
            }
          });
        });
      }
    });

    return results;
  };

  return (
    <PluginContext.Provider value={{ plugins, updatePluginEnabled, updatePluginConfig, getEnabledPluginOptions }}>
      {children}
    </PluginContext.Provider>
  );
}

export function usePlugins() {
  const context = useContext(PluginContext);
  if (!context) {
    throw new Error('usePlugins must be used within PluginProvider');
  }
  return context;
}
