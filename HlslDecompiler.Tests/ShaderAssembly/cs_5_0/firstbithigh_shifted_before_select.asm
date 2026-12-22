cs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_structured u0, 4
dcl_input vThreadID.x
dcl_temps 1
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.x, vThreadID.x, l(0), u0.x
firstbit_hi r0.y, r0.x
ishl r0.y, r0.y, l(16)
iadd r0.y, -r0.y, l(2031616)
movc r0.y, r0.x, r0.y, l(-65536)
countbits r0.z, r0.x
firstbit_lo r0.w, r0.x
bfrev r0.x, r0.x
bfi r0.x, vThreadID.x, l(24), r0.x, l(0)
bfi r0.z, l(24), l(8), r0.w, r0.z
iadd r0.y, r0.y, r0.z
iadd r0.x, r0.x, r0.y
store_structured u0.x, vThreadID.x, l(0), r0.x
ret
