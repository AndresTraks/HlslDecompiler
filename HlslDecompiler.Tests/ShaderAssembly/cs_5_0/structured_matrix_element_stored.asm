cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 24
dcl_uav_structured u0, 24
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 4, 1, 1
ld_structured_indexable(structured_buffer, stride=24)(mixed,mixed,mixed,mixed) r0.xyz, vThreadID.xxx, l(0), t0.xyz
ld_structured_indexable(structured_buffer, stride=24)(mixed,mixed,mixed,mixed) r1.xyz, vThreadID.xxx, l(12), t0.xyz
mov r0.w, r1.y
add r1.xy, r1.xz, r1.xz
add r0, r0, r0
mov r1.z, r0.w
mov r0.w, r1.x
store_structured u0, vThreadID.x, l(0), r0
store_structured u0.xy, vThreadID.xx, l(16), r1.zy
ret
