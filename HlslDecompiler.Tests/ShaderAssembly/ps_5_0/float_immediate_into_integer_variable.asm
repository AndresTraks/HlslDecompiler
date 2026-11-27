ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_structured u1, 16
dcl_uav_structured u2, 16
dcl_uav_structured u3, 16
dcl_output o0.x
dcl_temps 2
ieq r0.x, cb0[0].x, l(0)
if_z cb0[0].x
imm_atomic_alloc r1.x, u1
store_structured u1, r1.x, l(0), l(1, 1, 1, 1)
mov r0.y, l(10)
endif
if_z r0.x
ieq r0.x, cb0[0].x, l(1)
if_nz r0.x
imm_atomic_alloc r1.x, u2
store_structured u2, r1.x, l(0), l(1, 1, 1, 1)
mov r0.xyz, l(NaN, 10, NaN, 0)
else
mov r0.xz, l(0, 0, 0, 0)
endif
else
mov r0.xz, l(-1, 0, -1, 0)
endif
not r0.zw, r0.zx
and r0.z, r0.w, r0.z
if_nz r0.z
ieq r0.x, cb0[0].x, l(2)
if_nz r0.x
imm_atomic_alloc r1.x, u3
store_structured u3, r1.x, l(0), l(1, 1, 1, 1)
mov o0.x, l(10)
else
mov o0.x, r0.y
endif
else
mov o0.x, r0.y
endif
retc_nz r0.x
mov o0.x, l(0)
ret
