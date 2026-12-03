cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 64
dcl_resource_structured t1, 48
dcl_uav_typed_buffer (float,float,float,float) u0
dcl_input vThreadID.xyz
dcl_temps 3
dcl_thread_group 8, 8, 1
ishl r0.xy, vThreadID.yz, l(2, 4, 0, 0)
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r1.x, vThreadID.x, r0.x, t0.x
iadd r2.xyz, r0.xxx, l(16, 32, 48, 0)
iadd r0.x, r0.y, r0.x
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r1.y, vThreadID.x, r2.x, t0.x
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r1.z, vThreadID.x, r2.y, t0.x
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r1.w, vThreadID.x, r2.z, t0.x
store_uav_typed u0, vThreadID.x, r1
ld_structured_indexable(structured_buffer, stride=64)(mixed,mixed,mixed,mixed) r1.x, vThreadID.x, r0.x, t0.x
ld_structured_indexable(structured_buffer, stride=48)(mixed,mixed,mixed,mixed) r1.y, vThreadID.x, r0.x, t1.x
iadd r0.x, vThreadID.x, l(64)
mov r1.zw, l(0, 0, 0, 0)
store_uav_typed u0, r0.x, r1
ret
