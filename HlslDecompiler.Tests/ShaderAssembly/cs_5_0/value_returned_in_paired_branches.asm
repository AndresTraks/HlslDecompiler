cs_5_0
dcl_globalFlags refactoringAllowed
dcl_immediateConstantBuffer { { 0, 0, 0, 0 }, { 0.000000, 0.000000, 0.000000, 0 }, { 0.000000, 0.000000, 0.000000, 0 }, { 0.000000, 0.000000, 0.000000, 0 }, { 0, 0.000000, 0.000000, 0 }, { 0, 0.000000, 0.000000, 0 }, { 0, 0.000000, 0.000000, 0 }, { 0, 0.000000, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 }, { 0, 0, 0.000000, 0 } }
dcl_resource_structured t0, 16
dcl_uav_structured u0, 4
dcl_input vThreadIDInGroupFlattened
dcl_temps 5
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0.x, vThreadIDInGroupFlattened.x, l(0), t0.x
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0.y, vThreadIDInGroupFlattened.x, l(8), t0.x
iadd r0.zw, vThreadIDInGroupFlattened.xx, l(0, 0, 64, 128)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1.xyz, r0.zzz, l(0), t0.xyz
and r1.xyz, r1.xyz, l(255, 255, 255, 0)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r2.xyz, r0.www, l(0), t0.xyz
and r2.xyz, r2.xyz, l(255, 255, 255, 0)
and r0.xy, r0.xy, l(3, 3, 0, 0)
ieq r0.z, r0.y, l(2)
if_nz r0.z
iadd r0.w, l(64), -icb[r0.x].x
imul null, r3.xyz, r2.xyz, icb[r0.x].xxx
imad r3.xyz, r0.www, r1.xyz, r3.xyz
iadd r3.xyz, r3.xyz, l(32, 32, 32, 0)
ushr r3.xyz, r3.xyz, l(6, 6, 6, 0)
endif
if_z r0.z
ieq r0.y, r0.y, l(3)
if_nz r0.y
iadd r0.z, l(64), -icb[r0.x].y
imul null, r4.xyz, r2.xyz, icb[r0.x].yyy
imad r4.xyz, r0.zzz, r1.xyz, r4.xyz
iadd r4.xyz, r4.xyz, l(32, 32, 32, 0)
ushr r3.xyz, r4.xyz, l(6, 6, 6, 0)
endif
if_z r0.y
iadd r0.y, l(64), -icb[r0.x].z
imul null, r0.xzw, r2.xyz, icb[r0.x].zzz
imad r0.xyz, r0.yyy, r1.xyz, r0.xzw
iadd r0.xyz, r0.xyz, l(32, 32, 32, 0)
ushr r3.xyz, r0.xyz, l(6, 6, 6, 0)
endif
endif
ishl r0.xy, r3.yz, l(8, 16, 0, 0)
or r0.x, r0.x, r3.x
or r0.x, r0.y, r0.x
store_structured u0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
ret
