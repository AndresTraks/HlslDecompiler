cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_buffer (float,float,float,float) t0
dcl_uav_typed_buffer (float,float,float,float) u0
dcl_uav_typed_buffer (uint,uint,uint,uint) u1
dcl_uav_typed_buffer (uint,uint,uint,uint) u2
dcl_input vThreadID.xy
dcl_temps 2
dcl_thread_group 64, 1, 1
ishl r0.x, vThreadID.x, l(1)
ld_uav_typed_indexable(buffer)(float,float,float,float) r0.y, r0.x, u0.x
ld_indexable(buffer)(float,float,float,float) r0.z, vThreadID.x, t0.x
mad r0.y, r0.z, cb0[0].x, r0.y
store_uav_typed u0, r0.x, r0.y
ld_uav_typed_indexable(buffer)(uint,uint,uint,uint) r0.x, vThreadID.y, u1.x
iadd r0.x, r0.x, cb0[0].y
store_uav_typed u1, vThreadID.y, r0.x
ld_uav_typed_indexable(buffer)(uint,uint,uint,uint) r0.xy, vThreadID.xx, u2.xy
mov r1.xzw, cb0[0].yyy
mov r1.y, vThreadID.y
or r0, r0.xyxx, r1
store_uav_typed u2, vThreadID.x, r0
ret
