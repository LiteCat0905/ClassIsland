# Serverless 与组件布局配置指南

本文说明 NaviaLine 在学校私有部署中如何使用 Serverless 集控，以及何时由服务器强制下发组件布局。

## 1. 推荐部署模型

默认推荐让服务器负责课表、时间表、科目、档案和管理策略，而每个班级客户端自行保存、切换和编辑本地组件布局。

- 本地布局保存在客户端 `AppConfig/ComponentLayouts/*.json`；
- 每个班可以有不同的显示方案；
- 启用 Management 或 Serverless 本身**不会**接管组件布局；
- 只有策略中的 `enforceComponentLayouts` 为 `true` 时，客户端才下载并强制使用远端组件布局；
- 强制模式下，客户端不会把远端内容写回本地 `ComponentLayouts/*.json`，并应禁用本地组件编辑入口。

这使 Serverless 可以继续用于课表集控，同时保留各班显示界面的自主权。

## 2. Serverless 的工作方式

Serverless 是静态清单/JSON 拉取模式，不是完整的 ManagementServer。客户端会读取配置的 manifest URL，然后按清单中提供的 URL 拉取需要的数据。

Serverless URL 模板支持以下占位符：

- `{cuid}`：客户端唯一 ID；
- `{id}`：客户端设置中的班级标识。

例如，管理员可以为不同班级提供不同清单，但下面地址仅为格式示例，必须替换为学校实际可访问的 HTTPS 地址：

```text
https://management.example-school.invalid/navialine/manifests/{id}.json
```

不要把访问令牌、用户名或密码写入 URL 模板。若使用校内网或 VPN，应由网络层控制访问。

与完整 ManagementServer 不同，Serverless 不会向客户端推送 `DataUpdated` 命令。因此修改 manifest、策略或远端组件文件后，Serverless 客户端通常需要重启后才会重新读取并应用变更。

## 3. 最小 manifest 示例

客户端网络 JSON 使用 Web 约定的 camelCase 字段名。下面示例展示与组件布局有关的最小结构；未使用的数据源可以保留默认空对象：

```json
{
  "serverKind": 0,
  "organizationName": "示例学校",
  "coreVersion": "2.0.0.0",
  "classPlanSource": {
    "value": "https://management.example-school.invalid/navialine/data/class-plan.json",
    "version": 1
  },
  "timeLayoutSource": {
    "value": "https://management.example-school.invalid/navialine/data/time-layout.json",
    "version": 1
  },
  "subjectsSource": {
    "value": "https://management.example-school.invalid/navialine/data/subjects.json",
    "version": 1
  },
  "policySource": {
    "value": "https://management.example-school.invalid/navialine/data/policy.json",
    "version": 1
  },
  "componentsSource": {
    "value": "https://management.example-school.invalid/navialine/data/components.json",
    "version": 1
  }
}
```

说明：

- `serverKind: 0` 代表 Serverless；
- `coreVersion` 的主版本号必须与客户端核心版本主版本号一致，否则客户端会拒绝该集控数据；
- 只有将对应 `version` 增加为更大的整数，客户端才会下载对应新数据；
- `componentsSource` 在默认本地布局策略下不会被客户端下载或使用，可以保留空值或删除其 URL；
- URL 必须是客户端能够直接 GET 的绝对地址；
- 示例地址不可直接使用。

## 4. 策略：默认本地布局或强制远端布局

策略文件是 `ManagementPolicy` 的 JSON 表示。建议默认发布以下策略：

```json
{
  "enforceComponentLayouts": false
}
```

此配置下，Management/Serverless 继续下发课表等集控数据，但组件布局始终来自每台客户端自己的 `ComponentLayouts/*.json`。

仅在确实需要全校统一显示界面时才启用：

```json
{
  "enforceComponentLayouts": true
}
```

启用后：

1. 客户端读取 manifest 的 `componentsSource`；
2. 远端布局保存到客户端管理缓存 `Management/Components.json`；
3. 组件版本记录保存到 `Management/Versions.json`；
4. 客户端显示远端布局，并阻止本地组件布局切换和编辑；
5. 原有本地布局文件保持不变，关闭策略后客户端重新读取当前选择的本地方案。

旧策略缺少 `enforceComponentLayouts` 时，默认等价于 `false`。

## 5. 远端 components.json 格式

只有在 `enforceComponentLayouts` 为 `true` 时才需要发布 `components.json`。文件根对象为组件方案，包含 `lines`，每一行包含 `children`。每个组件项使用已安装组件的 GUID 作为 `id`。

下面是与客户端内置默认布局相同层级的最小示例：

```json
{
  "lines": [
    {
      "children": [
        {
          "id": "df3f8295-21f6-482e-bada-fa0e5f14bb66"
        },
        {
          "id": "1db2017d-e374-4bc6-9d57-0b4adf03a6b8"
        }
      ]
    }
  ]
}
```

不要猜测插件组件 GUID 或私有 `settings` 结构。先在目标客户端或受控测试客户端确认组件已注册，并从可工作的本地布局导出实际结构后，再发布为远端布局。

## 6. 安全发布顺序

强制远端布局时，按以下顺序发布，避免客户端看到新版本号却拿到不完整文件：

1. 在测试环境验证新的 `components.json`；
2. 先上传完整组件文件；
3. 确认客户端下载地址可访问且 JSON 有效；
4. 再将 manifest 中 `componentsSource.version` 递增；
5. 若更改策略，同时上传新的 `policy.json` 并递增 `policySource.version`；
6. Serverless 客户端重启后验证；完整 ManagementServer 可通过 `DataUpdated` 触发热刷新；
7. 确认本地 `ComponentLayouts/*.json` 未被改写后再推广。

## 7. 缓存与故障处理

远端强制布局下：

- 远端版本未增加时，客户端继续使用 `Management/Components.json` 缓存；
- 下载失败但缓存存在时，客户端继续使用缓存；
- 没有缓存且远端下载失败时，客户端使用内存安全默认布局，不会读取或覆盖本地布局；
- 清除组织数据或重新加入组织时，会清理远端组件缓存，防止不同组织之间复用旧布局。

默认本地布局策略下，客户端不需要远端组件缓存。若仍看到远端布局，应检查 `policy.json` 的 `enforceComponentLayouts` 是否意外为 `true`，并确认策略版本是否已递增。

## 8. 上线检查表

- [ ] `coreVersion` 主版本与客户端兼容；
- [ ] manifest、策略和数据 URL 都可从客户端网络访问；
- [ ] 默认策略明确设置为 `"enforceComponentLayouts": false`；
- [ ] 各班本地布局可创建、切换、编辑且重启后保持；
- [ ] 如需统一布局，已先在测试班级验证 `"enforceComponentLayouts": true`；
- [ ] 强制布局时 `componentsSource.version` 已递增；
- [ ] 强制布局只写入 `Management/Components.json`，不改写 `ComponentLayouts/*.json`；
- [ ] Serverless 更新后已重启客户端验证；
- [ ] 完整 ManagementServer 的 `DataUpdated` 刷新已单独验证。
