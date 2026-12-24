cs_5_1
dcl_globalFlags refactoringAllowed
dcl_sampler s3, mode_default
dcl_sampler s4, mode_default
dcl_resource_texture2d (float,float,float,float) t10
dcl_resource_texture2d (float,float,float,float) t11
dcl_resource_texture2d (float,float,float,float) t12
dcl_resource_texture2d (float,float,float,float) t13
dcl_resource_texture2d (float,float,float,float) t14
dcl_resource_texture2d (float,float,float,float) t15
dcl_resource_texture2d (float,float,float,float) t1
dcl_resource_texture2d (float,float,float,float) t2
dcl_resource_texture2d (float,float,float,float) t3
dcl_resource_texture2d (float,float,float,float) t4
dcl_resource_structured t16, 16
dcl_resource_structured t17, 16
dcl_resource_structured t18, 16
dcl_uav_typed_texture2d (float,float,float,float) u2
dcl_uav_typed_texture2d (float,float,float,float) u3
dcl_input vThreadID.xy
dcl_temps 3
dcl_thread_group 8, 8, 1
utof r0.xy, vThreadID.xy
add r0.xy, r0.xy, l(0.5, 0.5, 0, 0)
mul r0.xy, r0.xy, l(0.001953125, 0.001953125, 0, 0)
sample_l r1, r0.xyxx, t2, s3, l(0)
sample_l r0, r0.xyxx, t4, s4, l(1)
add r0, r0, r1
and r1.x, vThreadID.x, l(15)
ld_structured r1, r1.x, l(0), t18
mov r2.xy, vThreadID.xy
mov r2.zw, l(0, 0, 0, 0)
ld r2.x, r2.x, t15.x
mul r0, r0, r1
mul r0, r2.x, r0
store_uav_typed u3, vThreadID.xyyy, r0
ret
