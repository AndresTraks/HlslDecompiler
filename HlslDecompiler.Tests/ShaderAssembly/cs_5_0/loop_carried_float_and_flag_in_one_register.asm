cs_5_0
dcl_globalFlags refactoringAllowed
dcl_immediateConstantBuffer { { 1, 0, 0, 0 }, { 1.5, 0, 0, 0 }, { 2, 0, 0, 0 }, { 3, 0, 0, 0 }, { 5, 0, 0, 0 }, { 8, 0, 0, 0 }, { 12, 0, 0, 0 }, { 22.5, 0, 0, 0 } }
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_resource_buffer (uint,uint,uint,uint) t1
dcl_resource_texture2d (float,float,float,float) t2
dcl_resource_buffer (float,float,float,float) t3
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadID.x
dcl_temps 7
dcl_thread_group 64, 1, 1
ld_indexable(buffer)(uint,uint,uint,uint) r0.x, vThreadID.x, t1.x
ushr r0.yz, r0.xx, l(0, 8, 20, 0)
and r1.yz, r0.yz, l(0, 4095, 4095, 0)
and r0.yz, r0.xx, l(0, 254, 1, 0)
utof r2.xy, r0.yz
mul r0.y, r2.x, l(0.00196850393)
bfi r0.x, l(1), l(1), r0.x, l(0)
iadd r1.x, r1.y, r0.x
iadd r3.xy, r1.xz, l(-1, 0, 0, 0)
mov r3.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0.x, r3.x, t0.x
utof r0.zw, r1.yz
mov r2.z, l(1056964608)
add r0.zw, r0.zw, r2.yz
mov r1.w, l(0)
ld_indexable(texture2d)(float,float,float,float) r1.x, r1.y, t0.x
add r2.x, r0.x, r1.x
add r0.x, r0.x, -r1.x
lt r1.x, l(0), r0.x
lt r2.y, r0.x, l(0)
iadd r1.x, -r1.x, r2.y
itof r1.x, r1.x
mul r0.x, |r0.x|, l(0.25)
mov r3.x, l(0)
mov r3.y, cb0[0].y
mov r4.xy, l(22.5, 0, 0, 0)
mov r5.xy, l(22.5, 0, 0, 0)
mov r2.y, l(0)
loop
uge r2.z, r2.y, l(7)
breakc_nz r2.z
mul r2.zw, r3.xy, icb[r2.y].xx
mad r3.zw, r0.zw, cb0[0].xy, -r2.zw
sample_l_indexable(texture2d)(float,float,float,float) r3.z, r3.z, t0.x, s0, l(0)
mad r3.z, -r2.x, l(0.5), r3.z
ge r3.w, |r3.z|, r0.x
lt r4.z, icb[r2.y].x, r4.x
and r3.w, r3.w, r4.z
lt r4.z, l(0), r3.z
lt r3.z, r3.z, l(0)
iadd r3.z, -r4.z, r3.z
itof r3.z, r3.z
eq r6.y, r1.x, r3.z
mov r6.xz, icb[r2.y].xx
movc r4.xy, r3.ww, r6.xy, r4.xy
mad r2.zw, r0.zw, cb0[0].xy, r2.zw
sample_l_indexable(texture2d)(float,float,float,float) r2.z, r2.z, t0.x, s0, l(0)
mad r2.z, -r2.x, l(0.5), r2.z
ge r2.w, |r2.z|, r0.x
lt r3.z, icb[r2.y].x, r5.x
and r2.w, r2.w, r3.z
lt r3.z, l(0), r2.z
lt r2.z, r2.z, l(0)
iadd r2.z, -r3.z, r2.z
itof r2.z, r2.z
eq r6.w, r1.x, r2.z
movc r5.xy, r2.ww, r6.zw, r5.xy
iadd r2.y, r2.y, l(1)
endloop
min r0.x, r4.x, r5.x
add r0.z, r4.x, r5.x
div r0.x, r0.x, r0.z
add r0.x, -r0.x, l(0.5)
lt r0.z, r4.x, r5.x
movc r0.z, r0.z, r4.y, r5.y
and r0.x, r0.x, r0.z
max r0.x, r0.x, r0.y
lt r0.y, l(0.00999999978), r0.x
if_nz r0.y
ld_indexable(texture2d)(float,float,float,float) r0.yzw, r1.zww, t2.xyz
ld_indexable(buffer)(float,float,float,float) r2.xyz, vThreadID.xxx, t3.xyz
add r2, -r0.yzwy, r2.xyzx
mad r0, r0.x, r2, r0.yzwy
store_uav_typed u0, r1.yzzz, r0
endif
ret
