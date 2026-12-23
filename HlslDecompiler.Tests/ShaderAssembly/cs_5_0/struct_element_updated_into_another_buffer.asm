cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 32
dcl_uav_structured u0, 32
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), t0
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r1, vThreadID.x, l(16), t0
mad r0.xyz, r1.xyz, cb0[0].xxx, r0.xyz
store_structured u0, vThreadID.x, l(0), r0
xor r1.w, r1.w, l(0x00000002)
store_structured u0, vThreadID.x, l(16), r1
ret
