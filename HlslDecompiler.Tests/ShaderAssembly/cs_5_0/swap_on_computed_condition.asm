cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 16
dcl_input vThreadIDInGroupFlattened
dcl_temps 4
dcl_tgsm_structured g0, 32, 64
dcl_thread_group 64, 1, 1
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r0, vThreadIDInGroupFlattened.x, l(0), t0
iadd r1.xy, vThreadIDInGroupFlattened.xx, l(64, 128, 0, 0)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r2, r1.x, l(0), t0
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1.x, r1.y, l(0), t0.x
and r1.x, r1.x, l(7)
ult r1.y, r1.x, l(6)
if_nz r1.y
and r0, r0, l(-4, -4, -4, -4)
or r2, r2, l(3, 3, 3, 3)
iadd r1.yzw, -r0.xyz, r2.xyz
ult r1.x, r1.x, l(3)
if_nz r1.x
iadd r1.x, vThreadIDInGroupFlattened.x, l(192)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r3.xyz, r1.xxx, l(0), t0.xyz
iadd r3.xyz, -r0.xyz, r3.xyz
imul null, r3.xy, r1.yz, r3.xy
iadd r1.x, r3.y, r3.x
imad r1.x, r1.w, r3.z, r1.x
ilt r3.x, l(0), r1.x
itof r1.x, r1.x
mul r1.x, r1.x, l(63.4999886)
ftou r1.x, r1.x
imul null, r3.yz, r1.yz, r1.yz
iadd r3.y, r3.z, r3.y
imad r3.y, r1.w, r1.w, r3.y
ishl r3.y, r3.y, l(5)
ult r1.x, r3.y, r1.x
and r1.x, r1.x, r3.x
swapc r2, r0, r1.x, r2, r0
else
iadd r1.x, vThreadIDInGroupFlattened.x, l(192)
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r3.xyz, r1.xxx, l(0), t0.xyz
iadd r3.xyz, -r0.xyz, r3.xyz
imul null, r3.xy, r1.yz, r3.xy
iadd r1.x, r3.y, r3.x
imad r1.x, r1.w, r3.z, r1.x
ilt r3.x, l(0), r1.x
itof r1.x, r1.x
mul r1.x, r1.x, l(63.4999886)
ftou r1.x, r1.x
imul null, r1.yz, r1.yz, r1.yz
iadd r1.y, r1.z, r1.y
imad r1.y, r1.w, r1.w, r1.y
ishl r1.y, r1.y, l(5)
ult r1.x, r1.y, r1.x
and r1.x, r1.x, r3.x
swapc r2.xyz, r0.xyz, r1.xxx, r2.xyz, r0.xyz
endif
endif
store_structured g0, vThreadIDInGroupFlattened.x, l(0), r0
store_structured g0, vThreadIDInGroupFlattened.x, l(16), r2
sync_g_t
xor r0.x, vThreadIDInGroupFlattened.x, l(1)
ld_structured r1, r0.x, l(0), g0
imul null, r1, r1, l(3, 3, 3, 3)
ld_structured r0, r0.x, l(16), g0
xor r0, r0, r1
store_structured u0, vThreadIDInGroupFlattened.x, l(0), r0
ret
