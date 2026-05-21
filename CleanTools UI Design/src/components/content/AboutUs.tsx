import { Github, Twitter, Mail, Award, Heart, MessageSquare, Coffee, Info, Smartphone, Shield, Laptop, ChevronRight } from 'lucide-react';

export function AboutUs() {
  return (
    <div className="h-full overflow-auto bg-gradient-to-br from-gray-50 via-gray-100 to-gray-200 dark:from-gray-900 dark:via-gray-800 dark:to-gray-900 p-8">
      <div className="max-w-3xl mx-auto space-y-6">
        {/* 开发者卡片 */}
        <div className="bg-white dark:bg-gray-800 rounded-3xl shadow-xl overflow-hidden border border-gray-200 dark:border-gray-700">
          
          {/* 顶部背景图 & 软件信息 */}
          <div className="h-48 bg-gradient-to-r from-blue-600 to-indigo-600 relative overflow-hidden">
             {/* 装饰性背景元素 */}
            <div className="absolute top-0 left-0 w-full h-full opacity-10">
               <div className="absolute top-10 left-10 w-20 h-20 rounded-full bg-white blur-xl"></div>
               <div className="absolute bottom-10 right-10 w-32 h-32 rounded-full bg-white blur-2xl"></div>
            </div>

            {/* 软件信息 - 移至顶部 Banner */}
            <div className="absolute inset-0 z-10 flex flex-col md:flex-row items-center justify-between px-8 pb-4">
              <div className="flex items-center gap-4">
                <div className="w-14 h-14 bg-white/20 backdrop-blur-sm rounded-2xl flex items-center justify-center text-white text-xl font-bold shadow-lg border border-white/20">
                  CT
                </div>
                <div className="text-left">
                  <h4 className="text-xl font-bold text-white mb-1 shadow-black/10 drop-shadow-md">CleanTools Pro</h4>
                  <div className="flex items-center gap-2">
                    <span className="px-2 py-0.5 rounded-full bg-white/20 text-white text-xs font-medium border border-white/20 backdrop-blur-md">v2.5.0</span>
                    <span className="text-sm text-blue-100">Build 20241207</span>
                  </div>
                </div>
              </div>

              <div className="flex gap-3">
                <button className="px-4 py-2 bg-white/10 hover:bg-white/20 border border-white/20 text-white rounded-xl transition-all text-sm font-medium backdrop-blur-sm">
                  检查更新
                </button>
                <button className="px-4 py-2 bg-white text-blue-600 hover:bg-blue-50 rounded-xl transition-colors text-sm font-medium flex items-center gap-2 shadow-lg shadow-black/10">
                  访问官网
                  <ChevronRight className="w-4 h-4" />
                </button>
              </div>
            </div>
          </div>
          
          <div className="px-8 pb-8">
            <div className="relative flex flex-col items-center -mt-20">
              {/* 头像 */}
              <div className="w-40 h-40 rounded-full border-4 border-white dark:border-gray-800 bg-gray-200 dark:bg-gray-700 shadow-lg overflow-hidden flex items-center justify-center group relative">
                 <img 
                   src="https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?w=400&h=400&fit=crop" 
                   alt="刘秀" 
                   className="w-full h-full object-cover"
                 />
                 <div className="absolute inset-0 bg-black/30 flex items-center justify-center opacity-0 group-hover:opacity-100 transition-opacity">
                    <span className="text-white text-xs font-bold px-2 py-1 border border-white/50 rounded-full">超威老刘</span>
                 </div>
              </div>
              
              {/* 名字和头衔 */}
              <div className="mt-4 text-center">
                <h2 className="text-3xl font-bold text-gray-900 dark:text-white flex items-center gap-2 justify-center">
                  刘秀
                  <span className="bg-blue-100 text-blue-700 dark:bg-blue-900/30 dark:text-blue-300 text-xs px-2 py-0.5 rounded-full font-medium align-middle mt-1">独立开发者</span>
                </h2>
                <p className="text-gray-500 dark:text-gray-400 mt-1 font-mono text-sm">@ChaoweiOldLiu</p>
              </div>

              {/* 口头禅 */}
               <div className="mt-6 flex flex-wrap justify-center gap-2">
                 <div className="px-4 py-2 bg-gray-50 dark:bg-gray-700/50 rounded-full text-gray-600 dark:text-gray-300 text-sm font-medium border border-gray-100 dark:border-gray-700 flex items-center gap-2 shadow-sm">
                   <MessageSquare className="w-4 h-4 text-blue-500" />
                   "好，没事，行！"
                 </div>
               </div>
               
               {/* 个人简介/座右铭 */}
               <div className="mt-8 max-w-lg text-center">
                 <p className="text-xl italic text-gray-700 dark:text-gray-300 leading-relaxed font-serif relative">
                   <span className="absolute -top-4 -left-2 text-4xl text-gray-300 dark:text-gray-600">"</span>
                   人帅自有天帮，兄弟全都莫慌！
                   <span className="absolute -bottom-8 -right-2 text-4xl text-gray-300 dark:text-gray-600">"</span>
                 </p>
               </div>

               {/* 底部信息板块 */}
               <div className="mt-10 pt-8 border-t border-dashed border-gray-200 dark:border-gray-700 w-full">
                  <div className="grid grid-cols-1 md:grid-cols-3 gap-4 text-left">
                    <div className="p-4 rounded-xl border border-gray-100 dark:border-gray-700 hover:bg-gray-50 dark:hover:bg-gray-700/30 transition-colors">
                      <p className="text-xs text-gray-500 dark:text-gray-400 mb-1">开发者</p>
                      <p className="text-sm font-medium text-gray-900 dark:text-white flex items-center gap-2">
                        <Smartphone className="w-4 h-4 text-blue-500" />
                        超威老刘
                      </p>
                    </div>
                    <div className="p-4 rounded-xl border border-gray-100 dark:border-gray-700 hover:bg-gray-50 dark:hover:bg-gray-700/30 transition-colors">
                      <p className="text-xs text-gray-500 dark:text-gray-400 mb-1">开源协议</p>
                      <p className="text-sm font-medium text-gray-900 dark:text-white flex items-center gap-2">
                        <Shield className="w-4 h-4 text-green-500" />
                        MIT License
                      </p>
                    </div>
                    <div className="p-4 rounded-xl border border-gray-100 dark:border-gray-700 hover:bg-gray-50 dark:hover:bg-gray-700/30 transition-colors">
                      <p className="text-xs text-gray-500 dark:text-gray-400 mb-1">技术支持</p>
                      <p className="text-sm font-medium text-gray-900 dark:text-white flex items-center gap-2">
                        <Laptop className="w-4 h-4 text-purple-500" />
                        GitHub Issues
                      </p>
                    </div>
                  </div>
               </div>
               
               {/* 底部信息 */}
               <div className="mt-10 pt-8 border-t border-gray-100 dark:border-gray-700 w-full flex flex-col md:flex-row items-center justify-between gap-4 text-sm text-gray-500 dark:text-gray-400">
                 <div className="flex items-center gap-2">
                   <Coffee className="w-4 h-4" />
                   <span>Powered by Caffeine & Code</span>
                 </div>
                 <div className="flex items-center gap-2">
                   <Heart className="w-4 h-4 text-red-500 fill-red-500" />
                   <span>Made with love in 2024</span>
                 </div>
               </div>

            </div>
          </div>
        </div>
      </div>
    </div>
  );
}