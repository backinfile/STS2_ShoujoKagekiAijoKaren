# 恢复《下一个舞台+》原文

## 原始输入

karen下一个舞台之前改了什么

撤回文本修改

## 计划

将中、英、日文的 `KAREN_NEXT_STAGE.description` 恢复为 `3b6b5c0` 前的原文，保留延迟抽牌逻辑。核对三份本地化文件及变更范围。

## 结果

- 恢复了 `ShoujoKagekiAijoKaren/localization/` 下 `zhs`、`eng`、`jpn` 三份 `cards.json` 中的原描述。中文升级版为“此牌在牌堆之间移动时，抽1张牌。”基础版文案及升级版延迟抽牌逻辑保持不变。
- 三份 JSON 均可解析，与原分支相比各仅修改 `KAREN_NEXT_STAGE.description`，与 `3b6b5c0` 的父提交逐文件比对一致。`git diff --check` 通过。
