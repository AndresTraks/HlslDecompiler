cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_uav_structured u0, 32
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r0.xyz, vThreadID.xxx, l(16), u0.xyz
iadd r0.w, vThreadID.x, cb0[1].x
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r1.xyz, r0.www, l(16), u0.xyz
mad r0.xyz, r1.xyz, cb0[0].xxx, r0.xyz
mad r1.xyz, -r0.xyz, cb0[0].xxx, r1.xyz
store_structured u0.xyz, vThreadID.xxx, l(16), r0.xyz
store_structured u0.xyz, r0.www, l(16), r1.xyz
ret
