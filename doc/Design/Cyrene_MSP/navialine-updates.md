# NaviaLine 私有更新渠道配置指南

本文用于维护独立的 NaviaLine 更新渠道。它不是课程表集控服务器配置；课程表集控负责下发档案数据，更新渠道负责分发经过签名的应用文件。

## 1. 先理解组成

NaviaLine 更新使用仓库现有的 Phainon Distribution Center（PDC）协议和客户端部署逻辑，客户端访问的接口路径固定为：

- `GET api/v1/public/distributions/metadata`
- `GET api/v1/public/distributions/latest/{channelId}?appVersion={version}`
- `GET api/v1/public/distributions/{distributionId}/{subChannel}`

因此需要三部分：

1. **私有 PDC 服务**：提供上述兼容接口，并能保存发行信息。
2. **私有文件存储或 HTTPS 文件站**：保存 FileMap 中的压缩文件地址。
3. **NaviaLine 发布构建**：内置 NaviaLine 公钥，使用对应私钥签署每个发行的 FileMap。

本仓库包含 PDC 客户端和发布配置示例，但不包含 PDC 服务端实现。不能用一个静态 JSON 文件或“模拟客户端”替代 PDC 服务端；如果没有兼容服务，客户端应保持更新关闭。

## 2. 生成 NaviaLine 签名密钥

在只用于发布的安全机器上安装 GnuPG，并生成一对专用密钥。不要使用个人日常密钥，也不要把私钥提交到 Git、放进客户端或放进普通服务器目录。

示例命令：

```text
gpg --full-generate-key
gpg --list-secret-keys --keyid-format LONG
gpg --armor --export <NaviaLine_KEY_ID> > NaviaLine.MetadataPublisher.asc
gpg --armor --export-secret-keys <NaviaLine_KEY_ID> > NaviaLine.MetadataPublisher.private.asc
```

建议：

- 算法选择项目发布工具支持的现代 OpenPGP 签名算法；
- 为私钥设置强密码，并将私钥只保存到受控的 CI 密钥库或离线备份；
- 公钥可以随客户端发布，私钥绝不能随客户端发布；
- 记录公钥指纹，发布前核对指纹；
- 预先制定密钥轮换流程。当前客户端信任的是构建时嵌入的公钥，换钥后必须发布一个内置新公钥的客户端版本。

## 3. 把公钥放进 NaviaLine 客户端

将导出的公钥替换为：

```text
ClassIsland/Assets/TrustedPublicKeys/ClassIsland.MetadataPublisher.asc
```

文件名和资源路径暂时不要改动，因为 `UpdateService` 从这个资源读取信任根。发布构建会拒绝仍携带官方公钥的版本；这是故意的安全保护，不是配置错误。

验证方式：

```text
gpg --show-keys --with-fingerprint NaviaLine.MetadataPublisher.asc
```

构建前确认：

- 显示的指纹是 NaviaLine 指纹，而不是官方 ClassIsland 指纹；
- 客户端资源中的公钥与发布机实际签名所用私钥匹配；
- 私钥没有出现在仓库、压缩包、日志或客户端安装目录。

开发调试时可以使用更新设置页的调试公钥覆盖；该入口只用于开发构建，不应作为生产环境的密钥管理方案。

## 4. 部署私有 PDC

准备一个只通过 HTTPS 暴露的私有 PDC 服务，并为 NaviaLine 单独建立发行空间。服务至少要能：

- 返回发行元数据和可用频道；
- 按频道和客户端版本返回最新发行；
- 按发行 ID 和子频道返回 `DistributionInfo`；
- 保存 FileMap JSON 及其 detached signature；
- 让客户端通过 HTTPS 下载 FileMap 中列出的压缩文件；
- 对管理接口使用认证，管理令牌不能写入客户端 `Settings.json`。

客户端中的地址只填写 PDC 根地址，例如管理员实际部署的：

```text
https://updates.example-school.invalid/navialine/
```

上面只是格式示例，不是可直接使用的地址。地址必须是绝对 HTTPS URL，不得带用户名、密码或访问令牌。PDC 服务应在反向代理、校园 VPN 或其他访问控制层后运行；不要为了“能更新”而把管理接口和签名私钥暴露到公网。

## 5. 配置发行文件

复制并修改仓库根目录的：

```text
phainon.yml
```

至少检查这些字段：

- `name` 改为 NaviaLine；
- `fileRepoRoot` 指向私有文件仓库；
- `archiveRoot` 指向私有压缩包存储；
- `bucketKeyRoot` 和 `archiveBucketKeyRoot` 与实际对象存储路径一致；
- `appChangeLogPath` 指向 NaviaLine 的更新日志；
- `app` 根目录保持 `app-$(version)-$(number)/`，以兼容现有启动器；
- `launcher` 根目录保持包根目录，并排除 `app*/**`；
- 只发布客户端支持的包类型。当前应用内安装器支持 `folder`、`folderClassic` 和 `installer`，其他平台包应按各自平台的安装机制处理。

不要把真实存储令牌、PDC 管理令牌或签名私钥写入 `phainon.yml`。这些值只通过 CI 的受保护 Secret/Variable 注入。

## 6. 生成 FileMap 和签名

