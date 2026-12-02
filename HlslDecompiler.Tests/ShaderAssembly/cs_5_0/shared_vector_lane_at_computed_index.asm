cs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_structured u0, 4
dcl_input vThreadIDInGroup.x
dcl_temps 1
dcl_tgsm_raw g0, 16
dcl_thread_group 4, 1, 1
imul null, r0.x, vThreadIDInGroup.x, l(3)
ishl r0.y, vThreadIDInGroup.x, l(2)
store_raw g0.x, r0.y, r0.x
iadd r0.x, -r0.y, l(12)
sync_g_t
atomic_iadd g0, r0.x, l(5)
sync_g_t
ld_raw r0.x, l(0), g0.x
store_structured u0.x, vThreadIDInGroup.x, l(0), r0.x
ret
