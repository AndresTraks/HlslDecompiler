cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 4
dcl_uav_structured u0, 4
dcl_input vThreadGroupID.x
dcl_input vThreadIDInGroup.x
dcl_temps 3
dcl_tgsm_structured g0, 4, 256
dcl_thread_group 128, 1, 1
ishl r0.x, vThreadIDInGroup.x, l(1)
imad r0.y, vThreadGroupID.x, l(256), r0.x
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.z, r0.y, l(0), t0.x
store_structured g0.x, r0.x, l(0), r0.z
imad r0.z, vThreadIDInGroup.x, l(2), l(1)
iadd r0.w, r0.y, l(1)
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r1.x, r0.w, l(0), t0.x
store_structured g0.x, r0.z, l(0), r1.x
iadd r1.x, r0.x, l(2)
mov r1.yz, l(0, 1, 128, 0)
loop
uge r1.w, l(0), r1.z
breakc_nz r1.w
sync_g_t
ult r1.w, vThreadIDInGroup.x, r1.z
if_nz r1.w
imad r1.w, r1.y, r0.z, l(-1)
imad r2.x, r1.y, r1.x, l(-1)
ld_structured r1.w, r1.w, l(0), g0.x
ld_structured r2.y, r2.x, l(0), g0.x
add r1.w, r1.w, r2.y
store_structured g0.x, r2.x, l(0), r1.w
endif
ishl r1.y, r1.y, l(1)
ushr r1.z, r1.z, l(1)
endloop
sync_g_t
ld_structured r0.x, r0.x, l(0), g0.x
store_structured u0.x, r0.y, l(0), r0.x
ld_structured r0.x, r0.z, l(0), g0.x
store_structured u0.x, r0.w, l(0), r0.x
ret
