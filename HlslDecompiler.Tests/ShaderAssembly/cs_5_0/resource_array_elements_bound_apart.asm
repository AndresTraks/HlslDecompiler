cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (float,float,float,float) t1
dcl_resource_texture2d (float,float,float,float) t3
dcl_uav_typed_buffer (float,float,float,float) u0
dcl_uav_typed_buffer (uint,uint,uint,uint) u6
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 8, 1, 1
mov r0.x, vThreadID.x
mov r0.yzw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r1.x, r0.x, t1.x
ld_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t3.x
add r0.x, r0.x, r1.x
store_uav_typed u0, vThreadID.x, r0.x
store_uav_typed u6, vThreadID.x, vThreadID.x
ret
