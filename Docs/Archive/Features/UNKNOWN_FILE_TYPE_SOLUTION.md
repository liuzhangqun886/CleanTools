# 🔍 未知文件类型处理方案

---

## 📊 问题分析

### 当前问题
```
文件: game_data.pak (2.5 GB)
扩展名: .pak
问题: 不在已知类型列表中
结果: 被归类为"其他" ❌
```

### 用户困扰
1. "其他"分类太笼统，包含太多不同类型
2. 无法区分 `.pak`、`.dat`、`.bin` 等文件
3. 难以判断哪些可以删除
4. 排序时无法按实际用途分类

---

## 🎯 解决方案

### 方案 1: 智能识别 + 细分分类（推荐）

#### 1.1 扩展文件类型库

```csharp
public class FileTypeClassifier
{
    // 详细的文件类型映射
    private static readonly Dictionary<string, FileTypeInfo> _fileTypes = new()
    {
        // === 视频文件 ===
        [".mp4"] = new("视频", "MP4 视频", "📹", KnownType.Video),
        [".avi"] = new("视频", "AVI 视频", "📹", KnownType.Video),
        [".mkv"] = new("视频", "MKV 视频", "📹", KnownType.Video),
        [".mov"] = new("视频", "MOV 视频", "📹", KnownType.Video),
        [".wmv"] = new("视频", "WMV 视频", "📹", KnownType.Video),
        [".flv"] = new("视频", "Flash 视频", "📹", KnownType.Video),
        [".webm"] = new("视频", "WebM 视频", "📹", KnownType.Video),
        
        // === 压缩文件 ===
        [".zip"] = new("压缩包", "ZIP 压缩包", "📦", KnownType.Archive),
        [".rar"] = new("压缩包", "RAR 压缩包", "📦", KnownType.Archive),
        [".7z"] = new("压缩包", "7-Zip 压缩包", "📦", KnownType.Archive),
        [".tar"] = new("压缩包", "TAR 归档", "📦", KnownType.Archive),
        [".gz"] = new("压缩包", "GZ 压缩文件", "📦", KnownType.Archive),
        
        // === 镜像文件 ===
        [".iso"] = new("镜像", "ISO 镜像", "💿", KnownType.DiskImage),
        [".img"] = new("镜像", "IMG 镜像", "💿", KnownType.DiskImage),
        [".dmg"] = new("镜像", "DMG 镜像", "💿", KnownType.DiskImage),
        
        // === 游戏数据文件 ===
        [".pak"] = new("游戏数据", "游戏资源包", "🎮", KnownType.GameData),
        [".vpk"] = new("游戏数据", "Valve 资源包", "🎮", KnownType.GameData),
        [".wad"] = new("游戏数据", "游戏数据文件", "🎮", KnownType.GameData),
        [".bsa"] = new("游戏数据", "游戏存档", "🎮", KnownType.GameData),
        [".esm"] = new("游戏数据", "游戏模组", "🎮", KnownType.GameData),
        [".esp"] = new("游戏数据", "游戏插件", "🎮", KnownType.GameData),
        
        // === 数据库文件 ===
        [".db"] = new("数据库", "数据库文件", "🗄️", KnownType.Database),
        [".sqlite"] = new("数据库", "SQLite 数据库", "🗄️", KnownType.Database),
        [".mdf"] = new("数据库", "SQL Server 数据库", "🗄️", KnownType.Database),
        [".accdb"] = new("数据库", "Access 数据库", "🗄️", KnownType.Database),
        
        // === 虚拟机文件 ===
        [".vmdk"] = new("虚拟机", "虚拟磁盘", "💻", KnownType.VirtualMachine),
        [".vdi"] = new("虚拟机", "VirtualBox 磁盘", "💻", KnownType.VirtualMachine),
        [".vhd"] = new("虚拟机", "虚拟硬盘", "💻", KnownType.VirtualMachine),
        [".vhdx"] = new("虚拟机", "Hyper-V 磁盘", "💻", KnownType.VirtualMachine),
        
        // === 备份文件 ===
        [".bak"] = new("备份文件", "备份文件", "💾", KnownType.Backup),
        [".backup"] = new("备份文件", "备份文件", "💾", KnownType.Backup),
        [".old"] = new("备份文件", "旧版本文件", "💾", KnownType.Backup),
        
        // === 临时文件 ===
        [".tmp"] = new("临时文件", "临时文件", "🗑️", KnownType.Temporary),
        [".temp"] = new("临时文件", "临时文件", "🗑️", KnownType.Temporary),
        [".cache"] = new("临时文件", "缓存文件", "🗑️", KnownType.Temporary),
        
        // === 日志文件 ===
        [".log"] = new("日志文件", "日志文件", "📝", KnownType.Log),
        [".txt"] = new("文本文件", "文本文档", "📄", KnownType.Document),
        
        // === 二进制数据 ===
        [".bin"] = new("二进制数据", "二进制文件", "⚙️", KnownType.Binary),
        [".dat"] = new("二进制数据", "数据文件", "⚙️", KnownType.Binary),
        [".data"] = new("二进制数据", "数据文件", "⚙️", KnownType.Binary),
    };
    
    // 文件类型信息
    public record FileTypeInfo(
        string Category,      // 分类: "游戏数据"
        string Description,   // 描述: "游戏资源包"
        string Icon,          // 图标: "🎮"
        KnownType Type        // 类型枚举
    );
    
    public enum KnownType
    {
        Video,
        Archive,
        DiskImage,
        GameData,
        Database,
        VirtualMachine,
        Backup,
        Temporary,
        Log,
        Document,
        Binary,
        Unknown
    }
}
```

