cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 4
dcl_uav_structured u0, 4
dcl_input vThreadIDInGroupFlattened
dcl_input vThreadID.x
dcl_temps 2
dcl_tgsm_structured g0, 512, 2
dcl_thread_group 128, 1, 1
ishl r0.x, vThreadIDInGroupFlattened.x, l(2)
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.y, vThreadID.x, l(0), t0.x
store_structured g0.x, l(0), r0.x, r0.y
sync_g_t
mov r0.zw, l(0, 0, 0, 1)
loop
uge r1.x, r0.w, l(128)
breakc_nz r1.x
ld_structured r1.x, r0.z, r0.x, g0.x
uge r1.y, vThreadIDInGroupFlattened.x, r0.w
if_nz r1.y
iadd r1.y, -r0.w, vThreadIDInGroupFlattened.x
ishl r1.y, r1.y, l(2)
ld_structured r1.y, r0.z, r1.y, g0.x
iadd r1.x, r1.y, r1.x
endif
iadd r0.z, -r0.z, l(1)
store_structured g0.x, r0.z, r0.x, r1.x
sync_g_t
ishl r0.w, r0.w, l(1)
endloop
ld_structured r0.x, l(1), r0.x, g0.x
iadd r0.x, -r0.y, r0.x
store_structured u0.x, vThreadID.x, l(0), r0.x
ret
