cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadGroupID.xy
dcl_input vThreadIDInGroup.xy
dcl_temps 5
dcl_tgsm_structured g0, 288, 18
dcl_thread_group 64, 1, 1
ishl r0.xy, vThreadGroupID.xy, l(4, 4, 0, 0)
iadd r0.xy, r0.xy, l(-1, -1, 0, 0)
iadd r0.zw, cb0[0].xy, l(0, 0, -1, -1)
mov r1.zw, l(0, 0, 0, 0)
mov r2.x, vThreadIDInGroup.x
loop
uge r2.y, r2.x, l(324)
breakc_nz r2.y
udiv r3.x, r4.x, r2.x, l(18)
mov r4.y, r3.x
iadd r2.yz, r0.xy, r4.xy
imax r2.yz, r2.yz, l(0, 0, 0, 0)
imin r1.xy, r0.zw, r2.yz
ishl r2.y, r4.x, l(4)
ld_indexable(texture2d)(float,float,float,float) r4, r1, t0
store_structured g0, r3.x, r2.y, r4
iadd r2.x, r2.x, l(64)
endloop
sync_g_t
ishl r0.x, vThreadIDInGroup.x, l(4)
ld_structured r0, l(0), r0.x, g0
store_uav_typed u0, vThreadIDInGroup.xyyy, r0
ret
