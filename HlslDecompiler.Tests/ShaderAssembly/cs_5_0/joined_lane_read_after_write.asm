cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 4
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
if_nz cb0[0].x
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadID.x, l(0), t0
round_pi r0, r0
ftou r0, r0
ishl r0, r0, l(1, 1, 1, 1)
iadd r0.x, r0.y, r0.x
iadd r0.x, r0.z, r0.x
iadd r0.y, r0.x, l(-3)
and r0.z, cb0[0].x, l(4)
movc r1.x, r0.z, l(4), l(3)
umax r0.x, r0.w, r1.x
ushr r0.w, r0.x, l(1)
iadd r1.x, r0.w, l(-1)
imul null, r1.y, r0.w, r1.x
imad r0.w, r1.x, r0.w, -r0.w
iadd r0.w, r0.w, l(1)
imul null, r0.w, r0.w, l(3)
imad r1.x, r1.y, l(3), l(1)
movc r0.z, r0.z, r0.w, r1.x
iadd r0.z, r0.z, r0.y
else
mov r0.xyz, l(0, 0, 3, 0)
endif
ieq r0.w, r0.z, l(3)
if_z r0.w
imad r0.x, r0.y, r0.x, r0.z
endif
store_structured u0.x, vThreadID.x, l(0), r0.x
ret
