# gwriter Linux CLI 使用说明

`gwriter` 是 Windows `G-Writer.exe` 的 Linux 命令行移植：通过 FTDI MPSSE 的
**两线 TMSC** 时序访问目标芯片的 RISC-V Debug Module v0.13，再把算法写入
SRAM，由目标芯片的 SPIFI/SiFive SPI 控制器操作 SPI NOR Flash。

本次实现没有使用 `.NET`，也没有第三方 Python 依赖；只通过 `ctypes` 调用
`libftd2xx.so`。

## 快速开始

```bash
cd /home/yfzhao/ftdi_linux/writer

# 查看 D2XX 设备（不会打开或复位设备）
./bin/gwriter list-devices

# 推荐显式指定序列号与通道；也可以用 --index N 直接选择接口
./bin/gwriter --serial <SERIAL> --channel a probe

# 生产流程：按镜像范围擦除块 -> 编程 -> CRC 校验 -> 可选 SR 保护 -> 复位并运行
./bin/gwriter --serial <SERIAL> --channel a --yes write --file firmware.bin

# 也可以分步执行
./bin/gwriter --serial <SERIAL> --channel a --yes erase --range 0x0-0x40000
./bin/gwriter --serial <SERIAL> --channel a --yes program --file firmware.bin
./bin/gwriter --serial <SERIAL> --channel a verify --file firmware.bin
./bin/gwriter --serial <SERIAL> --channel a read --offset 0 --length 0x40000 --out dump.bin
```

等价写法：在没有安装包时用 `python3 -m gwriter ...`，或安装后直接运行
`gwriter ...`：

```bash
cd /home/yfzhao/ftdi_linux/writer
python3 -m gwriter --help
python3 -m pip install --user .     # 可选；需要 setuptools
```

### 两个 shell 注意事项

1. 全局选项既可在子命令前也可在子命令后给出，例如
   `gwriter --serial X probe --json` 和 `gwriter probe --serial X --json`
   等价。
2. 十六进制值建议写成 `0x...`；整数参数也接受十进制。

## 命令

| 命令 | 作用 | 示例 |
|---|---|---|
| `list-devices` / `list` | 列出 D2XX 接口；不打开设备 | `./bin/gwriter --list` |
| `probe` | 复位 JTAG，读 IDCODE/DTMCS/DM 信息，读 MISA、SPI 版本、Flash ID/SR | `./bin/gwriter probe` |
| `info` | 与 `probe` 相同的链路与 Flash 几何信息 | `./bin/gwriter info` |
| `erase --chip` | Flash 芯片全片擦除 | `./bin/gwriter --yes erase --chip` |
| `erase --range START-END` | 擦除 `[START, END)` 覆盖到的 64 KiB 块 | `./bin/gwriter --yes erase --range 0x0-0x10000` |
| `erase` | 擦除整个已识别 Flash 容量（每块 64 KiB） | `./bin/gwriter --yes erase` |
| `program --file fw.bin` | 写入镜像；默认只写不擦 | `./bin/gwriter --yes program --file fw.bin --offset 0x0` |
| `verify --file fw.bin` | 默认用目标芯片 CRC 算法校验；`--readback` 改为逐字节回读 | `./bin/gwriter verify --file fw.bin` |
| `read` | 通过 XIP 回读 Flash 到本地文件 | `./bin/gwriter read --offset 0 --length 0x10000 --out dump.bin` |
| `write` / `auto` | 全自动：范围擦除或全片擦除 → 编程 → CRC 校验 → 可选 SR 保护 → 运行 | `./bin/gwriter --yes write --file fw.bin` |

### 全局参数

