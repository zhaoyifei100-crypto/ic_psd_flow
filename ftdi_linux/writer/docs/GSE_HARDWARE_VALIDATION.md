# gse FT4232H / GD25Q40 实机验证记录

日期：2026-12-19（Asia/Shanghai）

主机：`gse` / `10.0.20.24`

工具：`/home/yfzhao/ftdi_linux/writer/bin/gwriter`

## 连接与设备选择

FT4232H 已重新接入 gse：

- USB：`0403:6011`，product string `ADV8003 EB`，底层 serial `AD8B2NFN`
- D2XX 设备 0：`AD8B2NFNA`，`FT4232H`，description `ADV8003 EB A`，LocId `0x1071`
- D2XX 设备 1：`AD8B2NFNB`，`FT4232H`，description `ADV8003 EB B`，LocId `0x1072`
- 两个 MPSSE 接口没有绑定 `ftdi_sio`；Channel C/D 仍由 `ftdi_sio` 占用。
  本轮没有运行 sudo，也没有修改系统驱动。

通道映射使用 D2XX 的 A/B 序列号后缀（而不是 LocId 或列表猜测）：

```bash
./bin/gwriter --serial AD8B2NFN --channel a probe
./bin/gwriter --serial AD8B2NFN --channel b probe
```

Channel A 为目标调试口；Channel B 本次读到 `idcode=0xffffffff`，未接目标。

## Probe

命令：

```bash
./bin/gwriter --serial AD8B2NFN --channel a probe
```

结果（退出码 0）：

```text
result=PASS
serial=AD8B2NFNA
device_index=0
device_type=FT4232H
channel=a
clock_hz=1000000
jtag_idcode=0x12000a6d
dtmcs=0x00007071
abits=7
dmstatus=0x004aeaa2
misa=0x40001104
spi_version=0x00010100
flash_id=0x001340c8
flash_name=default Flash
flash_capacity=524288
flash_page_size=256
flash_sr=0x0000
flash_supported=true
```

关键解码：

- DTMCS version=1，abits=7，idle=7
- `misa=0x40001104`（RV32）
- Flash JEDEC ID `0x1340C8`，即被原版硬编码表识别的 512 KiB / 256 B 页
  Flash（README 记为 GD25Q40）；状态寄存器 `SR=0x0000`

## Read / Verify

在读 Flash 前已把 Channel A 目标 hart 停在 debug halt，不执行擦写。

```bash
./bin/gwriter --serial AD8B2NFN --channel a read \
    --offset 0 --length 0x80000 --out /tmp/gwriter-flash-full.bin
```

- 结果：`PASS`，长度 524288
- 工具 `xcrc32`：`0xe19d030d`
- SHA-256：`72e8b52a0150f26763f7703d91de6994d6e5a5380c69c5b99b1841289266bbb6`
- 备份副本：`/home/yfzhao/ftdi_backups/gwriter-AD8B2NFN-full-20261219-145100.bin`
- 4 KiB 与 16 KiB 两次独立回读均与完整 dump 相同

硬件 CRC 校验（32 × 16 KiB）：

```bash
./bin/gwriter --serial AD8B2NFN --channel a verify \
    --file /home/yfzhao/ftdi_backups/gwriter-AD8B2NFN-full-20261219-145100.bin
```

结果：`PASS`，`verify_mode=crc32`，`blocks=32`，耗时约 21 秒。

`verify --readback --file /tmp/gwriter-read-4k.bin`：`PASS`。

## 写入/擦除的保留区域验证

完整备份显示块 1..7（`0x10000..0x7ffff`）均为全 `0xFF`，因此只在**已擦除的
第 7 块 `0x70000`** 做写入验证，不覆盖块 0 的现有固件：

1. 生成 4097 字节确定性测试数据（非 4 字节对齐，特意覆盖尾部 padding）。
2. 执行完整 `write` 流程（范围擦除 → 编程 → 硬件 CRC 校验 → resume）：

```bash
./bin/gwriter --serial AD8B2NFN --channel a --yes \
    write --file /tmp/gwriter-test.bin --offset 0x70000
```

输出：`result=PASS`，`bytes=4097`，`verified=true`，`resumed=true`，
`crc32=0x8f0327f9`。

3. 精确回读比较：

```bash
./bin/gwriter --serial AD8B2NFN --channel a verify --readback \
    --file /tmp/gwriter-test.bin --offset 0x70000
```

结果：`PASS`；`read` 到本地文件后 `cmp` 完全一致。

4. 擦回第 7 块：

```bash
./bin/gwriter --serial AD8B2NFN --channel a --yes \
    erase --range 0x70000-0x80000
```

结果：`PASS`；重新 `read` 的 64 KiB 块全为 `0xFF`，并与验证前备份的块 7
逐字节相同。再次整片 `verify` 32 块通过。

## 与项目当前 bin 的 CRC 对照

用户给出的 `.../gse1002_adc0_1g/Debug/gse1002.bin` 在该目录（以及项目内）
并不存在。该项目的 README、`linux/SHA256SUMS` 和 makefile 指向的实际构建
产物是 `Debug/1002.bin`（18,816 字节）；按该文件检查：

- SHA-256：`646412f57b54053fbd03d608da0f484c0a8172dc779c575b115470bce8c37863`
  （与 `linux/SHA256SUMS` 中的记录一致）
- 工具 CRC32 (`xcrc32`)：`0x64a3514f`
- Flash `0x00000..0x04980` 与该 bin 逐字节一致；`0x04980..0x80000` 全 `0xFF`
- 实机命令：

```bash
./bin/gwriter --serial AD8B2NFN --channel a verify \
  --file /home/yfzhao/Projects/gs_git/gse1002_adc0_1g/Debug/1002.bin
```

