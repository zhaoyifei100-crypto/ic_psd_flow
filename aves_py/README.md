# AVES Python CLI

macOS 使用 Python 3.10+。实机需先执行 `brew install libusb`。

```sh
cd aves_py
python3 -m venv .venv
source .venv/bin/activate
python -m pip install -e . pytest
python -m pytest
xml=../../gs_svn/gse1002/aves/GSE1K2_NTO.xml
aves --xml "$xml" list
aves --xml "$xml" --interface CDR list
aves --xml "$xml" read eth_bgr_pd
aves --xml "$xml" write eth_bgr_pd 1
aves --xml "$xml" --interface CDR dump
aves script ../../gs_svn/gse1002/aves/GSE1002ES1_aves.txt --dry-run
```

测试从本目录的 avesblue-mac-handoff.zip 读取原始样本。缺少 ZIP 时跳过样本测试。
默认每次调用创建独立的全零模拟寄存器，write 在同一次调用中回读。
实机在子命令前加 `--ftdi --channel 1`（A，B 为 2），可加 `--serial SN`。
`aves --ftdi scan` 输出七位地址。实机脚本要求 `--section "段落名"`。
FT4232H 设定 100 kHz，实机未验证。GSV6221 资料待补。

脚本支持 UTF-8、章节、页、段落、十六进制写入、毫秒延时和 include this。
预览按文件顺序展开所有段落，遇到缺失引用输出 UNRESOLVED INCLUDE。
执行前会拒绝含未解析引用的选区。外部 include 和 SETTINGS 参数尚未实现。
交接包的 gsu1001_2025_nto_scripts.txt 引用 04-10 write_EQ_ram，
gsu1001_nto_scripts.txt 引用 01-01-13 Set pipe_dp1 send clkdiv10，均未找到匹配段落。
