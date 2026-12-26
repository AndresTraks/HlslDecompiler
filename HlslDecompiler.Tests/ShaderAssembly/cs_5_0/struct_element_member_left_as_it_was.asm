cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_structured u0, 32
dcl_uav_structured u1, 32
dcl_input vThreadID.x
dcl_temps 4
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), u1
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r1.xyz, vThreadID.xxx, l(16), u1.xyz
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r2, vThreadID.x, l(0), u0
add r0.xyz, r0.xyz, -r2.xyz
max r3.w, r0.w, r2.w
mad r3.xyz, cb0[0].xxx, r0.xyz, r2.xyz
store_structured u1, vThreadID.x, l(0), r3
ld_structured_indexable(structured_buffer, stride=32)(mixed,mixed,mixed,mixed) r0.xyz, vThreadID.xxx, l(16), u0.xyz
add r1.xyz, -r0.xyz, r1.xyz
mad r0.xyz, cb0[0].xxx, r1.xyz, r0.xyz
store_structured u1.xyz, vThreadID.xxx, l(16), r0.xyz
ret
