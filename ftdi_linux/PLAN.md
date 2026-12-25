# G-Writer (GSE1001) → Linux 移植计划

> 目标仓库：`yfzhao@gse:~/ftdi_linux`
> 建立日期：2026-12-11
> 资料目录：`writer/`（反编译产物 + 原始样本 + 逆向报告）

## 实施状态（2026-12-19）

- **代码已落地**：`writer/gwriter/`（D2XX ctypes → MPSSE 两线 →
  RISC-V DM/progbuf → Flash）及 `writer/bin/gwriter` 可执行入口。
- **CLI 已实现**：`probe`/`info`/`erase`/`program`/`verify`/`read`/`write(auto)`，
  以及 `--serial`、`--channel`、`--clock`、`--slow`、`--config`、`--flash-config`、
  `--dry-run`、`--yes`、`--json`、`--log-file`、`--verbose`、`--repeat`、`--retry`。
  逐项用法与退出码见 `writer/docs/LINUX_USAGE.md`。
- **JTAG 引脚自动交换**：新增 `--jtag-swap auto|off|on`（默认 `auto`，MDI/MDIX
  风格）；`auto` 先试原始 `TCK=AD0/TMSC=AD1` 的 IDCODE/DTMCS 签名，失败后
  重新初始化并尝试交换 `TCK=AD1/TMSC=AD0`，交换模式使用 `0x81` GPIO 采样。
  结果 `jtag_swap=normal|swapped` 可见。
- **离线测试**：`cd writer && make test`，67 项通过（配置/CRC/镜像 header/
  页分块、设备选择、MPSSE/TAP 字节序列、RISC-V 指令编码与 DMI 批处理头、
  Flash 命令/读 ID/读取/编程暂存逻辑）。
- **实机验证已完成**（2026-12-19，FT4232H `AD8B2NFNA/B` + GD25Q40）：
  Channel A `probe` 通过（IDCODE `0x12000a6d`、MISA `0x40001104`、Flash ID
  `0x1340c8`）；整片 512 KiB `read` 和 32 块硬件 CRC `verify` 通过；在原本
  全 `0xFF` 的第 7 块 `0x70000` 上跑通 `write`（4097 B 范围擦除→编程→CRC→
  resume）并做逐字节 readback 校验，随后擦回全 `0xFF`，再次整片 verify
  通过。另已核对 `gse1002_adc0_1g/Debug/1002.bin`（18816 B；该目录实际构建
  产物，无 `gse1002.bin` 文件）与 Flash 完全一致，实机 CRC `0x64a3514f`
  PASS。另已按用户要求执行全片 `write --chip-erase`（chip erase → 写入
  `1002.bin` → CRC verify → resume），一次完整耗时 **13.515 秒**；重写后整片
  512 KiB verify 32 块 PASS（等于 `1002.bin` + `0xFF` 填充）。详细记录见
  `writer/docs/GSE_HARDWARE_VALIDATION.md`。
- **剩余未实现项**：USB-CDC（P6 可选）；JTAG CLI 若遇 `inc` 字段 5=1 会拒绝
  执行（可 `--force-jtag` 强制使用 JTAG）。

---

## 0. 一句话目标

在 Linux 上做一个**命令行烧写工具**，替代 Windows 下的 `G-Writer.exe`，能够通过 FTDI 调试口对目标板（GSV2201S / RISC-V + SPI NOR）完成 **probe / erase / program / verify / read / dump**，并可在产线脚本中无人值守运行。

---

## 1. 背景与可行性结论

### 1.1 软件身份

| 项 | 值 |
|---|---|
| 程序 | `G-Writer.exe`（窗口标题 `G-Writer v1.00`），2,231,296 字节 |
| 类型 | .NET Framework 4.0 / WinForms / AnyCPU |
| 依赖 | `FTD2XX_NET.dll` 1.1.0.0、`Newtonsoft.Json` 13.0.1 |
| 保护 | 无加壳 / 无混淆 / 无授权校验 / 无联网 / 无反调试 |
| 符号 | 自带完整 `G-Writer.pdb` |
| 原始工程 | `D:\work\gsv2201s\tools\gwriter`（PDB 泄露） |
| 目标芯片 | GSV2201S（基石酷联 GSCoolink，Type-C/DP1.4→HDMI2.0，内置 RISC-V MCU + Flash） |

