cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_uav_structured u0, 32
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), u0
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r1, vThreadID.x, l(16), u0
mad r0.xyz, r1.xyz, cb0[0].xxx, r0.xyz
iadd r2.x, vThreadID.x, cb0[1].x
store_structured u0, r2.x, l(0), r0
store_structured u0, r2.x, l(16), r1
ret
