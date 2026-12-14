import re,struct,pefile,sys
from capstone import *
d=open(r'C:/Program Files/XArena/Game/AoE-HD/EMPIRESX.EXE','rb').read()
p=pefile.PE(data=d)
def off2va(o):
    for s in p.sections:
        if s.PointerToRawData<=o<s.PointerToRawData+s.SizeOfRawData: return 0x400000+s.VirtualAddress+o-s.PointerToRawData
def va2off(v):
    for s in p.sections:
        a=0x400000+s.VirtualAddress
        if a<=v<a+s.SizeOfRawData: return s.PointerToRawData+v-a
text=p.sections[0]; tb=0x401000; td=d[text.PointerToRawData:text.PointerToRawData+text.SizeOfRawData]
md=Cs(CS_ARCH_X86,CS_MODE_32)
def xrefs(va):
    return [tb+m.start() for m in re.finditer(re.escape(struct.pack('<I',va)),td)]
def insns(start,end):
    o=va2off(start); return list(md.disasm(d[o:o+(end-start)],start))
def dis(start,end):
    for i in insns(start,end): print(hex(i.address),i.mnemonic,i.op_str)
def strva(s): return off2va(d.find(s))
def funcstart(va):
    # tìm lùi tới sau dãy int3/ret cc
    o=va2off(va)
    while o>0:
        if d[o-1] in (0xCC,0x90) and d[o-2] in (0xCC,0x90,0xC3): return off2va(o)
        if d[o-1]==0xC3 and d[o-2] in (0xCC,): return off2va(o)
        o-=1
