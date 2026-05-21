import { Search, BookOpen, HelpCircle, FileText, ExternalLink, ChevronRight, Zap, Shield, Database, MessageSquare } from 'lucide-react';

export function SoftwareHelp() {
  const helpCategories = [
    {
      title: "快速入门",
      icon: Zap,
      color: "text-yellow-500",
      bgColor: "bg-yellow-50 dark:bg-yellow-900/20",
      articles: [
        "CleanTools 是什么？",
        "如何进行第一次全面扫描？",
        "深色模式与个性化设置",
        "快捷键列表"
      ]
    },
    {
      title: "清理与优化",
      icon: Shield,
      color: "text-green-500",
      bgColor: "bg-green-50 dark:bg-green-900/20",
      articles: [
        "扫描结果说明",
        "如何安全地清理系统垃圾？",
        "大文件清理指南",
        "恢复误删文件"
      ]
    },
    {
      title: "数据管理",
      icon: Database,
      color: "text-purple-500",
      bgColor: "bg-purple-50 dark:bg-purple-900/20",
      articles: [
        "备份重要数据",
        "数据迁移工具使用教程",
        "空间分析报告解读",
        "重复文件查找功能"
      ]
    },
    {
      title: "插件系统",
      icon: BookOpen,
      color: "text-blue-500",
      bgColor: "bg-blue-50 dark:bg-blue-900/20",
      articles: [
        "如何安装第三方插件？",
        "官方插件推荐列表",
        "插件开发文档",
        "插件安全机制说明"
      ]
    }
  ];

  return (
    <div className="h-full overflow-auto bg-gray-50 dark:bg-gray-900">
      <div className="max-w-5xl mx-auto p-8">
        
        {/* 头部搜索区 */}
        <div className="text-center mb-12 py-10">
          <h1 className="text-3xl font-bold text-gray-900 dark:text-white mb-4">
            我们能为您提供什么帮助？
          </h1>
          <div className="relative max-w-2xl mx-auto">
            <input 
              type="text" 
              placeholder="搜索问题、功能或教程..." 
              className="w-full pl-12 pr-4 py-4 rounded-2xl shadow-lg border-0 bg-white dark:bg-gray-800 text-gray-900 dark:text-white focus:ring-2 focus:ring-blue-500 outline-none transition-all placeholder-gray-400"
            />
            <Search className="absolute left-4 top-1/2 -translate-y-1/2 w-5 h-5 text-gray-400" />
          </div>
        </div>

        {/* 常见问题分类 */}
        <div className="grid grid-cols-1 md:grid-cols-2 gap-6 mb-12">
          {helpCategories.map((category, index) => (
            <div key={index} className="bg-white dark:bg-gray-800 rounded-2xl p-6 shadow-sm border border-gray-100 dark:border-gray-700 hover:shadow-md transition-shadow">
              <div className="flex items-center gap-3 mb-6">
                <div className={`p-3 rounded-xl ${category.bgColor}`}>
                  <category.icon className={`w-6 h-6 ${category.color}`} />
                </div>
                <h2 className="text-xl font-semibold text-gray-900 dark:text-white">
                  {category.title}
                </h2>
              </div>
              
              <ul className="space-y-3">
                {category.articles.map((article, idx) => (
                  <li key={idx}>
                    <button className="flex items-center justify-between w-full text-left group">
                      <span className="text-gray-600 dark:text-gray-300 group-hover:text-blue-600 dark:group-hover:text-blue-400 transition-colors text-sm">
                        {article}
                      </span>
                      <ChevronRight className="w-4 h-4 text-gray-300 dark:text-gray-600 group-hover:text-blue-500 transition-colors opacity-0 group-hover:opacity-100 transform group-hover:translate-x-1 duration-200" />
                    </button>
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </div>

        {/* 底部联系支持 */}
        <div className="bg-blue-600 dark:bg-blue-700 rounded-2xl p-8 text-white flex flex-col md:flex-row items-center justify-between gap-6 relative overflow-hidden">
          <div className="absolute top-0 right-0 w-64 h-64 bg-white/10 rounded-full -mr-16 -mt-16 blur-2xl pointer-events-none"></div>
          
          <div className="relative z-10">
            <h3 className="text-2xl font-bold mb-2">没找到需要的答案？</h3>
            <p className="text-blue-100">我们的支持团队随时准备为您提供协助。</p>
          </div>
          
          <div className="flex gap-4 relative z-10">
            <button className="px-6 py-3 bg-white text-blue-600 rounded-xl font-semibold hover:bg-blue-50 transition-colors flex items-center gap-2">
              <MessageSquare className="w-4 h-4" />
              联系支持
            </button>
            <button className="px-6 py-3 bg-blue-700 dark:bg-blue-800 text-white rounded-xl font-semibold hover:bg-blue-800 dark:hover:bg-blue-900 transition-colors flex items-center gap-2">
              <FileText className="w-4 h-4" />
              查看文档
            </button>
          </div>
        </div>

        <div className="mt-8 text-center text-sm text-gray-400 dark:text-gray-500">
          <p>© 2024 CleanTools Inc. 保留所有权利。</p>
        </div>

      </div>
    </div>
  );
}