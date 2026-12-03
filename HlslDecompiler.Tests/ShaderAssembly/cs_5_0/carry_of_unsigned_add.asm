cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 4, 1, 1
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), u0
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1, vThreadID.x, l(0), t0
iadd r0.yw, r0.yw, r1.yw
uaddc r1.xy, r2.xy, r0.xz, r1.xz
iadd r1.zw, r0.yw, r2.xy
store_structured u0, vThreadID.x, l(0), r1.xzyw
ret
