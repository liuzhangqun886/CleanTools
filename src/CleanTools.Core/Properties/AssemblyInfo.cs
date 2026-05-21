using System.Runtime.CompilerServices;

// 允许测试项目访问内部类型
[assembly: InternalsVisibleTo("CleanTools.Core.Tests")]

// 允许 Moq 创建内部类型的代理（用于单元测试）
[assembly: InternalsVisibleTo("DynamicProxyGenAssembly2")]
