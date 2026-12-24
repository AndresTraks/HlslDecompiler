cs_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s3, mode_default
dcl_sampler s4, mode_default
dcl_resource_texture2d (float,float,float,float) t1
dcl_resource_texture2d (float,float,float,float) t2
dcl_resource_texture2d (float,float,float,float) t3
dcl_resource_texture2d (float,float,float,float) t4
dcl_resource_structured t5, 16
dcl_resource_structured t6, 16
dcl_resource_structured t7, 16
dcl_uav_typed_texture2d (float,float,float,float) u2
dcl_uav_typed_texture2d (float,float,float,float) u3
dcl_input vThreadID.xyz
dcl_temps 3
dcl_thread_group 8, 8, 1
utof r0.xy, vThreadID.xy
add r0.xy, r0.xy, l(0.5, 0.5, 0, 0)
mul r0.xy, r0.xy, l(0.001953125, 0.001953125, 0, 0)
and r0.z, cb0[0].x, l(1)
mov r0.w, cb0[0].x
sample_l r0, r0.xyxx, t[r0.w + 1], s[r0.z + 3], l(0)
mov r1.xy, vThreadID.xy
mov r1.zw, l(0, 0, 0, 0)
mov r2.x, vThreadID.z
ld r1, r1, t[r2.x + 1]
and r2.x, vThreadID.x, l(15)
mov r2.y, cb0[0].y
ld_structured r2, r2.x, l(0), t[r2.y + 5]
mad r0, r0, r2, r1
mov r1.x, cb0[0].z
store_uav_typed u[r1.x + 2], vThreadID.xyyy, r0
ret