#### 1.2 未知类型的智能处理

```csharp
public FileTypeInfo GetFileTypeInfo(string extension)
{
    extension = extension.ToLowerInvariant();
    
    // 1. 精确匹配
    if (_fileTypes.TryGetValue(extension, out var info))
    {
        return info;
    }
    
    // 2. 模糊匹配（基于扩展名特征）
    if (extension.EndsWith("bak") || extension.EndsWith("backup"))
    {
        return new FileTypeInfo("备份文件", $"{extension.TrimStart('.')} 备份", "💾", KnownType.Backup);
    }
    
    if (extension.EndsWith("log"))
    {
        return new FileTypeInfo("日志文件", $"{extension.TrimStart('.')} 日志", "📝", KnownType.Log);
    }
    
    if (extension.EndsWith("tmp") || extension.EndsWith("temp"))
    {
        return new FileTypeInfo("临时文件", $"{extension.TrimStart('.')} 临时文件", "🗑️", KnownType.Temporary);
    }
    
    // 3. 基于文件内容分析（可选）
    // var contentType = AnalyzeFileContent(filePath);
    
    // 4. 返回未知类型，但保留扩展名信息
    return new FileTypeInfo(
        "未知类型", 
        $"{extension.TrimStart('.')} 文件", 
        "❓", 
        KnownType.Unknown
    );
}
```

---

## 🎨 UI 展示方案

### 方案 A: 详细分类（推荐）

```
大文件查找结果 (156 个文件，85.6 GB)

📹 视频文件 (45 个，52.3 GB)
  ├─ MP4 视频 (28 个，35.2 GB)
  ├─ MKV 视频 (12 个，15.1 GB)
  └─ AVI 视频 (5 个，2.0 GB)

📦 压缩文件 (38 个，18.7 GB)
  ├─ ZIP 压缩包 (20 个，10.2 GB)
  ├─ RAR 压缩包 (15 个，7.5 GB)
  └─ 7-Zip 压缩包 (3 个，1.0 GB)

🎮 游戏数据 (15 个，8.5 GB)
  ├─ game_data.pak (2.5 GB) - 游戏资源包
  ├─ textures.vpk (1.8 GB) - Valve 资源包
  └─ mods.bsa (1.2 GB) - 游戏存档

💻 虚拟机文件 (8 个，12.3 GB)
  ├─ ubuntu.vmdk (5.2 GB) - 虚拟磁盘
  └─ windows.vdi (7.1 GB) - VirtualBox 磁盘

💾 备份文件 (12 个，3.2 GB)
🗑️ 临时文件 (18 个，0.8 GB)
📝 日志文件 (8 个，0.3 GB)

❓ 未知类型 (12 个，1.5 GB)
  ├─ data.xyz (500 MB) - xyz 文件
  ├─ config.abc (300 MB) - abc 文件
  └─ ... [展开查看]
```

### 方案 B: 扩展名分组

```
❓ 未知类型 (12 个，1.5 GB)

按扩展名分组:
  📄 .pak 文件 (3 个，800 MB)
    ├─ game_data.pak (500 MB)
    ├─ textures.pak (200 MB)
    └─ sounds.pak (100 MB)
  
  📄 .dat 文件 (5 个，400 MB)
    ├─ config.dat (150 MB)
    └─ ...
  
  📄 .xyz 文件 (2 个，200 MB)
  📄 .abc 文件 (2 个，100 MB)

[智能识别] [手动标记类型]
```

---

## 🔧 排序方案

### 1. 按类型优先级排序

