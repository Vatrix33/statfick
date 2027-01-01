import sys,importlib.util
S='/tmp/claude-0/s/554588943032/scratchpad/'
spec=importlib.util.spec_from_file_location('m',S+'work-gm7-a11/m.py'); m=importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
import os
W=os.environ['EDW']
for l,f,a,n in m.m:
    if open(W+f).read().count(a)!=1: print(repr(l)); print('   ',f.split('/')[-1]); print('   ',repr(a)); print('   ',repr(n))
