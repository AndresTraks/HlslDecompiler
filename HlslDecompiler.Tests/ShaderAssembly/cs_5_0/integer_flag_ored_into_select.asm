cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t1, 16
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 4, 1, 1
ige r0.x, cb0[0].x, l(15)
and r0.x, r0.x, l(1)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0.yzw, vThreadID.xxx, l(0), t1.xyz
movc r1.xyz, r0.yzw, l(0, 0, 0, 0), l(1, 1, 1, 0)
or r1.xyz, r0.xxx, r1.xyz
ishl r2.xyz, r0.yzw, cb0[0].xxx
iadd r0.xyz, r0.yzw, l(7, 7, 7, 0)
ishr r2.xyz, r2.xyz, l(16, 16, 16, 0)
movc r0.xyz, r1.xyz, r0.xyz, r2.xyz
mov r0.w, l(0)
store_structured u0, vThreadID.x, l(0), r0
ret
