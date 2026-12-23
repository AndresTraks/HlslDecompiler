cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadID.xy
dcl_temps 3
dcl_thread_group 8, 8, 1
resinfo_uint_indexable(texture2d)(float,float,float,float) r0.xy, l(0), t0.xy
ushr r0.xy, r0.xy, l(1, 1, 0, 0)
uge r0.xy, vThreadID.xy, r0.xy
or r0.x, r0.y, r0.x
if_nz r0.x
ret
endif
ishl r0.xy, vThreadID.xy, l(1, 1, 0, 0)
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0, r0, t0
imad r1, vThreadID.xyxy, l(2, 2, 2, 2), l(0, 1, 1, 0)
mov r2.xy, r1.zw
mov r2.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r2, r2, t0
add r0, r0, r2
mov r1.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r1, r1, t0
add r0, r0, r1
imad r1.xy, vThreadID.xy, l(2, 2, 0, 0), l(1, 1, 0, 0)
mov r1.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r1, r1, t0
add r0, r0, r1
mul r0, r0, l(0.25, 0.25, 0.25, 0.25)
store_uav_typed u0, vThreadID.xyyy, r0
ret
