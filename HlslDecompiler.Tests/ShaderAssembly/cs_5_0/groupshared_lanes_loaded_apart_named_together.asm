cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadIDInGroup.xy
dcl_input vThreadID.xy
dcl_temps 5
dcl_tgsm_structured g0, 288, 18
dcl_thread_group 16, 16, 1
ishl r0.x, vThreadIDInGroup.x, l(4)
utof r1, vThreadID.xyxy
store_structured g0, vThreadIDInGroup.y, r0.x, r1
sync_g_t
mov r0.yzw, l(0, 0, 0, 0)
mov r1.x, l(0)
loop
ige r1.y, r1.x, l(3)
breakc_nz r1.y
iadd r1.y, r1.x, vThreadIDInGroup.y
mov r2.xyz, r0.yzw
mov r1.z, l(0)
loop
ige r1.w, r1.z, l(3)
breakc_nz r1.w
iadd r1.w, r1.z, vThreadIDInGroup.x
ishl r2.w, r1.w, l(4)
ld_structured r3.x, r1.y, r2.w, g0.x
imad r4.xy, r1.ww, l(16, 16, 0, 0), l(4, 8, 0, 0)
ld_structured r3.y, r1.y, r4.x, g0.x
ld_structured r3.z, r1.y, r4.y, g0.x
add r2.xyz, r2.xyz, r3.xyz
iadd r1.z, r1.z, l(1)
endloop
mov r0.yzw, r2.xyz
iadd r1.x, r1.x, l(1)
endloop
iadd r1.x, vThreadIDInGroup.y, l(1)
iadd r0.x, r0.x, l(16)
ld_structured r1, r1.x, r0.x, g0
mad r0.xyz, r0.yzw, l(0.111111112, 0.111111112, 0.111111112, 0), -r1.xyz
mad r1.xyz, cb0[0].xxx, r0.xyz, r1.xyz
store_uav_typed u0, vThreadID.xyyy, r1
ret