```csharp
public class FileTypePriority
{
    private static readonly Dictionary<KnownType, int> _priorities = new()
    {
        [KnownType.Temporary] = 1,      // 临时文件 - 最优先（最可能删除）
        [KnownType.Backup] = 2,         // 备份文件
        [KnownType.Log] = 3,            // 日志文件
        [KnownType.Unknown] = 4,        // 未知类型
        [KnownType.GameData] = 5,       // 游戏数据
        [KnownType.Archive] = 6,        // 压缩包
        [KnownType.Video] = 7,          // 视频
        [KnownType.DiskImage] = 8,      // 镜像
        [KnownType.VirtualMachine] = 9, // 虚拟机
        [KnownType.Database] = 10,      // 数据库 - 最低优先级（谨慎删除）
    };
    
    public static int GetPriority(KnownType type)
    {
        return _priorities.TryGetValue(type, out var priority) ? priority : 999;
    }
}

// 排序逻辑
var sorted = items
    .OrderBy(i => FileTypePriority.GetPriority(i.FileType))  // 1. 按类型优先级
    .ThenByDescending(i => i.Size)                           // 2. 按大小
    .ToList();
```

### 2. 多种排序选项

```csharp
public enum SortOption
{
    // 基础排序
    SizeDesc,           // 大小降序
    SizeAsc,            // 大小升序
    NameAsc,            // 名称升序
    NameDesc,           // 名称降序
    
    // 时间排序
    AccessTimeDesc,     // 最近访问
    AccessTimeAsc,      // 最早访问
    CreateTimeDesc,     // 最近创建
    CreateTimeAsc,      // 最早创建
    
    // 智能排序
    TypePriority,       // 按类型优先级（推荐删除的在前）
    ExtensionGroup,     // 按扩展名分组
    LocationGroup,      // 按位置分组
    
    // 组合排序
    TypeThenSize,       // 类型优先，然后大小
    LocationThenSize,   // 位置优先，然后大小
}
```

### 3. UI 排序选择器

```xaml
<ComboBox SelectedItem="{Binding SelectedSort}">
    <!-- 基础排序 -->
    <ComboBoxItem Content="大小降序（默认）" Tag="SizeDesc"/>
    <ComboBoxItem Content="大小升序" Tag="SizeAsc"/>
    <ComboBoxItem Content="名称升序" Tag="NameAsc"/>
    <ComboBoxItem Content="名称降序" Tag="NameDesc"/>
    
    <Separator/>
    
    <!-- 时间排序 -->
    <ComboBoxItem Content="最近访问" Tag="AccessTimeDesc"/>
    <ComboBoxItem Content="最早访问" Tag="AccessTimeAsc"/>
    <ComboBoxItem Content="最近创建" Tag="CreateTimeDesc"/>
    <ComboBoxItem Content="最早创建" Tag="CreateTimeAsc"/>
    
    <Separator/>
    
    <!-- 智能排序 -->
    <ComboBoxItem Content="🎯 智能推荐（建议删除的在前）" Tag="TypePriority"/>
    <ComboBoxItem Content="📁 按扩展名分组" Tag="ExtensionGroup"/>
    <ComboBoxItem Content="📂 按位置分组" Tag="LocationGroup"/>
    
    <Separator/>
    
    <!-- 组合排序 -->
    <ComboBoxItem Content="类型 + 大小" Tag="TypeThenSize"/>
    <ComboBoxItem Content="位置 + 大小" Tag="LocationThenSize"/>
</ComboBox>
```

---

## 💡 智能推荐排序

### 推荐删除优先级

