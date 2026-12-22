cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_structured u0, 16
dcl_input vThreadGroupID.x
dcl_input vThreadIDInGroup.x
dcl_temps 2
dcl_thread_group 64, 1, 1
udiv null, r0.x, vThreadIDInGroup.x, l(18)
iadd r0.x, r0.x, cb0[0].x
imax r0.x, r0.x, l(0)
iadd r0.y, cb0[0].y, l(-1)
imin r0.x, r0.y, r0.x
mov r0.yzw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0, r0, t0
imad r1.x, vThreadGroupID.x, l(64), vThreadIDInGroup.x
store_structured u0, r1.x, l(0), r0
ret
