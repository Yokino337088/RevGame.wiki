**Windows、Android、WebGL 的正式包和测试包，加上 Windows、Linux 服务端包，八份成品都做好了。最后公开 Release 的一步却在一秒内报了 403。** 这次先把失败的请求和本轮源码对上，再用原运行里的成品恢复发布。现在可以从公开下载页核对这八份包。 [失败的发布步骤](https://github.com/Yokino337088/RevGame/actions/runs/47481648586/job/145570762571) · [本轮成品](https://github.com/Yokino337088/RevGame/releases/tag/revgame-bundle-47481648586)

- [先看第一个失败的动作](#-先看第一个失败的动作)
- [有 contents write 为什么还是报错](#-有-contents-write-为什么还是报错)
- [为什么构建前就要把标签固定下来](#-为什么构建前就要把标签固定下来)
- [发布脚本怎样接着上传和验包](#-发布脚本怎样接着上传和验包)
- [八份原包究竟怎样救回来](#-八份原包究竟怎样救回来)
- [下次遇到照这个顺序做](#-下次遇到照这个顺序做)

## 🔍 先看第一个失败的动作

**“没有调查，没有发言权”**。打开这次全平台工作流的任务列表，八个构建结果先对一遍。六个客户端包是三种平台各一个正式包、一个测试包，另外两份是服务端包。最后一个任务叫「核对八份成品并公开一条 Release」。里面的客户端下载、服务端下载和「验收附件并生成下载摘要」均已成功。展开下一步，第一条具体错误出现在 `gh release create` 所用的 Releases 接口。屏幕上的 `release not found` 来自脚本查草稿，第一次发布找不到本轮草稿本来就有可能，真正拦住它的是后面的 HTTP 403。 [第一次出现 403 的发布日志](https://github.com/Yokino337088/RevGame/actions/runs/47481648586/job/145570762571)

排查时先记一个清单。运行编号是 `47481648586`，它出包用的是 `1a5101a3`，发布用的标签名是 `revgame-bundle-47481648586`。这三个值分别回答「是哪一轮」「用哪版源码」「下载页绑在哪个 Git 标签」。还要记下出错的任务编号，稍后只重跑它。点“重跑全部”之前多看一眼这些值，已经花过时间构建的八份包就可以留下来接着用。 [原运行的任务和产物](https://github.com/Yokino337088/RevGame/actions/runs/47481648586)

**Actions 里的产物和 Releases 上的附件是两个阶段。** 构建任务先把安装包上传成运行产物，供同一轮的任务下载。最后的任务再拿这些文件核对来源、包型和摘要，放到 Release（仓库的版本下载页）里。第一处失败发生在哪一层，就在哪一层修。只看整个运行的红灯，会把下载、验收和公开合在一起猜。这里已经到公开前了，先确认八份旧产物未过期，再恢复最后一个任务，时间就用在有问题的地方。 [原运行的验包任务](https://github.com/Yokino337088/RevGame/actions/runs/47481648586/job/145570762571) · [同一轮恢复后的结果](https://github.com/Yokino337088/RevGame/actions/runs/47481648586/job/145575261819)

## 🔑 有 contents write 为什么还是报错

任务开始处的令牌权限表清楚写着 `Contents: write`。它能在允许的条件下创建 Release。原脚本同时传了一个额外信息，`--target "$GITHUB_SHA"`，意思是明确指定本次构建的旧提交作为目标。GitHub 会拿这个目标与当前默认分支比较。**当这两个提交之间的 `.github/workflows/` 文件有相关变化时，显式指定旧目标还会要求修改工作流的权限。** Actions 自带的 `GITHUB_TOKEN` 给不出这项额外授权。这就是已有 Contents 写权限仍会收到 403 的条件。 [GitHub 创建 Release 的权限说明](https://docs.github.com/en/rest/releases/releases#create-a-release) · [任务日志开头的权限表](https://github.com/Yokino337088/RevGame/actions/runs/47481648586/job/145570762571)

这次时间刚好撞上。总出包锁定了 `1a5101a3`。包在跑的时候，主分支推入了安卓 GameCI 的重试修复，改动了 `.github/workflows/revgame-gameci-personal-release.yml`。最后发布按原构建提交工作是正确的，八份包确实来自那版源码。问题出在最后才向 Release 接口发出带历史目标的创建请求。先用 Git 核对这两份提交之间的工作流差异，有了日志和文件证据，再决定如何修。 [当时的工作流差异](https://github.com/Yokino337088/RevGame/compare/1a5101a37433f705feacf04cf8d85f366d5c4c14...3d83677a63eec90839cb544b42336da36ebb080c) · [安卓重试修复提交](https://github.com/Yokino337088/RevGame/commit/566c45e0eb3cc1ae47d1c17876b7eb6d3b7a87a4)

下面是故障时的原脚本片段。Git 标签已经存在时，`target_commitish` 不再决定标签要指到哪里，但继续显式提交那个旧目标，仍可能触发权限检查。本次补好标签后的第三次尝试用了旧脚本，日志依旧是创建请求 403。这个对照很实用。一次回执解释权限够到哪一步，第二次证明单独补标签还差一步。 [旧版创建草稿逻辑](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/tools/UnityCI/publish_bundle.sh#L20) · [补标签后仍发送旧目标的运行](https://github.com/Yokino337088/RevGame/actions/runs/47481648586/job/145574335860)

```bash
# 先查本轮 Release。它还没创建时，转去调用 GitHub 的创建接口。
if ! gh release view "$tag" --json databaseId,targetCommitish,isDraft,url > "$metadata"; then
  # 原脚本每次显式传入本轮 SHA。main 前进以后，这个参数会带入历史目标的权限检查。
  # 同一命令的续行指定标题和本轮验包生成的说明。
  gh release create "$tag" --draft --target "$GITHUB_SHA" --latest=false \
      --title "RevGame 全平台出包 #$GITHUB_RUN_NUMBER" --notes-file "$files/release-notes.md"
  # 创建后重读草稿状态、身份与记录的目标。
  gh release view "$tag" --json databaseId,targetCommitish,isDraft,url > "$metadata"
fi
```

排查类似问题时，先看权限表，然后看失败的是哪个接口和它收到的参数。如果日志完全没有 Contents 写权限，要回到工作流声明查；如果已经有写权限，就接着读目标 SHA、当前默认分支、工作流差异和标签是否存在。看到“权限”两个字就去调高整个仓库的令牌级别，同样能把问题想复杂。对这次发布，最精确的处理是给经过确认的源码准备标签，再让发布按标签工作。 [GitHub CLI 的标签选项](https://cli.github.com/manual/gh_release_create)

## 📌 为什么构建前就要把标签固定下来

Git 标签是一张写有源码提交编号的固定记录。主分支会随着推送向前走，标签可以一直指向这轮构建的提交。**在构建开始前固定本轮标签，最后公开时就能直接使用这条记录。** 这样，打包中间即使有人推了新的脚本或 README，这一轮八份包也仍然属于原构建提交。临到发布才去尝试为历史提交创建标签，就可能卡在上面的权限条件里。标签没准备好时先让流程在出包前停下，省去先打完一整轮再发现无法公开的时间。 [本轮标签固定步骤](https://github.com/Yokino337088/RevGame/blob/23c926872845e9ac7d71c44f979b5457f3a10d82/.github/workflows/revgame-bundle-release.yml#L20) · [永久修复提交](https://github.com/Yokino337088/RevGame/commit/23c926872845e9ac7d71c44f979b5457f3a10d82)

现在的顺序是先核对同一个提交已有的 CI，再固定标签。Windows、Android 和 WebGL 的客户端任务，以及双平台服务端任务，等标签核对通过后再并行跑。第一次保存标签以后，重跑时只要它仍指向当前运行的 SHA，脚本就复用它。遇到同名标签早就指向另一版本时，任务明确失败，让维护者追这个标签的来路。直接把标签挪到最新 `main` 会让下载页写着今天的源码，里面装着昨天做好的包，之后定位运行问题会对不上版本。 [四类构建任务的前置](https://github.com/Yokino337088/RevGame/blob/23c926872845e9ac7d71c44f979b5457f3a10d82/.github/workflows/revgame-bundle-release.yml#L39) · [脚本的标签校验](https://github.com/Yokino337088/RevGame/blob/23c926872845e9ac7d71c44f979b5457f3a10d82/tools/UnityCI/publish_bundle.sh#L18)

```mermaid
flowchart TD
    A["手动启动总出包，记录本轮源码 SHA"] --> B["读取本轮已有 CI"]
    B --> C["创建或确认本轮 Git 标签"]
    C --> D["并行构建及验收八份包"]
    D --> E["按运行编号及源码下载本轮产物"]
    E --> F["复用标签创建或续传草稿"]
    F --> G["回读附件大小和 SHA-256"]
    G --> H["公开 Release 下载页"]
```

### 构建前两道关的逐行说明

这段配置从 CI 检查到固定标签。`needs` 指定前置。构建任务不必再各自创建一次标签，四类构建只需依赖这一个准备任务。例如 Windows 和 Android 正式包下面的 `needs: prepare-release-tag` 就表达了这回事。其余平台沿各自的入口构建。写权限放在需要写引用的任务，普通的八份构建仍各自生成并上传运行产物。 [准备与正式包任务](https://github.com/Yokino337088/RevGame/blob/23c926872845e9ac7d71c44f979b5457f3a10d82/.github/workflows/revgame-bundle-release.yml#L14) · [其他构建任务](https://github.com/Yokino337088/RevGame/blob/23c926872845e9ac7d71c44f979b5457f3a10d82/.github/workflows/revgame-bundle-release.yml#L59)

```yaml
# 先运行总出包复用的正式包门禁。
checks:
  # 限定这个任务查询结果与读取仓库所用的权限。
  permissions:
    # 给读取已有 Actions 检查回执的权限。
    actions: read
    # 给检出或读取内核构建信息的权限。
    contents: read
  # 执行项目实际的发布前检查工作流。
  uses: ./.github/workflows/revgame-release-checks.yml

# 新增构建前的标签准备任务。后面几个构建任务都依赖它。
prepare-release-tag:
  # Actions 页面显示的这一项名称。
  name: 固定本轮出包源码的 Release 标签
  # 先等同一源码的 CI 门禁成立。
  needs: checks
  # 只在 RevGame 主仓库的 main 发起该发布准备。
  if: github.repository == 'Yokino337088/RevGame' && github.ref == 'refs/heads/main'
  # 这一步只使用托管 Ubuntu 上的 Git 和 GitHub CLI。
  runs-on: ubuntu-latest
  # 给读取和写入一个引用设限时。
  timeout-minutes: 5
  # 下方是这个任务独自获得的权限。
  permissions:
    # 创建仓库标签需要写 Contents。
    contents: write
  # 接下来依次检出并准备源码标签。
  steps:
    # 检出 Actions 绑定的那一份源码。
    - uses: actions/checkout@v5
      # 传检出参数。
      with:
        # 只取 UnityCI 工具目录来执行发布脚本。
        sparse-checkout: tools/UnityCI
        # 这里的检出不保留临时 Git 凭据。
        persist-credentials: false
    # 此步骤实际执行标签准备。
    - name: 在并行构建前创建并核对标签
      # 把固定的认证来源与仓库名交给脚本。
      env:
        # GitHub CLI 使用该 job 的 Actions 令牌。
        GH_TOKEN: ${{ github.token }}
        # 把 API 操作仓库设成当前仓库。
        GH_REPO: ${{ github.repository }}
      # 在构建八份包之前创建并回读本轮标签。
      run: bash tools/UnityCI/publish_bundle.sh --prepare-tag
```

```yaml
# 这组负责 Windows、Android 的正式客户端。
official:
  # 每个平台的 job 名都会显示出来，便于根据失败找目标。
  name: 正式包 ${{ matrix.platform }}
  # 只有本轮标签准备成功，才开始这组构建。
  needs: prepare-release-tag
  # 用矩阵把多个平台展开为各自的 job。
  strategy:
    # 一个平台失败时让另一个平台留下自己的结果。
    fail-fast: false
    # 下面是要展开的平台参数。
    matrix:
      # 这里分出 Windows 和 Android。
      platform: [windows, android]
  # 每个平台复用同一个 GameCI 出包工作流。
  uses: ./.github/workflows/revgame-gameci-personal-release.yml
  # 给复用的流程传入这一项的参数。
  with:
    # 明确传当前矩阵的平台。
    platform: ${{ matrix.platform }}
    # 指定正式包型。
    test_package: false
```

## 📦 发布脚本怎样接着上传和验包

脚本有两次上场。开头用 `--prepare-tag` 确认或创建本轮标签，最后用验过的成品目录进入发布。**发布把真实标签指向的提交与 `GITHUB_SHA` 对齐，再用 `--verify-tag` 创建草稿。** 这时已有标签承担了版本绑定，命令不用再传历史 `--target`。如果草稿已存在，就接着用同一个 Release。标签要是缺了或对不上，发布会停下来。下面是修复后完整的脚本，逐行注释了这两个入口。 [修复后的发布脚本](https://github.com/Yokino337088/RevGame/blob/23c926872845e9ac7d71c44f979b5457f3a10d82/tools/UnityCI/publish_bundle.sh#L1)

<details>
<summary>展开完整发布脚本和逐行注释</summary>

```bash
#!/usr/bin/env bash
# 预先固定本轮标签。发布时将附件留在草稿中，核对远端摘要后才公开。
# 命令错误和缺变量都会中止，管道中任一条命令失败也会报出来。
set -euo pipefail

# 准备阶段这里收到 --prepare-tag，发布阶段收到成品目录。
files=$1
# 一个 Actions 运行对应一个 Release，失败任务重跑仍沿原草稿继续。
# 用本轮固定的运行编号组成标签。重跑时编号不变。
tag="revgame-bundle-$GITHUB_RUN_ID"
# 给本轮 Release 的 API 回执准备临时文件。
metadata="$RUNNER_TEMP/revgame-release.json"
# 另一份临时文件保存远端实际已上传附件的信息。
assets="$RUNNER_TEMP/revgame-uploaded-assets.json"

# 读远端的标签提交。带注释的标签优先取解引用后的提交，而不是标签对象。
# 把标签解析成可与构建 SHA 比较的提交编号。
tag_commit() {
  # 只在函数内保存远端引用列表。
  local refs
  # 同时查询普通标签和带注释标签的解引用结果。Git 请求失败原样返回。
  refs=$(git ls-remote --tags origin "refs/tags/$tag" "refs/tags/$tag^{}") || return
  # 有解引用时取真正的源码提交，否则取普通标签指向的提交。
  awk -v peeled="refs/tags/$tag^{}" '$2 == peeled { commit = $1 } NR == 1 { first = $1 } END { print commit ? commit : first }' <<< "$refs"
}

# 发布只认可本轮构建提交上的标签，并保留任何已有的不同标签供维护者排查。
# 进入发布前，用同一个校验确认标签真实存在、源码完全正确。
require_source_tag() {
  # 查不到标签时，发布无从绑定这批成品。
  if [[ -z "$1" ]]; then
    # 输出具体标签名，能回到哪一轮准备任务查参照。
    echo "::error::缺少本轮发布标签 $tag。请先固定本轮构建的提交。"
    # 以失败状态结束，后续发布不应继续。
    exit 1
  fi
  # 即使同名标签存在，也必须查到本次构建的完整 SHA。
  if [[ "$1" != "$GITHUB_SHA" ]]; then
    # 点名哪个标签指向了别的提交。
    echo "::error::Release 标签 $tag 指向另一个提交。"
    # 把不一致交给工作流处理，脚本在这里停住。
    exit 1
  fi
}

# 先看远端现在有无这个标签，以及它指向哪一版。
tagged=$(tag_commit)
# 判断本次是构建前的标签准备步骤，还是最后的成品发布步骤。
if [[ "$files" == '--prepare-tag' ]]; then
  # 在耗时的构建开始前创建标签。main 前进后，Release API 对显式历史目标可能要求额外的 workflows 权限。
  # 已经为同一轮创建过标签时直接进入后面的校验。
  if [[ -z "$tagged" ]]; then
    # 在 GitHub 创建此轮的真实标签，指向 Actions 选定的构建 SHA。
    gh api --method POST --silent "repos/$GH_REPO/git/refs" -f "ref=refs/tags/$tag" -f "sha=$GITHUB_SHA"
    # 写成功后重新查远端，直接验证最终落点。
    tagged=$(tag_commit)
  fi
  # 无论这次创建还是沿用，都确认标签指向本轮源码。
  require_source_tag "$tagged"
  # 记录已固定的运行标签和提交，构建前就能在日志查到。
  printf '已固定本轮发布标签 %s 到 %s\n' "$tag" "$GITHUB_SHA"
  # 准备完成以后回到工作流，允许后续构建开始。
  exit 0
fi

# 发布模式首先确认标签仍正确，避免成品挂到别的提交。
require_source_tag "$tagged"
# 尝试获得已经存在的草稿或公开 Release 及其身份。
if ! gh release view "$tag" --json databaseId,tagName,isDraft,url > "$metadata"; then
  # 标签已指向出包源码，创建草稿时复用它，避免向 API 请求处理历史 target_commitish。
  # 已有标签校验后才创建草稿。本次创建与续行共同设置标题和说明文件。
  gh release create "$tag" --draft --verify-tag --latest=false \
    --title "RevGame 全平台出包 #$GITHUB_RUN_NUMBER" --notes-file "$files/release-notes.md"
  # 再读一次实际建立的记录，让后面的上传对准 GitHub 返回的 Release。
  gh release view "$tag" --json databaseId,tagName,isDraft,url > "$metadata"
fi
# 核对 API 返回的 Release 标签正是本轮标签。
if [[ $(jq -er .tagName "$metadata") != "$tag" ]]; then
  # 如果返回了别的标签，就给出明确的绑定错误。
  echo '::error::Release 返回的标签与本轮标签不同。'
  # 停止发布，避免把成品推给错误的 Release。
  exit 1
fi
# 取服务端的 Release ID，供后面查询附件。
release_id=$(jq -er .databaseId "$metadata")
# 记录当前还是草稿，还是早已公开。
draft=$(jq -r .isDraft "$metadata")
# 上传和续传只针对草稿。
if [[ "$draft" == true ]]; then
  # 只上传约定类型的成品和校验文件。已公开的附件保持原状。
  # 上传三种包格式和下一行的两份校验附件。允许覆盖草稿中的旧副本以便重跑。
  gh release upload "$tag" "$files"/*.apk "$files"/*.zip "$files"/*.tar.gz \
    "$files/release-manifest.json" "$files/SHA256SUMS.txt" --clobber
fi
# 用 Release ID 列附件，保留 GitHub 给出的远端状态、大小和摘要。
gh api "repos/$GH_REPO/releases/$release_id/assets?per_page=100" > "$assets"
# 对比本轮本地成品与远端附件集合、字节数和 SHA-256。
python -B tools/UnityCI/release_bundle.py verify "$files" "$assets"
# 上传与验包结束后再次查标签，准备公开前确认源码没有漂移。
tagged=$(tag_commit)
# 复用同一校验，公开之前仍要求标签绑定正确 SHA。
require_source_tag "$tagged"
# 这次从草稿开始时，才执行公开动作。
if [[ "$draft" == true ]]; then
  # 公开已验证的草稿。这个总出包记录保留原有的 Latest 标记策略。
  gh release edit "$tag" --draft=false --latest=false >/dev/null
fi
# 实际回读 Release，只从公开结果提取下载页链接。
published=$(gh release view "$tag" --json isDraft,url --jq 'select(.isDraft == false) | .url')
# 拿不到公开链接即失败，避免摘要里留下一个空地址。
test -n "$published"
# 给 Actions 页写可点击的下载地址和完整源码 SHA。
printf '### 全平台成品已公开\n\n- [Release 下载页](%s)\n- 源码提交 `%s`\n' "$published" "$GITHUB_SHA" >> "$GITHUB_STEP_SUMMARY"
```

</details>

读取标签时，`git ls-remote` 会先给远端引用。简单的标签直接指向提交，带注释的标签有自己的对象编号，`^{}` 这一项对应它最终指向的提交。脚本优先用解引用的结果。丢失标签、飞到别的提交、返回了别的 Release 标签，都会当作明确失败。这样不会遇到“名字和说明都对，点源码却是另一版”的尴尬。 [读取标签及校验实现](https://github.com/Yokino337088/RevGame/blob/23c926872845e9ac7d71c44f979b5457f3a10d82/tools/UnityCI/publish_bundle.sh#L11)

**先当草稿，确认上传完整才公开。** 重跑以前某次失败时，草稿里可能已有一部分附件。脚本可以续传并覆盖这份草稿中同名的附件，每次都从同一轮验收目录取文件。已经公开的 Release 复跑时走回读校验。远端实际名称、每个文件的字节数、SHA-256（文件内容的摘要）和状态都要对上。只看有八个文件有时会看错，例如一份是相同文件名的旧包。校验阶段再比一次内容，能把这种偏差当场指出。 [远端附件校验实现](https://github.com/Yokino337088/RevGame/blob/23c926872845e9ac7d71c44f979b5457f3a10d82/tools/UnityCI/release_bundle.py#L129)

```python
# 输入本地准备好的目录和平台返回的附件清单。
def verify_remote(output, uploaded):
    """在公开前回读所有附件的摘要和大小。缺失、额外或未上传完的文件会阻断公开。"""
    # 计算本地每一项应该上传的成品字节数和 SHA-256。
    expected = {file.name: (file.stat().st_size, "sha256:" + sha256(file))
                # Release 正文是说明文档。期望附件只包含实际成品和校验文件。
                for file in output.iterdir() if file.name != "release-notes.md"}
    # 读取 GitHub 实际返回的附件 JSON。
    remote = json.loads(uploaded.read_text(encoding="utf-8"))
    # 只认已经上传完的每个文件，用原名称对上服务端大小和摘要。
    actual = {file["name"]: (file["size"], file["digest"]) for file in remote if file["state"] == "uploaded"}
    # 比较整个字典并核对附件条数，检测缺项和多项。
    if actual != expected or len(remote) != len(expected):
        # 字段或字节不同就抛错，调用方不会公开这一条 Release。
        raise ValueError("GitHub Release 附件集合、大小或 SHA-256 与本轮验收不一致。")
```

### 从下载八份产物到公开，流水线逐行做了什么

下方是完整的 `publish` 任务。GitHub Actions 从**同一运行**下载附件，名称模式里再带**同一提交**，随后由脚本检查包型、构建回执与必要文件，打成统一成品。GitHub 回读时有十个附件，八个是游戏或服务端成品，两份是发布清单和校验摘要。浏览器首屏也保留在运行记录里，发布条件要求正式、测试和服务端成品任务都通过。 [最终发布任务](https://github.com/Yokino337088/RevGame/blob/23c926872845e9ac7d71c44f979b5457f3a10d82/.github/workflows/revgame-bundle-release.yml#L100) · [组包和摘要生成](https://github.com/Yokino337088/RevGame/blob/23c926872845e9ac7d71c44f979b5457f3a10d82/tools/UnityCI/release_bundle.py#L96)

<details>
<summary>展开最终发布任务的 YAML 和逐行注释</summary>

```yaml
# 最终发布 job，出错时针对这一个恢复。
publish:
  # 在 Actions 的任务列表中按这个名字定位。
  name: 核对八份成品并公开一条 Release
  # 等待三端正式包、测试包、两端服务端以及浏览器观察结束。
  needs: [official, official-webgl, tests, server, browser-smoke]
  # 保留首屏任务现有观察口径，实际构建和包体验收必须全数成功。
  # 下面三行条件依次核对仓库与分支及取消状态、两类正式包结果、测试包和服务端结果。
  if: >-
    github.repository == 'Yokino337088/RevGame' && github.ref == 'refs/heads/main' && !cancelled() &&
    needs.official.result == 'success' && needs.official-webgl.result == 'success' &&
    needs.tests.result == 'success' && needs.server.result == 'success'
  # 验包和发布都在托管 Ubuntu runner 上完成。
  runs-on: ubuntu-latest
  # 限定上传、回读与公开的最大时间。
  timeout-minutes: 35
  # 声明这一项单独用到的权限。
  permissions:
    # 给 Release 草稿与附件发布所需的 Contents 写权限。
    contents: write
  # 按下面的顺序检出、下载、核验和发布。
  steps:
    # 检出这轮真实工作流对应的源码。
    - uses: actions/checkout@v5
      # 为检出动作传参数。
      with:
        # 下方第一行只下载验包工具，第二行取 Windows 内核构建收据以校验实际 DLL。
        sparse-checkout: |
          /tools/UnityCI/
          /RevGame_Client/RevGameCore/WindowsBuild.json
        # 按上面的逐个路径匹配。
        sparse-checkout-cone-mode: false
        # 离开检出步骤时不在 Git 里保留令牌。
        persist-credentials: false
    # 安装运行 Python 验包工具需要的环境。
    - uses: actions/setup-python@v6
      # 传入 Python 版本要求。
      with:
        # 使用 3.11 运行本项目的验包脚本。
        python-version: '3.11'
    # 先下载三个客户端平台的测试包和正式包。
    - name: 下载同一运行、同一提交的六份客户端包
      # 固定动作的具体版本，从本轮 Actions 产物下载。
      uses: actions/download-artifact@37930b1c2abaa49bbe596cd826c3c89aef350131 # v7.0.0
      # 下方用本次 SHA 筛客户端名称、指定落盘位置。
      with:
        # 客户端名称匹配这轮提交，包含正式与测试包型。
        pattern: RevGame-gameci-*-il2cpp-${{ github.sha }}
        # 都放到这一轮 runner 的输入目录。
        path: ${{ runner.temp }}/revgame-bundle-input
    # 再取 Windows 和 Linux 的服务端成果。
    - name: 下载同一运行、同一提交的两份服务端包
      # 同样从本次运行的附件服务取包。
      uses: actions/download-artifact@37930b1c2abaa49bbe596cd826c3c89aef350131 # v7.0.0
      # 给服务端的下载步骤指定匹配规则。
      with:
        # 仅接收名称含本次 SHA 的服务端产物。
        pattern: RevGame-Server-*-${{ github.sha }}
        # 客户端和服务端输入归入同一个目录由后续脚本处理。
        path: ${{ runner.temp }}/revgame-bundle-input
    # 所有包齐了，先做产品和回执校验。
    - name: 验收附件并生成下载摘要
      # 把八份成品整理到发布目录，写出清单、摘要与说明。
      run: python -B tools/UnityCI/release_bundle.py prepare "$RUNNER_TEMP/revgame-bundle-input" "$RUNNER_TEMP/revgame-release-files"
    # 最后交给打标签与发布脚本的发布模式。
    - name: 上传草稿、回读摘要并发布
      # 下方只把必要的认证来源与仓库名送给脚本。
      env:
        # 沿用这一个发布 job 的 Contents 写权限。
        GH_TOKEN: ${{ github.token }}
        # 指定要操作的本仓库。
        GH_REPO: ${{ github.repository }}
      # 使用本轮验收过的成品目录执行发布。
      run: bash tools/UnityCI/publish_bundle.sh "$RUNNER_TEMP/revgame-release-files"
```

</details>

## 🧪 八份原包究竟怎样救回来

先确认附件没过期，原来的验收步骤已经成功。然后把缺失的同名标签固定到 `1a5101a3`，只重跑当时失败的发布任务。第三次运行仍是 403。翻回该轮脚本就能看到，它仍然显式带着旧 `--target`。**重跑一个既有运行，会沿用它原来的提交与工作流。** 即使仓库已经有新修法，这一步也依旧执行当时提交里的发布脚本。 [第三次尝试](https://github.com/Yokino337088/RevGame/actions/runs/47481648586/job/145574335860) · [GitHub 关于重跑与提交的说明](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/re-run-workflows-and-jobs)

为原运行恢复发布时，由具备相应权限的维护者给这个已核对的标签准备同名草稿，同时把旧脚本会验证的 `target_commitish` 设为原始完整提交。第四次只恢复最后的发布任务。它从已存在的草稿接手，不再进入旧版的创建草稿分支。原有流程随后重新核对并上传八份包，回读附件摘要，最后公开。两次尝试之间，真正补齐的是那条草稿记录，八份构建产物的 ID 保持相同。 [只恢复出版任务后的实际结果](https://github.com/Yokino337088/RevGame/actions/runs/47481648586/job/145575261819)

**“这种态度，就是实事求是的态度。”** 最终验收可以公开回读。Release 已结束草稿状态，页面绑在 `revgame-bundle-47481648586`，清单的 `sourceCommit` 为 `1a5101a3`。页面有 Windows、Android、WebGL 的各两个包，和 Windows、Linux 的服务端各一个。清单里还能找到客户端 Build ID、Unity 版本、包大小和摘要。用它去核对 GitHub 返回的文件记录，八份包大小与摘要均吻合。 [公开下载页](https://github.com/Yokino337088/RevGame/releases/tag/revgame-bundle-47481648586) · [本轮发布清单](https://github.com/Yokino337088/RevGame/releases/download/revgame-bundle-47481648586/release-manifest.json) · [下载校验摘要](https://github.com/Yokino337088/RevGame/releases/download/revgame-bundle-47481648586/SHA256SUMS.txt)

## 🧭 下次遇到照这个顺序做

### 1. 认准失败的是哪一轮和哪个任务

先打开运行详情，记下运行编号、它绑定的完整 SHA 和失败 job 的名称。看构建和「验收附件并生成下载摘要」是否成功。展开红色发布步骤，重点查真正失败的接口、令牌 Contents 权限和 `--target` 参数。然后到该运行的 Artifacts 检查六份客户端和两份服务端是否仍在保留期内。若有包没生成或已过期，就先核对那个缺项。已有的产物越完整，恢复时需要重做的工作越少。 [原运行详情](https://github.com/Yokino337088/RevGame/actions/runs/47481648586)

以下 Bash 命令从一个有 `gh` 登录的终端执行。先用本次编号练习只读核对。排查新事故时换成实际运行编号，从第一条命令取得对应 SHA。

```bash
# 选中要查的仓库和运行，拿到它真正出包的完整源码 SHA。
repo=Yokino337088/RevGame
run_id=47481648586
source_sha=$(gh run view "$run_id" --repo "$repo" --json headSha --jq '.headSha')
tag="revgame-bundle-$run_id"
printf '%s %s\n' "$source_sha" "$tag"

# 查看每个任务，记下当前失败发布任务的 databaseId。
gh run view "$run_id" --repo "$repo" --json jobs \
  --jq '.jobs[] | {name, databaseId, conclusion}'

# 查看八份成品是否还在原运行里。
gh api "repos/$repo/actions/runs/$run_id/artifacts?per_page=100" \
  --jq '.artifacts[] | {name, expired, expires_at}'
```

### 2. 核对标签，再决定用哪条发布路径

到仓库根先查 `origin` 是对应仓库，再看同名标签的远端指向。正常的新流程已经在出包前固定了标签，重跑时按现有标签继续。如果查到同名标签指向别的提交，先停下来确定是选错了运行还是标签被其他人占用。**缺标签才补，已有标签要保留其指向。** 处理历史运行时，维护者可以在确认授权与源码后，用下方的 Git 命令登记它应有的标签。 [固定与核对标签的脚本](https://github.com/Yokino337088/RevGame/blob/23c926872845e9ac7d71c44f979b5457f3a10d82/tools/UnityCI/publish_bundle.sh#L11)

```bash
# 确认 origin 及标签目标，带 ^{} 的那行是注释标签的实际提交。
git remote get-url origin
git ls-remote --tags origin "refs/tags/$tag" "refs/tags/$tag^{}"

# 仅用于已确认缺标签的历史运行，并使用第 1 步拿到的完整 SHA。
git push origin "${source_sha}:refs/tags/$tag"

# 写入后读回真实引用，再进入发布。
git ls-remote --tags origin "refs/tags/$tag" "refs/tags/$tag^{}"
```

新流程的发布用 `--verify-tag` 和同名草稿即可继续。若正在恢复固定了旧脚本的历史运行，补标签后仍看到带旧 `target_commitish` 的创建请求被拒，就走本次草稿修复。先查看同名 Release。如果已经公开，直接检查它的附件。若尚无记录，由有相应仓库权限的维护者给已核对的标签建草稿，保持 `tag_name` 和旧脚本要核对的原始完整 SHA 一致。等待原发布任务完成验包再公开。 [旧脚本的草稿校验](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/tools/UnityCI/publish_bundle.sh#L20) · [创建 Release 的参数](https://docs.github.com/en/rest/releases/releases#create-a-release)

```bash
# 适用于仍跑旧版脚本且草稿确实缺失的历史运行。
# source_sha 和 tag 已在前两步核对，先建草稿供原发布任务续传。
gh api --method POST "repos/$repo/releases" \
  -f tag_name="$tag" \
  -f target_commitish="$source_sha" \
  -f name="RevGame 全平台出包 $run_id" \
  -f body="源码提交 $source_sha，构建与验收见 https://github.com/$repo/actions/runs/$run_id。" \
  -F draft=true \
  -f make_latest=false \
  --jq '{tag_name, target_commitish, draft}'
```

### 3. 让原运行只恢复发布，然后回读公开结果

在 Actions 里对失败的**最终发布任务**选择重新运行。用命令时，把第一步查到的那个发布 job 的 `databaseId` 填进命令，核对是当前失败的尝试。GitHub 继续用原运行的源码和引用，工作流直接下载同一轮八份附件，再验包、上传和回读摘要。本例最终公开后，运行仍然是 `47481648586`。 [重跑单个任务的规则](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/re-run-workflows-and-jobs#re-running-a-specific-job-in-a-workflow)

```bash
# 用第 1 步列出的当前失败发布任务 databaseId。
publish_job_id='替换为发布任务的 databaseId'
gh run rerun --repo "$repo" --job "$publish_job_id"
```

最后看四个可核对的结果。发布 job 通过，Release 已公开，源码标签仍指原构建提交，八份包与校验清单都在下载页。需要查某个包是否传错时，从 `release-manifest.json` 取这个名字的大小和摘要，用 GitHub 回读的附件信息逐项对照。实际下载后也能使用 `SHA256SUMS.txt` 复核。这个流程把报错、修复、复用和交付连在了同一份证据上，换个同事接手也能找到关键几步。 [本轮成品下载](https://github.com/Yokino337088/RevGame/releases/tag/revgame-bundle-47481648586) · [返回构建栏目](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA)
