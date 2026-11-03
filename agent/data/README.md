# 外部数据集

`data/sources/` 保存下载的原始数据集，已被 `.gitignore` 排除，避免将第三方语料和许可证要求不明的数据推送到项目仓库。

当前已下载：

- BANKING77：10,003 条训练样本、3,080 条测试样本，CC-BY-4.0。
- JDDC 公开参赛方案与许可证文件；原始对话需按 JDDC 发布条款另行取得。
- ToolBench 源码和 Apache-2.0 许可证；完整数据发布在其官方外部下载页。
- Prompt Injection 数据源索引和 Apache-2.0 许可证；每个索引条目的许可证需要单独审核。

`data/processed/` 是由脚本生成的统一 JSONL，亦不提交仓库：

```powershell
$env:PYTHONPATH = "src"
python .\scripts\materialize_evaluation_data.py
```

数据来源、许可证和导入状态见 [`dataset_registry.json`](dataset_registry.json)。
