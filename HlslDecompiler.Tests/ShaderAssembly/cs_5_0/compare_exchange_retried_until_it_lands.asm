cs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_raw u0
dcl_uav_structured u1, 4
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 64, 1, 1
utof r0.x, vThreadID.x
bfi r0.y, l(4), l(2), vThreadID.x, l(0)
ld_raw_indexable(raw_buffer)(mixed,mixed,mixed,mixed) r0.z, r0.y, u0.x
mov r0.w, r0.z
mov r1.x, l(0)
loop
uge r1.y, r1.x, l(32)
breakc_nz r1.y
mad r1.y, r0.x, l(0.5), r0.w
imm_atomic_cmp_exch r2.x, u0, r0.y, r0.w, r1.y
ieq r1.y, r0.w, r2.x
if_nz r1.y
mov r0.w, r2.x
break
endif
iadd r1.x, r1.x, l(1)
mov r0.w, r2.x
endloop
store_structured u1.x, vThreadID.x, l(0), r0.w
ret
