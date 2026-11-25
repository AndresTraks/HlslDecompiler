cs_5_0
dcl_globalFlags refactoringAllowed
dcl_immediateConstantBuffer { { 0, 0, 0, 0 }, { 0.000000, 0.000000, 0.000000, 0 }, { 0.000000, 0.000000, 0.000000, 0 }, { 0.000000, 0.000000, 0.000000, 0 }, { 0, 0.000000, 0.000000, 0 }, { 0, 0.000000, 0.000000, 0 }, { 0, 0.000000, 0.000000, 0 }, { 0, 0.000000, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 } }
dcl_resource_structured t0, 16
dcl_uav_structured u0, 4
dcl_input vThreadIDInGroupFlattened
dcl_temps 3
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadIDInGroupFlattened.x, l(0), t0
iadd r1.x, vThreadIDInGroupFlattened.x, l(64)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1, r1.x, l(0), t0.wzyx
uge r0.y, r0.y, l(4)
if_nz r0.y
and r0.x, r0.x, l(3)
ieq r0.y, r0.z, l(2)
if_nz r0.y
iadd r2.x, l(64), -icb[r0.x].x
imul null, r2.y, r0.w, icb[r0.x].x
imad r2.x, r2.x, r1.x, r2.y
iadd r2.x, r2.x, l(32)
ushr r2.x, r2.x, l(6)
endif
if_z r0.y
ieq r0.y, r0.z, l(3)
if_nz r0.y
iadd r0.z, l(64), -icb[r0.x].y
imul null, r2.y, r0.w, icb[r0.x].y
imad r0.z, r0.z, r1.x, r2.y
iadd r0.z, r0.z, l(32)
ushr r2.x, r0.z, l(6)
endif
if_z r0.y
iadd r0.y, l(64), -icb[r0.x].z
imul null, r0.x, r0.w, icb[r0.x].z
imad r0.x, r0.y, r1.x, r0.x
iadd r0.x, r0.x, l(32)
ushr r1.x, r0.x, l(6)
else
mov r1.x, r2.x
endif
else
mov r1.x, r2.x
endif
else
mov r1.x, l(255)
endif
and r0.x, r1.w, l(3)
ieq r0.xyz, r0.xxx, l(1, 2, 3, 0)
movc r2.zw, r0.zz, r1.xy, r1.yx
mov r2.xy, r1.wz
movc r2.yzw, r0.yyy, r1.xyz, r2.yzw
movc r0, r0.x, r1.xzyw, r2
ishl r0.yzw, r0.yzw, l(0, 8, 16, 24)
or r0.x, r0.y, r0.x
or r0.x, r0.z, r0.x
or r0.x, r0.w, r0.x
store_structured u0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
ret
