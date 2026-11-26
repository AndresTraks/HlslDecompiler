cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), t0
dp3 r1.x, r0.xyz, r0.xyz
add r1.x, r1.x, l(0.00100000005)
mul r0.w, r0.w, r1.x
sqrt r1.x, r1.x
div r1.x, l(1, 1, 1, 1), r1.x
div r0.w, l(1, 1, 1, 1), r0.w
mad r0.xyz, r0.xyz, r0.www, r0.zxy
mul r1.y, r1.x, r1.x
mul r0.w, r1.x, r1.y
store_structured u0, vThreadID.x, l(0), r0
ret