| 参数 | 默认 | 说明 |
|---|---|---|
| `--serial SERIAL` | 自动（仅当只有一组设备时） | 显式指定 FTDI 序列号；多设备时必须给出或给 `--index` |
| `--channel a\|b` | `a` | FT4232H/FT2232 的接口/通道；原始 C# 的 ADBUS 对应 Channel A |
| `--index N` | 无 | 直接使用 D2XX 设备列表下标，优先于 `--serial`/`--channel` |
| `--clock HZ` | `1000000` | MPSSE 基准 6 MHz 的整除分频；范围 92..6000000 Hz |
| `--slow` | 关闭 | 使用原始的慢速 100 kHz 时钟 |
| `--config FILE` | `writer/inc` | 原始七字段 `inc` 文件 |
| `--flash-config FILE` | `writer/artifacts/flash_config.json` | Flash 参数 JSON |
| `--force-jtag` | 关闭 | 忽略 `inc` 第 6 字段的 USB-CDC 选择，强制走 JTAG |
| `--jtag-swap auto\|off\|on` | `auto` | JTAG/I2C 复用引脚交换：`auto` 自动检测，`off`/`normal` 原始 TCK=AD0，`on`/`swapped` 使用 TCK=AD1、TMSC=AD0 |
| `--d2xx-lib FILE` | `GWITER_D2XX_LIBRARY` 或 `libftd2xx.so` | D2XX 动态库路径 |
| `-v`, `--verbose` | 关闭 | DEBUG 日志（输出到 stderr/日志文件） |
| `--log-file FILE` | 无 | 同时写日志文件（UTF-8，含时间戳） |
| `--json` | 关闭 | 结果以一整行 JSON 输出到 stdout |
| `-y`, `--yes` | 关闭 | 跳过终端确认；非交互环境执行破坏性命令时必须给 |
| `--dry-run` | 关闭 | 连接、probe 并打印计划，但不擦除/编程/写文件 |
| `--repeat N` | `1` | 完整执行 N 次，失败立即停止 |
| `--retry N` | `0` | 某次尝试失败后，用新会话最多再试 N 次 |
| `--list` | 关闭 | 顶层快捷列表，等价于 `list-devices` |

### JTAG/I2C 复用引脚自动交换（MDI/MDIX 风格）

JTAG 与 I2C 复用 FT4232H 低字节引脚，布线/转接可能把 TCK 与 TMSC 对调。
`--jtag-swap` 支持：

- `auto`（默认）：每个 session 打开时，先按原始映射 `TCK=AD0, TMSC=AD1`
  做 JTAG reset、读 IDCODE 与 DTMCS，并检查有效 RISC-V DTM 签名
  （IDCODE bit0=1、非全 0/全 F，DTMCS version=1，abits=1..16）。若不成立，
  重新初始化为 `TCK=AD1, TMSC=AD0` 后再试；两种都不行才报错，日志会列出
  两种映射各自的失败原因。检测在 `probe`/`verify`/`program`/`write`/`read`
  等所有需要打开目标的命令中都会执行，不只限于写入。
- `off` / `normal`：强制原始映射，不做交换检测。
- `on` / `swapped`：强制交换映射，不做检测。

交换模式不使用 MPSSE 的 `0x22` 读命令（它固定使用 AD0 作时钟），而是把
TMSC 引脚设为输入，用 `0x81` (`GET_DATA_BITS_LOW`) 直接采样低字节：

```text
原始: TCK=AD0, TMSC 驱动=AD1/输入=AD2  （保留原 0x22 行为）
交换: TCK=AD1, TMSC 驱动/输入=AD0      （使用 0x81 GPIO 采样）
```

`probe`/`info` 结果的 `jtag_swap` 字段会报告本次实际选中的模式
（`normal` 或 `swapped`）。例如：

```bash
./bin/gwriter --serial AD8B2NFN --channel a probe
# 结果会包含 jtag_swap=normal

# 强制/禁用自动检测
./bin/gwriter --jtag-swap off --serial AD8B2NFN --channel a probe
./bin/gwriter --jtag-swap on  --serial AD8B2NFN --channel a probe
```

自动检测仅在启动时使用轻量 IDCODE/DTMCS 签名筛选，随后仍会执行完整的
`examine` 和 Flash ID/SR 读取；两段都通过才算成功。

### 输出与退出码

- 正常结果写到 stdout，一行一个 `key=value`；`--json` 时是一行 JSON。
- 日志写到 stderr；时间戳/级别不混入 stdout 的 key/value。
- 退出码：

| 代码 | 含义 |
|---|---|
| `0` | 成功 |
| `1` | 参数/配置/用户拒绝确认等用法错误 |
| `2` | FTDI/D2XX/JTAG/DMI/SPI 硬件访问错误或超时 |
| `3` | 编程流程错误 |
| `4` | 回读/CRC 校验错误 |

常见 `probe` 结果示例：

```text
result=PASS
serial=AD8B2NFN
device_index=0
device_type=FT4232H
channel=a
clock_hz=1000000
jtag_swap=normal
jtag_idcode=0x00000001
dtmcs=0x...
misa=0x...
spi_version=0x...
flash_id=0x1340c8
flash_supported=true
...
```

## 安全性

