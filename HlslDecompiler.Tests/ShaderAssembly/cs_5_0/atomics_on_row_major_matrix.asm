cs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_structured u0, 24
dcl_uav_structured u1, 24
dcl_uav_structured u2, 16
dcl_input vThreadID.x
dcl_temps 2
dcl_tgsm_raw g0, 16
dcl_thread_group 8, 1, 1
if_z vThreadID.x
store_raw g0, l(0), l(0, 0, 0, 0)
endif
sync_g_t
atomic_iadd g0, l(8), vThreadID.x
ishl r0.x, l(1), vThreadID.x
mov r1.xz, vThreadID.xx
mov r1.yw, l(0, 20, 0, 8)
atomic_or u0, r1.xyxx, r0.x
atomic_or u1, r1.xyxx, r0.x
atomic_umax u0, r1.zwzz, vThreadID.x
mov r0.x, vThreadID.x
mov r0.y, l(4)
atomic_umax u1, r0.xyxx, vThreadID.x
sync_g_t
ld_raw r0, l(0), g0
store_structured u2, vThreadID.x, l(0), r0
ret
