# ftdi_linux — GSE1001 / GSV2201S FTDI JTAG Flash Writer

Linux 下通过 FT4232H + MPSSE 两线调试口（TCK + 双向 TMSC）访问
GSV2201S/GSV2201 的 RISC-V Debug Module，并向 SPI NOR Flash
执行 `probe / read / erase / program / verify / write` 的命令行工具。

本项目同时保留了早期 FT4232H I2C/SPI lab 的 C bridge、D2XX、
LibMPSSE 参考资料和实验记录，见[旧 FTDI Lab 文档](docs/FTDI_LAB_LEGACY.md)。

## 当前状态（gse 实机验证）

2026-12-19 在 gse（`10.0.20.24`）的 FT4232H 与 GD25Q40 上验证：

- `probe`：PASS
  - `jtag_idcode=0x12000a6d`
  - `dtmcs=0x00007071`，`abits=7`
  - `dmstatus=0x004aeaa2`，`misa=0x40001104`
  - `spi_version=0x00010100`
  - `flash_id=0x001340c8`，512 KiB / 256 B 页，`flash_sr=0x0000`
- 整片 512 KiB `read`、32 块硬件 CRC `verify`、`--readback`：PASS
- 全片 `write --chip-erase`（擦除 + 写入 18,816 B + CRC verify + resume）：
  **一次 13.515 秒**
  - 其中 probe/初始化约 3.55 s、chip erase 1.29 s、编程 7.54 s、
    CRC verify 0.89 s、resume 0.14 s
- 当前项目固件 `/home/yfzhao/Projects/gs_git/gse1002_adc0_1g/Debug/1002.bin`
  （18,816 B）与 Flash 逐字节一致
  - SHA-256 `646412f57b54053fbd03d608da0f484c0a8172dc779c575b115470bce8c37863`
  - 工具 CRC32 `0x64a3514f`
- 离线单元测试：**67 项通过**

完整命令输出、测试记录与排障过程见
[writer/docs/GSE_HARDWARE_VALIDATION.md](writer/docs/GSE_HARDWARE_VALIDATION.md)。

> `--clock` 默认保持原版 1 MHz。提高 `--clock` 可缩短 JTAG/DMI 搬运时间，
> 但需要板级信号质量验证；不要在生产参数里未经测试地调高。

## 快速开始

```bash
cd /home/yfzhao/ftdi_linux/writer

# 1. 查看 FTDI D2XX 接口
./bin/gwriter list-devices

# 2. probe（默认 --jtag-swap auto，自动检测 TCK/TMSC 是否交换）
./bin/gwriter --serial AD8B2NFN --channel a probe

# 3. 校验当前项目的 1002.bin 是否与 Flash 一致
./bin/gwriter --serial AD8B2NFN --channel a verify \
  --file /home/yfzhao/Projects/gs_git/gse1002_adc0_1g/Debug/1002.bin

# 4. 全片擦除 + 写入 + CRC verify + resume（破坏性，必须 --yes）
./bin/gwriter --serial AD8B2NFN --channel a --yes \
  write --file /home/yfzhao/Projects/gs_git/gse1002_adc0_1g/Debug/1002.bin \
  --chip-erase

# 5. 只读回一段 Flash
./bin/gwriter --serial AD8B2NFN --channel a read \
  --offset 0 --length 0x10000 --out /tmp/flash-dump.bin

# 6. 跑测试
make test
```

不需要安装额外 Python 包；直接运行源码入口即可；需要 `libftd2xx.so`
（gse 上为 `/usr/local/lib/libftd2xx.so`）。也可以：

```bash
python3 -m gwriter --help
python3 -m pip install --user .       # 可选，安装后可直接运行 gwriter
```

## 当前硬件

| 项 | 值 |
|---|---|
| Host | `gse@10.0.20.24` |
| FTDI | FT4232H，`0403:6011`，product string `ADV8003 EB` |
| D2XX index 0 | serial `AD8B2NFNA`，description `ADV8003 EB A`，Channel A |
| D2XX index 1 | serial `AD8B2NFNB`，description `ADV8003 EB B`，Channel B |
| 当前目标 | Channel A 接 RISC-V 调试口；Channel B 未接目标（读回全 F） |
| Flash | GD25Q40，JEDEC ID `0x1340c8`，512 KiB / 256 B 页 |
| JTAG 正常映射 | `TCK=AD0`，`TMSC=AD1`（输入采样 AD2） |
| JTAG 交换映射 | `TCK=AD1`，`TMSC=AD0`（使用 `0x81` GPIO 采样） |