### 1.2 逆向结论

- 反编译获得 **19 个 `.cs` 文件、12,208 行**可读 C#（变量名/方法名完整保留）。
- 核心链路已完全还原：
  `FTDI MPSSE 位操作` → 2 线调试口（TCK + 双向 TMSC）→ `RISC-V Debug Module v0.13` → 执行 SRAM 内嵌算法 → `SiFive SPI 控制器` → SPI NOR Flash。
- 两段 RISC-V 算法已从源码中提取为二进制：`writer/artifacts/nuclei_program_tbl.bin`（1068 B，烧写）、`crc_program_tbl.bin`（1100 B，校验）。
- 第二条 USB-CDC bootloader 通道协议也已完整还原（115200 8N1，`CC cmd 33 ... sum`）。

**结论：移植是"换外壳 + 换传输层"，不需要重新逆向。**

### 1.3 为什么这件事有把握

| 原实现依赖 | Linux 对应物 | 状态 |
|---|---|---|
| `ftd2xx.dll`（Windows） | `libftd2xx.so` | 服务器 `library/d2xx_1.4.35/` **已有** |
| FTDI 硬件 | FT4232H `0403:6011` / `AD8B2NFN` | 服务器**已接**（Channel A/B MPSSE） |
| WinForms UI | CLI | 待写 |
| 注册表枚举串口 | `/dev/ttyACM*` | 待写（小） |
| `QueryPerformanceCounter` | `time.monotonic()` / `Stopwatch` | 待写（小） |
| RISC-V 算法 | 同一段机器码，架构无关 | **直接复用** |

唯一无法在服务器上验证的是「真实目标板」，需要 GSE1001 编程器 + GSV2201S 板子（或用 FT4232H 自制 3 线探针接目标调试口）。

---

## 2. 目标产物

### 2.1 命令行接口

```
gwriter probe                     # 探测链路：DTMCS → misa → FlashID
gwriter erase   [--chip|--range A-B]
gwriter program --file fw.bin [--offset 0x0]
gwriter verify  --file fw.bin [--offset 0x0]
gwriter read    --offset 0x0 --length 0x8000 --out dump.bin
gwriter info                      # DM 信息、SPI 版本、Flash 几何参数
gwriter raw --cmd CC 01 33        # 直发 CDC 命令（调试用）
```

全局参数：`--serial <SN>`（显式指定 FTDI 设备）、`--channel a|b`、`--clock <Hz>`、`--slow`、`--config <inc>`、`--verbose`。

### 2.2 目录结构（计划）

```
~/ftdi_linux/
├── PLAN.md                       # 本文件
├── README.md                     # 既有 FTDI lab 文档（保持不动）
└── writer/                       # 本项目
    ├── README.md                 # 资料索引
    ├── decompiled/               # 反编译 C# 源码（参考实现，只读）
    ├── artifacts/                # 算法二进制 + flash_config.json
    ├── docs/                     # 逆向调查报告
    ├── original/                 # 原始 Windows 样本（对照用）
    └── notes/                    # 工具链与过程记录
    # 后续代码将出现在：
    #   gwriter/  (Python 包)  或  src/gwriter/  (C)
    #   tests/    cli/    tools/
```

---

## 3. 现有资产盘点

### 3.1 服务器（已勘察）

