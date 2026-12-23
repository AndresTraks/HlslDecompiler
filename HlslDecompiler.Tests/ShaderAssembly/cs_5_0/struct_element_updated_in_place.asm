cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), u0
mad r1.xy, r0.zw, cb0[0].xx, r0.xy
lt r0.xy, r1.xy, l(0, 0, 0, 0)
lt r2.xy, cb0[0].yz, r1.xy
or r0.xy, r0.xy, r2.xy
movc r1.zw, r0.xy, -r0.zw, r0.zw
store_structured u0, vThreadID.x, l(0), r1
ret
