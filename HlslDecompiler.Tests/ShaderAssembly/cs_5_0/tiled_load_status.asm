cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_structured t1, 16
dcl_resource_raw t2
dcl_uav_typed_buffer (float,float,float,float) u0
dcl_uav_structured u1, 16
dcl_input vThreadID.xy
dcl_temps 3
dcl_thread_group 8, 1, 1
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ld_s_indexable(texture2d)(float,float,float,float) r0, r1.x, r0, t0
check_access_fully_mapped r1.x, r1.x
movc r0, r1.x, r0, l(1, 1, 1, 1)
ld_structured_s_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1, r2.x, vThreadID.x, l(0), t1
check_access_fully_mapped r2.x, r2.x
itof r1.y, r1.y
movc r1, r2.x, r1, l(0, 0, 0, 0)
add r0, r0, r1
ishl r1.x, vThreadID.x, l(3)
ld_raw_s_indexable(raw_buffer)(mixed,mixed,mixed,mixed) r1.xy, r2.x, r1.xx, t2.xy
check_access_fully_mapped r1.z, r2.x
utof r1.xy, r1.xy
add r0.xy, r0.xy, r1.xy
utof r1.x, r1.z
add r0.z, r0.z, r1.x
ld_uav_typed_s_indexable(buffer)(float,float,float,float) null, r1.x, vThreadID.x, u0
check_access_fully_mapped r1.x, r1.x
utof r1.x, r1.x
add r0, r0, r1.x
store_structured u1, vThreadID.x, l(0), r0
ret