| 项 | 值 |
|---|---|
| 主机 | `gse` / `10.0.20.24` / Ubuntu 26.04 LTS / kernel 7.0.0-43 |
| 用户 | `yfzhao` (uid 1001)，home `/home/yfzhao` |
| 磁盘 | 1.9T，已用 349G，剩 1.4T |
| 工具 | `git 2.53`, `python3 3.14.4`, `gcc 15.2`, `make 4.4.1`, `cmake 4.2.3`, `pkg-config 2.5.1` |
| **缺** | **`dotnet`（无 .NET SDK/Runtime）、`pip3` 命令（需 `python3 -m pip` 或 venv 确认）** |
| FTDI | **FT4232H，`0403:6011`，序列号 `AD8B2NFN`，Channel A/B 可用** |
| 已有工程 | `libftdi_bridge.so`（C ABI，I2C/4线SPI/3线SPI）、D2XX 1.4.35、LibMPSSE 0.6、pyftdi 源码 |

### 3.2 关键硬件事实

- FT4232H 在原 C# 代码里对应 `current_device == 1`，**是代码支持得最好的分支**（时钟分频 `6MHz/clock - 1`，`batch_size = 24`）。
- 原代码按「序列号末位为 `A`」挑设备；`AD8B2NFN` 末位是 `N`，**不能沿用这个启发式**，新工具必须用 `--serial` 显式指定。
- 原代码用的是 **ADBUS（低字节）**，即 **Channel A**。本 lab 的 Channel A 目前接 AD9522 I2C，正式烧写时需单独占用或改接。
- 引脚映射：`AD0 = TCK`，`AD1 = TMSC（TMS/TDI 复用 + TDO 读回，双向）`，GND。**共 3 根线。**

---

## 4. 技术选型

### 4.1 决策：语言与传输层

| 方案 | 描述 | 依赖 | 直接复用度 | 预估 | 评价 |
|---|---|---|---|---|---|
| **B（推荐）** | **Python 3 + `ctypes` 调 `libftd2xx.so`** | 无新增依赖（D2XX 已有） | 逐行 1:1 翻译 `jtag.cs` / `riscv.cs` | 2–3 人日 | 与 lab 现有 Python 技术栈一致；ctypes 直通 D2XX，函数语义与 `FTD2XX_NET` 完全对应；无需安装 .NET |
| A | C# / .NET 8 直译 | 需先装 .NET 8（~200MB） | 最高（原样搬运） | 1–2 人日 + 环境 0.5 天 | 翻译成本最低，但要在这台机器上引入新运行时；Ubuntu 26.04 的 .NET 可用性需先验证 |
| C | C（复用 `libftdi_bridge.so` 风格） | gcc + D2XX 头文件 | 低（6000 行 C# → C 重写） | 5–8 人日 | 性能最好但工作量最大，位级逻辑重写风险高 |
| D | 完全用 OpenOCD | — | 不可行 | — | 目标是 **2 线复用 TMSC**，不是标准 4 线 JTAG；OpenOCD 的 ftdi 驱动不适配 |

**采纳 B。** 理由：服务器零新增运行时依赖、与既有 lab 一致、1:1 翻译路径清晰、便于用"黄金数据流"做字节级比对。

> 若后续确认必须复用 C# 资产（例如要与 Windows 版长期双轨维护），再切 A，届时把 Python 版当作可执行规格说明（executable spec）。

### 4.2 分层架构（Linux 侧）

```
┌─────────────────────────────────────────────────────────┐
│ cli/            gwriter probe|erase|program|verify|read │  argparse
├─────────────────────────────────────────────────────────┤
│ app/            业务编排（对应 Main.cs 的 mcu_* 方法）    │
│                 halt → erase → program → verify → resume │
├─────────────────────────────────────────────────────────┤
│ flash/          SPI NOR 驱动 + 算法加载 + CRC32          │  ← riscv.cs 后半段
├─────────────────────────────────────────────────────────┤
│ riscv/          DM v0.13：DTMCS/DMI/abstract cmd/progbuf │  ← riscv.cs 前半段
├─────────────────────────────────────────────────────────┤
│ jtag/           TAP 状态机 + 2 线时序（TMS/TDI 复用）     │  ← jtag.cs
├─────────────────────────────────────────────────────────┤
│ mpsse/          MPSSE 字节队列（0x80/0x22/... opcode）   │  ← jtag.cs 底层
├─────────────────────────────────────────────────────────┤
│ d2xx/           ctypes 绑定 libftd2xx.so（~18 个函数）    │  ← FTD2XX_NET
└─────────────────────────────────────────────────────────┘
```

