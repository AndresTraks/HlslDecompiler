cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 24
dcl_resource_structured t1, 24
dcl_uav_structured u0, 24
dcl_uav_structured u1, 16
dcl_input vThreadID.x
dcl_temps 4
dcl_thread_group 4, 1, 1
ld_structured_indexable(structured_buffer, stride=24)(mixed,mixed,mixed,mixed) r0.xyz, vThreadID.xxx, l(12), t0.xyz
mov r1.w, r0.y
ld_structured_indexable(structured_buffer, stride=24)(mixed,mixed,mixed,mixed) r1.xyz, vThreadID.xxx, l(0), t0.xyz
ld_structured_indexable(structured_buffer, stride=24)(mixed,mixed,mixed,mixed) r2, vThreadID.x, l(0), t1.yxzw
add r3, r1.xzwy, r2.yxzw
mul r2.z, r1.z, r2.w
store_structured u0, vThreadID.x, l(0), r3
ld_structured_indexable(structured_buffer, stride=24)(mixed,mixed,mixed,mixed) r0.yw, vThreadID.xx, l(16), t1.xy
add r0.xy, r0.yw, r0.xz
mov r2.y, r0.w
store_structured u0.xy, vThreadID.xx, l(16), r0.xy
iadd r0.x, vThreadID.x, l(1)
ld_structured_indexable(structured_buffer, stride=24)(mixed,mixed,mixed,mixed) r2.w, r0.x, l(16), t1.x
store_structured u1, vThreadID.x, l(0), r2
ret
