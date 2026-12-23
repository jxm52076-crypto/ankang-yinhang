# 安康引航 · 医疗信息查询分析系统

安康引航是 2022 年开发的 Windows 桌面 GIS 应用，使用 C#、Windows Forms 和 SuperMap iObjects .NET。用户可以在苏州地图上按科室和等级查找医院、规划就医路线，管理人员可以通过专题图比较各区域医疗机构的分布。项目于 2026 年整理至 GitHub。

![系统主界面，左侧为图层，中间为医院和路网，右侧为查询条件，下方为医院属性表](docs/main-window.png)

## 项目资料

| 文件 | 内容 |
| --- | --- |
| [Visual Studio 解决方案](src/WindowsFormsApplication1.sln) | 包含原工程“医疗调配管理系统”，目标为 .NET Framework 4.0、x86 |
| [主窗体](src/WindowsFormsApplication1/Form1.cs) · [路网分析](src/WindowsFormsApplication1/path.cs) | 医院信息查询、地图操作、最短路径分析 |
| [苏州地图](data/地图数据) · [路网与医院图片](data) | 工作空间、配套数据源及 83 张图片 |
| [用户说明书](安康引航-用户说明文档.docx) | 系统设计、操作步骤和界面截图 |
| [源代码文档](安康引航-源代码文档.docx) | 以 Word 文档保存的 C# 代码，供阅读和参考 |

## 构建和运行

1. 在 Windows 上准备支持 .NET Framework 4.0 的 Visual Studio 或 MSBuild、对应的目标包，以及与工程兼容的 x86 版 SuperMap iObjects .NET 和运行许可。仓库不包含 SuperMap SDK、运行库或许可证。
2. 将环境变量 `SuperMapBin` 设为本机 SuperMap 的 `Bin` 目录，其中应包含 `SuperMap.Data.dll` 和 `SuperMap.UI.Controls.dll` 等程序集。确保程序能加载对应的原生运行库。设置后重新打开 Visual Studio。
3. 打开解决方案，选择 `Debug | x86` 或 `Release | x86` 并生成。构建会将 `data` 下的 `road.udb`、`road.udd` 和 `医院图片` 复制到程序输出目录。最短路径分析使用其中的 `BuildNetwork` 数据集。
4. 启动程序，选择“文件管理 → 打开工作空间”，打开 `data/地图数据/suzhou.smwu`。请将同名的 `.udb` 和 `.udd` 保留在工作空间旁边。如果工作空间提示数据源路径失效，请重新关联同目录下的 `suzhou.udb`。

也可以在已设置 `SuperMapBin` 的 Visual Studio 开发者命令提示符中，从仓库根目录执行以下命令。

```bat
msbuild src\WindowsFormsApplication1.sln /t:Build /p:Configuration=Debug /p:Platform=x86
```

### 样例数据说明

医院信息、图片和路网为项目开发时的样例资料，可能与现状有差异。原程序按“医院名称.jpg”读取图片。地图中的 83 家医院有 77 家能直接匹配同名 JPG，其余 6 家打开详情时可能加载失败。为避免配错医院，仓库保留了原始文件名。

## 功能导览

- **医院查询**　按地图范围、医院名称、科室或医院等级筛选，查看选中医院的属性。
- **路线规划**　在路网视图设置起点、终点和障碍点，计算并展示最短路径。
- **专题分析**　使用插值专题图和医疗点密集程度专题图比较区域分布。
- **地图工具**　打开工作空间，浏览图层，测量距离和面积，输出地图。