D2XX 需要绑定的函数（从原代码提取）：`FT_GetDeviceInfoList`、`FT_OpenEx`、`FT_Close`、`FT_ResetDevice`、`FT_Purge`、`FT_SetChars`、`FT_SetTimeouts`、`FT_SetLatencyTimer`、`FT_SetBitMode`、`FT_SetUSBParameters`、`FT_Write`、`FT_Read`、`FT_GetQueueStatus`、`FT_GetDeviceID`、`FT_GetDeviceInfo`、`FT_CyclePort`、`FT_GetLibraryVersion`、`FT_SetVIDPID`。

---

## 5. 分阶段计划

### P0 — 资料入库与环境确认（本次完成）

- [x] 反编译并产出完整 C# 源码
- [x] 提取两段 RISC-V 算法二进制
- [x] 产出逆向调查报告
- [x] 在 `~/ftdi_linux` 初始化本地 git
- [x] 建立 `writer/` 并归档全部资料
- [x] 勘察服务器硬件与工具链

**验收**：`git log` 有首个提交；`writer/` 内 19 个 `.cs` 齐全；`du -sh writer/` 与本地一致。

---

### P1 — D2XX 绑定层 + MPSSE 冒烟测试

**目标**：能在 Linux 上用 Python 打开 FT4232H，发一条 MPSSE 命令并读回。

任务：

1. `python3 -m venv` / 确认 `python3 -m pip` 可用；补充 `requirements.txt`（若走 venv）。
2. 写 `d2xx.py`：`ctypes` 结构体（`FT_DEVICE_LIST_INFO_NODE`）、错误码枚举、`~18` 个函数原型。
3. 写 `device.py`：枚举 → 按 `--serial` 打开 → `Reset` → `Purge` → `SetTimeouts` → `SetLatency` → `SetBitMode(0, 2)` 启用 MPSSE → 同步（`0xAA` echo）。
4. 写 `mpsse.py`：把 `jtag.cs` 里的 `SetGPIOLow` / `TCK_TMS_OUT` / `TCK_TMS_IN` / flush 逻辑翻译成字节队列构造器。
5. **回环测试**：把 AD0 与 AD1 短接（或用现有 lab 的 AD9144/AD9522 通道），验证时钟与读回一致。

**验收**
- `python3 -m gwriter.probe --serial AD8B2NFN --list` 能打印设备信息（Type=FT4232H，ID，LocId）。
- MPSSE 同步握手成功，`0xAA` 回显正确。
- 单元测试 `tests/test_mpsse_bytes.py`：给定 TAP 动作序列，输出字节流与预期十六进制串一致。

**预估**：0.5–1 人日。**风险**：`ftdi_sio` 内核驱动占用设备 → 需 `modprobe -r ftdi_sio` 或 udev 规则（见附录 A）。

---

### P2 — 2 线时序验证（关键里程碑）

**目标**：证明 Linux 侧产生的 MPSSE 字节流与 Windows 版**逐字节一致**。

任务：

1. 在 Windows 机器上用 **USBPcap + Wireshark** 抓一次成功烧写的完整 USB 流量（GSE1001 插入 → 烧写完成）。
2. 导出 D2XX 层的 `FT_Write` 字节流（Wireshark 里按 `usb.endpoint_address` 过滤 bulk OUT），存为 `tests/golden/*.bin`。
3. 给 Python 侧的 `mpsse.py` 加"录制模式"：不真发，只把构造出的字节流落盘。
4. 回放对比：解析黄金流里的"D2XX 写入序列"，与我们构造的序列做 diff。
5. 修正 `TCK_TMS_OUT` / `TCK_TMS_IN` / `tap_state_change_*` 的所有细节（位序、`type` 语义、flush 时机、`batch_size`）。

