# PhoneDTMF

《深空当铺：可能是偷的》电话按键系统依赖模组，为其他模组提供通话中的 DTMF 数字输入回调。

```text
Mod ID      phone_dtmf
DLL         PhoneDTMF.dll
命名空间    PhoneDTMF
安装目录    Mods/PhoneDTMF
```

## 工坊与演示

- Steam 创意工坊：https://steamcommunity.com/sharedfiles/filedetails/?id=3854719387
- 《深空友人帐》：https://steamcommunity.com/sharedfiles/filedetails/?id=3854719666
- 演示视频：https://www.bilibili.com/video/BV1zDyczAEPS

## 仓库结构

```text
PhoneDTMF/
  src/                    C# 源码
  PhoneDTMF.csproj
  manifest.xml
  dist/                   可直接安装的构建产物
    PhoneDTMF.dll
    manifest.xml
```

## 安装

将 `dist/` 内全部文件放入：

```text
<游戏目录>\Mods\PhoneDTMF\
```

启用后，其他模组可通过 `PhoneDTMF.DtmfApi.Register` 注册代码回调。`DeepSpaceFriendBook` 需要先启用本模组才能使用电话服务。

## 构建

需要 .NET SDK 与游戏 Managed 目录。默认引用：

```text
D:\Steam\steamapps\common\Probably Stolen\Probably Stolen_Data\Managed
```

其他路径可覆盖：

```powershell
dotnet build .\PhoneDTMF.csproj -c Release -p:SkipInstall=true -p:ManagedDir="<游戏目录>\Probably Stolen_Data\Managed"
```