```csharp
public class SmartSortRecommendation
{
    public static List<CleanItemViewModel> SmartSort(List<CleanItemViewModel> items)
    {
        return items
            .Select(i => new
            {
                Item = i,
                Score = CalculateDeleteScore(i)  // 计算删除推荐分数
            })
            .OrderByDescending(x => x.Score)
            .Select(x => x.Item)
            .ToList();
    }
    
    private static int CalculateDeleteScore(CleanItemViewModel item)
    {
        int score = 0;
        
        // 1. 文件类型评分（0-100）
        score += item.FileType switch
        {
            KnownType.Temporary => 100,      // 临时文件 - 强烈推荐删除
            KnownType.Backup => 80,          // 备份文件 - 推荐删除
            KnownType.Log => 70,             // 日志文件 - 推荐删除
            KnownType.Unknown => 50,         // 未知类型 - 谨慎
            KnownType.GameData => 40,        // 游戏数据 - 谨慎
            KnownType.Archive => 30,         // 压缩包 - 谨慎
            KnownType.Video => 20,           // 视频 - 很谨慎
            KnownType.Database => 0,         // 数据库 - 不推荐删除
            _ => 10
        };
        
        // 2. 访问时间评分（0-50）
        var daysSinceAccess = (DateTime.Now - item.LastAccessTime).TotalDays;
        if (daysSinceAccess > 365) score += 50;       // 超过1年
        else if (daysSinceAccess > 180) score += 40;  // 超过6个月
        else if (daysSinceAccess > 90) score += 30;   // 超过3个月
        else if (daysSinceAccess > 30) score += 20;   // 超过1个月
        else if (daysSinceAccess > 7) score += 10;    // 超过1周
        
        // 3. 文件大小评分（0-30）
        var sizeGB = item.Size / (1024.0 * 1024 * 1024);
        if (sizeGB > 5) score += 30;       // 超过5GB
        else if (sizeGB > 2) score += 20;  // 超过2GB
        else if (sizeGB > 1) score += 10;  // 超过1GB
        
        // 4. 位置评分（0-20）
        if (item.Path.Contains(@"\Temp\", StringComparison.OrdinalIgnoreCase)) score += 20;
        else if (item.Path.Contains(@"\Downloads\", StringComparison.OrdinalIgnoreCase)) score += 15;
        else if (item.Path.Contains(@"\Desktop\", StringComparison.OrdinalIgnoreCase)) score += 10;
        
        return score;
    }
}
```

### 智能排序结果展示

```
🎯 智能推荐排序（建议删除的在前）

🔥 强烈推荐删除 (8 个，12.5 GB)
  ├─ temp_cache.tmp (3.2 GB) - 临时文件，1年未访问
  ├─ old_backup.bak (2.8 GB) - 备份文件，8个月未访问
  └─ debug.log (1.5 GB) - 日志文件，6个月未访问

⚠️ 推荐删除 (15 个，28.3 GB)
  ├─ game_old.pak (5.2 GB) - 游戏数据，4个月未访问
  └─ ...

💡 可以考虑 (25 个，35.8 GB)
  └─ ...

✅ 建议保留 (18 个，9.0 GB)
  └─ ...
```

---

## 🎨 完整的筛选 + 排序方案

### UI 设计

```
┌─────────────────────────────────────────────────────────┐
│ 🔍 筛选与排序                                            │
├─────────────────────────────────────────────────────────┤
│                                                          │
│ 文件类型: [全部 ▼] [视频] [压缩包] [游戏数据] [未知]   │
│                                                          │
│ 排序方式: [🎯 智能推荐 ▼]                                │
│           • 智能推荐（建议删除的在前）                   │
│           • 大小降序                                     │
│           • 最早访问                                     │
│           • 按扩展名分组                                 │
│                                                          │
│ 显示选项: ☑ 显示扩展名  ☑ 显示访问时间  ☑ 显示推荐标签  │
│                                                          │
│ [应用] [重置]                                            │
└─────────────────────────────────────────────────────────┘

显示 156 个文件，总计 85.6 GB

🔥 强烈推荐删除 (8 个，12.5 GB) [全选]
  ☑ temp_cache.tmp (3.2 GB) 🏷️临时文件 ⏰1年未访问
  ☑ old_backup.bak (2.8 GB) 🏷️备份文件 ⏰8个月未访问
  ...

⚠️ 推荐删除 (15 个，28.3 GB) [全选]
  ☐ game_old.pak (5.2 GB) 🏷️游戏数据 ⏰4个月未访问
  ...

💡 可以考虑 (25 个，35.8 GB)
  ...

✅ 建议保留 (18 个，9.0 GB)
  ...
```

---

## 📊 实现优先级

### 第一阶段（立即实现）
1. ✅ 扩展文件类型库（添加游戏数据、虚拟机等）
2. ✅ 未知类型显示扩展名
3. ✅ 基础排序选项

### 第二阶段（短期）
4. ✅ 智能推荐排序
5. ✅ 按扩展名分组
6. ✅ 删除推荐标签

### 第三阶段（中期）
7. ⏳ 文件内容分析
8. ⏳ 用户自定义类型
9. ⏳ 学习用户习惯

---

## ✅ 总结

### 未知类型处理
1. **扩展类型库** - 覆盖更多常见扩展名
2. **智能识别** - 基于扩展名特征
3. **保留信息** - 显示完整扩展名
4. **分组展示** - 按扩展名分组

### 排序方案
1. **智能推荐** - 自动计算删除优先级
2. **多种选项** - 10+ 种排序方式
3. **组合排序** - 类型+大小、位置+大小
4. **可视化标签** - 推荐等级标签

---

**这个方案解决了你的问题吗？需要我开始实现吗？** 🚀