`erase`、`program` 和 `write` 属于破坏性操作：

- 交互式终端下会列出计划并要求 `[y/N]` 确认；
- 非交互脚本必须显式传 `--yes`，否则退出码 1；
- `--dry-run` 不需要 `--yes`，但会先连上设备完成 probe 并读取镜像。

`program` 默认不擦除，只写入；如果目标不是已擦除状态，先自行 `erase`，或者
用 `program --erase`/`write`。`write` 默认在成功后调用
`riscv_resume(reset=True)` 使目标开始运行；不需要时可加 `--no-resume`。

## `inc` 配置与 Flash 参数

`inc` 是原工具的 7 字段文本，必须使用**全角逗号 `，`**（实现也兼容半角逗号）：

```text
0，1，0，0，0，0，0
```

| 字段 | 含义 |
|---|---|
| 0 | 启用 SR 保护（`write` 成功后写状态寄存器保护） |
| 1 | 启用 FE2P（原始 Windows 选项，保留在配置中） |
| 2 | 双分区模式（本 CLI 目前只实现单镜像直接按偏移烧写） |
| 3 | 分区大小档位（0/1/2） |
| 4 | 从分区 1 启动（保留） |
| 5 | 1 选择 USB-CDC 通道；本 CLI 为 FTDI JTAG CLI，此值为 1 时会拒绝执行，除非 `--force-jtag` |
| 6 | 未知 Flash ID 时强制使用默认 512 KiB / 256 B 参数 |

### 原版 JSON 的已知脏数据

`artifacts/flash_config.json` 的 `gd25q40` 条目是脏的：`flash_id=19273576`
并不等于真实 JEDEC ID `0x1340C8 (1261768)`，`flash_size=5390984` 也不合法。
实现与原 `riscv.cs` 一致：

- 六个硬编码 ID（`1261768, 1269893, 1258078, 1269854, 1261600, 1269939`）
  强制按 512 KiB、256 B 页处理，命令表也用硬编码；
- 其它 ID 才查 `flash_config.json`；匹配不到且 `inc[6]=0` 时，`probe` 报告
  `flash_supported=false`，破坏性命令拒绝执行；
- 可给 `--flash-config` 指定修好的配置，或设置 `inc[6]=1` 强制默认参数。

### 原版 SVID header 的 4 KiB 前移

原 `mcu_init_program_buff()` 在镜像中检测
`AA AA AA AA ?? ?? ?? ?? ?? ?? 55 55 55 55`，且第 5/6 字节为 `22 02` 时，
在 512 KiB 范围内把镜像整体向后移动 4096 字节并在前面填 `0xFF`。
本 CLI 在 `--offset 0` 时默认保留这一兼容行为；用 `--no-header-shift` 关闭。
指定非零 `--offset` 时不会做前移。与原始 `program_size < 524288` 条件一致，
已经占满容量（`program_size + 4096 > capacity`）的镜像保持原样、不做前移。

## `ftdi_sio` 占用（第一步排障）

Linux 的 `ftdi_sio` 内核驱动会占用接口；此时 D2XX 可能返回
`FT_DEVICE_NOT_OPENED`，或者设备列表里 `Flags=1` 且序列号/类型为空。
**本 CLI 不会运行 sudo，也不会自动 unbind 系统驱动。** 先确认该接口不是
别的设备（例如 Digilent/串口终端）：

```bash
lsusb | grep -i 0403
for f in /sys/bus/usb/devices/*/idVendor; do
  [ "$(cat "$f")" = 0403 ] && echo "${f%/idVendor} $(cat "${f%/idVendor}/product" 2>/dev/null)"
done
```

确认是 GSE1001 的 FT4232H 后，按 README/原始实验室步骤临时 unbind：先查
`/sys/bus/usb/drivers/ftdi_sio/` 下的接口名（例如 `1-8:1.0`），再：

```bash
echo "1-8:1.0" | sudo tee /sys/bus/usb/drivers/ftdi_sio/unbind
echo "1-8:1.1" | sudo tee /sys/bus/usb/drivers/ftdi_sio/unbind
./bin/gwriter list-devices
```

FT4232H 通常保留 Channel C/D 给串口，只解绑 A/B；每次重新枚举 USB 后都可能
需要重做。需要持久规则时参考上级 `README.md` 的 udev/blacklist 章节。

## 实现结构

