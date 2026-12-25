# writer/ — G-Writer (GSE1001) 逆向资料库

本目录存放 Windows 工具 `G-Writer.exe` 的**全部反编译产物与原始样本**，作为 Linux 移植的参考实现（reference implementation）。

移植计划见上级目录的 [`../PLAN.md`](../PLAN.md)。

## Linux CLI 实现（已完成代码移植）

`gwriter/` 是纯 Python 3 标准库实现，使用 `ctypes` 直接调用
`libftd2xx.so`；不依赖 `.NET`、`pyserial` 或第三方包：

```bash
cd /home/yfzhao/ftdi_linux/writer
./bin/gwriter list-devices
./bin/gwriter --serial <SERIAL> --channel a probe
./bin/gwriter --serial <SERIAL> --channel a --yes write --file firmware.bin
make test
```

支持 `probe` / `info` / `erase` / `program` / `verify` / `read` /
`write(auto)`，以及 `--serial`、`--channel`、`--clock`、`--slow`、
`--config inc`、`--flash-config`、`--jtag-swap auto|off|on`、`--dry-run`、`--yes`、`--json`、
`--log-file`、`--verbose`、`--repeat`、`--retry`。

完整命令行说明、退出码、`ftdi_sio` 解绑排障、`inc` 字段和本次的真实硬件验证
状态见 [`docs/LINUX_USAGE.md`](docs/LINUX_USAGE.md)；FT4232H + GD25Q40 实机
`probe` / `read` / `verify` / `write` / `erase` 记录见
[`docs/GSE_HARDWARE_VALIDATION.md`](docs/GSE_HARDWARE_VALIDATION.md)。

---

## 目录说明

| 目录 | 内容 | 用途 |
|---|---|---|
| `decompiled/` | 反编译出的完整 C# 工程（19 个 `.cs` + `.csproj` + `.sln`） | **主要参考实现**，移植时逐项对照 |
| `artifacts/` | 从源码中提取的两段 RISC-V 机器码 + Flash 参数表 | 移植时**直接复用**，无需重写 |
| `docs/` | 逆向调查报告（架构、协议、内存映射、反汇编） | 先读这个 |
| `original/` | 原始 Windows 二进制与配套文件 | 行为对照、验证基准 |
| `notes/` | 工具链与复现步骤 | 重做一遍反编译时用 |

---

## 建议阅读顺序

1. `docs/逆向调查报告.md` —— 全局图景，含两条烧写通道的完整协议表。
2. `decompiled/riscv.cs` —— 主体（4018 行）。前 1900 行是 RISC-V 调试模块，1900 行之后是 Flash 驱动。
3. `decompiled/jtag.cs` —— 底层（1823 行）。重点看 `TCK_TMS_OUT` / `TCK_TMS_IN` / `jtag_scan`：**2 线复用 TMSC** 的关键在这里。
4. `decompiled/usb_cdc.cs` —— 第二条通道（595 行），协议简单，可最后看。
5. `decompiled/Main.cs` —— 业务编排，对应新工具的 CLI 语义。

---

## 源码文件清单（按重要性）

| 文件 | 行数 | 内容 |
|---|---|---|
| `riscv.cs` | 4018 | RISC-V DM v0.13 + SiFive SPI + Flash 烧写/校验/擦除 |
| `Main.cs` | 2331 | 主窗体与业务流程（halt/erase/program/verify/resume、双分区、配置） |
| `jtag.cs` | 1823 | FTDI MPSSE 位操作、TAP 状态机、设备枚举与初始化 |
| `HexBox.cs` | 1052 | 十六进制视图控件（**移植时丢弃**，纯 UI） |
| `usb_cdc.cs` | 595 | USB-CDC bootloader 协议（第二条通道） |
| `ImageUpgrade_Control.cs` | 569 | 镜像升级界面 |
| `Main.Designer.cs` | 421 | 界面布局（**移植时丢弃**） |
| `UserCommand.cs` | 340 | 手发命令调试界面 |
| `Setup.cs` | 252 | 设置界面（写 `inc`） |
| `flash.cs` | 65 | Flash 参数数据结构（JSON 映射） |
| 其余 `*.Designer.cs` / `View.cs` / `CompareView.cs` | — | 纯 UI，**移植时丢弃** |

> 反编译输出保留了 IL 层面的 `Token: 0x...` / `File Offset: 0x...` 注释，这是正常现象，不影响阅读。

---

## artifacts/ 说明

| 文件 | 大小 | 说明 |
|---|---|---|
| `nuclei_program_tbl.bin` | 1068 B | Flash 烧写算法。位置无关 RISC-V 机器码，运行时加载到 `0x8000_0000` 执行 |
| `crc_program_tbl.bin` | 1100 B | Flash CRC 校验算法，同样 PIC |
| `flash_config.json` | 1092 B | 原程序附带的 Flash 参数表（**含错误数据，见下**） |

烧写算法入口反汇编（验证其为自洽 PIC 代码）：

```
0x80000000  00000117   auipc  sp, 0            # sp = pc
0x80000004  42C10113   addi   sp, sp, 0x42C    # 栈顶 = 0x8000042C（块末尾）
0x80000008  18C000EF   jal    ra, +0x18C       # 主例程 @0x80000198
0x8000000C  00100073   ebreak                  # 返回调试器
```

调用约定（`a0..a5`）：

```
a0 = 0x10004000            SPI 控制器基地址
a1 = 页大小                (256 或 flash_cfg.flash_page_size)
a2 = 0x80008000            数据暂存区
a3 = 0x20000000 | offset   目标 Flash 偏移
a4 = 长度                  (每次 ≤ 2048)
a5 = SPI 命令码            (0x02 = Page Program)
```

### ⚠️ `flash_config.json` 的数据是脏的

- `gd25q40` 的 `flash_id` 写成 `19273576`，而真实 JEDEC ID 是 `0x1340C8 = 1261768`。**该配置项永远匹配不上真实芯片。**
- `flash_size` = `5390984`，不是 2 的幂（GD25Q40 实际 512 KB）。

真正生效的是 `riscv.cs` 里硬编码的 6 个 ID 表（强制 512 KB / 256 B 页）。**移植时以代码为准，不要以这个 JSON 为准。**

---

## 原始样本（original/）

| 文件 | 说明 |
|---|---|
| `G-Writer.exe` | 2,231,296 B，.NET 4.0 WinForms |
| `G-Writer.pdb` | 267,776 B，**完整调试符号**（泄露原始路径 `D:\work\gsv2201s\tools\gwriter`） |
| `FTD2XX_NET.dll` | FTDI 官方 .NET 封装 1.1.0.0 |
| `Newtonsoft.Json.dll` | 13.0.1 |
| `flash_config.json` / `inc` | 运行期配置文件 |

> `inc` 是 28 字节文本，内容 `0，1，0，0，0，0，0`，**分隔符是全角逗号 `，`（U+FF0C）**，7 个字段。移植时必须原样兼容，否则解析失败。

---

## 法律与使用边界

- 本资料来自对**本地合法持有**软件的技术分析，仅供内部维护与 Linux 平台适配使用。
- 该软件为芯片原厂（GSCoolink 基石酷联）的产线工具，**非开源项目**。对外分发移植成果前需取得原厂授权。
- 不要在未授权的第三方设备上使用本工具链。