**验收**
- 对同一段 TAP 操作（IDCODE 读 + DTMCS 读 + 一次 DR scan），黄金流与本地产出**完全一致**（0 字节差异）。
- 无黄金流时，退化验收：能读出目标 `IDCODE = 0x00000001`（RISC-V 标准值）、`DTMCS.version = 0x1`、`DTMCS.abits = 0x7`。

**预估**：1–1.5 人日。**这是全项目最关键的一步**；此关一过，剩下都是纯逻辑。

> 若拿不到黄金流：用 FT4232H 回环 + 逻辑分析仪（或第二通道采样）自建参考，精度稍低但可行。

---

### P3 — RISC-V Debug Module

**目标**：`probe` 子命令能完整走通 `examine()`。

任务：

1. 移植 `dtmcontrol_scan` / `dmi_scan` / `dmi_opration` / `dmi_read` / `dmi_write`。
2. 移植抽象命令：`execute_abstract_command`、`register_read_abstract` / `register_write_abstract`、`wait_for_idle`、`dmregisters_check`。
3. 移植 progbuf 内存访问：`read_memory_progbuf*` / `write_memory_programbuf`（含 `riscv_program` 指令编码器 40+ 个方法）。
4. 移植 `dmcontrol_reset` / `set_hartsel` / `riscv_halt` / `riscv_resume` / `riscv_run`。

**验收**
- `gwriter probe` 输出与 Windows 版 `examine()` 的日志结构一致：`dtm control / abits / dmstatus / hartinfo / abstractcs / misa`。
- `misa` 读回非零且含 RV32/64 标识。
- `dfi` 压力测试 1000 次读写无超时。

**预估**：1 人日。

---

### P4 — Flash 层

**目标**：`erase` / `program` / `verify` / `read` 全通。

任务：

1. 加载 `artifacts/nuclei_program_tbl.bin` → `write_memory_programbuf(0x80000000, ...)`。
2. 移植 `flash_command()` 命令表（含 6 个硬编码 ID 的 512KB/256B 强制逻辑）。
3. 移植 `flash_erase` / `flash_program` / `flash_read` / `flash_checksum` / `flash_sr_*` / `flash_enable_xip`。
4. 移植 `xcrc32()`（标准反射 CRC-32，init `0xFFFFFFFF`，无 xorout）与 `get_crc32`。
5. `flash_config.json` 与 `inc` 解析（**注意 `inc` 用全角逗号 `，` 分隔，7 个字段**）。

**验收**
- 对已知固件：`program` + `verify` 通过，CRC 与 `flash_checksum` 一致。
- `read` 回读与源文件逐字节相同。
- 空片 `erase --chip` 后全 `0xFF`。
- 单次 512KB 烧写耗时记录（用于产线节拍评估）。

**预估**：1 人日。**风险**：`flash_config.json` 数据是脏的（`flash_id` 写错、`flash_size` 非 2 的幂），**以代码硬编码表为准**。

---

### P5 — CLI 收口与验收

任务：

1. `argparse` 子命令、退出码规范（0 成功 / 1 参数错 / 2 硬件错 / 3 烧写错 / 4 校验错）。
2. 日志：分级 + `--log-file`，机器可解析行（产线 MES 对接）。
3. 批量模式：`--repeat N`、失败重试、串行号写日志。
4. `--dry-run`（只连不烧）、`--yes`（跳过确认）。
5. 写 `docs/LINUX_USAGE.md`；补 `tests/`。

**验收**
- 全流程 `probe → erase → program → verify → read` 单命令跑通。
- 断线重连、超时、错芯片 ID 均返回明确错误码且不挂死。
- 连续 20 次烧写成功率 100%（有硬件时）。

**预估**：0.5–1 人日。

---

### P6 — 可选扩展

- USB-CDC bootloader 通道（`writer/usb_cdc` 协议已还原，`pyserial` ~100 行）
- 双分区 / A-B 镜像 / 引导选择（对应 `g_partition_size`、`Boot From Par 1/2`）
- GUI（Avalonia / PySide6），仅当操作员需要
- 产线夹具集成、条码绑定、烧写记录上传

---

## 6. 里程碑与总估