结果：`PASS`，`verify_mode=crc32`，`bytes=18816`，`blocks=2`，
`crc32=0x64a3514f`。第一次尝试即通过（修复下文的 anyhavereset 问题后）。

## 全片擦除、重写与耗时（15:07）

在用户明确要求后，执行了全片 `erase --chip` 并重新写入 `Debug/1002.bin`：

```bash
./bin/gwriter --serial AD8B2NFN --channel a --yes --verbose \
  write --file /home/yfzhao/Projects/gs_git/gse1002_adc0_1g/Debug/1002.bin \
  --chip-erase
```

命令退出码 0；结果：`bytes=18816`、`flash_id=0x001340c8`、
`crc32=0x64a3514f`、`verified=true`、`resumed=true`。

计时（Python `time.monotonic()` 包住整条 CLI，含进程启动）：

| 阶段 | 日志时间跨度 |
|---|---:|
| FTDI 打开 + probe/examine/Flash 识别 | 3.55 s |
| Chip erase | 1.29 s |
| 编程 18,816 B（0x0000..0x4980） | 7.54 s |
| 硬件 CRC verify（2 块） | 0.89 s |
| resume | 0.14 s |
| **日志内合计** | **13.415 s** |
| **外层实测总耗时** | **13.515 s** |

随后用 `/tmp/gse1002_expected_512k.bin`（`1002.bin` + `0xFF` 填充到 512 KiB）
运行整片 `verify`：`PASS`、`blocks=32`、`crc32=0xe19d030d`、耗时约 21 秒，
确认 chip erase 后整个 512 KiB 范围都等于 `1002.bin` + 全 `0xFF`。随后
resume 目标。原整片备份仍在
`/home/yfzhao/ftdi_backups/gwriter-AD8B2NFN-full-20261219-145100.bin`。

## 实机联调中发现并修复的问题

1. **D2XX handle 包装**：`D2XXLibrary.open_index()` 必须返回 `D2XXDevice`
   包装对象；最初直接返回 `ctypes.c_void_p`，导致初始化时无 `reset()` 方法。
2. **DMI 状态枚举数值**：RISC-V Debug Spec 和原 `riscv.cs` 均为
   `SUCCESS=0, RESERVED=1, FAILED=2, BUSY=3`。初版误设为 BUSY=0，导致 probe
   一直把成功当 BUSY 重试；修复后 probe 立即通过。
3. **通道选择**：Linux D2XX 对 FT4232H 返回 `AD8B2NFNA/B` 且两个接口 LocId
   不同。选择逻辑现在优先使用 A/B 序列号后缀决定通道，不再用 LocId 拒绝
   `--channel a|b`；只有无后缀的同 serial 歧义才会拒绝。
4. **硬件 CRC 必须开启 XIP**：CRC 算法从 `0x20000000` XIP 窗口取数；原
   `flash_checksum()` 未主动开启 XIP时读到全零（CRC `0x9eb4d52a`）。现在
   `FlashController.checksum()` 在运行前后按需 enable/restore XIP，整片 32 块
   CRC 与本地 CRC 全部一致。
5. **anyhavereset 被误带 haltreq**：probe 结束后第一次 `run_algorithm()` 会
   看到 `dmstatus.anyhavereset`；原实现用 `dmcontrol=0x90000001` 清除它，但
   该值同时带 `haltreq`，会把刚 resume 的 CRC 算法立即 halt，读到未完成的
   部分 CRC（实测首次失败值 `0x20000e55`），重试才成功。修复为：examine
   结束时写 `ackhavereset|haltreq|dmactive`（保持 halt 状态但清除 reset 事件）；
   `run_algorithm()` 中若仍看到 anyhavereset，则只写 `ackhavereset|dmactive`
   (`0x10000001`)，不再 haltreq。修复后 `Debug/1002.bin` 首次 verify 直接通过。
6. **verify 容错**：除修复根因外，保留单块 CRC 重试 3 次、readback 重读 1 次，
   作为 USB/JTAG 瞬时误码的额外保护；实际失败时会有 `WARNING` 日志，不会静默
   当作通过。

## JTAG/I2C 复用引脚交换自检

当前板卡没有物理交换，`--jtag-swap auto` 在实机上检测并选择了 normal：

```text
JTAG idcode=0x12000a6d (normal mapping)
JTAG pin mapping: normal (TCK=AD0, TMSC=AD1)
probe result ... jtag_swap=normal
```

`--jtag-swap on` 在当前 normal 布线上会按预期快速失败（退出码 2，读到的
IDCODE/DTMCS 均为 0），不会把错误映射误判为成功。

为了在不改线的条件下验证交换模式的 GPIO 采样时序，在 normal 布线上运行了
内部 `JtagEngine(swap=False, gpio_read=True)`：用 `0x81 GET_DATA_BITS_LOW`
采样 AD1 的替代读路径（而非原始 `0x22`）完整读到了
`idcode=0x12000a6d`、`DTMCS=0x7071`、`misa=0x40001104`、
`flash_id=0x001340c8`、`SR=0`；并成功执行 examine 与 resume。交换模式的
字节编码、方向掩码（`0x52`）和 `auto` 先 normal 后 swapped 的 fallback 逻辑
由离线单元测试覆盖。尚未在真正物理交换过 TCK/TMSC 的板卡上实测 swapped。

## 当前结论

FT4232H + 目标板的 **probe → read → verify CRC/readback → 范围 erase →
program → verify → resume** 链路已经在 gse 实机跑通，并在用户要求后完成了
**全片 chip erase → 重写 `Debug/1002.bin` → CRC verify → resume**，一次完整
操作实测 13.5 秒。重写后再做整片 512 KiB verify，结果与 `1002.bin` + 全
`0xFF` 填充完全一致。
