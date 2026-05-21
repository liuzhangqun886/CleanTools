# Everything 安装和配置指南

> CleanTools 需要 Everything 才能提供极速文件搜索功能

## ⚠️ 重要说明

**CleanTools 严格依赖 Everything 搜索引擎**

- ✅ **必须安装** - Everything 是 CleanTools 的核心依赖
- ✅ **必须运行** - 使用 CleanTools 时 Everything 必须在后台运行
- ❌ **不使用内置方案** - 我们不提供内置搜索，以确保最佳性能

### 为什么必须使用 Everything？

1. **极速性能** - 毫秒级全盘搜索，无可替代
2. **低资源占用** - 仅占用几 MB 内存
3. **实时更新** - 文件变化立即反映
4. **久经考验** - 业界标准的文件搜索工具

---

## 📥 安装 Everything

### 方法一：自动下载（推荐）

CleanTools 首次启动时会检测 Everything 状态：

1. **未安装时**
   ```
   ┌─────────────────────────────────────┐
   │  Everything 未安装                  │
   │                                     │
   │  CleanTools 需要 Everything 才能    │
   │  提供极速文件搜索功能。             │
   │                                     │
   │  [下载并安装]  [稍后提醒]          │
   └─────────────────────────────────────┘
   ```

2. 点击 **[下载并安装]** 按钮
3. 浏览器会打开 Everything 官网下载页面
4. 下载并运行安装程序
5. 按照安装向导完成安装

### 方法二：手动下载

1. **访问官网**
   ```
   https://www.voidtools.com/
   ```

2. **下载安装程序**
   - 64位系统（推荐）: Everything-x64-Setup.exe
   - 32位系统: Everything-x86-Setup.exe

3. **运行安装程序**
   - 双击下载的安装文件
   - 选择安装位置
   - 建议勾选 "以服务方式运行"
   - 完成安装

---

## ⚙️ 配置 Everything

### 首次运行配置

1. **启动 Everything**
   - 安装完成后会自动启动
   - 或从开始菜单启动

2. **等待索引完成**
   ```
   状态栏显示: "正在索引..."
   
   首次索引时间取决于文件数量:
   - 少量文件（< 10万）: 几秒钟
   - 中等数量（10-50万）: 1-2 分钟
   - 大量文件（> 50万）: 3-5 分钟
   ```

3. **验证搜索功能**
   ```
   在 Everything 搜索框输入: *.dll
   应该立即看到所有 DLL 文件
   ```

### 推荐设置

打开 Everything → 工具 → 选项：

#### 常规选项卡
```
✅ 开机时运行
✅ 以服务方式运行（推荐）
✅ 最小化到系统托盘
✅ 最小化时隐藏窗口
```

#### 索引选项卡
```
✅ 监视文件系统变化
✅ NTFS 索引
✅ 包含文件夹
✅ 包含文件
```

#### 性能选项卡
```
内存使用: 中等
数据库位置: 默认
```

---

## 🔍 验证安装

### 检查 Everything 状态

#### 方法一：通过 CleanTools

启动 CleanTools，查看状态栏：

```
✅ Everything 已就绪 (版本 1.4.1.1030)
```

如果显示错误：
```
❌ Everything 未安装 - 请点击安装
❌ Everything 未运行 - 请启动 Everything
⚠️  数据库加载中 - 请稍候
```

#### 方法二：手动检查

1. **检查进程**
   ```powershell
   # 打开任务管理器
   # 查找 "Everything.exe" 进程
   ```

2. **检查系统托盘**
   ```
   系统托盘应该有 Everything 图标
   ```

3. **测试搜索**
   ```
   打开 Everything
   搜索: *.tmp
   应该立即显示结果
   ```

---

## 🚨 常见问题

### Q1: Everything 未运行

**症状**
```
CleanTools 提示: "Everything 未运行"
```

**解决方案**
```
1. 从开始菜单启动 Everything
2. 或在 CleanTools 中点击 "启动 Everything"
3. 等待几秒让 Everything 初始化
```

### Q2: 数据库未加载

**症状**
```
CleanTools 提示: "Everything 数据库未加载"
```

**解决方案**
```
1. 打开 Everything 应用
2. 查看状态栏，等待 "正在索引..." 消失
3. 首次运行可能需要几分钟
4. 索引完成后 CleanTools 即可使用
```

### Q3: 搜索速度慢

**症状**
```
搜索需要几秒钟才有结果
```

**可能原因**
```
- Everything 数据库未加载完成
- 搜索范围过大
- 网络驱动器索引
```

**解决方案**
```
1. 等待 Everything 索引完成
2. 使用更具体的搜索条件
3. 在 Everything 设置中排除网络驱动器
```

### Q4: 为什么不内置搜索？

**回答**
```
CleanTools 坚持使用 Everything 的原因:

1. 性能无可替代
   - Everything: 毫秒级搜索
   - Windows 搜索: 秒级甚至分钟级
   - 自实现方案: 无法达到 Everything 的性能

2. 资源占用
   - Everything: 几 MB 内存
   - 自实现方案: 需要大量内存和 CPU

3. 实时性
   - Everything: 实时监控文件变化
   - 自实现方案: 需要定期扫描

4. 稳定性
   - Everything: 久经考验的成熟产品
   - 自实现方案: 需要大量测试和维护

结论: 使用 Everything 是对用户负责的选择
```

---

## 📊 性能对比

### 搜索速度对比

| 搜索方式 | 搜索 100 万文件 | 内存占用 | 实时更新 |
|---------|----------------|----------|---------|
| **Everything** | < 1 秒 | ~10 MB | ✅ 是 |
| Windows 搜索 | 10-30 秒 | ~100 MB | ❌ 否 |
| 自实现索引 | 5-15 秒 | ~200 MB | ⚠️ 需定期扫描 |

### 资源占用对比

```
Everything:
- 内存: 5-15 MB
- CPU: < 1%
- 磁盘: 实时监控，无需扫描

自实现方案:
- 内存: 100-500 MB
- CPU: 5-20%（扫描时）
- 磁盘: 需要定期全盘扫描
```

---

## ✅ 安装检查清单

完成以下步骤后，CleanTools 即可正常使用：

- [ ] 下载 Everything 安装程序
- [ ] 安装 Everything
- [ ] 启动 Everything
- [ ] 等待首次索引完成
- [ ] 配置 Everything 开机自启
- [ ] 配置以服务方式运行
- [ ] 验证搜索功能正常
- [ ] 启动 CleanTools
- [ ] 确认 CleanTools 显示 "Everything 已就绪"

---

## 🔗 相关链接

- [Everything 官网](https://www.voidtools.com/)
- [Everything 下载](https://www.voidtools.com/downloads/)
- [Everything 文档](https://www.voidtools.com/support/everything/)
- [Everything 搜索语法](https://www.voidtools.com/support/everything/searching/)

---

## 📞 需要帮助？

如果遇到问题：

1. 查看本文档的 [常见问题](#常见问题)
2. 查看 [Everything 官方文档](https://www.voidtools.com/support/everything/)
3. 提交 [Issue](https://github.com/yourname/cleantools/issues)

---

**最后更新**: 2025-11-26  
**维护者**: CleanTools Team  
**版本**: v1.0.0
