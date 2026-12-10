# 放到 GitHub 上

## 先准备

将分享包解压，打开包含 `README.md`、`LunaDeskPet.cs` 和 `assets/` 的目录。发布前确认角色素材、代码和台词有权分享，检查没有私人或公司文件。建议先建 Private 仓库；确认公开范围后再改成 Public。此分享包未预设许可证。

## 方法一：只用网页

1. 登录 https://github.com/new 。Repository name 填 `LunaDeskPet`，Description 可填写 `三角洲露娜喵桌宠，带透明桌面鼠标瞄准训练。`。
2. 先选择 Private，暂不添加 README、.gitignore 和 License（本地包中已经有 README 和 .gitignore）。点 Create repository。
3. 空仓库页面点 `uploading an existing file`，进入上传页。有文件的仓库也可以从 `Add file → Upload files` 进入。
4. 拖入解压目录的**内部文件和子文件夹**，包括 README.md、.gitignore、源码、assets、docs、voices、三个 cmd 等。不要只上传 ZIP，也不要把外层目录再套一层。确认目录层级完整，尤其是 assets 和 docs/images。
5. Commit message 填 `Initial commit: LunaDeskPet v0.2.4`，提交到 main。回到 Code 页确认 README 和图片显示正确。如网页无法保留文件夹层级，改用下面的 Git 方法。
6. 私有仓库测试无误、确认分享权限后，在 Settings → General → Danger Zone 的 Change repository visibility 将仓库改成 Public。

## 更新已经存在的仓库和发行版

1. 解压 `LunaDeskPet-v0.2.4-source-r1.zip`，在仓库根目录使用 `Add file → Upload files` 上传内部所有文件和子文件夹，保留路径并提交到 `main`。不要将 ZIP 文件本身上传到代码仓库。
2. 如果已经发布 `v0.2.4`，可以编辑该 Release，删除旧 Windows ZIP 附件，再上传 `LunaDeskPet_v0.2.4_Windows-r1.zip`，更新说明后保存。旧 tag 指向的 GitHub 自动源码归档不会因此更新。
3. 如果希望自动生成的 Source code (zip) 也包含最新 README 与图片，推荐在新提交上创建新 tag `v0.2.4-r1` 和新 Release，上传同一个新版 Windows ZIP。`r1` 仅表示文档及打包修订，程序仍为 v0.2.4。

## 方法二：Git 命令（以后更新更方便）

先安装 Git for Windows（https://git-scm.com/download/win），创建一个空仓库，然后在解压目录空白处右键打开终端（PowerShell / Git Bash）。依次执行：

```bash
git init -b main
git add .
git status
git commit -m "Initial commit: LunaDeskPet v0.2.4"
git remote add origin https://github.com/YOUR_USERNAME/LunaDeskPet.git
git push -u origin main
```

将 `YOUR_USERNAME` 换成自己的 GitHub 用户名，或复制空仓库页面显示的 HTTPS URL。Git 若提示缺少提交身份，按提示设置 `git config user.name "你的名字"` 和 `git config user.email "你的提交邮箱"`（可使用 GitHub 设置中的 noreply 邮箱），再执行 commit。首次推送一般会提示通过浏览器登录。不要使用 GitHub 登录密码作为 Git 推送密码。

以后修改文件后：

```bash
git add .
git status
git commit -m "Describe what changed"
git push
```

## 添加 Releases（可选）

推荐上传可运行的源码 ZIP，而不是把 EXE、压缩包和源码全塞进 Git 仓库历史。

1. 仓库首页点击 Releases → Create a new release / Draft a new release。
2. Choose a tag 输入 `v0.2.4`，选择创建新 tag，Target 为 main。
3. 标题填 `LunaDeskPet v0.2.4`，正文复制本目录 `RELEASE_NOTES.md` 的内容。
4. 上传 `LunaDeskPet_v0.2.4_Windows-r1.zip` 作为附件。它是源码包，用户需要解压并运行 `start.cmd`，不是预编译 EXE。也可以使用 GitHub 自动生成的 Source code (zip)。
5. 建议勾选 pre-release（开发测试版），确认说明和附件后发布。如果仍不确定素材公开权利，请保持私有。

官方教程：[创建仓库](https://docs.github.com/en/repositories/creating-and-managing-repositories/creating-a-new-repository)、[上传文件](https://docs.github.com/en/repositories/working-with-files/managing-files/adding-a-file-to-a-repository)、[管理 Releases](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository)。