| 阶段 | 内容 | 预估 | 依赖 |
|---|---|---|---|
| P0 | 资料入库（已完成） | — | — |
| P1 | D2XX + MPSSE 冒烟 | 0.5–1 d | FT4232H |
| P2 | **2 线时序对齐（关键）** | 1–1.5 d | 黄金数据流 |
| P3 | RISC-V DM | 1 d | P2 |
| P4 | Flash 层 | 1 d | P3 |
| P5 | CLI 收口 | 0.5–1 d | P4 |
| **合计** | 可用的 Linux 烧写 CLI | **4–5.5 人日** | |

不含：GUI（+3–5 d）、CDC 通道（+0.5 d）、真实硬件联调（取决于板子到位时间）。

---

## 7. 风险登记

| # | 风险 | 影响 | 应对 |
|---|---|---|---|
| R1 | 无 GSE1001 / 目标板 | 阻断 P2 验收 | 用 FT4232H 自制 3 线探针；或先做纯离线回放（黄金流）验证 |
| R2 | 2 线时序细节有偏差 | 链路完全不通 | P2 黄金流逐字节比对，**不靠猜** |
| R3 | `ftdi_sio` 抢占设备 | 打不开设备 | 附录 A 的 udev/blacklist 方案 |
| R4 | 设备选择启发式失效 | 打不开正确设备 | 弃用"序列号末位 A"规则，改 `--serial` 显式指定 |
| R5 | `flash_config.json` 脏数据 | 误判 Flash 几何 | 以代码硬编码表为准，JSON 仅作补充 |
| R6 | 原代码本身有 bug（`SetClock` 慢速分支、若干 `// please add cmd` 空实现） | 行为不一致 | 以"Windows 版实测行为"为基准，不追求代码美观 |
| R7 | Python 3.14 过新，第三方库兼容性 | 环境问题 | 优先 ctypes 直连 D2XX（无第三方依赖）；必要时建 3.11 venv |
| R8 | 授权/合规 | 不能对外分发 | 本工具仅供内部使用；对外发布前需获得 GSCoolink 授权 |

---

## 8. 附录

### A. `ftdi_sio` 释放设备

```bash
# 临时
sudo modprobe -r ftdi_sio usbserial
# 永久（只对特定 VID:PID）
echo 'blacklist ftdi_sio' | sudo tee /etc/modprobe.d/blacklist-ftdi.conf
# 或为实验室设备写 udev 规则，避免每次 sudo
sudo tee /etc/udev/rules.d/99-ftdi.rules <<'EOF'
SUBSYSTEM=="usb", ATTR{idVendor}=="0403", ATTR{idProduct}=="6011", MODE="0666", GROUP="plugdev"
EOF
sudo udevadm control --reload-rules && sudo udevadm trigger
```

### B. 关键常量速查

| 名称 | 值 | 用途 |
|---|---|---|
| `SRAM_BASE` | `0x8000_0000` | 算法加载 / 栈顶 +0x42C / 暂存区 +0x8000 |
| `SPI_0_BASE_ADDR` | `0x1000_4000` | SiFive SPI 控制器 |
| `FLASH_XIP_BASE` | `0x2000_0000` | Flash 映射窗口 |
| 算法长度 | 1068 B（烧写）/ 1100 B（CRC） | `artifacts/*.bin` |
| 调试 TAP IR | IDCODE=0x01, DTMCS=0x10, DMI=0x11 | 5 bit |
| CDC 帧 | `CC cmd 33 [payload] sum8`，ACK=`A0` NACK=`00` | 通道 B |
| `inc` 分隔符 | 全角逗号 `，`，7 字段 | 配置 |

### C. 参考资料索引

- 逆向报告：`writer/docs/逆向调查报告.md`
- 原始样本：`writer/original/`
- 反编译源码：`writer/decompiled/`
- 算法二进制：`writer/artifacts/`
- 服务器既有 FTDI 工程说明：`../README.md`

---

*本计划随实施进展更新；每个阶段完成后在本文件对应条目打勾并记录实测数据。*