FT4232H 的 Channel C/D 仍可被 `ftdi_sio` 占用；A/B 两个 MPSSE 接口需要
不被 `ftdi_sio` 占用。D2XX `--list` 的 `open=yes / UNKNOWN / 空序列号`
通常表示内核驱动或别的进程占着接口，请按
[LINUX_USAGE.md 的 ftdi_sio 章节](writer/docs/LINUX_USAGE.md#ftdi_sio-占用第一步排障)
手动解绑；CLI 不会自动运行 sudo 或改系统驱动。

## 目录结构

```text
ftdi_linux/
├── README.md                       # 本文件
├── PLAN.md                         # G-Writer 移植计划与实施记录
├── writer/                         # ★ FTDI JTAG Flash Writer（Python CLI）
│   ├── bin/gwriter                 # 可直接执行入口
│   ├── gwriter/                    # D2XX/JTAG/RISC-V/Flash/CLI 实现
│   ├── artifacts/                  # nuclei/crc RISC-V 算法 + flash_config.json
│   ├── docs/LINUX_USAGE.md         # 完整命令行/配置/安全说明
│   ├── docs/GSE_HARDWARE_VALIDATION.md
│   ├── tests/                      # unittest 离线测试 67 项
│   ├── inc                         # 原始全角逗号七字段配置
│   └── Makefile / pyproject.toml
├── docs/FTDI_LAB_LEGACY.md         # 旧 FT4232H I2C/SPI lab README
├── docs/PROGRESS.md                # 早期 AD9522 I2C bring-up 记录
├── src/ftdi_bridge/                # 旧统一 C bridge（I2C / 4-wire / 3-wire SPI）
├── build/linux_x86_64/             # 旧 libftdi_bridge.so 构建产物
├── library/                        # D2XX 1.4.35、LibMPSSE 0.6、pyftdi 参考
└── work/                           # 旧 I2C/SPI 实验文件
```

旧 `src/ftdi_bridge`、`library/`、`work/` 与 `docs/PROGRESS.md` 是先前 lab
资产；新 Flash Writer 位于 `writer/`。

## CLI 命令

| 命令 | 作用 |
|---|---|
| `list-devices` / `list` | 列出 D2XX 接口，不打开设备 |
| `probe` / `info` | JTAG reset、读 DTMCS、DM、misa、SPI 版本、Flash ID 和 SR |
| `erase` | 按 `--chip` 全片擦除，或按 `--range START-END` 以 64 KiB 块擦除 |
| `program --file fw.bin` | 写入镜像（默认只写不擦）；可加 `--erase`、`--verify`、`--resume` |
| `verify --file fw.bin` | 默认用目标芯片算法做硬件 CRC 校验；`--readback` 做逐字节比较 |
| `read --offset N --length N --out dump.bin` | 通过 XIP 回读 Flash 到文件 |
| `write` / `auto` | 范围或全片擦除 → 编程 → CRC verify → 可选 SR 保护 → resume |

常用全局参数：

- `--serial AD8B2NFN`、`--channel a|b`、`--index N`
- `--clock HZ`（默认 `1000000`）、`--slow`（100 kHz）
- `--jtag-swap auto|off|on`（默认 `auto`，见下）
- `--config FILE`（`inc`）、`--flash-config FILE`
- `--dry-run`、`--yes`、`--json`、`--verbose`、`--log-file FILE`
- `--repeat N`、`--retry N`、`--force-jtag`

完整参数、退出码（0/1/2/3/4）与示例见
[writer/docs/LINUX_USAGE.md](writer/docs/LINUX_USAGE.md)。

### JTAG/I2C 引脚复用与自动交换

JTAG 与 I2C 复用 FT4232H 低字节引脚，TCK/TMSC 可能被对调。
`--jtag-swap auto`（MDI/MDIX 风格）在每次 session 打开时：

1. 先按 normal 映射读 IDCODE/DTMCS，检查 RISC-V DTM 签名（IDCODE bit0=1、
   非全 0/全 F；DTMCS version=1，abits=1..16）；
2. 不成立时重新初始化 MPSSE，切到 swapped 映射再试；
3. 两种都失败才返回退出码 2。

强制模式：`--jtag-swap off`/`normal` 或 `--jtag-swap on`/`swapped`。
`probe` 输出中的 `jtag_swap=normal|swapped` 显示实际问题使用的映射。
交换模式不能沿用固定时钟在 AD0 的 `0x22`，因此用 `0x81 GET_DATA_BITS_LOW`
采样低字节；验证与限制见
[GSE_HARDWARE_VALIDATION.md](writer/docs/GSE_HARDWARE_VALIDATION.md)。

## 安全与配置

- `erase`、`program`、`write` 是破坏性命令，交互式终端会确认；非交互必须显式
  传 `--yes`，否则退出码 1。`--dry-run` 可只连接/查看计划。
- `program` 默认不擦除；`program --erase` 或 `write` 会在写入前擦除。
- `write` 默认范围为镜像覆盖的 64 KiB 块，完成后做 CRC verify 并按 `inc`
  决定是否启用 SR 保护，最后 resume；`--chip-erase` 使用全片擦除。
- `inc` 是原版 7 字段全角逗号文件（默认 `writer/inc`，内容
  `0，1，0，0，0，0，0`）。字段 5=1 选择 USB-CDC，本 JTAG CLI 会拒绝执行
  （除非 `--force-jtag`）。
- `artifacts/flash_config.json` 的原始 `gd25q40` 数据是脏的；代码对六个
  硬编码 Flash ID 强制 512 KiB/256 B，其它 ID 才查 JSON。详见
  [LINUX_USAGE.md](writer/docs/LINUX_USAGE.md)。
- 支持原版 SVID header 的 4096 字节前移逻辑（offset 0 且镜像有空间时）；
  `--no-header-shift` 可关闭。

## 实现

```text
writer/gwriter/
├── d2xx.py      # ctypes -> libftd2xx.so
├── device.py    # D2XX 设备/通道选择
├── jtag.py      # 两线 MPSSE、TAP 状态机、IDCODE、引脚交换
├── riscv.py     # RISC-V DM v0.13、抽象命令、progbuf、run_algorithm
├── flash.py     # SiFive SPI、SPI NOR 擦写/读/ID/SR/CRC
├── image.py     # CRC32、SVID header shift、页对齐分块
├── config.py    # inc / flash_config.json
├── session.py   # connect/probe 与高层 Flash 操作、auto swap
├── cli.py       # argparse、日志、确认、退出码、retry/repeat
└── errors.py
```

核心协议对照 `writer/decompiled/G-Writer/*.cs` 移植。CRC32 实际为
MSB-first `0x04C11DB7`、init `0xFFFFFFFF`、无 xorout（CRC-32/MPEG-2
位序），测试向量 `"123456789" -> 0x0376E6E7`。算法机码由
`writer/artifacts/nuclei_program_tbl.bin`（1068 B）和
`crc_program_tbl.bin`（1100 B）提供。

## 测试与文档

```bash
cd /home/yfzhao/ftdi_linux/writer
make test       # unittest，67 项
make compile
```

- [writer/docs/LINUX_USAGE.md](writer/docs/LINUX_USAGE.md) — 完整 CLI/配置/排障
- [writer/docs/GSE_HARDWARE_VALIDATION.md](writer/docs/GSE_HARDWARE_VALIDATION.md) — 实机结果、时间与问题修复
- [docs/FTDI_LAB_LEGACY.md](docs/FTDI_LAB_LEGACY.md) — 旧 I2C/SPI C bridge 与 lab 资料
- [writer/README.md](writer/README.md) — 反编译参考与移植资料索引
- [PLAN.md](PLAN.md) — 移植计划、实施状态与原始技术分析

## 法律/使用边界

`writer/decompiled/` 与 `writer/original/` 来自对合法持有软件的逆向分析；
原产线工具及其派生移植成果仅供内部维护与平台适配，对外分发前需确认
芯片原厂授权。详见 [writer/README.md](writer/README.md)。
