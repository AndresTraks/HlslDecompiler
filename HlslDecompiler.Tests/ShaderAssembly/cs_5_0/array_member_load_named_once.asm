cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_structured u0, 48
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(16), u0
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r1.x, vThreadID.x, l(32), u0.x
iadd r1.x, r1.x, l(1)
mul r2, r0, cb0[0].x
mad r0, r0, cb0[0].x, r0
store_structured u0, vThreadID.x, l(0), r2
store_structured u0, vThreadID.x, l(16), r0
store_structured u0.x, vThreadID.x, l(32), r1.x
ret
