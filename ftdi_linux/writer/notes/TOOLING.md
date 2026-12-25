# 反编译工具链与复现步骤

记录本次逆向所用的工具、版本与命令，便于日后重做或在其它样本上复用。

---

## 1. 样本信息

```
G-Writer.exe    2,231,296 B   PE32 / AnyCPU / .NET Framework 4.0 WinForms
G-Writer.pdb      267,776 B   Full PDB
FTD2XX_NET.dll     74,520 B   FTDI 2009-2013, v1.1.0.0
Newtonsoft.Json.dll 576,040 B Json.NET 13.0.1
```

判定依据：
- 数据目录 `Dir[14]`（CLI Header）非零 → 是 .NET 程序集
- 节区只有 `.text` / `.rsrc` / `.reloc`，无加壳特征
- PDB 为 Full 类型（含局部变量名与源文件路径）

---

## 2. 工具

**dnSpyEx v6.6.0（netframework 版）**

- 项目：<https://github.com/dnSpyEx/dnSpy>
- 资产：`dnSpy-netframework.zip`（31,956,698 B）
- 选择理由：本机只有 .NET Framework 4.8、没有 .NET SDK，而 netframework 版 dnSpy 是唯一**免安装、可直接以控制台批处理**的成熟 C# 反编译器。

下载与解压（PowerShell）：

```powershell
$ProgressPreference='SilentlyContinue'
Invoke-WebRequest -Uri 'https://github.com/dnSpyEx/dnSpy/releases/download/v6.6.0/dnSpy-netframework.zip' `
                  -OutFile dnSpy-netframework.zip -UseBasicParsing
Expand-Archive -LiteralPath dnSpy-netframework.zip -DestinationPath dnspy -Force
```

---

## 3. 反编译命令

```powershell
.\dnspy\dnSpy.Console.exe `
    --asm-path  <样本目录> `
    --no-resources `
    --spaces 4 `
    -o <输出目录> `
    <样本目录>\G-Writer.exe
```

关键参数说明：

| 参数 | 作用 |
|---|---|
| `--asm-path` | 依赖程序集搜索路径（否则解析不到 `FTD2XX_NET` / `Newtonsoft.Json`） |
| `--no-resources` | 不解包 `.resources`，避免输出一堆位图 |
| `--spaces 4` | 4 空格缩进 |
| `-o` | 输出成完整 VS 工程（含 `.csproj` / `.sln`） |

其它可用语言：`-l` 后接 GUID 可切 IL / VB / IL-with-C#，排查位级细节时看 IL 更直接：

```
C#        {4162dada-67c3-4de4-a5f3-6552c8353ece}
IL        {a4f35508-691f-4bd0-b74d-d5d5d1d0e8e6}
IL with C#{ca52a515-12ae-4182-bc88-81ed037c3d32}
```

---

## 4. 从源码中提取算法二进制

两段 RISC-V 机器码以 `private byte[] xxx = new byte[] { ... }` 的形式内嵌在 `riscv.cs`（约 3362 行起）。提取方法：正则抓取数组体，把 `byte.MaxValue` 替换为 `255`，收集所有整数，按字节写出。

```python
import re
txt = open("riscv.cs", encoding="utf-8").read()
for name in ("nuclei_program_tbl", "crc_program_tbl"):
    m = re.search(name + r"\s*=\s*new byte\[\]\s*\{(?<body>[\s\S]*?)\};", txt)
    body = re.sub(r"byte\.MaxValue", "255", m.group("body"))
    body = re.sub(r"//.*", "", body)
    nums = [int(x) for x in re.findall(r"\b\d+\b", body)]
    open("artifacts/%s.bin" % name, "wb").write(bytes(nums))
```

校验结果：`nuclei_program_tbl` = **1068 字节**（= 267 个字，与代码里 `write_memory_programbuf(0x80000000, 4, 267, ...)` 的 267 完全吻合），`crc_program_tbl` = **1100 字节**（275 字）。

> 长度与调用点吻合，是"提取正确"的强证据。

---

## 5. 从 PDB 恢复原始路径

PDB 里的源文件路径是明文 ASCII，直接扫即可：

```powershell
$b = [IO.File]::ReadAllBytes("G-Writer.pdb")
[regex]::Matches([Text.Encoding]::ASCII.GetString($b), '[A-Za-z]:\\[^\x00]{3,200}\.cs') |
    ForEach-Object { $_.Value } | Sort-Object -Unique
```

结果指向 `D:\work\gsv2201s\tools\gwriter\`，据此确认了目标芯片族为 GSV2201S。

---

## 6. 若要用 ILSpy 复核

ILSpy 的输出与 dnSpy 略有差异（尤其 `goto` 与 `switch` 的还原风格），交叉比对有助于确认少量可疑片段：

- GUI 版：ILSpy 9.x（WPF，需 .NET Desktop Runtime）
- CLI 版：`ilspycmd`（需 .NET SDK，`dotnet tool install -g ilspycmd`）

本次**未安装 .NET SDK**，因此只用 dnSpy 一路到底；如需二次复核再补装。

---

## 7. 已知的反编译噪音（不用管）

- 每个成员上方有 `// Token: 0x0600005F RID: 95` —— IL 元数据标记，正常。
- 方法签名后有 `File Offset: 0x...` —— PDB 序列点信息。
- 少量 `goto IL_0212;` —— `switch` 被编译成跳转表后的还原结果（如 `flash_command()`），语义正确但可读性差。
- 自动生成的 `*.Designer.cs` —— 界面布局代码，移植时整体丢弃。
