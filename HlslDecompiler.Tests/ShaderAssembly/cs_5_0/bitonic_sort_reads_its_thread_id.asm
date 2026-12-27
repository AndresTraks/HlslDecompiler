cs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_structured u0, 4
dcl_input vThreadIDInGroupFlattened
dcl_input vThreadGroupID.x
dcl_temps 3
dcl_tgsm_structured g0, 4, 128
dcl_thread_group 128, 1, 1
imad r0.x, vThreadGroupID.x, l(128), vThreadIDInGroupFlattened.x
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.y, r0.x, l(0), u0.x
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.y
sync_g_t
mov r0.y, vThreadIDInGroupFlattened.x
mov r0.z, l(2)
loop
ult r0.w, l(128), r0.z
breakc_nz r0.w
ushr r0.w, r0.z, l(1)
mov r1.x, r0.y
mov r1.y, r0.w
loop
uge r1.z, l(0), r1.y
breakc_nz r1.z
xor r1.z, r1.y, r1.x
ld_structured r1.w, r1.x, l(0), g0.x
ld_structured r2.x, r1.z, l(0), g0.x
and r2.y, r0.z, r1.x
ieq r2.y, r2.y, l(0)
sync_g_t
ult r2.z, r1.x, r1.z
ult r2.w, r2.x, r1.w
ieq r2.y, r2.y, r2.w
and r2.y, r2.y, r2.z
if_nz r2.y
store_structured g0.x, r1.x, l(0), r2.x
store_structured g0.x, r1.z, l(0), r1.w
endif
sync_g_t
ushr r1.y, r1.y, l(1)
endloop
ishl r0.z, r0.z, l(1)
endloop
ld_structured r0.y, vThreadIDInGroupFlattened.x, l(0), g0.x
store_structured u0.x, r0.x, l(0), r0.y
ret
