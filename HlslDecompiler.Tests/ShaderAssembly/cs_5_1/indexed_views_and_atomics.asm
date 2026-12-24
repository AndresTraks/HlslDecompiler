cs_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_sampler s1, mode_default
dcl_sampler s2, mode_default
dcl_sampler s3, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_texture2d (float,float,float,float) t1
dcl_resource_texture2d (float,float,float,float) t2
dcl_resource_texture2d (float,float,float,float) t3
dcl_resource_texture2d (float,float,float,float) t4
dcl_resource_texture2d (float,float,float,float) t5
dcl_resource_texture2d (float,float,float,float) t6
dcl_resource_texture2d (float,float,float,float) t7
dcl_resource_raw t8
dcl_resource_raw t9
dcl_uav_structured u0, 16
dcl_uav_structured u1, 16
dcl_uav_structured u2, 16
dcl_uav_raw u3
dcl_uav_raw u4
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 64, 1, 1
mov r0.x, cb0[0].x
resinfo_uint r0.xy, l(0), t[r0.x + 0].xy
udiv r1.x, r2.x, vThreadID.x, r0.x
utof r2.x, r2.x
utof r2.y, r1.x
utof r0.xy, r0.xy
div r0.xy, r2.xy, r0.xy
iadd r0.z, cb0[0].x, l(1)
mov r0.w, cb0[0].y
gather4 r0, r0.xyxx, t[r0.z + 0], s[r0.w + 0].x
ishl r1.x, vThreadID.x, l(2)
mov r1.y, cb0[0].z
ld_raw r1.x, r1.x, t[r1.y + 8].x
mul r0, r0, r1.x
mov r1.x, cb0[0].w
store_structured u[r1.x + 0], vThreadID.x, l(0), r0
and r0.x, cb0[0].w, l(1)
atomic_iadd u[r0.x + 3], l(0), l(1)
ret
