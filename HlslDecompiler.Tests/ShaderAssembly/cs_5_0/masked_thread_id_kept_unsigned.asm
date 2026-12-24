cs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_structured u0, 4
dcl_uav_structured u1, 4
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
and r0.x, vThreadID.x, l(255)
iadd r0.z, vThreadID.x, l(1)
mov r0.y, l(0)
imm_atomic_cmp_exch r1.x, u0, r0.xyxx, l(0), r0.z
if_z r1.x
utof r0.z, vThreadID.x
store_structured u1.x, r0.x, l(0), r0.z
else
or r0.z, r1.x, l(-2147483648)
atomic_cmp_store u0, r0.xyxx, r1.x, r0.z
endif
ret