发布流程会先组装应用和启动器，再使用 PDCC 根据 `phainon.yml` 生成 FileMap。FileMap 中记录：

- 组件根目录；
- 每个文件的相对路径；
- 文件 SHA-512；
- 文件压缩包下载地址；
- 是否允许差分更新。

PDC 发布工具随后使用 NaviaLine 私钥为 `FileMapJson` 生成 detached signature，并将发行信息写入 PDC。客户端会在下载和安装两个阶段验证签名，并在解压后验证每个文件的 SHA-512；签名不匹配时不会部署。

建议发布顺序：

1. 在隔离环境生成完整包、FileMap 和签名；
2. 用新版本客户端验证 FileMap 签名；
3. 先上传全部压缩包和静态文件；
4. 确认 HTTPS 下载地址全部可访问；
5. 再向 PDC 提交发行详情；
6. 最后将发行设置为频道可见；
7. 先用测试频道和一台测试客户端升级，再推广到所有班级。

不要先发布 PDC 元数据再上传文件，否则客户端可能看到可用更新但下载失败。

## 7. CI 发布参数

仓库现有发布工作流使用以下类型的 CI 配置：

- PDC 服务地址：普通 CI Variable，例如 `PDC_ENDPOINT`；
- PDC 管理令牌：受保护 Secret，例如 `PDC_TOKEN`；
- PDC 签名私钥：受保护 Secret，例如 `PDC_SigningKey`；
- 存储访问凭据：受保护 Secret；
- 发布版本、主版本和频道：工作流输入或受控变量。

NaviaLine 应复制发布流程到自己的私有 CI，并替换官方项目、签名服务、PDC 地址和存储路径。不要直接复用官方 PDC 令牌、官方签名私钥或官方频道 ID。

PDCC 本身也应固定版本并验证来源。若发布环境无法安全取得 PDCC，就先在受控环境构建并缓存经过核验的 PDCC，而不是让生产客户端承担发布工具下载职责。

## 8. 客户端配置

NaviaLine 客户端的更新源位于更新设置页的“私有 PDC 根 Url”。默认值为空，且自动更新模式默认为“从不自动更新”。这是为了确保旧版配置升级后不会继续访问官方分发服务。

配置步骤：

1. 安装已经内置 NaviaLine 公钥的发布构建；
2. 打开“设置 → 更新”；
3. 填入管理员提供的 HTTPS PDC 根地址；
4. 选择私有频道；
5. 点击“检查更新”；
6. 首次只选择“自动检查更新并通知”，确认测试无误后再启用下载或安装；
7. 修改更新源后重启应用。

更新源变更时，客户端会清理旧更新源的元数据、发行详情和未完成下载，避免把旧官方源或另一私有源的缓存用于当前源。更新源未配置、地址不是 HTTPS、或者构建仍携带官方公钥时，检查、下载和部署都会被拒绝。

## 9. 版本和子频道要求

客户端按数值版本比较更新，例如：

```text
2.1.0.0
2.1.0.1
```

正常更新不会自动降级。回滚应发布一个更高版本的修复包，或通过人工恢复处理。

PDC 必须为实际要支持的每种组合发布对应子频道。子频道由客户端运行环境组成：

```text
操作系统_架构_构建类型_打包类型
```

例如 Windows、x64、full、folder 与 Linux、arm64、selfContained、folder 是不同子频道。缺少对应子频道时，元数据检查可能成功，但下载发行详情会失败。

## 10. 密钥和更新故障排查

### 检查到更新但下载失败

- 检查 FileMap 中的每个压缩包 URL 是否能从客户端访问；
- 检查 PDC 返回的发行详情是否对应客户端子频道；
- 检查存储路径是否包含错误的版本或主版本；
- 检查 HTTPS 证书和反向代理路径。

### 提示签名校验失败

- 重新核对客户端内置公钥指纹；
- 核对 PDC 使用的签名私钥是否属于该公钥；
- 确认 FileMap 在签名后没有被格式化、转义或改写；
- 确认客户端不是仍使用旧安装目录中的官方版本。

### 修改地址后仍显示旧频道

重启客户端。更新缓存按源切换清理；如果存在未完成部署，先在更新页取消并重新检查。

### 想更换签名密钥

不能只替换服务器上的公钥。先构建一个内置新公钥的 NaviaLine 客户端，再使用新私钥签署后续发行；在旧客户端仍需要更新到新信任根的情况下，应提前设计密钥轮换版本和人工分发路径。

## 11. 最小上线检查表

- [ ] PDC 服务不是课程表集控服务，并且接口路径兼容；
- [ ] PDC 管理接口有访问控制；
- [ ] 文件存储使用 HTTPS；
- [ ] NaviaLine 公钥已嵌入客户端；
- [ ] 私钥只存在受保护的发布环境；
- [ ] `phainon.yml` 不再指向官方文件仓库；
- [ ] 所有目标子频道都有发行详情；
- [ ] 新客户端能验证 FileMap 签名；
- [ ] 全新安装和从旧 NaviaLine 版本升级都测试过；
- [ ] 测试频道升级成功后才推广正式频道；
- [ ] 未配置源时客户端不会产生更新网络请求。
