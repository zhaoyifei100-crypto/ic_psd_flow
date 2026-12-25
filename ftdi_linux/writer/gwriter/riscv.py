"""RISC-V Debug Module v0.13 and program-buffer memory access.

Direct Python port of the debugger half of writer/decompiled/G-Writer/riscv.cs.
The original program-buffer batch protocol is retained because it is what the
GSV2201S debug module expects.
"""

from __future__ import annotations

import enum
import logging
import time

from .errors import ProtocolError
from .jtag import SCAN_IO, SCAN_OUT, TAP_IDLE, _pack_bits


log = logging.getLogger(__name__)


class DmiOp(enum.IntEnum):
    NOP = 0
    READ = 1
    WRITE = 2


class DmiStatus(enum.IntEnum):
    # RISC-V Debug Spec DMI op status: 0=success, 2=failed, 3=busy.
    SUCCESS = 0
    RESERVED = 1
    FAILED = 2
    BUSY = 3


DMI_STATUS_NAMES = {
    0: "SUCCESS",
    1: "RESERVED",
    2: "FAILED",
    3: "BUSY",
}


class RiscvDebug:
    DMCONTROL = 0x10
    DMSTATUS = 0x11
    DMHARTINFO = 0x12
    DMABSTRACTCS = 0x16
    DMCOMMAND = 0x17
    DMABSTRACTAUTO = 0x18
    DMDATA0 = 0x04
    DBG_DCS = 0x7B0
    DBG_DPC = 0x7B1
    CSR_MSTATUS = 0x300
    CSR_MISA = 0x301
    GPR_S0 = 0x1008
    GPR_S1 = 0x1009
    GPR_A0 = 0x100A
    GPR_S2 = 0x1012

    ACCESS_REGISTER = 0x00200000
    ACCESS_MEMORY = 0x02000000
    TRANSFER = 0x00020000
    WRITE = 0x00010000
    # The bit names/locations differ between Access Register and Access
    # Memory: aarpostincrement is bit 18, aampostincrement is bit 19.
    AR_POSTINCREMENT = 0x00040000
    AM_POSTINCREMENT = 0x00080000
    EXECUTE_PROGBUF = 0x00001000
    ABSTRACT_CMD_BUSY = 0x00001000
    ABSTRACT_CMD_ERR_MASK = 0x00000700

    def __init__(self, jtag):
        self.jtag = jtag
        self.abits = 7
        self.dmi_busy_delay = 7
        self.dtmcs_idle = 0
        self.datacount = 0
        self.progbufsize = 0
        self.support_increment = True
        self.progbuf_cache = [0] * 32
        self.EXECUTE_DELAY = 7
        # The original constant is 2 (Environment.TickCount milliseconds).
        # A modestly larger budget avoids false timeouts from USB scheduling
        # jitter while still bounding a broken target.
        self.CMD_TIMEOUT = 100
        self.batch_size = int(getattr(jtag, "batch_size", 24))
        self.start_debug = 0
        self.program = Program()
        self.info = ""

    # ------------------------------------------------------------------- DMI
    def select_dmi(self):
        self.jtag.return_tap_state = TAP_IDLE
        self.jtag.queue_ir(0x11, 5)

    def dtmcontrol_scan(self, send=0):
        self.jtag.out_buffer.clear()
        self.jtag.push_idx = 0
        self.jtag.pop_idx = 0
        self.jtag.return_tap_state = TAP_IDLE
        self.jtag.queue_ir(0x10, 5)
        self.jtag.queue_dr(int(send) & 0xFFFFFFFF, 32, SCAN_IO)
        self.jtag.queue_ir(0x11, 5)
        bits = self.jtag.jtag_execute_queue()
        value = _pack_bits(bits) & 0xFFFFFFFF
        log.debug("DTMCS: 0x%X (sent 0x%08X)", value, int(send) & 0xFFFFFFFF)
        return value

    def increase_dmi_busy_delay(self):
        log.debug("increase dmi busy delay %d", self.dmi_busy_delay)
        self.dmi_busy_delay += self.dmi_busy_delay // 10 + 1
        self.dtmcontrol_scan(0x10000)

    def _dmi_scan(self, addr_out, data_out, op, execute_progbuf):
        self.jtag.out_buffer.clear()
        self.jtag.push_idx = 0
        self.jtag.pop_idx = 0
        self.jtag.return_tap_state = TAP_IDLE
        num_bits = self.abits + 2 + 32
        addr_mask = (1 << self.abits) - 1
        tmp = (
            ((int(data_out) & 0xFFFFFFFF) << 2)
            | int(op)
            | ((int(addr_out) & addr_mask) << 34)
        )
        self.jtag.queue_dr(tmp, num_bits, SCAN_IO)
        if self.dmi_busy_delay:
            self.jtag.jtag_idle(self.dmi_busy_delay)
        if execute_progbuf:
            self.jtag.jtag_idle(self.EXECUTE_DELAY)
        bits = self.jtag.jtag_execute_queue()
        result = _pack_bits(bits) & ((1 << num_bits) - 1)
        status = DmiStatus(result & 3)
        data_in = (result >> 2) & 0xFFFFFFFF
        addr_in = (result >> 34) & addr_mask
        return status, data_in, addr_in

    def dmi_operation(
        self,
        op,
        addr,
        data_out=0,
        execute_progbuf=False,
        ensure_success=True,
        timeout_ms=None,
    ):
        timeout_ms = self.CMD_TIMEOUT if timeout_ms is None else timeout_ms
        self.select_dmi()
        start = time.monotonic()
        status = DmiStatus.BUSY
        data_in = 0
        while True:
            status, data_in, _ = self._dmi_scan(
                addr, data_out, op, execute_progbuf
            )
            if status != DmiStatus.BUSY:
                break
            self.increase_dmi_busy_delay()
            if _elapsed_ms(start) > timeout_ms:
                raise ProtocolError(
                    "DMI timeout (BUSY) operation {}, addr 0x{:x}".format(
                        DmiOp(op).name, addr
                    )
                )
        if status != DmiStatus.SUCCESS:
            raise ProtocolError(
                "DMI status {} for operation {}, addr 0x{:x}".format(
                    DMI_STATUS_NAMES.get(int(status), str(status)),
                    DmiOp(op).name,
                    addr,
                )
            )
        if ensure_success:
            start = time.monotonic()
            while True:
                status, data_in, _ = self._dmi_scan(
                    addr, 0, DmiOp.NOP, False
                )
                if status != DmiStatus.BUSY:
                    break
                self.increase_dmi_busy_delay()
                if _elapsed_ms(start) > timeout_ms:
                    raise ProtocolError(
                        "DMI timeout (BUSY) waiting for NOP, addr 0x{:x}".format(addr)
                    )
            if status != DmiStatus.SUCCESS:
                raise ProtocolError(
                    "DMI NOP status {} for addr 0x{:x}, data 0x{:x}".format(
                        DMI_STATUS_NAMES.get(int(status), str(status)), addr, data_in
                    )
                )
        return data_in & 0xFFFFFFFF

    def dmi_read(self, address):
        return self.dmi_operation(DmiOp.READ, address)

    def dmi_read_exec(self, address):
        return self.dmi_operation(DmiOp.READ, address, execute_progbuf=True)

    def dmi_write(self, address, value):
        self.dmi_operation(DmiOp.WRITE, address, int(value) & 0xFFFFFFFF)

    def dmi_write_exec(self, address, value, ensure_success=True):
        self.dmi_operation(
            DmiOp.WRITE,
            address,
            int(value) & 0xFFFFFFFF,
            execute_progbuf=True,
            ensure_success=ensure_success,
        )

    # ---------------------------------------------------------- DM registers
    def dmstatus_read(self, authenticated=True):
        return self.dmi_read(self.DMSTATUS)

    def dmcontrol_reset(self):
        self.dmi_write(self.DMCONTROL, 0)
        self.dmi_write(self.DMCONTROL, 1)

    def wait_for_idle(self):
        start = time.monotonic()
        while True:
            abstractcs = self.dmi_read(self.DMABSTRACTCS)
            if (abstractcs & self.ABSTRACT_CMD_BUSY) == 0:
                return abstractcs
            if _elapsed_ms(start) > self.CMD_TIMEOUT:
                error = (abstractcs & 0x700) >> 8
                errors = [
                    "none",
                    "busy",
                    "not support",
                    "exception",
                    "halt/resume",
                    "reserved",
                    "reserved",
                    "other",
                ]
                raise ProtocolError(
                    "abstract command timeout: error {}, abstractcs=0x{:08x}".format(
                        errors[error], abstractcs
                    )
                )

    def execute_abstract_command(self, command):
        self.dmi_write_exec(self.DMCOMMAND, int(command) & 0xFFFFFFFF, False)
        try:
            abstractcs = self.wait_for_idle()
        except ProtocolError:
            # wait_for_idle() returned a negative value in the C# original,
            # after which execute_abstract_command still cleared the sticky
            # cmderr bits. Preserve that cleanup before propagating.
            try:
                self.dmi_write(self.DMABSTRACTCS, 0x700)
            except Exception as exc:
                log.debug("could not clear abstractcs error bits: %s", exc)
            raise
        error = (abstractcs & 0x700) >> 8
        if error != 0:
            # Clear the command error bits like the original.
            try:
                self.dmi_write(self.DMABSTRACTCS, 0x700)
            except Exception:
                pass
            raise ProtocolError(
                "abstract command 0x{:08x} failed, error {}, abstractcs=0x{:08x}".format(
                    command, error, abstractcs
                )
            )

    def read_abstract_arg(self, index, size_bits):
        offset = int(index) * int(size_bits) // 32
        return self.dmi_read(self.DMDATA0 + offset)

    def write_abstract_arg(self, index, size_bits, value):
        offset = int(index) * int(size_bits) // 32
        self.dmi_write(self.DMDATA0 + offset, int(value) & 0xFFFFFFFF)

    def register_read_abstract(self, offset):
        command = (
            self.ACCESS_REGISTER | self.TRANSFER | (int(offset) & 0xFFFF)
        )
        self.execute_abstract_command(command)
        return self.read_abstract_arg(0, 32)

    def register_write_abstract(self, offset, value):
        self.write_abstract_arg(0, 32, value)
        command = (
            self.ACCESS_REGISTER
            | self.TRANSFER
            | self.WRITE
            | (int(offset) & 0xFFFF)
        )
        self.execute_abstract_command(command)

    def set_hartsel(self, init, index):
        init = int(init) & 0xFFFFFFFF
        init &= 4227923967
        init &= 4294901823
        index_lo = int(index) & 1023
        init |= index_lo << 16
        index_hi = (int(index) >> 10) & 0x3F
        init |= index_hi << 6
        return init & 0xFFFFFFFF

    def riscv_select_current_hart(self):
        dmcontrol = self.dmi_read(self.DMCONTROL)
        dmcontrol = self.set_hartsel(dmcontrol, 0)
        self.dmi_write(self.DMCONTROL, dmcontrol)

    def access_memory_command(self, size, bvirtual, postincrement, write):
        command = self.ACCESS_MEMORY
        if bvirtual:
            command |= 0x00800000
        command |= (int(size) & 0xF) << 20
        if postincrement:
            command |= self.AM_POSTINCREMENT
        if write:
            command |= self.WRITE
        return command

    def read_memory_abstract(self, address, size, cnt, buffer=None):
        if buffer is None:
            buffer = bytearray(int(size) * int(cnt))
        command = self.access_memory_command(
            size, False, self.support_increment, False
        )
        updateaddr = True
        index = 0
        for j in range(int(cnt)):
            if updateaddr:
                self.write_abstract_arg(1, 32, int(address) + j * int(size))
            result_ok = True
            try:
                self.execute_abstract_command(command)
            except ProtocolError:
                result_ok = False
            if self.support_increment:
                if not result_ok:
                    self.support_increment = False
                    command = self.access_memory_command(size, False, False, False)
                    self.execute_abstract_command(command)
                elif self.read_abstract_arg(1, 32) == ((int(address) + int(size)) & 0xFFFFFFFF):
                    log.debug("abstract memory auto increment")
                else:
                    log.debug("abstract memory auto increment failed")
                    self.support_increment = False
            if not result_ok:
                raise ProtocolError("abstract memory read failed at 0x{:x}".format(address))
            value = self.read_abstract_arg(0, 32)
            for k in range(int(size)):
                buffer[index] = (value >> (8 * k)) & 0xFF
                index += 1
        return buffer

    # ----------------------------------------------------- RISC-V instruction encoders
    @staticmethod
    def bits(value, hi, lo):
        return (int(value) >> lo) & ((1 << (hi + 1 - lo)) - 1)

    @staticmethod
    def bit(value, b):
        return (int(value) >> b) & 1

    def inst_rd(self, r):
        return (self.bits(r, 4, 0) << 7) & 0xFFFFFFFF

    def inst_rs1(self, r):
        return (self.bits(r, 4, 0) << 15) & 0xFFFFFFFF

    def inst_rs2(self, r):
        return (self.bits(r, 4, 0) << 20) & 0xFFFFFFFF

    def imm_i(self, r):
        return (self.bits(r, 11, 0) << 20) & 0xFFFFFFFF

    def imm_s(self, r):
        return ((self.bits(r, 11, 5) << 25) | (self.bits(r, 4, 0) << 7)) & 0xFFFFFFFF

    def imm_b(self, r):
        return (
            (self.bits(r, 10, 5) << 25)
            | (self.bits(r, 4, 1) << 8)
            | (self.bit(r, 11) << 7)
            | (self.bit(r, 12) << 31)
        ) & 0xFFFFFFFF

    def imm_u(self, r):
        return (self.bits(r, 31, 12) << 12) & 0xFFFFFFFF

    def imm_j(self, r):
        return (
            (self.bits(r, 19, 12) << 12)
            | (self.bits(r, 10, 1) << 21)
            | (self.bit(r, 11) << 20)
            | (self.bit(r, 20) << 31)
        ) & 0xFFFFFFFF

    def jal(self, rd, imm):
        return (self.imm_j(imm) | self.inst_rd(rd) | 111) & 0xFFFFFFFF

    def csrsi(self, csr, imm):
        return (self.imm_i(csr) | self.inst_rs1(imm) | 24691) & 0xFFFFFFFF

    def sw(self, src, baseaddr, offset):
        return (
            self.imm_s(offset)
            | self.inst_rs2(src)
            | self.inst_rs1(baseaddr)
            | 8227
        ) & 0xFFFFFFFF

    def sd(self, src, baseaddr, offset):
        return (
            self.imm_s(offset)
            | self.inst_rs2(src)
            | self.inst_rs1(baseaddr)
            | 12338
        ) & 0xFFFFFFFF

    def sh(self, src, baseaddr, offset):
        return (
            self.imm_s(offset)
            | self.inst_rs2(src)
            | self.inst_rs1(baseaddr)
            | 4146
        ) & 0xFFFFFFFF

    def sb(self, src, baseaddr, offset):
        return (
            self.imm_s(offset)
            | self.inst_rs2(src)
            | self.inst_rs1(baseaddr)
            | 35
        ) & 0xFFFFFFFF

    def lw(self, rd, baseaddr, offset):
        return (
            self.imm_i(offset)
            | self.inst_rd(rd)
            | self.inst_rs1(baseaddr)
            | 8195
        ) & 0xFFFFFFFF

    def ld(self, rd, baseaddr, offset):
        return (
            self.imm_i(offset)
            | self.inst_rd(rd)
            | self.inst_rs1(baseaddr)
            | 12291
        ) & 0xFFFFFFFF

    def lh(self, rd, baseaddr, offset):
        return (
            self.imm_i(offset)
            | self.inst_rd(rd)
            | self.inst_rs1(baseaddr)
            | 4099
        ) & 0xFFFFFFFF

    def lb(self, rd, baseaddr, offset):
        return (
            self.imm_i(offset)
            | self.inst_rd(rd)
            | self.inst_rs1(baseaddr)
            | 3
        ) & 0xFFFFFFFF

    def csrw(self, src, csr):
        return (self.imm_i(csr) | self.inst_rs1(src) | 4211) & 0xFFFFFFFF

    def addi(self, dest, src, imm):
        return (
            self.imm_i(imm) | self.inst_rd(dest) | self.inst_rs1(src) | 19
        ) & 0xFFFFFFFF

    def csrr(self, rd, csr):
        return (self.imm_i(csr) | self.inst_rd(rd) | 8307) & 0xFFFFFFFF

    def csrrs(self, rd, rs, csr):
        return (
            self.imm_i(csr) | self.inst_rd(rd) | self.inst_rs1(rs) | 8307
        ) & 0xFFFFFFFF

    def csrrw(self, rd, rs, csr):
        return (
            self.imm_i(csr) | self.inst_rd(rd) | self.inst_rs1(rs) | 4211
        ) & 0xFFFFFFFF

    def csrrci(self, rd, zimm, csr):
        return (
            self.imm_i(csr) | self.inst_rd(rd) | self.inst_rs1(zimm) | 28787
        ) & 0xFFFFFFFF

    def csrrsi(self, rd, zimm, csr):
        return (
            self.imm_i(csr) | self.inst_rd(rd) | self.inst_rs1(zimm) | 24691
        ) & 0xFFFFFFFF

    def fsw(self, src, baseaddr, offset):
        return (
            self.imm_s(offset)
            | self.inst_rs2(src)
            | self.inst_rs1(baseaddr)
            | 8231
        ) & 0xFFFFFFFF

    def fsd(self, src, baseaddr, offset):
        return (
            self.imm_s(offset)
            | self.inst_rs2(src)
            | self.inst_rs1(baseaddr)
            | 12327
        ) & 0xFFFFFFFF

    def flw(self, dest, baseaddr, offset):
        return (
            self.imm_i(offset)
            | self.inst_rs2(dest)
            | self.inst_rs1(baseaddr)
            | 8199
        ) & 0xFFFFFFFF

    def fld(self, dest, baseaddr, offset):
        return (
            self.imm_i(offset)
            | self.inst_rs2(dest)
            | self.inst_rs1(baseaddr)
            | 12295
        ) & 0xFFFFFFFF

    def fmv_x_w(self, dest, src):
        return (
            self.inst_rs1(src) | self.inst_rd(dest) | 3758096467
        ) & 0xFFFFFFFF

    def fmv_x_d(self, dest, src):
        return (
            self.inst_rs1(src) | self.inst_rd(dest) | 3791650899
        ) & 0xFFFFFFFF

    def fmv_w_x(self, dest, src):
        return (
            self.inst_rs1(src) | self.inst_rd(dest) | 4026531923
        ) & 0xFFFFFFFF

    def fmv_d_x(self, dest, src):
        return (
            self.inst_rs1(src) | self.inst_rd(dest) | 4060086355
        ) & 0xFFFFFFFF

    @staticmethod
    def ebreak():
        return 1048691

    @staticmethod
    def ebreak_c():
        return 36866

    @staticmethod
    def wfi():
        return 273678451

    @staticmethod
    def fence_i():
        return 4111

    @staticmethod
    def fence():
        return 15

    def lui(self, dest, imm):
        return (self.imm_u(imm) | self.inst_rd(dest) | 55) & 0xFFFFFFFF

    def xori(self, dest, src, imm):
        return (
            self.imm_i(imm) | self.inst_rd(dest) | self.inst_rs1(src) | 16403
        ) & 0xFFFFFFFF

    def srli(self, dest, src, shamt):
        return (
            self.inst_rs2(shamt) | self.inst_rd(dest) | self.inst_rs1(src) | 20499
        ) & 0xFFFFFFFF

    def auipc(self, dest):
        return (self.inst_rd(dest) | 23) & 0xFFFFFFFF

    def vsetvli(self, dest, src, imm):
        return (
            (self.bits(imm, 10, 0) << 20)
            | self.inst_rd(dest)
            | self.inst_rs1(src)
            | 28759
        ) & 0xFFFFFFFF

    def vmv_x_s(self, rd, vs2):
        return (self.inst_rs2(vs2) | self.inst_rd(rd) | 1107304535) & 0xFFFFFFFF

    def vmv_s_x(self, vd, vs2):
        return (self.inst_rs1(vs2) | self.inst_rd(vd) | 1107320919) & 0xFFFFFFFF

    def vslide1down_vx(self, vd, vs2, rs1, vm):
        return (
            ((vm & 1) << 25)
            | self.inst_rs1(rs1)
            | self.inst_rs2(vs2)
            | self.inst_rd(vd)
            | 1006657623
        ) & 0xFFFFFFFF

    # ---------------------------------------------------------- program buffer
    def init_program(self):
        self.program.instruction_count = 0
        for i in range(32):
            self.program.debug_buff[i] = 0xFFFFFFFF
            self.program.writes_xreg[i] = False

    def insert_program(self, ins):
        count = self.program.instruction_count
        if count >= 32 or count > self.progbufsize:
            raise ProtocolError("program buffer overflow at instruction {}".format(count))
        self.program.debug_buff[count] = int(ins) & 0xFFFFFFFF
        self.program.instruction_count = count + 1
        return 0

    def program_fence_i(self):
        return self.insert_program(self.fence_i())

    def program_fence(self):
        return self.insert_program(self.fence())

    def program_ebreak(self):
        if self.program.instruction_count == self.progbufsize:
            return 0
        return self.insert_program(self.ebreak())

    def program_lbr(self, d, b, offset=0):
        return self.insert_program(self.lb(d, b, offset))

    def program_ldr(self, d, b, offset=0):
        return self.insert_program(self.ld(d, b, offset))

    def program_lwr(self, d, b, offset=0):
        return self.insert_program(self.lw(d, b, offset))

    def program_lhr(self, d, b, offset=0):
        return self.insert_program(self.lh(d, b, offset))

    def program_sbr(self, d, b, offset=0):
        return self.insert_program(self.sb(d, b, offset))

    def program_shr(self, d, b, offset=0):
        return self.insert_program(self.sh(d, b, offset))

    def program_swr(self, d, b, offset=0):
        return self.insert_program(self.sw(d, b, offset))

    def program_sdr(self, d, b, offset=0):
        return self.insert_program(self.sd(d, b, offset))

    def program_addi(self, d, s, imm):
        return self.insert_program(self.addi(d, s, imm))

    def riscv_write_debug_buffer(self, index, data):
        if index < 0 or index >= len(self.progbuf_cache):
            raise ProtocolError("bad program-buffer index {}".format(index))
        data &= 0xFFFFFFFF
        if self.progbuf_cache[index] != data:
            self.dmi_write(0x20 + index, data)
            self.progbuf_cache[index] = data

    def riscv_program_write(self):
        for i in range(self.program.instruction_count):
            self.riscv_write_debug_buffer(i, self.program.debug_buff[i])

    def riscv_execute_debug_buffer(self):
        command = (
            self.ACCESS_REGISTER | self.AR_POSTINCREMENT | self.EXECUTE_PROGBUF
        )
        self.execute_abstract_command(command)

    def riscv_program_exec(self):
        self.program_ebreak()
        self.riscv_program_write()
        self.riscv_execute_debug_buffer()

    def execute_fence(self):
        self.init_program()
        self.program_fence_i()
        self.program_fence()
        self.riscv_program_exec()

    # --------------------------------------------------------- memory via progbuf
    def read_memory_progbuf_one(self, address, size, buffer=None):
        if buffer is None:
            buffer = bytearray(int(size))
        s0_saved = self.register_read_abstract(self.GPR_S0)
        self.init_program()
        if size == 1:
            self.program_lbr(self.GPR_S0, self.GPR_S0, 0)
        elif size == 2:
            self.program_lhr(self.GPR_S0, self.GPR_S0, 0)
        elif size == 4:
            self.program_lwr(self.GPR_S0, self.GPR_S0, 0)
        elif size == 8:
            self.program_ldr(self.GPR_S0, self.GPR_S0, 0)
        self.program_ebreak()
        self.riscv_program_write()
        self.write_abstract_arg(0, 32, address)
        command = (
            self.ACCESS_REGISTER
            | self.TRANSFER
            | self.WRITE
            | self.AR_POSTINCREMENT
            | self.GPR_S0
        )
        try:
            self.execute_abstract_command(command)
            value = self.register_read_abstract(self.GPR_S0)
            for i in range(int(size)):
                buffer[i] = (value >> (8 * i)) & 0xFF
        finally:
            self.register_write_abstract(self.GPR_S0, s0_saved)
        return buffer

    def _read_memory_progbuf_inner(self, address, size, cnt, buffer, increment):
        self.register_write_abstract(self.GPR_S0, address)
        if increment == 0:
            self.register_write_abstract(self.GPR_S2, 0)
        command = (
            self.ACCESS_REGISTER
            | self.TRANSFER
            | self.AR_POSTINCREMENT
            | self.GPR_S1
        )
        self.execute_abstract_command(command)
        if cnt == 1:
            value = self.register_read_abstract(self.GPR_S1)
            for k in range(int(size)):
                buffer[k] = (value >> (8 * k)) & 0xFF
            return 0
        # The original enables abstractauto for the batch read and always
        # writes it back to zero before returning to its one-by-one fallback.
        # Use finally so an exception from the batch path cannot leak
        # DMABSTRACTAUTO=1 into subsequent ordinary DMI operations.
        try:
            self.dmi_write(self.DMABSTRACTAUTO, 1)
            value = self.dmi_read_exec(self.DMDATA0)
            index = 0
            while index < cnt:
                reads = 0
                self.jtag.out_buffer.clear()
                self.jtag.push_idx = 0
                self.jtag.pop_idx = 0
                self.jtag.return_tap_state = TAP_IDLE
                for i in range(index, cnt):
                    self._dmi_add_batch_read(self.DMDATA0)
                    reads += 1
                    if reads >= self.batch_size:
                        break
                bits = self.jtag.jtag_execute_queue()
                samples = bits[: len(bits) - (len(bits) % 41)]
                packed = []
                for start in range(0, len(samples), 41):
                    packed.append(_pack_bits(samples[start : start + 41]))
                abstractcs = self.dmi_read(self.DMABSTRACTCS)
                start_time = time.monotonic()
                while abstractcs & self.ABSTRACT_CMD_BUSY:
                    abstractcs = self.dmi_read(self.DMABSTRACTCS)
                    if _elapsed_ms(start_time) > 50:
                        raise ProtocolError("read_memory_progbuf: abstract timeout")
                next_index = index
                error = (abstractcs & 0x700) >> 8
                if error == 0:
                    next_index = index + reads
                elif error == 1:
                    log.debug("read_memory_progbuf BUSY at index %d", index)
                    self.EXECUTE_DELAY += self.EXECUTE_DELAY // 10 + 1
                    self.dmi_write(self.DMABSTRACTCS, 0x700)
                    self.dmi_write(self.DMABSTRACTAUTO, 0)
                    dmidata0 = self.dmi_read(self.DMDATA0)
                    dmidata = self.dmi_read(self.DMDATA0 + 1)
                    if increment == 0:
                        next_index = self.register_read_abstract(self.GPR_S2)
                    else:
                        next_addr = self.register_read_abstract(self.GPR_S0)
                        next_index = (
                            ((next_addr - address) & 0xFFFFFFFF) // increment
                        )
                    for c in range(int(size)):
                        pos = next_index - 2 * size + c
                        if 0 <= pos < len(buffer):
                            buffer[pos] = (dmidata0 >> (8 * c)) & 0xFF
                    for c in range(int(size)):
                        pos = next_index - size + c
                        if 0 <= pos < len(buffer):
                            buffer[pos] = (dmidata >> (8 * c)) & 0xFF
                    self.dmi_write_exec(self.DMCOMMAND, command, True)
                    next_index += 1
                    self.dmi_write(self.DMABSTRACTAUTO, 1)
                else:
                    raise ProtocolError(
                        "read_memory_progbuf: abstract error {} at index {}".format(
                            error, index
                        )
                    )
                for n in range(next_index - index):
                    if n >= len(packed):
                        break
                    val = (packed[n] >> 2) & 0xFFFFFFFF
                    for k in range(int(size)):
                        pos = (index + n) * int(size) + k
                        if 0 <= pos < len(buffer):
                            buffer[pos] = (val >> (8 * k)) & 0xFF
                index = next_index
            return 0
        except ProtocolError:
            try:
                self.dmi_write(self.DMABSTRACTCS, 0x700)
            except Exception as exc:
                log.debug("could not clear abstractcs error bits: %s", exc)
            raise
        finally:
            try:
                self.dmi_write(self.DMABSTRACTAUTO, 0)
            except Exception as exc:
                log.debug("could not clear abstractauto: %s", exc)

    def read_memory_progbuf(
        self, address, size, cnt, buffer=None, increment=4
    ):
        cnt = int(cnt)
        size = int(size)
        increment = int(increment)
        if size not in (1, 2, 4):
            raise ProtocolError(
                "program-buffer access only supports 1, 2, or 4-byte elements"
            )
        if buffer is None:
            buffer = bytearray(size * cnt)
        for i in range(min(len(buffer), size * cnt)):
            buffer[i] = 0
        self.select_dmi()
        self.execute_fence()
        if cnt == 1:
            self.read_memory_progbuf_one(address, size, buffer)
            return buffer
        s0_saved = self.register_read_abstract(self.GPR_S0)
        s1_saved = self.register_read_abstract(self.GPR_S1)
        s2_saved = self.register_read_abstract(self.GPR_S2)
        self.init_program()
        if size == 1:
            self.program_lbr(self.GPR_S1, self.GPR_S0, 0)
        elif size == 2:
            self.program_lhr(self.GPR_S1, self.GPR_S0, 0)
        elif size == 4:
            self.program_lwr(self.GPR_S1, self.GPR_S0, 0)
        elif size == 8:
            self.program_ldr(self.GPR_S1, self.GPR_S0, 0)
        if increment == 0:
            self.program_addi(self.GPR_S2, self.GPR_S2, 1)
        else:
            self.program_addi(self.GPR_S0, self.GPR_S0, increment)
        self.program_ebreak()
        self.riscv_program_write()
        try:
            self._read_memory_progbuf_inner(
                address, size, cnt, buffer, increment
            )
        except ProtocolError:
            # The original falls back to one-word reads; do the same for
            # transient abstract-command errors where possible.
            one = bytearray(size)
            addr = address
            for j in range(cnt):
                self.read_memory_progbuf_one(addr, size, one)
                for k in range(size):
                    buffer[j * size + k] = one[k]
                if increment:
                    addr = (addr + increment) & 0xFFFFFFFF
        finally:
            try:
                self.register_write_abstract(self.GPR_S0, s0_saved)
                self.register_write_abstract(self.GPR_S1, s1_saved)
                if increment == 0:
                    self.register_write_abstract(self.GPR_S2, s2_saved)
            except Exception as exc:
                log.warning("could not restore progbuf saved registers: %s", exc)
        return buffer

    def write_memory_programbuf(self, address, size, cnt, buffer):
        buffer = bytes(buffer)
        size = int(size)
        cnt = int(cnt)
        if size not in (1, 2, 4):
            raise ProtocolError(
                "program-buffer access only supports 1, 2, or 4-byte elements"
            )
        self.select_dmi()
        s0_saved = self.register_read_abstract(self.GPR_S0)
        s1_saved = self.register_read_abstract(self.GPR_S1)
        self.init_program()
        if size == 1:
            self.program_sbr(self.GPR_S1, self.GPR_S0, 0)
        elif size == 2:
            self.program_shr(self.GPR_S1, self.GPR_S0, 0)
        elif size == 4:
            self.program_swr(self.GPR_S1, self.GPR_S0, 0)
        self.program_addi(self.GPR_S0, self.GPR_S0, size)
        self.program_ebreak()
        self.riscv_program_write()
        try:
            cur_addr = int(address) & 0xFFFFFFFF
            fin_addr = (int(address) + size * cnt) & 0xFFFFFFFF
            setup_needed = True
            while cur_addr < fin_addr:
                num = ((cur_addr - int(address)) & 0xFFFFFFFF) // size
                writes = 0
                self.jtag.out_buffer.clear()
                self.jtag.push_idx = 0
                self.jtag.pop_idx = 0
                self.jtag.return_tap_state = TAP_IDLE
                for i in range(num, cnt):
                    offset = size * i
                    value = 0
                    if size == 1:
                        b0 = buffer[offset] if offset < len(buffer) else 0xFF
                        for j in range(4):
                            value |= b0 << (8 * j)
                    else:
                        for k in range(size):
                            idx = offset + k
                            value |= (
                                buffer[idx] if idx < len(buffer) else 0xFF
                            ) << (8 * k)
                    value &= 0xFFFFFFFF
                    if setup_needed:
                        self.register_write_abstract(
                            self.GPR_S0, (int(address) + offset) & 0xFFFFFFFF
                        )
                        self.dmi_write(self.DMDATA0, value)
                        command = (
                            self.ACCESS_REGISTER
                            | self.TRANSFER
                            | self.AR_POSTINCREMENT
                            | self.WRITE
                            | self.GPR_S1
                        )
                        self.execute_abstract_command(command)
                        self.dmi_write(self.DMABSTRACTAUTO, 1)
                        setup_needed = False
                        self.jtag.out_buffer.clear()
                        self.jtag.push_idx = 0
                        self.jtag.pop_idx = 0
                        self.jtag.return_tap_state = TAP_IDLE
                        writes += 1
                    else:
                        self._dmi_add_batch_write(self.DMDATA0, value)
                        writes += 1
                    if writes >= self.batch_size:
                        break
                self.jtag.jtag_execute_queue()
                busy = False
                status, _, _ = self._dmi_scan(
                    self.DMABSTRACTCS, 0, DmiOp.READ, False
                )
                if status == DmiStatus.BUSY:
                    busy = True
                    log.debug("write_memory_programbuf busy")
                abstractcs = self.dmi_read(self.DMABSTRACTCS)
                times = 0
                while abstractcs & self.ABSTRACT_CMD_BUSY:
                    abstractcs = self.dmi_read(self.DMABSTRACTCS)
                    if times > 10:
                        raise ProtocolError("write_memory_programbuf: abstract timeout")
                    times += 1
                error = (abstractcs & 0x700) >> 8
                if error == 0 and not busy:
                    cur_addr = (cur_addr + writes * size) & 0xFFFFFFFF
                else:
                    if error != 1 and not busy:
                        log.error("write_memory_programbuf error %d", error)
                        self.dmi_write(self.DMABSTRACTCS, 0x700)
                        raise ProtocolError(
                            "write_memory_programbuf: abstract error {}".format(error)
                        )
                    log.debug("write_memory_programbuf BUSY, retrying")
                    self.EXECUTE_DELAY += self.EXECUTE_DELAY // 10 + 1
                    self.dmi_write(self.DMABSTRACTCS, 0x700)
                    self.dmi_write(self.DMABSTRACTAUTO, 0)
                    cur_addr = self.register_read_abstract(self.GPR_S0)
                    setup_needed = True
        except BaseException:
            self._cleanup_write_progbuf(s0_saved, s1_saved, suppress_errors=True)
            raise
        else:
            self._cleanup_write_progbuf(s0_saved, s1_saved, suppress_errors=False)

    def _cleanup_write_progbuf(self, s0_saved, s1_saved, suppress_errors):
        actions = [
            ("clear DMABSTRACTAUTO", lambda: self.dmi_write(self.DMABSTRACTAUTO, 0)),
            ("restore s0", lambda: self.register_write_abstract(self.GPR_S0, s0_saved)),
            ("restore s1", lambda: self.register_write_abstract(self.GPR_S1, s1_saved)),
            ("execute fence", self.execute_fence),
        ]
        first_error = None
        for description, action in actions:
            try:
                action()
            except Exception as exc:
                if suppress_errors:
                    log.debug("program-buffer cleanup failed (%s): %s", description, exc)
                elif first_error is None:
                    first_error = exc
        if first_error is not None:
            raise first_error

    def _dmi_add_batch_write(self, addr, value):
        num_bits = self.abits + 2 + 32
        tmp = (
            ((int(value) & 0xFFFFFFFF) << 2)
            | int(DmiOp.WRITE)
            | ((int(addr) & ((1 << self.abits) - 1)) << 34)
        )
        self.jtag.queue_dr(tmp, num_bits, SCAN_OUT)
        if self.dmi_busy_delay:
            self.jtag.jtag_idle(self.dmi_busy_delay)
        if self.EXECUTE_DELAY > 0:
            self.jtag.jtag_idle(self.EXECUTE_DELAY)
        # The response to the batch write is a separate type-3 DMI scan with
        # the same address and a NOP data field.
        tmp = (int(addr) & ((1 << self.abits) - 1)) << 34
        self.jtag.queue_dr(tmp, num_bits, SCAN_IO)
        if self.dmi_busy_delay:
            self.jtag.jtag_idle(self.dmi_busy_delay)
        if self.EXECUTE_DELAY > 0:
            self.jtag.jtag_idle(self.EXECUTE_DELAY)

    def _dmi_add_batch_read(self, addr):
        num_bits = self.abits + 2 + 32
        tmp = int(DmiOp.READ) | (
            (int(addr) & ((1 << self.abits) - 1)) << 34
        )
        self.jtag.queue_dr(tmp, num_bits, SCAN_OUT)
        if self.dmi_busy_delay:
            self.jtag.jtag_idle(self.dmi_busy_delay)
        if self.EXECUTE_DELAY > 0:
            self.jtag.jtag_idle(self.EXECUTE_DELAY)
        tmp = (int(addr) & ((1 << self.abits) - 1)) << 34
        self.jtag.queue_dr(tmp, num_bits, SCAN_IO)
        if self.dmi_busy_delay:
            self.jtag.jtag_idle(self.dmi_busy_delay)
        if self.EXECUTE_DELAY > 0:
            self.jtag.jtag_idle(self.EXECUTE_DELAY)

    # ---------------------------------------------------------------- algorithms
    def run_algorithm(self, pc, params_tbl, timeout_ms, skip=True):
        pc = int(pc) & 0xFFFFFFFF
        params_tbl = [int(x) & 0xFFFFFFFF for x in params_tbl[:8]]
        save_pc = self.register_read_abstract(self.DBG_DPC)
        saved = []
        for num, reg in enumerate(range(self.GPR_A0, self.GPR_A0 + len(params_tbl))):
            if not skip:
                saved.append(self.register_read_abstract(reg))
            else:
                saved.append(0)
            self.register_write_abstract(reg, params_tbl[num])
        mstatus = self.register_read_abstract(self.CSR_MSTATUS)
        self.register_write_abstract(self.CSR_MSTATUS, mstatus & 0xFFFFFFF0)
        self.register_write_abstract(self.DBG_DPC, pc)
        self.riscv_run(False)
        start = time.monotonic()
        while True:
            tmp = self.dmstatus_read(True)
            if tmp & (1 << 18):  # anyhavereset
                # Acknowledge havereset without asserting haltreq.  The
                # original mask 0x90000001 included DMCONTROL_HALTREQ, which
                # stops a just-resumed algorithm before it finishes.
                log.debug("acknowledging anyhavereset, status=0x%08X", tmp)
                self.dmi_write(
                    self.DMCONTROL, self.set_hartsel(0x10000001, 0)
                )
            if tmp & (1 << 9):  # allhalted
                break
            if _elapsed_ms(start) > int(timeout_ms):
                raise ProtocolError(
                    "algorithm at 0x{:08x} timed out after {} ms, dmstatus=0x{:08x}".format(
                        pc, timeout_ms, tmp
                    )
                )
        log.debug("algorithm stopped, dmstatus=0x%08X", tmp)
        # Restore machine state saved above.
        self.register_write_abstract(self.CSR_MSTATUS, mstatus)
        self.register_write_abstract(self.DBG_DPC, save_pc)
        if not skip:
            for reg, val in zip(range(self.GPR_A0, self.GPR_A0 + len(params_tbl)), saved):
                self.register_write_abstract(reg, val)

    def riscv_halt(self):
        self.dmi_write(self.DMCONTROL, self.set_hartsel(2147483649, 0))

    def riscv_resume(self, reset=True):
        # Must leave flash XIP enabled when handing control back to firmware.
        from .flash import FlashController

        FlashController(self).enable_xip()
        if reset:
            self.dmi_write(self.DMCONTROL, self.set_hartsel(3, 0))
        time.sleep(0.010)
        self.dmi_write(self.DMCONTROL, self.set_hartsel(1073741825, 0))

    def riscv_run(self, step=False):
        dcsr = self.register_read_abstract(self.DBG_DCS)
        if step:
            dcsr |= 4
        else:
            dcsr &= ~4
        dcsr |= 32768 | 8192 | 4096
        self.register_write_abstract(self.DBG_DCS, dcsr)
        self.dmstatus_read(True)
        self.dmi_write(self.DMCONTROL, self.set_hartsel(1073741825, 0))
        self.dmstatus_read(True)
        self.dmi_write(self.DMCONTROL, self.set_hartsel(1, 0))
        self.dmstatus_read(True)
        if step:
            self.riscv_halt()

    def examine_dm(self, dtmcontrol=None):
        lines = []
        if dtmcontrol is None:
            dtmcontrol = self.dtmcontrol_scan(0)
        self.dtmcontrol = dtmcontrol
        lines.append("dtm control = 0x{:X}".format(dtmcontrol))
        lines.append("    dmireset = {:X}".format((dtmcontrol >> 16) & 1))
        lines.append("    idle = {:X}".format((dtmcontrol >> 12) & 0xF))
        lines.append("    dmistate = {:X}".format((dtmcontrol >> 10) & 0x3))
        lines.append("    abits = {:X}".format((dtmcontrol >> 4) & 0x3F))
        lines.append("    ver = {:X}".format(dtmcontrol & 0xF))
        self.dtmcs_idle = (dtmcontrol >> 12) & 0xF
        self.dmi_write(self.DMCONTROL, 0)
        self.dmi_write(self.DMCONTROL, 1)
        self.dmi_write(self.DMCONTROL, 134217665)
        dmcontrol = self.dmi_read(self.DMCONTROL)
        if (dmcontrol & 1) == 0:
            raise ProtocolError("no RISC-V debug module (dmcontrol.dmactive=0)")
        dmstatus = self.dmi_read(self.DMSTATUS)
        self.dmstatus = dmstatus
        if (dmstatus & 0xF) not in (2, 3):
            raise ProtocolError(
                "unexpected RISC-V DM version 0x{:X} (dmstatus=0x{:08x})".format(
                    dmstatus & 0xF, dmstatus
                )
            )
        hartinfo = self.dmi_read(self.DMHARTINFO)
        self.hartinfo = hartinfo
        datasize = hartinfo & 0xF
        dataaccess = hartinfo & 1
        dataaddr = hartinfo & 0xFFF
        lines.append(
            "datasize = {}, dataaddr = {}, data access = {}".format(
                datasize, dataaddr, dataaccess
            )
        )
        if (dmstatus & 0x80) == 0:
            raise ProtocolError("RISC-V DM is not authenticated (dmstatus=0x{:08x})".format(dmstatus))
        abstractcs = self.dmi_read(self.DMABSTRACTCS)
        self.datacount = abstractcs & 0xF
        self.progbufsize = (abstractcs & 0x1F000000) >> 24
        lines.append(
            "datacount = {}, progbufsize = {}".format(
                self.datacount, self.progbufsize
            )
        )
        self.riscv_select_current_hart()
        self.dmi_write(self.DMCONTROL, self.set_hartsel(2147483649, 0))
        self.dmstatus_read(True)
        # Acknowledge an earlier reset while keeping haltreq asserted, so the
        # first run_algorithm() after probe does not see anyhavereset.
        self.dmi_write(self.DMCONTROL, self.set_hartsel(0x90000001, 0))
        self.dmstatus_read(True)
        lines.append("halt hart 0")
        misa = self.register_read_abstract(self.CSR_MISA)
        self.misa = misa
        lines.append("misa {:X}".format(misa))
        self.start_debug = 0
        self.info = "\n".join(lines) + "\n"
        return lines


class Program:
    def __init__(self):
        self.debug_buff = [0xFFFFFFFF] * 32
        self.instruction_count = 0
        self.writes_xreg = [False] * 32


def _elapsed_ms(start):
    return (time.monotonic() - start) * 1000.0
