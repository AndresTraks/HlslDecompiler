cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 12
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 4
dcl_thread_group 64, 1, 1
iadd r0.x, vThreadID.x, l(1)
ld_structured_indexable(structured_buffer, stride=12)(mixed,mixed,mixed,mixed) r0.xyz, r0.xxx, l(0), t0.xyz
ld_structured_indexable(structured_buffer, stride=12)(mixed,mixed,mixed,mixed) r1.xyz, vThreadID.xxx, l(0), t0.xyz
iadd r0.xyz, r0.xyz, -r1.xyz
ishl r1.xyz, r1.xyz, l(6, 6, 6, 0)
imad r0.xyz, r0.xyz, cb0[0].yyy, r1.xyz
iadd r0.xyz, r0.xyz, l(32, 32, 32, 0)
ishr r0.xyz, r0.xyz, l(6, 6, 6, 0)
imul null, r1.xyz, r0.xyz, l(-31, -31, -31, 0)
ishr r1.xyz, r1.xyz, l(5, 5, 5, 0)
ineg r1.xyz, r1.xyz
ilt r2.xyz, r0.xyz, l(0, 0, 0, 0)
imul null, r0.xyz, r0.xyz, l(31, 31, 31, 0)
ishr r3.xyz, r0.xyz, l(5, 5, 5, 0)
ishr r0.xyz, r0.xyz, l(6, 6, 6, 0)
movc r1.xyz, r2.xyz, r1.xyz, r3.xyz
ineg r2.xyz, r1.xyz
or r2.xyz, r2.xyz, l(32768, 32768, 32768, 0)
ilt r3.xyz, r1.xyz, l(0, 0, 0, 0)
movc r1.xyz, r3.xyz, r2.xyz, r1.xyz
ieq r0.w, cb0[0].x, l(95)
movc r0.xyz, r0.www, r0.xyz, r1.xyz
mov r0.w, l(15360)
store_structured u0, vThreadID.x, l(0), r0
ret
