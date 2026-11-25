cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 8
dcl_resource_structured t1, 4
dcl_uav_structured u0, 8
dcl_uav_structured u1, 4
dcl_input vThreadID.x
dcl_temps 4
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=8)(mixed,mixed,mixed,mixed) r0.x, vThreadID.x, l(4), t0.x
iadd r0.yzw, vThreadID.xxx, l(0, 1, 2, 3)
ld_structured_indexable(structured_buffer, stride=8)(mixed,mixed,mixed,mixed) r0.y, r0.y, l(0), t0.x
ld_structured_indexable(structured_buffer, stride=8)(mixed,mixed,mixed,mixed) r0.z, r0.z, l(0), t0.x
ld_structured_indexable(structured_buffer, stride=8)(mixed,mixed,mixed,mixed) r0.w, r0.w, l(4), t0.x
ult r1.x, vThreadID.x, cb0[0].x
if_nz r1.x
ld_structured_indexable(structured_buffer, stride=8)(mixed,mixed,mixed,mixed) r1.x, vThreadID.x, l(0), t0.x
iadd r1.y, r0.x, cb0[0].y
else
mov r1.xy, l(0, 0, 0, 0)
endif
ieq r1.z, r1.x, l(3)
if_nz r1.z
mov r1.zw, l(0, 0, 1, 1)
else
ult r2.x, r0.x, r1.x
if_nz r2.x
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r1.z, r1.x, l(0), t1.x
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r1.w, r1.y, l(0), t1.x
else
iadd r1.x, r0.x, -r1.x
imad r2.x, l(3), r1.y, l(-6)
itof r2.y, r2.x
imul null, r2.z, r1.x, l(-12)
imad r2.x, r2.x, r2.x, r2.z
utof r2.x, r2.x
sqrt r2.x, r2.x
add r2.x, -r2.x, r2.y
add r2.x, r2.x, l(0.00100000005)
mad r2.x, r2.x, l(0.166666672), l(1)
ftou r2.x, r2.x
iadd r1.y, r1.y, -r2.x
iadd r1.y, r1.y, l(-1)
iadd r2.y, r2.x, l(-1)
imul null, r2.y, r1.y, r2.y
imad r1.x, r2.y, l(-3), r1.x
iadd r2.y, -r2.x, r1.y
imul null, r2.z, r2.y, l(3)
ult r2.z, r1.x, r2.z
if_nz r2.z
ieq r2.z, cb0[0].z, l(1)
udiv r2.w, null, r1.x, r2.y
imad r1.x, -r2.w, r2.y, r1.x
iadd r1.x, r2.x, r1.x
ige r2.y, r2.x, cb0[0].z
ishl r3.x, cb0[0].z, l(1)
iadd r3.y, -r2.x, r3.x
iadd r3.y, r2.z, r3.y
movc r2.y, r2.y, r3.y, r2.x
and r2.w, r2.w, l(1)
iadd r2.x, -r1.x, r2.x
iadd r1.y, r1.y, r2.x
movc r1.x, r2.w, r1.x, r1.y
ige r1.y, r1.x, cb0[0].z
iadd r2.x, -r1.x, r3.x
iadd r2.x, r2.z, r2.x
movc r1.x, r1.y, r2.x, r1.x
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r1.z, r2.y, l(0), t1.x
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r1.w, r1.x, l(0), t1.x
else
mov r1.zw, l(0, 0, 0.5, 0.5)
endif
endif
endif
store_structured u0.xy, vThreadID.xx, l(0), r1.zw
imad r0.x, r0.y, r0.z, r0.x
iadd r0.x, r0.w, r0.x
store_structured u1.x, vThreadID.x, l(0), r0.x
ret
