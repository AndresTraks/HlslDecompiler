cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 16
dcl_input vThreadID.x
dcl_temps 3
dcl_thread_group 1, 1, 1
if_nz cb0[0].x
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), t0.xwyz
else
mov r0, l(0, 0, 0, 0)
endif
iadd r1.x, vThreadID.x, l(1)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1.x, r1.x, l(12), t0.x
uge r1.y, r1.x, r0.z
if_nz r1.y
iadd r1.x, -r0.z, r1.x
imul null, r1.y, r1.x, l(-12)
imad r1.y, r0.w, r0.w, r1.y
utof r1.y, r1.y
sqrt r1.y, r1.y
mad r1.y, r1.y, l(0.166666672), l(1)
ftou r0.z, r1.y
iadd r1.y, -r0.z, r0.w
iadd r0.w, r1.y, l(-1)
iadd r1.y, r0.z, l(-1)
imul null, r1.y, r0.w, r1.y
imad r1.y, r1.y, l(-3), r1.x
iadd r1.z, -r0.z, r0.w
imul null, r2.x, r1.z, l(3)
ult r2.x, r1.y, r2.x
if_nz r2.x
udiv r1.x, null, r1.y, r1.z
mov r1.w, l(1)
else
mov r1.xyw, r1.zzz
endif
else
mov r1, l(0, 0, 0, 0)
endif
iadd r0, r0.xzwy, r1
store_structured u0, vThreadID.x, l(0), r0
ret
