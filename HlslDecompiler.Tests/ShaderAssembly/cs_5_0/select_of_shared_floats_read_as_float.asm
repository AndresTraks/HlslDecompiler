cs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_structured u0, 4
dcl_input vThreadID.xy
dcl_temps 1
dcl_tgsm_raw g0, 4
dcl_tgsm_raw g1, 4
dcl_thread_group 8, 8, 1
ieq r0.xy, vThreadID.xy, l(0, 0, 0, 0)
and r0.x, r0.y, r0.x
if_nz r0.x
store_raw g0.x, l(0), l(1065353216)
store_raw g1.x, l(0), l(1073741824)
endif
sync_g_t
utof r0.x, vThreadID.y
ult r0.y, vThreadID.y, vThreadID.x
ld_raw r0.z, l(0), g1.x
ld_raw r0.w, l(0), g0.x
movc r0.y, r0.y, r0.z, r0.w
add r0.x, r0.x, r0.y
store_structured u0.x, vThreadID.x, l(0), r0.x
ret