```text
writer/
├── gwriter/
│   ├── d2xx.py       ctypes -> libftd2xx.so
│   ├── device.py     D2XX 设备/通道选择
│   ├── jtag.py       两线 MPSSE 字节队列、TAP 状态转移、IDCODE
│   ├── riscv.py      DM v0.13、抽象命令、progbuf、内存访问、算法运行
│   ├── flash.py      SiFive SPI 寄存器、SPI NOR 擦写/读/ID/SR/CRC
│   ├── image.py      CRC32、SVID header shift、页对齐分块
│   ├── config.py     inc / flash_config.json 解析与 6 个硬编码 ID
│   ├── session.py    connect -> probe -> 高层操作
│   ├── cli.py        argparse 子命令、日志、确认、退出码、retry/repeat
│   └── errors.py     错误类型与退出码
├── bin/gwriter
├── artifacts/        nuclei/crc 算法二进制 + 原始 flash_config.json
├── tests/            unittest 离线测试（67 项）
├── docs/LINUX_USAGE.md
└── inc               默认 `0，1，0，0，0，0，0`
```

## 测试与验证状态

```bash
cd /home/yfzhao/ftdi_linux/writer
make test
```

离线测试覆盖：`inc` 全角逗号与 7 字段、脏 JSON 的 512 KiB 覆盖、CRC 表与
标准测试向量、SVID header 4096 字节 shift、页分块、设备选择/通道选择、
MPSSE 基础字节、原始复位字节序列、DMI 指令编号与批处理头部、RISC-V 指令
编码、Flash ID 的真实 4 次 RX 读取顺序等。

本次在 gse 上的实机验证（2026-12-19，FT4232H `AD8B2NFNA/B`）已完成：

- `--serial AD8B2NFN --channel a probe`：通过；`jtag_idcode=0x12000a6d`、
  `misa=0x40001104`、Flash ID `0x1340c8`、GD25Q40 512 KiB / 256 B、SR 0。
- 整片 512 KiB `read`：通过；完整备份 SHA-256
  `72e8b52a0150f26763f7703d91de6994d6e5a5380c69c5b99b1841289266bbb6`，
  工具 CRC32 `0xe19d030d`。
- 整片 `verify`（硬件 CRC 算法，32 × 16 KiB）：通过；`verify --readback`
  4 KiB 通过。
- 在原本全 `0xFF` 的第 7 块 `0x70000` 上执行 `write`（4097 字节范围擦除 →
  编程 → CRC → resume）：通过；`verify --readback` 与 `read` 导出的文件
  逐字节一致。
- 随后用 `erase --range 0x70000-0x80000` 擦回该块，读回全 `0xFF`，与原始
  备份的块 7 相同；再次整片 `verify` 通过。
- `gse1002_adc0_1g/Debug/1002.bin`（18816 B，该目录实际构建产物）与 Flash
  0..18816 完全一致，硬件 CRC `verify` 通过：`crc32=0x64a3514f`，
  `blocks=2`，首次尝试即 PASS。
- 已按用户要求执行全片 `write --chip-erase`：`chip erase` + 写入 18816 B +
  硬件 CRC verify + resume 共 **13.515 秒**（其中 chip erase 1.29 s、编程
  7.54 s、verify 0.89 s、probe/初始化 3.55 s）。重写后整片 512 KiB CRC
  verify（与 `1002.bin`+`0xFF` 填充比较）32 块全部 PASS。

详细命令输出、备份路径和实机排障记录见
[`GSE_HARDWARE_VALIDATION.md`](GSE_HARDWARE_VALIDATION.md)。

## 与原 Windows 版的关系

- 二线 TMSC 的 MPSSE 时序、TAP 恢复序列、DMI/抽象命令位域、progbuf 批量
  读写流程、六个硬编码 Flash ID 与原始脏 JSON 的处理均直接对照
  `decompiled/G-Writer/*.cs` 移植；
- CRC32 实际是 **MSB-first 0x04C11DB7、init=0xFFFFFFFF、xorout=0**
  （即 CRC-32/MPEG-2 的多项式/位序），不是反向 IEEE CRC；见
  `image.xcrc32()`，测试向量 `"123456789" -> 0x0376E6E7`；
- `decompiled/`、`original/`、`artifacts/` 是反编译/参考资料，运行期只读
  `artifacts/*.bin` 与配置；
- 本实现不提供 `usb_cdc.py` 通道（原计划 P6 可选），只提供 FTDI JTAG CLI。

外发/量产分发前请仍按 `writer/README.md` 的授权提示确认原厂授权。
