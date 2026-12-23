cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadGroupID.xy
dcl_input vThreadIDInGroup.xy
dcl_temps 4
dcl_tgsm_structured g0, 288, 18
dcl_thread_group 16, 16, 1
ishl r0.xy, vThreadGroupID.xy, l(4, 4, 0, 0)
iadd r0.xy, r0.xy, l(-1, -1, 0, 0)
imad r0.z, vThreadIDInGroup.y, l(16), vThreadIDInGroup.x
mov r1.zw, l(0, 0, 0, 0)
mov r0.w, r0.z
loop
uge r2.x, r0.w, l(324)
breakc_nz r2.x
udiv r2.x, r3.x, r0.w, l(18)
ishl r2.y, r3.x, l(4)
mov r3.y, r2.x
iadd r1.xy, r0.xy, r3.xy
ld_indexable(texture2d)(float,float,float,float) r3, r1, t0
store_structured g0, r2.x, r2.y, r3
iadd r0.w, r0.w, l(256)
endloop
sync_g_t
ishl r0.x, vThreadIDInGroup.x, l(4)
ld_structured r1, vThreadIDInGroup.y, r0.x, g0
iadd r0.yz, r0.xx, l(0, 16, 32, 0)
ld_structured r2, vThreadIDInGroup.y, r0.y, g0
add r1, r1, r2
ld_structured r2, vThreadIDInGroup.y, r0.z, g0
add r1, r1, r2
iadd r2.xy, vThreadIDInGroup.yy, l(1, 2, 0, 0)
ld_structured r3, r2.x, r0.x, g0
add r1, r1, r3
ld_structured r3, r2.x, r0.y, g0
add r1, r1, r3
ld_structured r3, r2.x, r0.z, g0
add r1, r1, r3
ld_structured r3, r2.y, r0.x, g0
add r1, r1, r3
ld_structured r3, r2.y, r0.y, g0
add r1, r1, r3
ld_structured r0, r2.y, r0.z, g0
add r0, r0, r1
imad r1, vThreadGroupID.xyyy, l(16, 16, 16, 16), vThreadIDInGroup.xyyy
mul r0, r0, l(0.111111112, 0.111111112, 0.111111112, 0.111111112)
store_uav_typed u0, r1, r0
ret
